using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

sealed partial class Island {
    sealed record EmojiClip(string Id,string Label) {public override string ToString()=>PulseLocale.T(Label);}
    static readonly EmojiClip[] Stock=[
        new("","Нет"), new("grin","😀 Улыбка"),new("wink","😉 Подмигивание"),
        new("party","🥳 Праздник"),new("rocket","🚀 Старт"),new("heart","💓 Сердце"),
        new("cat","😺 Кот"),new("think","🤔 Задумался"),new("sleep","😴 Сон"),
        new("pop","🎉 Конфетти"),new("confused","😕 Растерянность"),new("cry","😢 Слеза"),new("cool","😎 Очки")];
    readonly Dictionary<string,BitmapSource[]> stockFrames=new(StringComparer.Ordinal);
    readonly EmojiLayer leftStock=new(),rightStock=new();
    sealed class EmojiLayer {
        public readonly Image View=new(){Width=27,Height=27,Opacity=0,IsHitTestVisible=false};
        public BitmapSource[]? Frames;
        public DateTime Start;
        public int Priority;public string? Generated;public bool Adaptive;
    }
    BitmapSource[]? FramesFor(string? id){
        if(string.IsNullOrEmpty(id)||!Stock.Any(x=>x.Id==id))return null;
        if(stockFrames.TryGetValue(id,out var cached))return cached;
        try{
            using var input=File.OpenRead(Path.Combine(AppContext.BaseDirectory,"EmojiClips",id+".png"));
            var atlas=BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(atlas.PixelWidth!=384||atlas.PixelHeight!=256)return null;
            atlas.Freeze();
            var frames=new BitmapSource[24];
            for(int i=0;i<24;i++){
                var frame=new CroppedBitmap(atlas,new Int32Rect((i%6)*64,(i/6)*64,64,64));frame.Freeze();frames[i]=frame;
            }
            return stockFrames[id]=frames;
        }catch{return null;}
    }
    void ClearStock(EmojiLayer layer,TextBlock emoji){
        layer.Frames=null; layer.Priority=0;layer.Generated=null;layer.Adaptive=false;layer.View.Opacity=0;emoji.Opacity=1;
    }
    void StartStock(string ev){
        if(!layout.React||!SystemParameters.ClientAreaAnimation)return;
        int priority=ev=="notice"?3:ev=="key"?2:1;
        var now=DateTime.UtcNow;
        Start(leftStock,leftEmoji,ev=="notice"?layout.LeftNotice:ev=="key"?layout.LeftKey:layout.LeftMusic);
        Start(rightStock,rightEmoji,ev=="notice"?layout.RightNotice:ev=="key"?layout.RightKey:layout.RightMusic);
        void Start(EmojiLayer layer,TextBlock widget,string id){
            if(widget.Visibility!=Visibility.Visible||layer.Priority>=priority)return;
            if(ev=="key"&&id=="auto-keys"){layer.Frames=null;layer.Generated=id;layer.Adaptive=false;layer.Start=now;layer.Priority=priority;layer.View.Source=LiveSketch(id,0,0);layer.View.Opacity=1;widget.Opacity=0;return;} var frames=FramesFor(id);if(frames==null)return;layer.Generated=null;layer.Adaptive=false;
            layer.Frames=frames;layer.Start=now;layer.Priority=priority;layer.View.Source=frames[0];layer.View.Opacity=1;widget.Opacity=0;
        }
    }
    bool DrawStock(){
        var now=DateTime.UtcNow;
        return Paint(leftStock,leftEmoji)|Paint(rightStock,rightEmoji);
        bool Paint(EmojiLayer l,TextBlock e){
            if(l.Generated is string kind){double t=(now-l.Start).TotalSeconds;if(t>.89||t<0||!layout.React||!SystemParameters.ClientAreaAnimation||e.Visibility!=Visibility.Visible){ClearStock(l,e);return false;}l.View.Source=LiveSketch(kind,0,t);return true;}if(l.Frames==null)return false;
            int n=(int)((now-l.Start).TotalMilliseconds/62.5);
            if(n<0||n>=24||e.Visibility!=Visibility.Visible||!layout.React||!SystemParameters.ClientAreaAnimation){ClearStock(l,e);return false;}
            if(!ReferenceEquals(l.View.Source,l.Frames[n]))l.View.Source=l.Frames[n];return true;
        }
    }
    void ConfigureStock(Panel area){
        var h=ST("Анимации реакций",14,true);h.Margin=new Thickness(0,12,0,2);area.Children.Add(h);
        area.Children.Add(ST("Обычные эмодзи: поставь курсор в поле выше и нажми Win + точка.",11));
        area.Children.Add(ST("Клавиши включаются отдельно через меню. Анимации работают без интернета.",11));
        var preview=new Image{Width=44,Height=44,HorizontalAlignment=HorizontalAlignment.Left,Stretch=System.Windows.Media.Stretch.Uniform};
        var previewLabel=ST("Выбери реакцию для предпросмотра",11);
        var clock=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(62.5)};
        BitmapSource[]? sample=null;string? previewMode=null;int frame=0;
        clock.Tick+=(_,_)=>{if(previewMode!=null){if(++frame>=24){clock.Stop();return;}preview.Source=LiveSketch(previewMode,.45+.3*Math.Sin(frame*.5),frame/28.0);return;}if(sample==null||++frame>=sample.Length){clock.Stop();return;}preview.Source=sample[frame];};
        (string,string)[] events=[("Музыка","music"),("Клавиши","key"),("Уведомления","notice")];
        foreach(var (label,id) in events){
            var row=new WrapPanel{Margin=new Thickness(0,3,0,3)};
            var caption=ST(label,12);caption.Width=105;caption.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(caption);
            foreach(bool left in new[]{true,false}){
                string current=(left,id) switch{(true,"music")=>layout.LeftMusic,(false,"music")=>layout.RightMusic,(true,"key")=>layout.LeftKey,(false,"key")=>layout.RightKey,(true,_)=>layout.LeftNotice,_=>layout.RightNotice};
                var list=(id=="music"?new[]{new EmojiClip("auto-eq","▥ Эквалайзер"),new EmojiClip("auto-headphones","🎧 Наушники"),new EmojiClip("auto-speaker","🔊 Колонка")}:id=="key"?new[]{new EmojiClip("auto-keys","АБВ · Буквы")}:Array.Empty<EmojiClip>()).Concat(Stock).ToArray();var choice=new ComboBox{Width=156,MinHeight=26,Margin=new Thickness(0,0,5,3),ItemsSource=list,IsTextSearchEnabled=true,SelectedItem=list.FirstOrDefault(x=>x.Id==current)??Stock[0]};
                System.Windows.Automation.AutomationProperties.SetName(choice,PulseLocale.T(label+(left?" слева":" справа")));
                choice.SelectionChanged+=(_,_)=>{
                    if(choice.SelectedItem is not EmojiClip c)return;
                    layout=(left,id) switch {
                        (true,"music")=>layout with{LeftMusic=c.Id},(false,"music")=>layout with{RightMusic=c.Id},
                        (true,"key")=>layout with{LeftKey=c.Id},(false,"key")=>layout with{RightKey=c.Id},
                        (true,_)=>layout with{LeftNotice=c.Id},_=>layout with{RightNotice=c.Id}};
                    SaveLayout();Preview(c,left,label);
                };
                row.Children.Add(choice);
                row.Children.Add(SB("▶",()=>{if(choice.SelectedItem is EmojiClip c)Preview(c,left,label);}));
            }
            area.Children.Add(row);
        }
        var previewRow=new StackPanel{Orientation=Orientation.Horizontal};previewRow.Children.Add(preview);previewRow.Children.Add(previewLabel);area.Children.Add(previewRow);
        void Preview(EmojiClip c,bool left,string label){
            clock.Stop();previewMode=c.Id.StartsWith("auto-",StringComparison.Ordinal)?c.Id:null;sample=FramesFor(c.Id);frame=0;preview.Source=previewMode!=null?LiveSketch(previewMode,.5,.1):sample?[0];previewLabel.Text=PulseLocale.T(label)+" · "+PulseLocale.T(left?"слева":"справа");
            if((sample!=null||previewMode!=null)&&SystemParameters.ClientAreaAnimation)clock.Start();
        }
        if(layoutWindow is { } w) w.Closed+=(_,_)=>clock.Stop();
    }
    async Task VerifyStock(){
        foreach(var clip in Stock.Skip(1)){
            var f=FramesFor(clip.Id);
            if(f is not {Length:24})throw new InvalidDataException("Missing clip "+clip.Id);
            var distinct=new HashSet<string>();bool hasInk=false;
            foreach(var src in f){
                var pixels=new byte[64*64*4];
                var image=new FormatConvertedBitmap(src,System.Windows.Media.PixelFormats.Bgra32,null,0);image.CopyPixels(pixels,256,0);
                distinct.Add(Convert.ToBase64String(pixels));
                for(int i=3;i<pixels.Length;i+=4)if(pixels[i]>24){hasInk=true;break;}
            }
            if(distinct.Count<3||!hasInk)throw new InvalidDataException("Frozen clip "+clip.Id);
        }
        if(SystemParameters.ClientAreaAnimation){
            var old=layout;layout=layout with {LeftMode="Свой эмодзи",RightMode="Свой эмодзи",LeftMusic="party",RightMusic="cool",LeftKey="auto-keys",RightKey="wink",React=true};ApplyBadges();
            try{
                badgeUntil=default;lastAmbientRight=default; ReactSoundAccent();
                if(leftStock.View.Source==null||leftStock.View.Opacity!=1||leftEmoji.Opacity!=0)throw new InvalidDataException("Music clip not visible");
                var first=leftStock.View.Source; await Task.Delay(225);DrawStock();
                if(ReferenceEquals(first,leftStock.View.Source))throw new InvalidDataException("Music clip not progressing");
                ReactKeyboard(DateTime.UtcNow.AddSeconds(3));
                if(rightStock.Priority!=2||leftStock.Generated!="auto-keys")throw new InvalidDataException("Keyboard clip not routed");
                ShowNotice("Pulse QA","Test");
                if(leftStock.Priority!=3||rightStock.Priority!=3)throw new InvalidDataException("Notification clip not routed");
                await Task.Delay(1600);DrawStock();
                if(leftStock.View.Opacity!=0||leftEmoji.Opacity!=1||rightEmoji.Opacity!=1)throw new InvalidDataException("Base emoji not restored"); layout=layout with{LeftMusic="auto-eq"};ApplyBadges();liveEq=0;var mark=DateTime.UtcNow;DrawAdaptive(.01,true,mark);var q1=leftStock.View.Source;double quiet=liveEq;DrawAdaptive(.70,true,mark.AddMilliseconds(70));if(!leftStock.Adaptive||leftStock.View.Source==q1||liveEq<=quiet||leftEmoji.Opacity!=0)throw new InvalidDataException("Equalizer display did not follow peak");DrawAdaptive(0,false,mark.AddMilliseconds(140));if(leftStock.Adaptive||leftEmoji.Opacity!=1)throw new InvalidDataException("Equalizer did not stop in silence");
            }finally{layout=old;ApplyBadges();}
        }
    }
}

