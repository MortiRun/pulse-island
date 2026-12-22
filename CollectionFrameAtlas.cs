using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Pulse-native cel atlases: 6 rows x 6 cels, 160x160 per cel. Every cel is a distinct authored drawing.
internal static class CollectionFrameAtlas {
    const int Size=160, Count=6;
    sealed record Bank(DrawingImage[,] Frames,int SleepHold);
    static readonly Dictionary<string,Bank?> Cache=new(StringComparer.OrdinalIgnoreCase);
    static Bank? Load(CollectionArt.Entry entry){
        if(entry.Id.Length!=3||entry.Id[0] is not ('p' or 'm')||!char.IsAsciiDigit(entry.Id[1])||!char.IsAsciiDigit(entry.Id[2]))return null;
        string root=Path.GetDirectoryName(Path.GetDirectoryName(entry.Path))!;
        string path=Path.Combine(root,"animations",entry.Id+".png");
        if(Cache.TryGetValue(path,out var cached))return cached;
        if(Cache.Count>=160)Cache.Clear();
        Bank? result=null;
        try{
            var file=new FileInfo(path);
            if(file.Exists&&file.Length is >1000 and <=2_500_000){
                using var st=file.OpenRead();var atlas=BitmapFrame.Create(st,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                if(atlas.PixelWidth==Size*Count&&atlas.PixelHeight==Size*Count){
                    atlas.Freeze();var frames=new DrawingImage[Count,Count];
                    bool pixel=entry.Style.Contains("pixel",StringComparison.OrdinalIgnoreCase)||entry.Theme.Contains("пиксел",StringComparison.OrdinalIgnoreCase);
                    for(int row=0;row<Count;row++)for(int col=0;col<Count;col++){
                        var cel=new CroppedBitmap(atlas,new Int32Rect(col*Size,row*Size,Size,Size));cel.Freeze();
                        var group=new DrawingGroup();RenderOptions.SetBitmapScalingMode(group,pixel?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality);
                        using(var dc=group.Open()){
                            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,160,160));
                            dc.DrawImage(cel,new Rect(14,14,132,132));
                        }
                        group.Freeze();var picture=new DrawingImage(group);picture.Freeze();frames[row,col]=picture;
                    }
                    int hold=5;var holdFile=Path.ChangeExtension(path,"sleep.txt");var holdInfo=new FileInfo(holdFile);if(holdInfo.Exists&&holdInfo.Length is >0 and <=8&&int.TryParse(File.ReadAllText(holdFile).Trim(),out int chosen)&&chosen is >=1 and <=5)hold=chosen;result=new Bank(frames,hold);
                }
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or FileFormatException){}
        // Keep at most four decoded atlas images (missing entries cost no bitmap memory).
        if(result!=null&&Cache.Values.Count(v=>v!=null)>=4){var oldest=Cache.First(x=>x.Value!=null).Key;Cache.Remove(oldest);}
        Cache[path]=result;return result;
    }
    internal static bool Has(CollectionArt.Entry e)=>Load(e)!=null;
    // Hold anticipation and action peak, speed the inbetweens and ease into the shared neutral.
    static readonly int[] Idle=[800,80,100,80,120,1450],Work=[85,90,135,75,95,115],
       Wave=[105,95,125,205,115,190],Dance=[110,115,115,110,115,115],
       Nap=[160,240,200,220,230,500],Notice=[75,100,135,215,135,200];
    static (int Row,int Col) Neutral=(0,0);
    static (int Row,int Col) Gesture(int row,int col)=>col==0||col==5?Neutral:(row,col);
            static int At(int[] timing,double t,bool loop){
        var total=timing.Sum();double ms=Math.Max(0,double.IsFinite(t)?t*1000:0);if(loop)ms%=total;
        for(int i=0;i<timing.Length;i++){if(ms<timing[i])return i;ms-=timing[i];}
        return timing.Length-1;
    }
    internal static (int Row,int Col)? Cell(CollectionAction a,double t,bool animate){
        if(!animate)return (0,0);
        return a switch{
            CollectionAction.Idle=>Gesture(0,At(Idle,t,true)),
            CollectionAction.Typing or CollectionAction.Thinking=>Gesture(1,At(Work,t,true)),
            CollectionAction.Greeting or CollectionAction.Wink or CollectionAction.Success or CollectionAction.Happy or CollectionAction.Reply or CollectionAction.Reconnect or CollectionAction.Sent=>Gesture(2,At(Wave,t,false)),
            CollectionAction.Music=>Gesture(3,At(Dance,t,true)),
            CollectionAction.MusicStart=>Gesture(3,At(Dance,t,false)),
            CollectionAction.Sleep=>At(Nap,t,false)==0?Neutral:(4,At(Nap,t,false)),
            CollectionAction.Wake=>At(Nap,t,false)==5?Neutral:(4,5-At(Nap,t,false)),
            CollectionAction.Alert or CollectionAction.Timer or CollectionAction.Surprise or CollectionAction.Offline or CollectionAction.Error=>Gesture(5,At(Notice,t,false)),
            _=>null
        };
    }
    internal static DrawingImage? Frame(CollectionArt.Entry e,(int Row,int Col) cell)=>Load(e) is {} bank&&cell.Row is >=0 and <6&&cell.Col is >=0 and <6?bank.Frames[cell.Row,cell.Row==4?Math.Min(cell.Col,bank.SleepHold):cell.Col]:null;
    internal static DrawingImage? Draw(CollectionArt.Entry e,CollectionAction a,double time,bool animate){
        if(Cell(a,time,animate) is not {} cell||Load(e) is not {} bank)return null;
        return bank.Frames[cell.Row,cell.Row==4?Math.Min(cell.Col,bank.SleepHold):cell.Col];
    }
}
