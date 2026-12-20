using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
sealed partial class Island {
    sealed record DotClip(int Count,int Ms,int Unique, string Path);
    readonly Dictionary<string,DotClip> dotClips=new(StringComparer.Ordinal);
    readonly Dictionary<string,CroppedBitmap[]> dotImages=new(StringComparer.Ordinal);
    readonly DispatcherTimer dotFaceClock=new(){Interval=TimeSpan.FromMilliseconds(34)};
    readonly string[] dotIdles=["double-blink","blossie-look-around","breathe","wink","curious-tilt"];
    DateTime dotFaceStart,dotNextIdle;
    string dotFace="",dotLastFrame="";
    int dotIdleIndex;
    bool dotManual;
    static readonly Dictionary<string,string> DotTitles=new(){
        ["wink"]="Подмигнуть",["double-blink"]="Моргнуть",["blossie-look-around"]="Посмотреть по сторонам",["key-press"]="Клавиатура",["thinking-inspecting"]="Думает",["wave"]="Помахать",["eye-smile"]="Улыбнуться глазами",["curious-tilt"]="Наклон головы",["slow-nod"]="Кивнуть",["little-hop"]="Подпрыгнуть",["breathe"]="Спокойно дышать",["lean-in-to-read"]="Наклониться и прочитать",["double-take"]="Удивиться",["little-shiver"]="Вздрогнуть",["take-a-bow"]="Поклониться"
    };
    void SetupDotFace(ContextMenu menu){
        try{
            if(avatarDisk==null)return;
            if(CompanionAsset(Path.Combine("AvatarFrames","motion.tsv")) is not { } manifest)return;
            foreach(string line in File.ReadLines(manifest)){
                var v=line.Split('\t');
                if(v.Length!=4||v[0].Length<1||v[0].Length>60||v[0].Any(x=>!(x is >= 'a' and <= 'z' or >= '0' and <= '9' or '-'))||
                    !int.TryParse(v[1],out int n)||n<4||n>180||!int.TryParse(v[2],out int ms)||ms<35||ms>90||!int.TryParse(v[3],out int distinct)||distinct<3)continue;
                if(CompanionAsset(Path.Combine("AvatarFrames",v[0]+".png")) is string path)dotClips.TryAdd(v[0],new DotClip(n,ms,distinct,path));
            }
        } catch(IOException){}catch(UnauthorizedAccessException){}
        if(dotClips.Count==0)return;
        avatarButton.Width=39;avatarButton.Height=39;
        var options=new MenuItem{Header=$"Значок · родные анимации ({dotClips.Count})"};
        foreach(var id in dotClips.Keys.OrderBy(x=>DotTitles.ContainsKey(x)?0:1).ThenBy(x=>x,StringComparer.Ordinal)){
            var item=new MenuItem{Header=DotTitles.GetValueOrDefault(id,id.Replace('-',' '))};
            item.Click+=(_,_)=>StartDotFace(id,true);
            options.Items.Add(item);
        }
        menu.Items.Add(options);
        dotNextIdle=DateTime.UtcNow.AddSeconds(3);
        dotFaceClock.Tick+=(_,_)=>UpdateDotFace();
        Loaded+=(_,_)=>{if(!test)dotFaceClock.Start();};
        Closed+=(_,_)=>dotFaceClock.Stop();
        if(rightHolder!=null){
            rightHolder.MouseEnter+=(_,_)=>StartDotFace("curious-tilt");
            rightHolder.PreviewMouseLeftButtonUp+=(_,_)=>StartDotFace("wink");
        }
    }
    CroppedBitmap[]? DotImages(string id){
        if(dotImages.TryGetValue(id,out var got))return got;
        if(!dotClips.TryGetValue(id,out var clip))return null;
        try{
            using var s=File.OpenRead(clip.Path);
            var img=BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(img.PixelWidth!=1152||img.PixelHeight!=((clip.Count+7)/8)*144)return null;
            img.Freeze();
            var result=new CroppedBitmap[clip.Count];
            for(int i=0;i<clip.Count;i++){
                var b=new CroppedBitmap(img,new Int32Rect((i%8)*144+10,(i/8)*144+10,124,124));b.Freeze(); var colored=ApplyCodexAccent(b); result[i]=colored as CroppedBitmap??new CroppedBitmap(colored,new Int32Rect(0,0,124,124)); result[i].Freeze();
            }
            // Bound steady-state image resources; an album preview does not load everything permanently.
            if(dotImages.Count>=8)dotImages.Remove(dotImages.Keys.First(x=>x!=dotFace));
            dotImages[id]=result;
            return result;
        }catch{return null;}
    }
    void StartDotFace(string id,bool manual=false){
        if(!layout.React||!SystemParameters.ClientAreaAnimation||layout.RightMode!="Dot"||avatarDisk==null||
            !dotClips.ContainsKey(id)||(!manual&&dotManual&&dotFace.Length>0))return;
        if(!manual&&dotFace==id)return;
        if(DotImages(id)==null)return;
        dotFace=id;dotManual=manual;dotFaceStart=DateTime.UtcNow;dotLastFrame="";
        UpdateDotFace();
    }
    void UpdateDotFace(){
        if(layout.RightMode!="Dot"||avatarDisk==null||!layout.React||!SystemParameters.ClientAreaAnimation){if(avatarDisk!=null&&avatarButton.Source!=avatarDisk)avatarButton.Source=avatarDisk;dotFace="";dotManual=false;return;}
        var now=DateTime.UtcNow;
        if(dotFace.Length>0&&dotClips.TryGetValue(dotFace,out var clip)&&DotImages(dotFace) is { } poses){
            int index=(int)((now-dotFaceStart).TotalMilliseconds/clip.Ms);
            if(index<poses.Length){
                string k=dotFace+index.ToString(CultureInfo.InvariantCulture);
                if(dotLastFrame!=k){avatarButton.Source=poses[Math.Max(0,index)];dotLastFrame=k;}
                return;
            }
            dotManual=false;dotFace="";dotNextIdle=now.AddMilliseconds(3900+950*(dotIdleIndex%4));
        }
        if(dotFace.Length==0&&DotImages("breathe") is {Length:>0} neutral&&avatarButton.Source!=neutral[0])avatarButton.Source=neutral[0];
        if(!test&&now>=dotNextIdle){
            dotNextIdle=now.AddSeconds(5);
            if(lastReactiveKind=="dot-working"&&now<badgeUntil)StartDotFace("thinking-inspecting");
            else StartDotFace(dotIdles[dotIdleIndex++%dotIdles.Length]);
        }
    }
    void DotEventMotion(string kind){
        switch(kind){
            case "chat-typing": StartDotFace("key-press");break;
            case "chat-sent": StartDotFace("lean-in-to-read");break;
            case "dot-working": StartDotFace("thinking-inspecting");break;
            case "dot-done":case "chat-reply": StartDotFace("eye-smile");break;
            case "timer": StartDotFace("little-hop");break;
            case "network-down": StartDotFace("little-shiver");break;
            case "network-up": StartDotFace("slow-nod");break;
            case "notice": StartDotFace("wave");break;
            case "codex": StartDotFace("take-a-bow");break;
        }
    }
    async Task<int> VerifyDotFace(){
        if(dotClips.Count==0)return 0;
        var old=layout;layout=layout with{RightMode="Dot",React=true};ApplyBadges();
        try{
            foreach(var id in new[]{"wink","double-blink","blossie-look-around","key-press","thinking-inspecting","eye-smile","breathe"}){
                if(!dotClips.TryGetValue(id,out var motion)||DotImages(id) is not {Length:>3} p||p.Length!=motion.Count)
                    throw new InvalidDataException($"Missing original Dot clip: {id}");
            }
            int n=0;
            foreach(var (id,meta) in dotClips){if(DotImages(id)?.Length!=meta.Count)throw new InvalidDataException($"Corrupt Dot clip: {id}");n++;}
            if(SystemParameters.ClientAreaAnimation){
                StartDotFace("wink",true);var image=avatarButton.Source;await Task.Delay(155);UpdateDotFace();
                if(image is not CroppedBitmap||avatarButton.Source is not CroppedBitmap||ReferenceEquals(avatarButton.Source,image))throw new InvalidDataException("Native Dot frame did not change in WPF");
            }
            return n;
        }finally{dotFace="";dotManual=false;avatarButton.Source=avatarDisk;layout=old;ApplyBadges();}
    }
}
