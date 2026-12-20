using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

sealed record CodexChoice(string? Pet,string? DotAccent);
static class CodexAppearance {
    // This private test build reads only Codex's appearance preferences via a read-only handle.
    const string Query="SELECT scope,key,value FROM settings WHERE key IN ('last-observed-cloud-pet-selection-v1','cloud-pet-artwork-cache') OR key LIKE 'aeon-appearance-v2:%'";
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)]string name,out IntPtr db,int flags,IntPtr vfs);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db,[MarshalAs(UnmanagedType.LPUTF8Str)]string sql,int len,out IntPtr st,IntPtr tail);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr st);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text(IntPtr st,int col);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_column_bytes(IntPtr st,int col);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr st);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
    static string ReadCol(IntPtr s,int c)=>sqlite3_column_bytes(s,c) is >0 and <=65_536 ? Marshal.PtrToStringUTF8(sqlite3_column_text(s,c))??"" : "";
    internal static string DefaultDB=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex",".codex-global-state.sqlite");
    internal static string AtlasRoot=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PulseIslandPortable","Companions","PetAtlases");
    internal static bool SafeId(string? s)=>s!=null&&Regex.IsMatch(s,@"\A[a-z0-9_-]{1,72}\z",RegexOptions.CultureInvariant);
    static string? S(JsonElement j,string k)=>j.ValueKind==JsonValueKind.Object&&j.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString():null;
    internal static CodexChoice? Read(string path) {
        IntPtr db=0,st=0;
        try {
            if(!File.Exists(path)||sqlite3_open_v2(path,out db,1,0)!=0||sqlite3_prepare_v2(db,Query,-1,out st,0)!=0)return null;
            var rows=new List<(string Scope,string Key,string Value)>();
            int rc;
            while((rc=sqlite3_step(st))==100&&rows.Count<100)rows.Add((ReadCol(st,0),ReadCol(st,1),ReadCol(st,2)));
            if(rc!=101)return null;
            return Parse(rows);
        }catch{return null;}
        finally{if(st!=0)sqlite3_finalize(st);if(db!=0)sqlite3_close(db);}
    }
    internal static CodexChoice? Parse(IEnumerable<(string Scope,string Key,string Value)> rows){
        foreach(var group in rows.GroupBy(r=>r.Scope,StringComparer.Ordinal)){
            try {
                string? selection=group.FirstOrDefault(r=>r.Key=="last-observed-cloud-pet-selection-v1").Value;
                string? art=group.FirstOrDefault(r=>r.Key=="cloud-pet-artwork-cache").Value;
                if(selection==null||art==null)continue;
                using var a=JsonDocument.Parse(art);using var s=JsonDocument.Parse(selection);
                var account=S(a.RootElement,"accountId");var uid=S(a.RootElement,"userId");
                if(account==null||uid==null||s.RootElement.ValueKind!=JsonValueKind.Object)continue;
                string? pet=null;
                foreach(var kv in s.RootElement.EnumerateObject()){
                    try{using var k=JsonDocument.Parse(kv.Name);var v=k.RootElement;
                        if(v.ValueKind==JsonValueKind.Array&&v.GetArrayLength()==2&&v[0].GetString()==account&&v[1].GetString()==uid&&kv.Value.ValueKind==JsonValueKind.String)pet=kv.Value.GetString();
                    }catch(JsonException){}catch(InvalidOperationException){}
                }
                if(!SafeId(pet))continue;
                string? accent=null;DateTimeOffset last=DateTimeOffset.MinValue;
                foreach(var row in group.Where(r=>r.Key.StartsWith("aeon-appearance-v2:",StringComparison.Ordinal))){
                    try{using var j=JsonDocument.Parse(row.Value);if(!j.RootElement.TryGetProperty("cloudAvatarSync",out var v))continue;
                        if(DateTimeOffset.TryParse(S(v,"updatedAt"),out var d)&&d>last){last=d;accent=S(v,"accentColor");}
                    }catch(JsonException){}
                }
                return new CodexChoice(pet,accent);
            }catch(JsonException){}
        }
        return null;
    }
    internal static BitmapSource? Atlas(string id){
        if(!SafeId(id)||id=="default")return null;
        try{
            var f=new FileInfo(Path.Combine(AtlasRoot,id+".png"));
            if(!f.Exists||f.Length is <32 or >12_000_000)return null;
            using var s=f.OpenRead();var b=BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(b.PixelWidth!=1536||b.PixelHeight is not (1872 or 2288))return null;
            b.Freeze();return b;
        }catch{return null;}
    }
}

sealed partial class Island {
    readonly DispatcherTimer codexFollow=new(){Interval=TimeSpan.FromSeconds(2)};
    BitmapSource? originalPet,originalDot;
    string? followedPet,followedAccent;
    bool followBusy,followOn;
    int followEpoch;
    string FollowFlag=>Path.Combine(StudioDir,"codex-appearance-follow.on");
    void SetupCodexFollow(ContextMenu menu){
        if(test||!companionHost)return;
        originalPet=petAtlas;originalDot=avatarDisk;
        var follow=new MenuItem{Header="Следовать за Codex · питомец и облик Dot",IsCheckable=true,IsChecked=File.Exists(FollowFlag)};
        menu.Items.Add(follow);
        followOn=follow.IsChecked;
        follow.Click+=(_,_)=>{
            try{
                if(follow.IsChecked){Directory.CreateDirectory(StudioDir);File.WriteAllText(FollowFlag,"1");}
                else if(File.Exists(FollowFlag))File.Delete(FollowFlag);
            }catch{follow.IsChecked=followOn;return;}
            followOn=follow.IsChecked;followEpoch++;
            if(followOn){codexFollow.Start();_=RefreshCodex();}
            else{codexFollow.Stop();SetFollowPet(null,originalPet);ClearCloudDot();SetFollowAccent(null);}
        };
        codexFollow.Tick+=async (_,_)=>await RefreshCodex();
        Loaded+=async (_,_)=>{if(followOn){codexFollow.Start();await RefreshCodex();}};
        Closed+=(_,_)=>{followEpoch++;followOn=false;codexFollow.Stop();};
    }
    async Task RefreshCodex(){
        if(!followOn||followBusy)return;
        followBusy=true;int epoch=followEpoch;var old=followedPet;
        try{
            // SQLite is a background read; WPF must decode and crop its bitmap on the UI dispatcher.
            RefreshCloudDot();var s=await Task.Run(()=>CodexAppearance.Read(CodexAppearance.DefaultDB));
            if(!followOn||epoch!=followEpoch||s==null)return;
            var atlas=s.Pet is { } key&&key!=old?CodexAppearance.Atlas(key):null;
            if(s.Pet!=followedPet&&(s.Pet=="default"||atlas!=null))SetFollowPet(s.Pet,atlas);
            if(dotCloudCurrent==null&&s.DotAccent!=followedAccent)SetFollowAccent(s.DotAccent);
        } catch(System.IO.IOException) { } catch(InvalidOperationException) { }
        finally {followBusy=false;}
    }
    void SetFollowPet(string? id,BitmapSource? img){
        followedPet=id;petAtlas=img;
        byteStateUntil=bytePreviewUntil=default;bytePreview=-1;
        frames.Clear();lastFrameKey=-1;petImage.Source=null;
        byteNeutralAvailable=img!=null&&ByteCellHasInk(0,6);
        ApplyBadges();DrawPet();
    }
    void SetFollowAccent(string? value){
        followedAccent=value;
        dotImages.Clear();dotFace="";dotLastFrame="";dotManual=false;
        if(originalDot!=null){avatarDisk=ApplyCodexAccent(originalDot);avatarButton.Source=avatarDisk;}
    }
    BitmapSource ApplyCodexAccent(BitmapSource original)=>original;
}
