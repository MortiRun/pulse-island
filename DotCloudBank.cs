using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

sealed partial class Island {
    static string DotCloudRoot=>Path.Combine(StudioDir,"DotCloud");
    static readonly HashSet<string> TrustedDotClips=new(StringComparer.Ordinal){"wink","double-blink","blossie-look-around","key-press","thinking-inspecting","wave","eye-smile","curious-tilt","slow-nod","little-hop","squish-and-stretch","breathe","lean-in-to-read","double-take","little-shiver","work-underline","take-a-bow","peek","float","shimmy","look-around","lean-closer","squint","trace-a-triangle","eyes-closed","one-eye-at-a-time","rock-to-rest","look-up-and-nod","turn-to-profile","low-sweep","raise-a-brow","slow-to-open","chin-dip","bank-at-the-edge","perk-little-hop","unfold","come-closer","backflip","watch-overhead","read-below","pirouette","barrel-roll","drift-up","study-find-the-middle","study-factor-down","study-odd-one-left","work-count-through","work-proof-two-columns","work-work-the-eraser","pulse-two-ticks-and-a-hold","busy-two-lane-dash","busy-auger-walk","thinking-considering-two-options","thinking-disagreeing"}; Dictionary<string,DotClip>? dotLocalClips;
    BitmapSource? dotLocalPortrait;
    string? dotCloudCurrent;
    string? dotCloudRejected;
    static readonly Regex BankPattern=new(@"\A[a-f0-9]{24}\z",RegexOptions.CultureInvariant);
    static readonly Regex ClipPattern=new(@"\A[a-z0-9-]{1,60}\z",RegexOptions.CultureInvariant);
    bool RefreshCloudDot(){
        if(!followOn)return false;
        try{
            var mark=new FileInfo(Path.Combine(DotCloudRoot,"current.txt"));
            if(!mark.Exists||mark.Length is <24 or >34)return dotCloudCurrent!=null;
            var key=File.ReadAllText(mark.FullName).Trim();
            if(key==dotCloudCurrent||key==dotCloudRejected||!BankPattern.IsMatch(key))return dotCloudCurrent!=null;
            var folder=Path.Combine(DotCloudRoot,key);
            if(!File.Exists(Path.Combine(folder,"complete.on")))return dotCloudCurrent!=null;
            var manifest=new FileInfo(Path.Combine(folder,"AvatarFrames","motion.tsv"));
            if(!manifest.Exists||manifest.Length is <30 or >16384)return dotCloudCurrent!=null;
            var next=new Dictionary<string,DotClip>(StringComparer.Ordinal);
            foreach(var line in File.ReadLines(manifest.FullName)){
                var v=line.Split('\t');
                if(v.Length!=4||!ClipPattern.IsMatch(v[0])||!int.TryParse(v[1],out int n)||n is <4 or >180||
                   !int.TryParse(v[2],out int ms)||ms is <35 or >90||!int.TryParse(v[3],out int unique)||unique<3)return Reject(key);
                var clip=new FileInfo(Path.Combine(folder,"AvatarFrames",v[0]+".png"));
                if(!clip.Exists||clip.Length is <200 or >12_000_000||!next.TryAdd(v[0],new DotClip(n,ms,unique,clip.FullName)))return Reject(key);
            }
            if(!TrustedDotClips.SetEquals(next.Keys))return Reject(key);
            var pic=new FileInfo(Path.Combine(folder,"Avatar.png"));
            if(!pic.Exists||pic.Length is <200 or >2_000_000)return Reject(key);
            using var f=pic.OpenRead();
            var b=BitmapFrame.Create(f,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(b.PixelWidth is <96 or >512||b.PixelHeight is <96 or >512)return Reject(key);
            b.Freeze();
            if(dotLocalClips==null){dotLocalPortrait=originalDot??avatarDisk;
            dotLocalClips=new Dictionary<string,DotClip>(dotClips,StringComparer.Ordinal);}
            dotCloudCurrent=key;dotCloudRejected=null;
            InstallDotBank(b,next);
            if(File.ReadAllText(mark.FullName).Trim()==key){
                string tmp=Path.Combine(DotCloudRoot,"applied.tmp");
                File.WriteAllText(tmp,key);
                File.Move(tmp,Path.Combine(DotCloudRoot,"applied.txt"),true);
            }
            return true;
        }catch(IOException){return dotCloudCurrent!=null;}catch(UnauthorizedAccessException){return dotCloudCurrent!=null;}
        catch(InvalidOperationException){return dotCloudCurrent!=null;}
        catch(FormatException){return dotCloudCurrent!=null;}
    }
    bool Reject(string key){dotCloudRejected=key;return dotCloudCurrent!=null;}
    void InstallDotBank(BitmapSource? b,IReadOnlyDictionary<string,DotClip> clips){
        dotImages.Clear();dotClips.Clear();
        foreach(var (id,clip) in clips)dotClips.Add(id,clip);
        dotFace="";dotLastFrame="";dotManual=false;dotNextIdle=DateTime.UtcNow.AddSeconds(1);
        avatarDisk=b;avatarButton.Source=b;
        ApplyBadges();
    }
    void ClearCloudDot(){
        dotCloudCurrent=null;dotCloudRejected=null;
        if(dotLocalClips is { } clips)InstallDotBank(dotLocalPortrait,clips);
        try{
            string marker=Path.Combine(DotCloudRoot,"applied.txt");
            if(File.Exists(marker))File.Delete(marker);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
}

