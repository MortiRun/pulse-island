using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

internal sealed record PulsePrefs(string Theme="Система", int Opacity=82, bool Pet=true) {
    static string PathForPrefs => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PulseIslandPortable","appearance.json");
    public static PulsePrefs Read(){
        try{
            if(new FileInfo(PathForPrefs).Length>4096)return new();
            var p=JsonSerializer.Deserialize<PulsePrefs>(File.ReadAllText(PathForPrefs));
            return p is {Opacity:100 or 82 or 62, Theme:"Система" or "Тёмная" or "Светлая" or "Медь"}?p:new();
        }catch{return new();}
    }
    public void Save(){try{Directory.CreateDirectory(Path.GetDirectoryName(PathForPrefs)!);File.WriteAllText(PathForPrefs,JsonSerializer.Serialize(this));}catch{}}
}

internal sealed class PulseSignals : IDisposable {
    static string Channel => Environment.GetEnvironmentVariable("PULSE_ISLAND_QA_PIPE")=="1" ? "PulseIsland.Portable.Events.v28.qa" : "PulseIsland.Portable.Events.v28";
    readonly CancellationTokenSource cts=new();
    public event Action<string>? Received;
    public static bool IsCallback(string[] a) => a.Length>0&&(a[0]=="--codex-notify"||a[0]=="--dot-notify"||a[0]=="--codex-stop"||a[0]=="--chat-reply"||a[0]=="--dot-working"||a[0]=="--dot-done");
    public static int Callback(string[] a){
        if(a[0]=="--dot-notify")return Send("dot")?0:2; if(a[0]=="--chat-reply")return Send("chat-reply")?0:2; if(a[0]=="--dot-working")return Send("dot-working")?0:2; if(a[0]=="--dot-done")return Send("dot-done")?0:2;
        if(a[0]=="--codex-stop"){
            try{
                char[] block=new char[2048];int count=0,n;
                while((n=Console.In.Read(block,0,block.Length))>0&&count<=1_000_000)count+=n;
                if(count<=1_000_000)Send("codex");
            }catch{}
            return 0;
        }
        if(a.Length!=2||a[1].Length>1_000_000)return 0;
        try{
            using var json=JsonDocument.Parse(a[1],new JsonDocumentOptions{MaxDepth=32});
            if(json.RootElement.TryGetProperty("type",out var item)&&item.GetString()=="agent-turn-complete")Send("codex");
        }catch{}
        return 0;
    }
    static bool Send(string source){
        try{
            using var p = new NamedPipeClientStream(".",Channel,PipeDirection.Out,PipeOptions.CurrentUserOnly);
            p.Connect(700);p.WriteByte(source switch{"codex"=>(byte)1,"chat-reply"=>(byte)5,"dot-working"=>(byte)6,"dot-done"=>(byte)7,_=>(byte)2});return true;
        }catch{return false;}
    }
    static string? LegacyChannel {
        get {
            if (Environment.GetEnvironmentVariable("PULSE_ISLAND_QA_PIPE")=="1")
                return "PulseIsland.LegacyCompat.qa";
            var profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PulseIslandPortable");
            return File.Exists(Path.Combine(profile,"local-legacy-bridge.on")) ? "PulseIsland.Events.v03" : null;
        }
    }
    public Task Listen() {
        var legacy=LegacyChannel;
        return legacy==null ? ListenChannel(Channel) : Task.WhenAll(ListenChannel(Channel), ListenChannel(legacy));
    }
    async Task ListenChannel(string channel){
        while(!cts.IsCancellationRequested){
            try{
                using var p=new NamedPipeServerStream(channel,PipeDirection.In,1,PipeTransmissionMode.Byte,PipeOptions.CurrentUserOnly|PipeOptions.Asynchronous);
                await p.WaitForConnectionAsync(cts.Token).ConfigureAwait(false);
                using var deadline=CancellationTokenSource.CreateLinkedTokenSource(cts.Token);deadline.CancelAfter(850);
                byte[] data=new byte[1];
                if(await p.ReadAsync(data, deadline.Token).ConfigureAwait(false)==1){
                    if(data[0]==1)Received?.Invoke("Codex");
                    if(data[0]==2)Received?.Invoke("Dot"); if(data[0]==3)Received?.Invoke("ChatTyping"); if(data[0]==4)Received?.Invoke("ChatSent"); if(data[0]==5)Received?.Invoke("ChatReply"); if(data[0]==6)Received?.Invoke("DotWorking"); if(data[0]==7)Received?.Invoke("DotDone");
                }
            }catch(OperationCanceledException) when(cts.IsCancellationRequested){break;}
            catch {if(!cts.IsCancellationRequested)await Task.Delay(250).ConfigureAwait(false);}
        }
    }
    public void Dispose()=>cts.Cancel();
}

internal sealed class ToastFeed {
    UserNotificationListener? listener;
    readonly HashSet<uint> baseline=new();
    public bool Enabled{get;private set;}
    public bool Busy{get;private set;}
    public bool ShowTitle{get;set;}
    public string Status{get;private set;}="Выключены. Нужен доступ Windows.";
    public string PackageIdentity{
        get{
            try{return Windows.ApplicationModel.Package.Current.Id.Name;}
            catch{return "portable";}
        }
    }
    public async Task Enable(){
        if(Busy||Enabled)return;
        Busy=true;
        try{
            listener=UserNotificationListener.Current;
            var access=await listener.RequestAccessAsync();
            if(access!=UserNotificationListenerAccessStatus.Allowed){Status="Windows не дала доступ к уведомлениям.";return;}
            var list=await listener.GetNotificationsAsync(NotificationKinds.Toast);
            baseline.Clear(); foreach(var item in list)baseline.Add(item.Id);
            Enabled=true;Status="Доступ получен. Ждём новые уведомления.";
        }catch{Status=PackageIdentity=="portable"?"Этой сборке Windows не открыла уведомления; нужна версия MSIX.":"Не удалось подключить уведомления Windows.";}
        finally{Busy=false;}
    }
    public void Disable(){ Enabled=false;baseline.Clear();Status="Выключены. Нужен доступ Windows.";}
    public async Task<List<(string source,string title,string? app)>> Poll(){
        var hits=new List<(string,string,string?)>();
        if(!Enabled||Busy||listener==null)return hits;
        Busy=true;
        try{
            if(listener.GetAccessStatus()!=UserNotificationListenerAccessStatus.Allowed){
                Disable();Status="Доступ к уведомлениям отозван.";return hits;
            }
            foreach(var n in (await listener.GetNotificationsAsync(NotificationKinds.Toast)).OrderBy(n=>n.CreationTime).ThenBy(n=>n.Id)){
                if(!Enabled)break;
                if(!baseline.Add(n.Id))continue;
                string source;
                try{ source=n.AppInfo.DisplayInfo.DisplayName; }catch{source="Windows";}
                string? app=null;
                try { app=NativeWorkspace.PackagedSender(n.AppInfo.AppUserModelId); } catch {}
                string details="";
                if(ShowTitle){
                    try{
                        var binding=n.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
                        details=binding?.GetTextElements().FirstOrDefault()?.Text??"";
                        if(details.Length>70)details=details[..70];
                    }catch{}
                }
                if(source.Length>32)source=source[..32];
                hits.Add((source,details,app));
            }
        }catch{ Disable();Status="Windows остановила чтение уведомлений.";}
        finally{Busy=false;}
        return hits.TakeLast(8).ToList();
    }
}

internal sealed class EndpointPeak : IDisposable {
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface EnumDevice{
        [PreserveSig]int EnumAudioEndpoints(int flow,int mask,out Devices list);
        [PreserveSig]int GetDefaultAudioEndpoint(int flow,int role,out Device device);
    }
    [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Devices{
        [PreserveSig]int GetCount(out uint count);
        [PreserveSig]int Item(uint i,out Device device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Device{
        [PreserveSig]int Activate(ref Guid id,uint context,IntPtr parameters,[MarshalAs(UnmanagedType.IUnknown)] out object obj); [PreserveSig]int OpenPropertyStore(uint access,out IntPtr p); [PreserveSig]int GetId(out IntPtr id);
    }
    [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Meter{
        [PreserveSig]int GetPeakValue(out float value);
    }
    readonly List<(Meter Api,string Id)> meters=new();readonly AudioPeakGate quality=new();readonly Dictionary<string,(float Min,float Max,int N)> optSamples=new();public bool Diagnostics {get;set;}
    DateTime renewal;
    public bool Available=>meters.Count>0;
    public int Count=>meters.Count;
    static void Release(object? obj){if(obj!=null&&Marshal.IsComObject(obj))try{Marshal.ReleaseComObject(obj);}catch{}}
    void Add(Device d) {
        try{string label="fallback-"+meters.Count;IntPtr ptr=IntPtr.Zero;try{if(d.GetId(out ptr)>=0&&ptr!=IntPtr.Zero)label=Marshal.PtrToStringUni(ptr)??label;}catch{}finally{if(ptr!=IntPtr.Zero)Marshal.FreeCoTaskMem(ptr);}var id=typeof(Meter).GUID;if(d.Activate(ref id,23,IntPtr.Zero,out var x)>=0&&x is Meter m)meters.Add((m,label));else Release(x);}
        finally{Release(d);}
    }
    void Renew(){
        Dispose();
        EnumDevice? e=null; Devices? list=null;
        try{
            const int Render=0,Active=1,Multimedia=1;
            var kind=Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))!;
            e=(EnumDevice)Activator.CreateInstance(kind)!;
            if(e.EnumAudioEndpoints(Render,Active,out list)>=0 && list.GetCount(out var count)>=0){
                for(uint i=0;i<Math.Min(count,12);i++)if(list.Item(i,out var device)>=0&&device!=null)Add(device);
            }
            if(meters.Count==0 && e.GetDefaultAudioEndpoint(Render,Multimedia,out var fallback)>=0&&fallback!=null)Add(fallback);
        }catch{}finally{Release(list);Release(e);}
    }
    public float Read(){
        if(DateTime.UtcNow>=renewal){renewal=DateTime.UtcNow.AddSeconds(meters.Count==0?3:8);Renew();}
        float highest=0;
        var now=DateTime.UtcNow;foreach(var m in meters){try{if(m.Api.GetPeakValue(out var p)>=0&&float.IsFinite(p)){if(Diagnostics){var q=optSamples.TryGetValue(m.Id,out var old)?old:(Min:p,Max:p,N:0);optSamples[m.Id]=(Math.Min(q.Min,p),Math.Max(q.Max,p),q.N+1);}highest=Math.Max(highest,quality.Candidate(m.Id,p,now));}}catch{}}
        return Math.Clamp(highest,0,1);
    }
    public string Report()=>string.Join(" | ",optSamples.Values.Select((s,i)=>FormattableString.Invariant($"endpoint {i+1}: {s.Min:F5}..{s.Max:F5} ({s.N})")));public void Dispose(){foreach(var m in meters)Release(m.Api);meters.Clear();}
}

internal static class NativeWorkspace {
    [ComImport,Guid("2e941141-7f97-4756-ba1d-9decde894a3d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ActivationManager {
        [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string aumid,[MarshalAs(UnmanagedType.LPWStr)] string? arguments,uint options,out uint pid);
    }
    internal const string PackageFamily="OpenAI.Codex_2p2nqsd0c76g0";
    public static uint Launch()=>LaunchRegistered(PackageFamily+"!App");
    internal static string? PackagedSender(string? id){
        if(string.IsNullOrWhiteSpace(id)||id.Length>130)return null;
        // Only accept packaged identities supplied by the Windows notification service.
        return System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[A-Za-z0-9][A-Za-z0-9.-]{2,49}_[a-z0-9]{13}![A-Za-z][A-Za-z0-9.-]{0,63}\z",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant)?id:null;
    }
    public static uint LaunchRegistered(string id) {
        if(PackagedSender(id)==null)return 0;
        object? x=null;
        try{
            x=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"))!);
            if(x is ActivationManager manager && manager.ActivateApplication(id,null,0,out uint p)>=0)return p;
        }catch{}
        finally{if(x!=null&&Marshal.IsComObject(x))Marshal.ReleaseComObject(x);}
        return 0;
    }
}










