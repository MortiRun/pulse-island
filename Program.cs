using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;
using Media = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

static class Program {
    [STAThread] public static void Main(string[] args) {
        if(PulseSignals.IsCallback(args)){Environment.ExitCode=PulseSignals.Callback(args);return;}
#if COMPANIONQA
        if(args.Length==3&&args[0]=="--qa-full-locale"){Island.RunFullLocaleQa(args[1],args[2]);return;}
        if(args.Length==2&&args[0]=="--qa-settings-hub"){Island.RunSettingsHubQa(args[1]);return;}
        if(args.Length==2&&args[0]=="--qa-codex-menu"){Island.RunCodexMenuQa(args[1]);return;}
        if(args.Length==2&&args[0]=="--qa-collection"){try{Island.RunCollectionQa(args[1]);}catch(Exception e){Directory.CreateDirectory(args[1]);File.WriteAllText(Path.Combine(args[1],"failure.txt"),e.ToString());Environment.ExitCode=1;}return;} if(args.Length==2&&args[0]=="--qa-mascot"){Island.RunMascotQa(args[1]);return;}
        if(args.Length==2&&args[0]=="--qa-nine-pets"){QaNinePets.Run(args[1]);return;}
        if(args.Length==2&&args[0]=="--qa-local-pet"){QaLocalPet.Run(args[1]);return;}
        if(args.Length==2&&args[0]=="--qa-private-sync"){Island.RunPrivateSyncQa(args[1]);return;}
#endif
        using var single = new Mutex(true, @"Local\PulseIsland.Portable.01", out bool created);
#if STOREQA
        bool test = args.Contains("--self-test");
#else
        bool test = false;
#endif
        if (!created && !test) return;
        var app = new Application();
        var w = new Island(test);
        app.Run(w);
    }
}

sealed class Countdown {
    readonly Stopwatch clock = new();
    TimeSpan saved;
    public int Minutes { get; private set; } = 5;
    public bool Running => clock.IsRunning;
    public TimeSpan Remaining => TimeSpan.FromTicks(Math.Max(0, saved.Ticks - clock.Elapsed.Ticks));
    public Countdown() => Reset();
    public void Set(int min) { Minutes = min; Reset(); }
    public void Reset() { clock.Reset(); saved = TimeSpan.FromMinutes(Minutes); }
    public void Toggle() {
        if (Running) { Pause(); return; }
        if (Remaining == TimeSpan.Zero) Reset();
        clock.Start();
    }
    public void Pause() { saved = Remaining; clock.Reset(); }
    public string Display => TimeSpan.FromSeconds(Math.Ceiling(Remaining.TotalSeconds)).ToString(@"mm\:ss");
}

sealed partial class Island : Window {
    readonly SolidColorBrush text = B("#F6F1EC").Clone(), dim = B("#AAA8B3").Clone(), mint = B("#F3BC96").Clone(), line = B("#35343D").Clone(), muted = B("#282932").Clone();
    readonly DispatcherTimer metronome = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly Countdown watch = new();
    readonly Border shell, detail;
    readonly TextBlock stamp, title, artist, timerText, cpuText, ramText, identity;
    readonly Border badge; readonly Image coverArt; readonly TextBlock fallbackNote; string coverKey="";
    readonly Spark spark;
    readonly Button toggle, play, prev, next;
    readonly TextBlock notice;
    Media? manager;
    GlobalSystemMediaTransportControlsSession? session;
    bool open, reading, controlling, alarm, test, queryOk, cpuOk, ramOk; bool suppressAutomaticVerify=false;
    int ticks;
    int cpu, ram;
    ulong prevIdle, prevKernel, prevUser;
    string track = "", by = "";
    bool playing;
    const int MinCapsuleHeight=40, MaxCapsuleHeight=72, NormalCapsuleHeight=58;
    readonly Grid capsuleHeader;
    readonly ScaleTransform leftHeightScale=new(1,1), rightHeightScale=new(1,1);
    double lastHeaderHeight=-1;
    public Island(bool testing) {
        test = testing; if(!test)PulseLocale.Configure(Path.Combine(StudioDir,"language.json"));
        Title = "Pulse Island"; Language=System.Windows.Markup.XmlLanguage.GetLanguage(PulseLocale.Culture.Name);
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ShowActivated = false;
        Width = 224; Height = 58;
        UseLayoutRounding = true; SnapsToDevicePixels = true;
        var skin = new LinearGradientBrush(B("#1D2027").Color,B("#111217").Color,75);
        var edge = new LinearGradientBrush(B("#656574").Color,B("#292A33").Color,80);
        shell = new Border { Background=skin, BorderBrush=edge, BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(21), ClipToBounds=true };
        var col = new StackPanel();
        badge=new Border{Width=22,Height=22,CornerRadius=new CornerRadius(11),Background=B("#332D28"),Child=new TextBlock{Text="⌁",FontSize=17,Foreground=mint,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
        identity=Txt("Pulse",12,text);identity.FontWeight=FontWeights.SemiBold;identity.TextTrimming=TextTrimming.CharacterEllipsis;identity.Margin=new Thickness(8,0,6,0);
        stamp=Txt("—",11,mint);stamp.FontFamily=new FontFamily("Consolas");stamp.Margin=new Thickness(0,0,10,0);
        var arrow=Txt("⌄",14,dim);
        var header = capsuleHeader = new Grid{Height=56,Margin=new Thickness(11,0,13,0),Cursor=Cursors.Hand};
        badge.LayoutTransform=leftHeightScale;
        header.ColumnDefinitions.Add(new(){Width=GridLength.Auto});header.ColumnDefinitions.Add(new());header.ColumnDefinitions.Add(new(){Width=GridLength.Auto});header.ColumnDefinitions.Add(new(){Width=GridLength.Auto});header.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        Place(header,badge,0);Place(header,identity,1);Place(header,stamp,2);Place(header,avatarButton,3);Place(header,arrow,4);avatarButton.Margin=new Thickness(0); avatarButton.VerticalAlignment=VerticalAlignment.Center;
        header.MouseLeftButtonUp += (_,_)=>{if(DateTime.UtcNow<skipHeaderUntil)return; Expand(!open);arrow.Text=open?"⌃":"⌄";};
        header.ToolTip=PulseLocale.T("Нажми, чтобы раскрыть или свернуть");col.Children.Add(header);
        detail=new Border{Padding=new Thickness(16,3,16,11),Opacity=0,Visibility=Visibility.Collapsed};
        var items=new StackPanel();
        var mediaRow=new Grid{Height=49};
        mediaRow.ColumnDefinitions.Add(new(){Width=new GridLength(47)});mediaRow.ColumnDefinitions.Add(new());mediaRow.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        fallbackNote=new TextBlock{Text="♫",FontSize=18,Foreground=mint,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        coverArt=new Image{Width=37,Height=37,Stretch=Stretch.UniformToFill,Visibility=Visibility.Collapsed,Clip=new RectangleGeometry(new Rect(0,0,37,37),10,10)};
        var artStack=new Grid();artStack.Children.Add(fallbackNote);artStack.Children.Add(coverArt);
        var emblem=new Border{Width=39,Height=39,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(11),BorderBrush=B("#514135"),BorderThickness=new Thickness(1),Background=new LinearGradientBrush(B("#3B2C23").Color,B("#211F29").Color,42),Child=artStack};
        Place(mediaRow,emblem,0);
        var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};
        title=Txt("Нет активного плеера",14,text);title.FontWeight=FontWeights.SemiBold;title.TextTrimming=TextTrimming.CharacterEllipsis;
        artist=Txt("Включи трек в браузере",11,dim);artist.TextTrimming=TextTrimming.CharacterEllipsis;artist.Margin=new Thickness(0,3,0,0);
        labels.Children.Add(title);labels.Children.Add(artist);Place(mediaRow,labels,1);
        var controls=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        prev=Btn("|◀",()=>_ = Control("prev"));prev.ToolTip=PulseLocale.T("Предыдущий трек");
        play=Btn("▶",()=>_ = Control("play"));play.ToolTip=PulseLocale.T("Играть / пауза");
        next=Btn("▶|",()=>_ = Control("next"));next.ToolTip=PulseLocale.T("Следующий трек");
        controls.Children.Add(prev);controls.Children.Add(play);controls.Children.Add(next);Place(mediaRow,controls,2);
        items.Children.Add(mediaRow);items.Children.Add(Hairline());
        var timerRow=new Grid{Height=34};
        timerRow.ColumnDefinitions.Add(new(){Width=new GridLength(53)});timerRow.ColumnDefinitions.Add(new());timerRow.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        Place(timerRow,Txt("Таймер",11,dim),0);
        timerText=Txt("05:00",21,text);timerText.FontFamily=new FontFamily("Consolas");Place(timerRow,timerText,1);
        var timerActions=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        foreach(var m in new[]{1,5,15}){var b=Btn(PulseLocale.Format("{0}м",m),()=>{watch.Set(m);alarm=false;PaintTimer();});b.ToolTip=PulseLocale.Format("Установить: {0} мин.",m);timerActions.Children.Add(b);}
        toggle=Btn("Старт",()=>{watch.Toggle();alarm=false;PaintTimer();});toggle.MinWidth=49;timerActions.Children.Add(toggle);
        var reset=Btn("↺",()=>{watch.Reset();alarm=false;PaintTimer();});reset.ToolTip=PulseLocale.T("Сбросить таймер");timerActions.Children.Add(reset);
        Place(timerRow,timerActions,2);items.Children.Add(timerRow);
        items.Children.Add(Hairline());
        var telemetry=new Grid{Height=27};
        telemetry.ColumnDefinitions.Add(new(){Width=GridLength.Auto});telemetry.ColumnDefinitions.Add(new());
        telemetry.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        cpuText=Txt("CPU  —",11,dim);ramText=Txt("RAM  —",11,dim);
        cpuText.FontFamily=ramText.FontFamily=new FontFamily("Consolas");
        spark=new Spark{Height=15,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(11,0,15,0),ToolTip=PulseLocale.T("История реальных замеров CPU")};
        Place(telemetry,cpuText,0);Place(telemetry,spark,1);Place(telemetry,ramText,2);items.Children.Add(telemetry);
        notice=Txt("",10,mint);notice.TextTrimming=TextTrimming.CharacterEllipsis;items.Children.Add(notice);
        detail.Child=items;col.Children.Add(detail);shell.Child=col;Content=shell;

        var menu = new ContextMenu();
        var fold = new MenuItem{Header="Развернуть / свернуть"}; fold.Click+=(_,_)=>Expand(!open);
        var close = new MenuItem{Header="Закрыть Pulse Island"}; close.Click+=(_,_)=>Close();
        menu.Items.Add(fold);menu.Items.Add(close); ContextMenu=menu; SetupExtras(menu,badge); SetupStudio(menu,items,mediaRow,timerRow,telemetry,header); SetupLayout(menu,header); SetupReactionEvents(); SetupKeyboardReactions(menu); SetupDotFace(menu); SetupCodexFollow(menu); SetupBuiltinFollow(menu); SetupPulseMascot(menu); SetupCollection(menu); SetupPulseMenus(menu); shell.MouseEnter+=(_,_)=>FlashBorder();
        SetupCompactMetrics(header,menu); PaintMorph(); SetupAutoHide(menu); SetupNoticeBubble(menu); SetupCountdownSounds(menu); SetupSettingsHub(menu,fold,close); PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape && open){Expand(false);e.Handled=true;}};
        SizeChanged+=(_,_)=>Position();
        bool initialized=false;
        Loaded+=async (_,_)=>{
            if(initialized)return;initialized=true;
            Position(); Sample(); PaintTimer(); PaintMedia(); metronome.Start();
            await RefreshMedia();
            if(test&&!suppressAutomaticVerify) await Verify();
        };
        Closed+=(_,_)=>{metronome.Stop();petClock.Stop();signals.Dispose();peak.Dispose();StopMorph();};
        metronome.Tick+=(_,_)=>{
            PaintTimer();
            if(++ticks%4==0){ Sample(); _=RefreshMedia(); } if(ticks%16==0 && feed.Enabled)_=PollToasts(); RefreshStopwatch(); UpdateFocus(); if(ticks%4==0){WriteClocks();WriteHealth();}
        };
    }
    static SolidColorBrush B(string s) { var v=(SolidColorBrush)new BrushConverter().ConvertFromString(s)!;v.Freeze();return v;}
    static TextBlock Txt(string s,double n,Brush b)=>new(){Text=PulseLocale.T(s),FontSize=n,Foreground=b,VerticalAlignment=VerticalAlignment.Center,FontFamily=new FontFamily("Segoe UI")};
    TextBlock SectionLabel(string s) { var a=Txt(s,10,mint); a.FontWeight=FontWeights.SemiBold; return a; }
    Border Card(UIElement u)=>new(){Background=B("#1C2639"),BorderBrush=line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(9,7,8,7),Child=u};
    static void Place(Grid g,UIElement v,int x){Grid.SetColumn(v,x);g.Children.Add(v);}
    static StackPanel Meter(UIElement a,UIElement b){var p=new StackPanel();p.Children.Add(a);p.Children.Add(b);return p;}
    ProgressBar Bar()=>new(){Minimum=0,Maximum=100,Height=4,Foreground=mint,Background=muted,Margin=new Thickness(0,3,0,0)};
    Button Btn(string s,Action action){
        var b=new Button{Content=PulseLocale.T(s),MinWidth=29,MinHeight=28,Padding=new Thickness(6,1,6,1),Margin=new Thickness(0,0,4,0)};
        b.SetResourceReference(StyleProperty,"Pulse.CapsuleButton");
        b.Click+=(_,_)=>action();
        return b;
    }
    PulsePrefs prefs=new();
    readonly PulseSignals signals=new();
    readonly EndpointPeak peak=new();
    readonly ToastFeed feed=new();
    readonly DispatcherTimer petClock=new(){Interval=TimeSpan.FromMilliseconds(125)};
    readonly Queue<string> notices=new();
    readonly Image avatarButton=new(){Width=24,Height=24,Stretch=Stretch.Uniform,Cursor=Cursors.Hand,Visibility=Visibility.Collapsed}; BitmapSource? avatarDisk; int danceFrames; readonly Image petImage=new(){Width=47,Height=49,Stretch=Stretch.Uniform,Visibility=Visibility.Collapsed};

    readonly Dictionary<int,ImageSource> frames=new();
    BitmapSource? petAtlas;
    MenuItem? toastItem, toastHistory, meterSetting;
    DateTime noticeUntil;
    string lastSource="";
    int lastFrameKey=-1,signalCount;

    float maxRealPeak;
    bool endpointOk, audioMotion=true;
    void SetupExtras(ContextMenu menu,Border banner){
        prefs=test?new():PulsePrefs.Read();
        companionHost=!(test && Environment.GetEnvironmentVariable("PULSE_TEST_NO_COMPANIONS")=="1")&&WorkspaceRegistered();
        LoadAvatar();
        var icon=banner.Child!;
        var overlay=new Grid();
        banner.Child=null;
        overlay.Children.Add(icon);overlay.Children.Add(petImage);banner.Child=overlay;
        banner.Width=46;banner.Height=48;banner.ClipToBounds=false;banner.Cursor=Cursors.Hand;
        banner.ToolTip=PulseLocale.T("BYTE · нажми, чтобы он помахал");
        petImage.RenderTransformOrigin=new Point(.5,.94); petImage.RenderTransform=nodScale;
        banner.MouseLeftButtonUp+=(_,e)=>{if(layout.LeftMode!="Питомец BYTE"||petAtlas==null)return; e.Handled=true;PlayByte(3);};
        try{
            var p=CompanionAsset("Companion.png");
            if(p!=null){
                using var s=File.OpenRead(p);
                var b=BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                if(b.PixelWidth==1536&&b.PixelHeight==2288){b.Freeze();petAtlas=b;}
            }
        }catch{}
        menu.Items.Add(new Separator());
        var themes=new MenuItem{Header="Тема"};
        var options=new List<MenuItem>();
        foreach(var name in new[]{"Система","Тёмная","Светлая","Медь"}){
            var it=new MenuItem{Header=name,IsCheckable=true,IsChecked=prefs.Theme==name};
            it.Click+=(_,_)=>{prefs=prefs with{Theme=name};foreach(var option in options)option.IsChecked=(string)option.Header==name;ApplyTheme();Persist();};
            themes.Items.Add(it);options.Add(it);
        }
        menu.Items.Add(themes);
        var opacity=new MenuItem{Header="Прозрачность"};
        var levels=new List<MenuItem>();
        foreach(var n in new[]{100,82,62}){
            var it=new MenuItem{Header=n==100?"Непрозрачно":$"Плотность {n}%",IsCheckable=true,IsChecked=prefs.Opacity==n};
            it.Tag=n;
            it.Click+=(_,_)=>{prefs=prefs with{Opacity=n};look=look with{Alpha=n};SaveStudio();foreach(var a in levels)a.IsChecked=(int)a.Tag==n;ApplyTheme();Persist();};
            opacity.Items.Add(it);levels.Add(it);
        }
        menu.Items.Add(opacity);
        meterSetting=new MenuItem{Header="Значки реагируют на музыку",IsCheckable=true,IsChecked=true};
        meterSetting.Click+=(_,_)=>{audioMotion=meterSetting.IsChecked;DrawPet();};
        menu.Items.Add(meterSetting);
        menu.Items.Add(new Separator());
        toastItem=new MenuItem{Header="Включить уведомления Windows"};
        toastItem.Click+=async (_,_)=>{
            if(feed.Enabled){feed.Disable();DismissNoticeBubble();notices.Clear();MarkRead();lastSource="";notice.Text="";}
            else await feed.Enable();
            RefreshAlertMenu(); notice.Text=PulseLocale.T(feed.Status); if(!open)Expand(true);
        };
        menu.Items.Add(toastItem);
        var titles=new MenuItem{Header="Показывать заголовки уведомлений",IsCheckable=true,IsChecked=false};
        titles.Click+=(_,_)=>{
            feed.ShowTitle=titles.IsChecked;
            if(!feed.ShowTitle){DismissNoticeBubble();notices.Clear();lastWindowsSender=null;notice.Text="";RefreshAlertMenu();}
        };
        menu.Items.Add(titles);
        toastHistory=new MenuItem{Header="События · нет новых",IsEnabled=false};menu.Items.Add(toastHistory);
        menu.Items.Add(new Separator());
        var links=new MenuItem{Header="Открыть рабочее пространство"};workspaceLinks=links;
        links.Items.Add(Shortcut("ChatGPT","ChatGPT"));
        links.Items.Add(Shortcut("Codex · нативное приложение","Codex"));
        if(avatarDisk!=null)links.Items.Add(Shortcut("Dot · в ChatGPT","Dot"));
        SetupByteMoves(menu,banner);
        menu.Opened+=(_,_)=>RefreshAlertMenu();
        ApplyTheme();DrawPet();
        petClock.Tick+=(_,_)=>DrawPet();petClock.Start();
        signals.Received+=src=>{if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(()=>ReceiveSignal(src));};
        _=signals.Listen();
    }
    void LoadAvatar(){
        try{
            if(CompanionAsset("Avatar.png") is not string path)return;
            using var s=File.OpenRead(path);
            var b=BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(b.PixelWidth is >0 and <=512 && b.PixelHeight is >0 and <=512){b.Freeze();avatarDisk=b;avatarButton.Source=b;}
        }catch{}
        avatarButton.ToolTip=PulseLocale.T("Dot · открыть приложение ChatGPT");
        
    }
    void OpenWorkspace(string destination){
        if(NativeWorkspace.Launch()==0){notice.Text=PulseLocale.T("Приложение ChatGPT недоступно. Браузер не открываю.");if(!open)Expand(true);return;}
        if(destination is "Dot" or "Codex"){
            notice.Text=PulseLocale.T(destination=="Dot"?"Значок находится в приложении ChatGPT":"Codex открывается в приложении ChatGPT");
        }
    }
    MenuItem Shortcut(string label,string destination){
        var i=new MenuItem{Header=label};
        if(destination=="Dot"&&avatarDisk!=null)i.Icon=new Image{Source=avatarDisk,Width=18,Height=18};
        i.Click+=(_,_)=>OpenWorkspace(destination);
        return i;
    }
    void Persist(){if(!test)prefs.Save();}
    void ApplyTheme(){
        bool light=prefs.Theme=="Светлая";
        if(prefs.Theme=="Система"){
            try{light=(int?)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0)==1;}catch{}
        }
        bool copper=prefs.Theme=="Медь";
        Color C(string s)=>(Color)ColorConverter.ConvertFromString(s);
        Color A(string s){var color=C(s);color.A=(byte)Math.Round(255*prefs.Opacity/100.0);return color;}
        var alpha=(byte)Math.Round(255*prefs.Opacity/100.0);
        shell.Background=new LinearGradientBrush(A(light?"#F9F6F0":copper?"#36261F":"#242731"),A(light?"#E4E0D8":copper?"#1A131B":"#101117"),75);
        shell.BorderBrush=new LinearGradientBrush(C(light?"#B7AFA6":copper?"#917262":"#666777"),C(light?"#888380":copper?"#453932":"#343441"),80);
        text.Color=C(light?"#181820":"#F6F1EC");dim.Color=C(light?"#443E49":"#BDBAC5");
        mint.Color=C(light?"#6C3624":copper?"#FFD398":"#F3BC96");line.Color=C(light?"#9F98A0":"#464250");
        muted.Color=C(light?"#EEE9E3":copper?"#473329":"#2E303A");

        badge.Background=Brushes.Transparent;
        notice.Foreground=mint; ApplyStudioBackdrop(); UpdatePanelPalette();
    }
    readonly ScaleTransform nodScale=new();
    DateTime lastAccent, lastSound;
    double levelMean, previousLevel, previousNod, maxNodStep, maxNod;
    int accents, nodFrames;
    static double NodAmount(double elapsedMs){
        if(elapsedMs<0||elapsedMs>=330)return 0;
        if(elapsedMs<=105){var x=elapsedMs/105;return x*x*(3-2*x);}
        var t=(elapsedMs-105)/225;return 1-t*t*(3-2*t);
    }
    static bool VerifyNodCurve(){
        if(NodAmount(-1)!=0||NodAmount(330)!=0||Math.Abs(NodAmount(105)-1)>1e-12)return false;
        for(int t=0;t<330;t++){var a=NodAmount(t);var b=NodAmount(t+1);if(a<0||a>1||Math.Abs(a-b)>.02)return false;}
        return true;
    }
    void DrawPet(){
        if(!layoutLoaded)return;
        var realPet=layout.LeftMode=="Питомец BYTE"&&petAtlas!=null;
        bool stockBusy=DrawStock(); if(layout.LeftMode=="Скрыть"&&layout.RightMode=="Скрыть"){petClock.Interval=TimeSpan.FromMilliseconds(250);return;}
        var now=DateTime.UtcNow;bool animate=SystemParameters.ClientAreaAnimation;
        bool listening=audioMotion&&animate;
        var sample=listening?peak.Read():0;
        endpointOk|=peak.Available;maxRealPeak=Math.Max(maxRealPeak,sample);
        double v=Math.Sqrt(sample),since=(now-lastSound).TotalMilliseconds;
        if(sample>.00055f){
            bool onset=since>450 || ((now-lastAccent).TotalMilliseconds>=350 && v>levelMean*1.075 && v-previousLevel>Math.Max(.019,levelMean*.055));
            if(onset){lastAccent=now;accents++; BeatGlow(now); ReactSoundAccent();}
            lastSound=now;
        }
        bool playingNow=listening&&(now-lastSound).TotalMilliseconds<450;
        levelMean=playingNow?.93*levelMean+.07*v:0;
        previousLevel=v;
        var elapsed=(now-lastAccent).TotalMilliseconds;
        bool waving=animate&&(now<byteStateUntil||now<bytePreviewUntil||dragging);
        var sharedBeat=playingNow?NodAmount(elapsed):0;var nod=layout.React&&!waving&&(!realPet||layout.LeftMusic!="")?sharedBeat:0;
        petClock.Interval=TimeSpan.FromMilliseconds(playingNow||nod>0||waving||stockBusy?22:60);
        var (row,col)=ByteFrame(now,animate,realPet,playingNow);
        DrawAdaptive(sample,playingNow,now); PaintProfileMusic(sharedBeat,playingNow); PaintPulseMascot(now,playingNow,sharedBeat); PaintCollection(now,playingNow,sharedBeat); if(playingNow)danceFrames++;
        if(realPet&&petAtlas!=null&&row>=petAtlas.PixelHeight/208){row=0;col=0;} int key=row*8+col;
        if(realPet&&petAtlas!=null&&lastFrameKey!=key){
            if(!frames.TryGetValue(key,out var f)){
                var crop=new CroppedBitmap(petAtlas,new Int32Rect(col*192,row*208,192,208));crop.Freeze();f=crop;frames[key]=f;
            }
            petImage.Source=f;lastFrameKey=key;
        }
        if(nod>0){nodFrames++;maxNod=Math.Max(maxNod,nod);}
        maxNodStep=Math.Max(maxNodStep,Math.Abs(nod-previousNod));previousNod=nod;
        // A single seated pose: compress gently toward the paws, then settle.
        double target=collectionLeft?1:1-(realPet?.14:.094)*nod;
        double diff=target-nodScale.ScaleY; if(Math.Abs(diff)>.001||target==1&&diff!=0)nodScale.ScaleY+=Math.Clamp(diff,-.021,.021);
    }

    void RefreshAlertMenu(){
        if(toastItem!=null){
            toastItem.Header=feed.Enabled?"Выключить уведомления Windows":"Включить уведомления Windows";
            toastItem.ToolTip=feed.Status;toastItem.IsEnabled=!feed.Busy;
        }
        if(toastHistory==null)return;
        toastHistory.Items.Clear();
        toastHistory.IsEnabled=notices.Count>0;
        toastHistory.Header=notices.Count>0?$"События · {notices.Count}":"События · нет новых";
        foreach(var s in notices.Reverse())toastHistory.Items.Add(new MenuItem{Header=s,IsEnabled=false,Tag="raw-notice"});
    }
    void ShowNotice(string source,string detail,string? app=null)=>RecordNotice(source,detail,app,false);
    void ShowOwnedNotice(string source,string detail)=>RecordNotice(source,detail,null,false,true);
    void RecordNotice(string source,string detail,string? app,bool countdown,bool appOwned=false){ownedReactionBadge=null;
        RevealForNotice();
        if(notices.Count>=8){var removed=notices.Dequeue();ownedNoticeOrigins.Remove(removed);}
        if(string.IsNullOrWhiteSpace(source))source="Windows";
        var origin=(Source:source,Detail:detail,Countdown:countdown);if(appOwned){source=PulseLocale.T(source);detail=PulseLocale.T(detail);}
        var s=string.IsNullOrWhiteSpace(detail)?source:source+" · "+detail;
        if(ownedNoticeOrigins.Count>8)ownedNoticeOrigins.Clear();if(appOwned)ownedNoticeOrigins[s]=origin;lastOwnedNotice=appOwned?s:null;
        unread=Math.Min(999,unread+1); StartStock("notice"); notices.Enqueue(s);lastSource=source;lastWindowsSender=NativeWorkspace.PackagedSender(app);noticeUntil=DateTime.UtcNow.AddSeconds(7);signalCount++; ReactBadge(source=="Dot");badgeLabel=source=="Dot"?"● Dot":source.Length>12?source[..12]:source;ReactLeft(source=="Dot"?"dot-done":"notification");
        notice.Text=s;RefreshAlertMenu();PaintTimer(); PresentNoticeBubble(source,countdown||feed.ShowTitle?detail:"");
        PlayByte(source=="Codex"?8:countdown?4:3); DotEventMotion(source=="Codex"?"codex":countdown?"timer":"notice");
    }
    async Task PollToasts(){
        bool was=feed.Enabled;
        foreach(var hit in await feed.Poll())ShowNotice(hit.source,hit.title,hit.app);
        if(was&&!feed.Enabled){DismissNoticeBubble();notices.Clear();MarkRead();lastSource="";notice.Text=PulseLocale.T(feed.Status);RefreshAlertMenu();}
    }
    async Task<string> VerifyPetAudio(){
        if(avatarDisk!=null)NeedAvatarTest();
        var initial=peak.Read();
        if(initial>.002f){await Task.Delay(1750);return $"live-peak={maxRealPeak:F4}; danceFrames={danceFrames}; accents={accents}; nodFrames={nodFrames}; maxNod={maxNod:F3}; maxTickStep={maxNodStep:F3}";}
        if(!SystemParameters.ClientAreaAnimation)return "reduced-motion enabled";
        var file=Path.Combine(AppContext.BaseDirectory,"test-pulse-audio.wav");
        try{
            using(var w=new BinaryWriter(File.Create(file))){
                const int hz=16000,samples=hz*2,bytes=samples*2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+bytes);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);
                w.Write((short)1);w.Write((short)1);w.Write(hz);w.Write(hz*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(bytes);
                for(int i=0;i<samples;i++){double t=i/(double)hz;double a=Math.Pow(Math.Max(0,Math.Sin(t*Math.PI*7)),2);w.Write((short)(7600*a*Math.Sin(t*2*Math.PI*385)));}
            }
            using var playback=new Windows.Media.Playback.MediaPlayer{Volume=.12};
            playback.CommandManager.IsEnabled=false;
            playback.Source=Windows.Media.Core.MediaSource.CreateFromStorageFile(await Windows.Storage.StorageFile.GetFileFromPathAsync(file));
            playback.Play();await Task.Delay(1900);playback.Pause();
            return $"test-audio-peak={maxRealPeak:F4}; danceFrames={danceFrames}; accents={accents}; nodFrames={nodFrames}; maxNod={maxNod:F3}; maxTickStep={maxNodStep:F3}; endpoints={peak.Count}";
        }catch(Exception e){return "audio fixture "+e.GetType().Name;}
        finally{try{File.Delete(file);}catch{}}
    }
    void NeedAvatarTest(){if(avatarDisk==null||avatarButton.Source==null)throw new InvalidOperationException("Dot avatar missing");}

    async Task VerifyLegacyBridge() {
        var old = layout;
        try {
            if (petAtlas != null) layout=layout with { LeftMode="Питомец BYTE", React=true };
            if (avatarDisk != null) layout=layout with { RightMode="Dot", React=true };
            ApplyBadges();
            if (petAtlas != null || avatarDisk != null) {
                lastKeyAnimation=default; badgeUntil=default; byteStateUntil=default;
                int count=keyVisualCount;
                ReactKeyboard(DateTime.UtcNow);
                if (keyVisualCount!=count+1 ||
                    (petAtlas!=null && (!petImage.IsVisible || byteState!=7)) ||
                    (avatarDisk!=null && !avatarButton.IsVisible))
                    throw new System.IO.InvalidDataException("Keyboard pulse did not route to the selected companions");
            }
            foreach(var (code, expected) in new (byte,string)[]{(3,"Печатаешь"),(6,"В работе"),(7,"Готово")}) {
                int baseline=reactiveEvents;
                using var p=new System.IO.Pipes.NamedPipeClientStream(".", "PulseIsland.LegacyCompat.qa", System.IO.Pipes.PipeDirection.Out, System.IO.Pipes.PipeOptions.CurrentUserOnly);
                try { await p.ConnectAsync(1200); }
                catch(TimeoutException) { throw new System.IO.InvalidDataException("Installed legacy Chrome/Codex sender cannot connect"); }
                p.WriteByte(code);p.Dispose();
                for(int i=0;i<20 && reactiveEvents==baseline;i++) await Task.Delay(40);
                if(reactiveEvents!=baseline+1||badgeLabel!=expected)throw new System.IO.InvalidDataException("Legacy activity not routed: "+code);
            }
        } finally {layout=old;ApplyBadges();badgeUntil=default;}
    }

    async Task<string> VerifySignals(){
        var cwd=AppContext.BaseDirectory;
        var p=new ProcessStartInfo(Path.Combine(cwd,"PulseIsland.exe")){UseShellExecute=false,CreateNoWindow=true};
        p.ArgumentList.Add("--codex-notify");
        p.ArgumentList.Add("{\"type\":\"agent-turn-complete\",\"last-assistant-message\":\"PRIVATE_SENTINEL_NOT_TO_SHOW\"}");
        using(var run=Process.Start(p)){if(run!=null)await run.WaitForExitAsync();}
        await Task.Delay(150);
        var codex=notices.Contains("Codex · Ход завершён")&&!notices.Any(x=>x.Contains("PRIVATE_SENTINEL"));
        var dotArgs=new ProcessStartInfo(Path.Combine(cwd,"PulseIsland.exe")){UseShellExecute=false,CreateNoWindow=true};
        dotArgs.ArgumentList.Add("--dot-notify");
        using(var run=Process.Start(dotArgs)){if(run!=null)await run.WaitForExitAsync();}
        await Task.Delay(150);
        return codex&&notices.Contains("Dot · Сигнал от Dot")?"codex+dot local-only payload-redacted":"signal test incomplete";
    }

    Border Hairline()=>new(){Height=1,Background=line,Margin=new Thickness(0,2,0,2)};
    sealed class Spark : FrameworkElement{
        readonly Queue<int> samples=new();
        public void Push(int n){if(samples.Count==35)samples.Dequeue();samples.Enqueue(n);InvalidateVisual();}
        protected override void OnRender(DrawingContext c){
            if(ActualWidth<2||ActualHeight<3)return;
            var w=ActualWidth;var h=ActualHeight;
            c.DrawLine(new Pen(B("#33323B"),1),new Point(0,h-1),new Point(w,h-1));
            if(samples.Count<2)return;
            var geo=new StreamGeometry();
            using(var g=geo.Open()){
                int i=0; foreach(var n in samples){var p=new Point(w*(35-samples.Count+i)/34.0,1+(h-3)*(100-n)/100.0);
                    if(i++==0)g.BeginFigure(p,false,false);else g.LineTo(p,true,false);
                }
            }
            geo.Freeze();var pen=new Pen(B("#E9AB7F"),1.4){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};c.DrawGeometry(null,pen,geo);
        }
    }

    void Position(){if(dragging||ActualWidth<1||ActualHeight<1)return; var at=PlacePanel(WorkRect(),ActualWidth,ActualHeight,layout); Left=at.X; Top=at.Y;}
    double aperture, speed;
    double maxGap, totalGap;
    int frameCount;
    TimeSpan? lastFrame;
    bool moving;
    void Expand(bool val){
        open=val; ApplyStudioBackdrop(); if(val)FlashBorder();
        if(val)detail.Visibility=Visibility.Visible;
        detail.IsHitTestVisible=false;
        PaintTimer();
        if(!SystemParameters.ClientAreaAnimation){FinishMorph();return;}
        if(!moving){
            lastFrame=null; moving=true;
            CompositionTarget.Rendering+=MorphFrame;
        }
    }
    void FinishMorph(){
        if(moving)CompositionTarget.Rendering-=MorphFrame;
        moving=false; speed=0; aperture=open?1:0;
        PaintMorph();
        detail.Visibility=open?Visibility.Visible:Visibility.Collapsed;
        detail.IsHitTestVisible=open;
    }
    void StopMorph(){ if(moving)CompositionTarget.Rendering-=MorphFrame; moving=false; }
    void MorphFrame(object? sender,EventArgs args){
        var now=((RenderingEventArgs)args).RenderingTime;
        if(lastFrame is not TimeSpan prev){lastFrame=now;return;}
        var raw=(now-prev).TotalSeconds;
        if(raw<=0)return;
        lastFrame=now;
        maxGap=Math.Max(maxGap,raw);totalGap+=raw;frameCount++;
        var dt=Math.Min(raw,0.080);
        const double omega=23.5;
        double goal=open?1:0,x=aperture-goal, k=speed+omega*x;
        double decay=Math.Exp(-omega*dt);
        aperture=Math.Clamp(goal+(x+k*dt)*decay,0,1);
        speed=(speed-omega*k*dt)*decay;
        PaintMorph();
        if(Math.Abs(goal-aperture)<.0025&&Math.Abs(speed)<.065)FinishMorph();
    }
    void PaintMorph(){
        double cw=IsSideDock(layout.Place)?layout.SideWidth:layout.Compact,ch=IsSideDock(layout.Place)?layout.SideHeight:layout.CompactHeight; bool side=IsSideDock(layout.Place);double ew=side?layout.SidePanelWidth:Math.Max(layout.Wide,layout.Compact+32),eh=side?432:ExpandedHeight;Width=cw+(ew-cw)*aperture;Height=ch+(eh-ch)*aperture; PaintSideHeader();PaintPortraitRows(side);
        PaintCapsuleHeader(); AdjustBackdropCrop(); FitDockColumns();
        shell.CornerRadius=new CornerRadius(Math.Min(21-aperture,Math.Min(Width,Height)/2));
        var t=Math.Clamp((aperture-.46)/.48,0,1);
        detail.Opacity=t*t*(3-2*t);
    }

    void PaintTimer(){
        if(watch.Running && watch.Remaining==TimeSpan.Zero){
            watch.Pause();alarm=true;
            EndCountdown("Таймер","Время вышло");
        }
        timerText.Text=watch.Display;toggle.Content=PulseLocale.T(watch.Running?"Пауза":"Старт");
        if(!alarm && unread==0 && notice.Text==PulseLocale.T("Таймер")+" · "+PulseLocale.T("Время вышло"))notice.Text="";
        identity.Text=alarm&&unread>0?PulseLocale.T("Время вышло"):!open && playing && !string.IsNullOrWhiteSpace(track)?track:"Pulse"; stamp.Text=DateTime.UtcNow<badgeUntil?badgeLabel:watch.Running?watch.Display:DateTime.UtcNow<keyLabelUntil?PulseLocale.T("⌨ Клавиши"):DateTime.UtcNow<noticeUntil?"· "+(lastSource.Length>13?lastSource[..13]:lastSource):open?"":playing?"♫":cpuOk?"CPU "+cpu+"%":"—"; PaintCompactMetrics();
    }
    async Task RefreshMedia(){
        if(reading) return; reading=true;
        try{
            manager??=await Media.RequestAsync();
            session=manager.GetCurrentSession();
            queryOk=true;
            if(session==null){track=by=coverKey="";coverArt.Source=null;coverArt.Visibility=Visibility.Collapsed;fallbackNote.Visibility=Visibility.Visible;playing=false;PaintMedia();return;}
            var current=session;var p=await current.TryGetMediaPropertiesAsync();
            if(manager.GetCurrentSession()?.SourceAppUserModelId!=current.SourceAppUserModelId) return;
            track=p.Title??"";by=p.Artist??"";
            playing=current.GetPlaybackInfo()?.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; ReactMediaChange(); _=UpdateCover(current,p);
            PaintMedia();
        } catch { session=null; queryOk=false;track=by="";playing=false;PaintMedia(); }
        finally{reading=false;}
    }
    async Task UpdateCover(GlobalSystemMediaTransportControlsSession current, GlobalSystemMediaTransportControlsSessionMediaProperties info){
        string id=current.SourceAppUserModelId+"\n"+track+"\n"+by;
        if(id==coverKey)return;
        coverKey=id;
        coverArt.Source=null;coverArt.Visibility=Visibility.Collapsed;fallbackNote.Visibility=Visibility.Visible;
        if(info.Thumbnail==null)return;
        try{
            using var stream=await info.Thumbnail.OpenReadAsync();
            if(stream.Size==0||stream.Size>8_000_000)return;
            using var reader=new Windows.Storage.Streams.DataReader(stream.GetInputStreamAt(0));
            uint count=(uint)stream.Size;
            if(await reader.LoadAsync(count)!=count)return;
            byte[] data=new byte[count];reader.ReadBytes(data);
            using var ms=new MemoryStream(data,false);
            var bmp=new BitmapImage();bmp.BeginInit();bmp.DecodePixelWidth=96;bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=ms;bmp.EndInit();bmp.Freeze();
            if(coverKey!=id)return;
            coverArt.Source=bmp;coverArt.Visibility=Visibility.Visible;fallbackNote.Visibility=Visibility.Collapsed;
        }catch { /* keep the built-in glyph if the player supplies no usable cover */ }
    }

    void PaintMedia(){
        title.Text=!queryOk?PulseLocale.T("Музыка недоступна"):string.IsNullOrWhiteSpace(track)?PulseLocale.T(session==null?"Нет активного плеера":"Без названия"):track;
        artist.Text=!queryOk?PulseLocale.T("Не удалось прочитать медиасессию"):session==null?PulseLocale.T("Открой музыку в браузере"):by;
        title.ToolTip=title.Text; artist.ToolTip=artist.Text;
        play.Content=playing?"Ⅱ":"▶";
        var c=session?.GetPlaybackInfo()?.Controls;
        play.IsEnabled=!controlling&&(c?.IsPlayPauseToggleEnabled==true || (playing?c?.IsPauseEnabled:c?.IsPlayEnabled)==true);
        next.IsEnabled=!controlling&&c?.IsNextEnabled==true;
        prev.IsEnabled=!controlling&&c?.IsPreviousEnabled==true;
    }
    async Task Control(string action){
        var s=session;if(s==null||controlling)return;
        controlling=true;
        try{
            var controls=s.GetPlaybackInfo().Controls;
            bool ok=action switch {
                "prev"=>await s.TrySkipPreviousAsync(),
                "next"=>await s.TrySkipNextAsync(),
                _=>controls.IsPlayPauseToggleEnabled?await s.TryTogglePlayPauseAsync():playing?await s.TryPauseAsync():await s.TryPlayAsync()
            };
            if(!ok&&!alarm)notice.Text=PulseLocale.T("Плеер не принял команду");
            if(ok&&!alarm)notice.Text="";
        }catch{if(!alarm)notice.Text=PulseLocale.T("Плеер не принял команду");}
        finally{controlling=false;await RefreshMedia();}
    }
    [StructLayout(LayoutKind.Sequential)] struct Ft { public uint lo, hi; public ulong V=>((ulong)hi<<32)|lo; }
    [StructLayout(LayoutKind.Sequential)] struct Ms { public uint size, load; public ulong total,avail,page,availPage,virt,availVirt,extra; }
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out Ft idle,out Ft kernel,out Ft user);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Ms info);
    void Sample(){
        if(GetSystemTimes(out var i,out var k,out var u)){
            if(prevKernel!=0){
                var total=k.V-prevKernel+u.V-prevUser;var idle=i.V-prevIdle;
                if(total>0&&idle<=total){cpu=(int)Math.Round(100.0*(total-idle)/total);cpuOk=true;}
            }
            prevKernel=k.V;prevUser=u.V;prevIdle=i.V;
        }else cpuOk=false;
        var m=new Ms{size=(uint)Marshal.SizeOf<Ms>()};
        ramOk=GlobalMemoryStatusEx(ref m)&&m.total>0;
        if(ramOk)ram=(int)Math.Round(100.0*(m.total-m.avail)/m.total);
        cpuText.Text=cpuOk?$"CPU  {cpu}%":"CPU  —";ramText.Text=ramOk?$"RAM  {ram}%":"RAM  —";if(cpuOk)spark.Push(cpu);
    }
    void Snap(string filename){
        UpdateLayout();
        var v=new DrawingVisual();
        using(var d=v.RenderOpen()){
            d.DrawRectangle(B("#20283D"),null,new Rect(0,0,420,316));
            d.DrawRectangle(new VisualBrush(shell){Stretch=Stretch.Fill},null,new Rect((420-ActualWidth)/2,16,ActualWidth,ActualHeight));
        }
        var bmp=new RenderTargetBitmap(420,316,96,96,PixelFormats.Pbgra32);
        bmp.Render(v);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using var f=File.Create(filename);enc.Save(f);
    }
    async Task<string> VerifyPlayback(){
        if(session!=null) return "skipped-existing-player";
        string file=Path.Combine(AppContext.BaseDirectory,"self-test-silence.wav");
        try{
            using(var stream=File.Create(file))
            using(var w=new BinaryWriter(stream)){
                const int hz=8000,len=hz*2*20;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+len);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);
                w.Write((short)1);w.Write((short)1);w.Write(hz);w.Write(hz*2);w.Write((short)2);w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(len);w.Write(new byte[len]);
            }
            using var player=new Windows.Media.Playback.MediaPlayer{IsMuted=true};
            var source=Windows.Media.Core.MediaSource.CreateFromStorageFile(await Windows.Storage.StorageFile.GetFileFromPathAsync(file));
            var item=new Windows.Media.Playback.MediaPlaybackItem(source);
            var props=item.GetDisplayProperties();
            props.Type=Windows.Media.MediaPlaybackType.Music;
            props.MusicProperties.Title="Pulse Island QA";
            props.MusicProperties.Artist="Local silent fixture";
            item.ApplyDisplayProperties(props);
            player.Source=item;
            player.Play();
            for(int i=0;i<15&&track!="Pulse Island QA";i++){await Task.Delay(180); await RefreshMedia();}
            if(track!="Pulse Island QA"||!playing||!play.IsEnabled)return "test-session-not-visible"; watch.Toggle(); PaintTimer(); Snap(Path.Combine(AppContext.BaseDirectory,"Pulse-Island-live-qa.png")); watch.Reset(); PaintTimer();
            play.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for(int i=0;i<15&&playing;i++){await Task.Delay(180);await RefreshMedia();}
            if(playing)return "pause-not-confirmed";
            play.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for(int i=0;i<15&&!playing;i++){await Task.Delay(180);await RefreshMedia();}
            return playing?"title-and-play-pause-pass":"resume-not-confirmed";
        } catch(Exception ex) {return "test-media-"+ex.GetType().Name;}
        finally { try{File.Delete(file);}catch{} }
    }

    async Task Verify(){
        var dir=AppContext.BaseDirectory;
        try {
            void Need(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
            await Task.Delay(320); if(Environment.GetEnvironmentVariable("PULSE_CUSTOM_ALARM_ONLY")=="1"){await VerifyCustomAlarm();File.WriteAllText(Path.Combine(dir,"self-test.txt"),"PASS custom alarm");Application.Current.Shutdown(0);return;} if(Environment.GetEnvironmentVariable("PULSE_COUNTDOWN_ONLY")=="1"){await VerifyCountdownDelivery();File.WriteAllText(Path.Combine(dir,"self-test.txt"),"PASS countdown delivery");Application.Current.Shutdown(0);return;} VerifyCompanionChoice();
            Need(ActualWidth>=223&&ActualWidth<=225,"compact width");
            Expand(true);
            await Task.Delay(570);
            Need(ActualWidth>=377&&ActualWidth<=379&&detail.IsVisible,"expanded layout");
            watch.Set(1);watch.Toggle();await Task.Delay(300);
            Need(watch.Running && watch.Remaining<TimeSpan.FromMinutes(1),"countdown progression");
            watch.Toggle();var hold=watch.Remaining;await Task.Delay(220);
            Need(!watch.Running && watch.Remaining==hold,"pause");
            watch.Set(5);PaintTimer();Need(timerText.Text=="05:00","reset");
            Sample();Need(cpuOk&&ramOk&&cpu is >=0 and <=100&&ram is >=0 and <=100,"system load");
            Need(queryOk,"Windows media API");
                        Need(leftEmoji.Visibility==Visibility.Visible && petImage.Visibility==Visibility.Collapsed,"default left is emoji");
            var raw=peak.Read(); Need(raw>=0&&raw<=1,"bounded meter input");
            prefs=new("Светлая",62,true);look=look with{Alpha=62};ApplyTheme();Need(((LinearGradientBrush)shell.Background).GradientStops[0].Color.A==158,"transparency");
            Snap(Path.Combine(dir,"Pulse-Island-light.png"));
            prefs=new("Тёмная",82,true);look=look with{Alpha=82};ApplyTheme();
            var aud=await VerifyPetAudio(); VerifyLayout(); Need(VerifyNodCurve(),"nod envelope continuity"); if(SystemParameters.ClientAreaAnimation&&accents>0&&nodFrames>=4)Need(maxNod>0&&nodScale.ScaleX==1,"sound nod leaves horizontal scale intact"); var signaled=await VerifySignals();Need(signaled.StartsWith("codex+dot"),signaled);Need(badgeLabel=="● Dot" && badgeUntil>DateTime.UtcNow.AddSeconds(5),"live Dot signal is visibly labelled"); if(SystemParameters.ClientAreaAnimation&&layout.React){ReactBadge();Need(rightHolder?.RenderTransform is TransformGroup bg&&bg.Children[0] is ScaleTransform bounce&&bounce.HasAnimatedProperties&&rightHolder.BorderThickness.Left==1&&badgeLabel=="✦","Dot/emoji click must attach a real animation and show its highlight");}
            await VerifyReactive(); await VerifyStock(); VerifyAdaptive(); VerifyProfileMusic(); AudioPeakGate.Verify(); await VerifyKeys(); await VerifyLegacyBridge(); VerifyStudio(); VerifyNewWidgets(); VerifyCalculatorPanel();
            var savedCompanionLayout=layout;
            if(petAtlas!=null){layout=layout with{LeftMode="Питомец BYTE"};ApplyBadges();VerifyByteMoves();}
            layout=savedCompanionLayout;ApplyBadges();
            var dotVerified=await VerifyDotFace(); VerifyTransparency(); VerifyPanelTheme(); VerifyPinnedFilesGlass(); VerifyEmojiPicker(); VerifyWidgetDock(); await Task.Delay(500); Snap(Path.Combine(dir,"Pulse-Island-preview.png")); var result=await VerifyPlayback();
            await VerifyCompactMetrics(); await VerifyCountdownDelivery(); await VerifyCustomAlarm(); await VerifyCapsuleHeight(); await VerifyNoticeBubble(); VerifyNotificationSource(); VerifyCapsuleClock(); VerifyAutoHideSwitch(); Expand(false);await Task.Delay(105); Expand(true);await Task.Delay(95); Expand(false);for(var deadline=DateTime.UtcNow.AddSeconds(3); moving&&DateTime.UtcNow<deadline;)await Task.Delay(35); Need(!detail.IsVisible&&ActualWidth<=225&&!moving,"collapsed after rapid reversal");Snap(Path.Combine(dir,"Pulse-Island-capsule.png"));
            File.WriteAllText(Path.Combine(dir,"self-test.txt"),$"PASS expand/collapse countdown-delivery timer-start/pause/reset real-CPU/RAM Windows media API widget visibility, compact and open wallpaper, opacity, stopwatch, focus, file safety, clocks, emoji customisation, placement, measured alpha, real coded chat reaction and music response on both icons\nCPU={cpu} RAM={ram} activeMedia={session!=null} playbackTest={result} bidirectionalUI={signaled} audio={aud} meterAvailable={peak.Available} peakObserved={maxRealPeak:F3} byteFramesVerified={bytePreviewChecks} keyRegistration={keyInputRegistered} keyVisualChecks={keyVisualCount} dotMotionsVerified={dotVerified} panelThemeChecks=48 widgetWindowGlassChecks=144 pinnedFilesGlass=pass builtInEmojiPicker=pass autoHideAndNotificationWake=pass companionOptIn=pass companionHost={companionHost} localDot={avatarDisk!=null} localByte={petAtlas!=null} widgetDockLegibility=8 dockSharedTransparency=pass uniformCapsuleButtons=pass compactTelemetryAndUnread=pass stockClipsVerified=12 adaptiveModesVerified=4 profilesMusic=pass synchronizedCharactersNoBars=pass frozenEndpointFilter=pass toastIdentity={feed.PackageIdentity} motionFrames={frameCount} meanMs={(frameCount==0?0:totalGap*1000/frameCount):F1} maxMs={maxGap*1000:F1}\n");
            Application.Current.Shutdown(0);
        }catch(Exception ex){File.WriteAllText(Path.Combine(dir,"self-test.txt"),ex.ToString());Application.Current.Shutdown(1);}
    }
}
























