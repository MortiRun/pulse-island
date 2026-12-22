using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

internal static class CollectionArt {
    internal const string PetMode="Питомец Pulse", CharacterMode="Маскот Pulse";
    internal sealed record Entry(string Id,string Name,string Theme,string Motif,string Motion,string Style,string Path,Dictionary<string,string> Poses,Point Pivot);
    static readonly Regex IdPattern=new(@"\A[pm][0-9]{2}\z",RegexOptions.CultureInvariant);
    static readonly Lazy<Entry[]> Entries=new(()=>Read(AppContext.BaseDirectory));
    internal static Entry[] Items(bool pet)=>Entries.Value.Where(x=>x.Id[0]==(pet?'p':'m')).ToArray();
    internal static Entry? Select(bool pet,string? id)=>Items(pet).FirstOrDefault(x=>x.Id==id)??Items(pet).FirstOrDefault();
    internal static Entry[] Read(string baseDir){
        var results=new List<Entry>();
        foreach(var (dir,prefix,max) in new[]{("pets","p",50),("mascots","m",30)}){
            try{
                var root=Path.GetFullPath(Path.Combine(baseDir,"Originals",dir));
                var manifest=new FileInfo(Path.Combine(root,"manifest.json"));
                if(!manifest.Exists||manifest.Length is <2 or >300_000)continue;
                using var doc=JsonDocument.Parse(File.ReadAllText(manifest.FullName));
                if(doc.RootElement.ValueKind!=JsonValueKind.Array)continue;
                string? FilePath(string? p){
                    if(string.IsNullOrWhiteSpace(p)||p.Length>140||Path.IsPathRooted(p)||p.Contains(':'))return null;
                    string full=Path.GetFullPath(Path.Combine(root,p));
                    if(!full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!full.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return null;
                    var f=new FileInfo(full);
                    return f.Exists&&f.Length is >100 and <=1_200_000?full:null;
                }
                foreach(var e in doc.RootElement.EnumerateArray().Take(max)){
                    if(e.ValueKind!=JsonValueKind.Object)continue;
                    string Field(string key)=>e.TryGetProperty(key,out var x)&&x.ValueKind==JsonValueKind.String?x.GetString()??"":"";
                    var id=Field("id");var n=Field("name");var theme=Field("theme");
                    if(!IdPattern.IsMatch(id)||!id.StartsWith(prefix,StringComparison.Ordinal)||n.Length is <1 or >60||theme.Length is <1 or >80||results.Any(x=>x.Id==id))continue;
                    if(!int.TryParse(id[1..],out int idx)||idx<1||idx>max)continue;
                    var path=FilePath(Field("file"));if(path==null)continue;
                    var poses=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                    if(e.TryGetProperty("poses",out var obj)&&obj.ValueKind==JsonValueKind.Object){
                        foreach(var prop in obj.EnumerateObject()){
                            if(poses.Count>=24||!Enum.TryParse<CollectionAction>(prop.Name,true,out _)||prop.Value.ValueKind!=JsonValueKind.String)continue;
                            if(FilePath(prop.Value.GetString()) is string pose)poses[prop.Name]=pose;
                        }
                    }
                    Point pivot=new(80,106); if(e.TryGetProperty("anchors",out var anchors)&&anchors.ValueKind==JsonValueKind.Object&&anchors.TryGetProperty("pivot",out var v)&&v.ValueKind==JsonValueKind.Array&&v.GetArrayLength()==2&&v[0].TryGetDouble(out var px)&&v[1].TryGetDouble(out var py)&&double.IsFinite(px)&&double.IsFinite(py)){if(px<=1&&py<=1){px*=160;py*=160;} if(px>=0&&px<=160&&py>=0&&py<=160)pivot=new Point(14+px*.825,14+py*.825);} results.Add(new(id,n,theme,Field("motif"),Field("motion"),Field("style"),path,poses,pivot));
                }
            }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException or InvalidOperationException){}
        }
        return results.OrderBy(x=>x.Id).ToArray();
    }
    sealed record Picture(BitmapSource Bitmap);
    static readonly Dictionary<string,Picture> Cache=new(StringComparer.OrdinalIgnoreCase);
    static Picture? Image(string path){
        if(Cache.TryGetValue(path,out var p))return p;
        try{
            using var stream=File.OpenRead(path);
            var b=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(b.PixelWidth is <64 or >512||b.PixelHeight is <64 or >512)return null;
            b.Freeze();
            if(Cache.Count>=16)Cache.Remove(Cache.Keys.First());
            return Cache[path]=new(b);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException or System.IO.FileFormatException or ArgumentException){return null;}
    }
    internal static ImageSource? Thumbnail(Entry e)=>Image(e.Path)?.Bitmap;
    static Color Accent(Entry e)=> e.Id[0]=='p'?Color.FromRgb(247,218,165):Color.FromRgb(169,231,230);
    static SolidColorBrush Ink(Color c,double a=1){var b=new SolidColorBrush(c){Opacity=Math.Clamp(a,0,1)};b.Freeze();return b;}
    // Use the actual unwarped sprite, with hand-authored anticipation and ease-out.
    internal static DrawingImage Draw(Entry e,PulseMascot.Motion motion,double seconds,double beat,bool animated)=>
        Draw(e,(CollectionAction)(int)motion,seconds,beat,animated);
    internal static DrawingImage Draw(Entry e,CollectionAction action,double seconds,double beat,bool animated){
        if(!double.IsFinite(seconds))seconds=0;if(!double.IsFinite(beat))beat=0; if(CollectionFrameAtlas.Draw(e,action,seconds,animated) is {} cel)return cel;
        if(!animated){action=CollectionAction.Idle;seconds=0;beat=0;}
        double t=Math.Max(0,seconds);
        var pose=CollectionMotionDesign.Sample(e,action,t,beat,animated);
        bool pixel=e.Style.Contains("pixel",StringComparison.OrdinalIgnoreCase)||e.Theme.Contains("пиксел",StringComparison.OrdinalIgnoreCase);
        var alt=CollectionMotionDesign.AuthoredPose(action); if(alt==null||!e.Poses.ContainsKey(alt)){alt=action switch{CollectionAction.Alert or CollectionAction.Timer or CollectionAction.Offline=>"Surprise",CollectionAction.Happy or CollectionAction.Success or CollectionAction.Reply or CollectionAction.Greeting or CollectionAction.Reconnect=>"Wink",CollectionAction.MusicStart=>"Stretch",CollectionAction.Wake=>t<.40?"Sleep":"Stretch",_=>alt};}
        string path=e.Path;
        // Let authored poses appear on the action's accent, then return to the familiar resting silhouette.
        if(animated&&alt!=null&&e.Poses.TryGetValue(alt,out var alternate)&&
            (action is CollectionAction.Sleep or CollectionAction.Music or CollectionAction.Typing or CollectionAction.Thinking ||
             (t>=.12&&t<CollectionMotionDesign.Duration(action)*.77)))path=alternate;
        var src=Image(path)??Image(e.Path);
        var group=new DrawingGroup();
        RenderOptions.SetBitmapScalingMode(group,pixel?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality);
        using(var dc=group.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,160,160));
            if(src!=null){
                dc.PushTransform(new TranslateTransform(pose.X,pose.Y));
                dc.PushTransform(new RotateTransform(pose.Angle,e.Pivot.X,e.Pivot.Y));
                dc.PushTransform(new ScaleTransform(pose.ScaleX,pose.ScaleY,e.Pivot.X,e.Pivot.Y));
                dc.DrawImage(src.Bitmap,new Rect(14,14,132,132));
                dc.Pop();dc.Pop();dc.Pop();
            }
            if(animated&&pose.Cue>.08)DrawCue(dc,action,pose.Cue,t,Accent(e),pixel);
        }
        group.Freeze();var image=new DrawingImage(group);image.Freeze();return image;
    }
    static void DrawCue(DrawingContext dc,CollectionAction a,double opacity,double t,Color accent,bool pixel){
        // One quiet, readable prop instead of a perpetual shower of AI-like particles.
        double x=128,y=18;var white=Ink(Colors.White,opacity*.97);var color=Ink(accent,opacity*.96);
        var pen=new Pen(white,2.6){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        var colored=new Pen(color,2.6){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        void Geo(Brush? fill,Pen? p,string d){dc.DrawGeometry(fill,p,Geometry.Parse(d));}
        void Text(string s,double size=20){var f=new FormattedText(s,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),size,white,1);dc.DrawText(f,new Point(x-f.Width/2,y-8));}
        dc.PushOpacity(Math.Clamp(opacity*1.2,0,1));
        switch(a){
            case CollectionAction.Typing:
                dc.DrawRoundedRectangle(Ink(Color.FromRgb(25,33,44),.85),colored,new Rect(111,15,36,20),4,4);
                for(int j=0;j<3;j++)for(int i=0;i<5;i++)if(j<2||i is 1 or 2 or 3)
                    dc.DrawRectangle(i==(int)(t*17)%5&&j==0?white:color,null,new Rect(115+6*i,19+5*j,4,3));break;
            case CollectionAction.Thinking: case CollectionAction.Listening:
                dc.DrawRoundedRectangle(Ink(Color.FromRgb(34,48,57),.9),colored,new Rect(111,12,38,24),9,9);
                Geo(color,null,"M 117,34 L 113,40 L 125,35 Z");
                for(int i=0;i<3;i++)dc.DrawEllipse(i==(int)(t*3)%3?white:color,null,new Point(120+9*i,24),2.2,2.2);
                break;
            case CollectionAction.Music: case CollectionAction.MusicStart: 
                Geo(null,colored,"M 122,16 L 122,34 M 122,16 L 142,11 L 142,29");
                dc.DrawEllipse(color,null,new Point(117,34),6,4); dc.DrawEllipse(color,null,new Point(137,29),6,4);break;
            case CollectionAction.MusicStop:
                dc.DrawRoundedRectangle(color,null,new Rect(119,12,5,23),2,2);dc.DrawRoundedRectangle(color,null,new Rect(130,12,5,23),2,2);break;
            case CollectionAction.Sent:
                Geo(color,null,"M 111,12 L 151,21 L 122,39 L 126,26 Z");Geo(null,pen,"M 126,26 L 143,22");break;
            case CollectionAction.Reply:
                dc.DrawRoundedRectangle(color,null,new Rect(111,12,35,23),7,7);Geo(color,null,"M 117,31 L 114,40 L 126,34 Z");
                var dark=new SolidColorBrush(Color.FromRgb(34,48,57));for(int i=0;i<3;i++)dc.DrawEllipse(dark,null,new Point(120+8*i,23),2,2);break;
            case CollectionAction.Timer:
                dc.DrawEllipse(Ink(Color.FromRgb(27,43,54),.9),colored,new Point(130,25),13,13);Geo(null,pen,"M 130,15 L 130,25 L 137,29 M 126,9 L 134,9");break;
            case CollectionAction.Alert: 
                Geo(color,null,"M 118,29 Q 122,25 122,20 Q 122,11 130,11 Q 138,11 138,20 Q 138,25 142,29 Z");
                dc.DrawEllipse(color,null,new Point(130,33),3,3);break;
            case CollectionAction.Error: case CollectionAction.Offline: 
                Geo(null,colored,"M 112,20 Q 130,5 148,20 M 118,26 Q 130,16 142,26 M 125,32 Q 130,27 135,32");
                Geo(null,pen,"M 119,10 L 143,36");break;
            case CollectionAction.Reconnect:
                Geo(null,colored,"M 112,20 Q 130,5 148,20 M 118,26 Q 130,16 142,26 M 125,32 Q 130,27 135,32");dc.DrawEllipse(white,null,new Point(130,37),2.5,2.5);break;
            case CollectionAction.Success:
                dc.DrawEllipse(Ink(Color.FromRgb(34,89,70),.90),colored,new Point(130,23),13,13);Geo(null,pen,"M 123,23 L 128,28 L 138,17");break;
            case CollectionAction.Happy: case CollectionAction.Wink:
                Geo(color,null,"M 130,37 C 126,32 111,25 117,16 C 121,10 127,13 130,19 C 133,13 141,10 144,17 C 149,26 134,34 130,37 Z");break;
            case CollectionAction.Sleep:
                Text("z",19);var f=new FormattedText("z",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),13,white,1);dc.DrawText(f,new Point(141,4));break;
            case CollectionAction.Wake: case CollectionAction.Stretch:
                Geo(null,colored,"M 130,10 L 130,16 M 119,15 L 123,20 M 141,15 L 137,20 M 116,26 L 122,26 M 138,26 L 144,26");dc.DrawEllipse(null,colored,new Point(130,27),6,6);break;
            case CollectionAction.Curious:Text("?");break;
            case CollectionAction.Surprise:Text("!");break;
            case CollectionAction.Greeting:
                Geo(null,colored,"M 117,17 Q 124,11 129,17 M 133,17 Q 140,11 146,17 M 121,27 Q 131,34 142,27");break;
        }
        dc.Pop();
    }
}
