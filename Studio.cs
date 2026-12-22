using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Media.Effects;
using Microsoft.Win32;

sealed record StudioPrefs(int Alpha=82,int ImageMix=54,string Backdrop="Графит",bool Sheen=true,bool Music=true,bool Timer=true,bool Load=true,bool Stopwatch=true,bool Calendar=true,bool Notes=true,bool RhythmRim=false,bool Focus=true,bool Files=true,bool Clocks=true,bool Health=true,int Shade=32,bool Calculator=true);
sealed partial class Island {
#if COMPANIONQA
    static string? QaStudioDir; static string StudioDir => QaStudioDir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PulseIslandPortable");
#else
    static string StudioDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PulseIslandPortable");
#endif
    static string StudioFile => Path.Combine(StudioDir,"studio.json");
    static string WallpaperFile => Path.Combine(StudioDir,"background.png");
    static string NotesFile => Path.Combine(StudioDir,"note.txt");
    StudioPrefs look = new();
    BitmapSource? wallpaper;
    Grid? musicWidget,timerWidget,loadWidget;
    System.Windows.Controls.Primitives.UniformGrid? widgetDock; Border? widgetSurface;
    Window? settingsPanel;
    readonly Stopwatch stopWatch = new();
    TextBlock? stopwatchReadout;
    Button? stopwatchToggle;
    TextBlock? backdropStatus;

    const int ExpandedHeight=294;
    void SetupStudio(ContextMenu menu, StackPanel items, Grid music, Grid timer, Grid load, Grid header){
        musicWidget=music;timerWidget=timer;loadWidget=load;
        if(!test){
            try{
                if(new FileInfo(StudioFile).Length<=4096) look=JsonSerializer.Deserialize<StudioPrefs>(File.ReadAllText(StudioFile))??new(Alpha:prefs.Opacity);
            }catch{look=new(Alpha:prefs.Opacity);}
            try{if(File.Exists(WallpaperFile))wallpaper=ReadWallpaper(WallpaperFile);}
            catch{wallpaper=null;}
        }
        look=look with{Alpha=Math.Clamp(look.Alpha,0,100),ImageMix=Math.Clamp(look.ImageMix,0,75),Shade=Math.Clamp(look.Shade,0,70)};
        if(look.Backdrop is not ("Графит" or "Сакура" or "Аврора" or "Своя картинка"))look=look with{Backdrop="Графит"};
        widgetDock=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};widgetSurface=new Border{Child=widgetDock,Padding=new Thickness(5),Margin=new Thickness(0,6,0,3),CornerRadius=new CornerRadius(12),BorderThickness=new Thickness(0),Background=Brushes.Transparent,SnapsToDevicePixels=true};
        items.Children.Insert(Math.Max(0,items.Children.Count-1),widgetSurface);
        var settings = new MenuItem{Header="Настроить островок…"};
        settings.Click+=(_,_)=>OpenStudio();
                menu.Items.Insert(0,settings);
        var noFill=new MenuItem{Header="Без фона и рамки",IsCheckable=true,IsChecked=look.Alpha==0};
        int previousAlpha=look.Alpha>0?look.Alpha:20;
        menu.Opened+=(_,_)=>noFill.IsChecked=look.Alpha==0;
        noFill.Click+=(_,_)=>{
            if(noFill.IsChecked){if(look.Alpha>0)previousAlpha=look.Alpha;look=look with{Alpha=0};}
            else look=look with{Alpha=previousAlpha};
            ApplyTheme();SaveStudio();
        };
        menu.Items.Insert(1,noFill);
        ApplyWidgets();ApplyStudioBackdrop();
    }
    void SaveStudio(){
        if(test)return;
        try{
            Directory.CreateDirectory(StudioDir);
            string tmp=StudioFile+".new";
            File.WriteAllText(tmp,JsonSerializer.Serialize(look),Encoding.UTF8);
            File.Move(tmp,StudioFile,true);
        }catch{if(backdropStatus!=null)backdropStatus.Text=PulseLocale.T("Изменения применены, но не сохранились.");}
    }
    void ApplyWidgets(){
        if(musicWidget==null||timerWidget==null||loadWidget==null||widgetDock==null)return;
        musicWidget.Visibility=look.Music?Visibility.Visible:Visibility.Collapsed;
        timerWidget.Visibility=look.Timer?Visibility.Visible:Visibility.Collapsed;
        loadWidget.Visibility=look.Load?Visibility.Visible:Visibility.Collapsed;
        if(musicWidget.Parent is StackPanel rows){
            if(rows.Children.Count>=4){
                rows.Children[1].Visibility=look.Music&&(look.Timer||look.Load)?Visibility.Visible:Visibility.Collapsed;
                rows.Children[3].Visibility=look.Timer&&look.Load?Visibility.Visible:Visibility.Collapsed;
            }
        }
        widgetDock.Children.Clear();
        if(look.Stopwatch)widgetDock.Children.Add(DockButton("Секундомер",OpenStopwatch));
        if(look.Calendar)widgetDock.Children.Add(DockButton("Календарь",OpenCalendar));
        if(look.Notes)widgetDock.Children.Add(DockButton("Заметки",OpenNotes));
        if(look.Focus)widgetDock.Children.Add(DockButton("Фокус",OpenFocus));
        if(look.Files)widgetDock.Children.Add(DockButton("Файлы",OpenFiles));
        if(look.Clocks)widgetDock.Children.Add(DockButton("Часы",OpenClocks,"Часовые пояса"));
        if(look.Health)widgetDock.Children.Add(DockButton("Сеть и диск",OpenHealth)); if(look.Calculator)widgetDock.Children.Add(DockButton("Калькулятор",OpenCalculator));
        if(widgetDock.Children.Count==0&&!look.Music&&!look.Timer&&!look.Load)
            widgetDock.Children.Add(Txt("Виджеты скрыты",11,dim));
        if(widgetSurface!=null)widgetSurface.Visibility=widgetDock.Children.Count==0?Visibility.Collapsed:Visibility.Visible; FitDockColumns();
    }
    void OpenStudio(){
        if(settingsPanel is { IsVisible:true }){settingsPanel.Activate();return;}
        settingsPanel=BuildStudio();
        settingsPanel.Closed+=(_,_)=>{settingsPanel=null;backdropStatus=null;SaveStudio();};
        settingsPanel.Show();
    }
    static SolidColorBrush S(string hex)=>B(hex);
    static TextBlock ST(string value,double size,bool title=false){var textBlock=new TextBlock{
        Text=PulseLocale.T(value),FontFamily=new FontFamily("Segoe UI"),FontSize=size,FontWeight=title?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap
    }; Tone(textBlock,TextBlock.ForegroundProperty,title?Ink:Soft);Tone(textBlock,UIElement.EffectProperty,"Pulse.DockText"); return textBlock; }
    static Button SB(string text,Action f){
        var b=new Button{Content=PulseLocale.T(text),Padding=new Thickness(9,5,9,5),Margin=new Thickness(0,0,6,6),MinHeight=30,Cursor=Cursors.Hand};
        b.SetResourceReference(StyleProperty,"Pulse.SecondaryButton");b.Click+=(_,_)=>f();return b;
    }
    Window BuildStudio(){
        var w=PulseWindow("Студия",650,659,460,420,true);
        var outer=new StackPanel{Margin=new Thickness(23,16,23,18)};
        outer.Children.Add(ST("PULSE  /  СТУДИЯ",12,true));
        var title=ST("Твой островок",29,true);title.Margin=new Thickness(0,1,0,9);outer.Children.Add(title);
        var p=new Border{Height=112,CornerRadius=new CornerRadius(19),BorderBrush=S("#584458"),BorderThickness=new Thickness(1),Background=MakeBackdrop(true),Padding=new Thickness(17,14,17,14)};
        var sample=new StackPanel();
        sample.Children.Add(ST("PULSE ISLAND",12,true));
        var tagline=ST("Управляй тем, что видишь",22,true);tagline.Margin=new Thickness(0,5,0,2);sample.Children.Add(tagline);
        sample.Children.Add(ST("Фон · виджеты · лёгкая анимация",11));
        foreach(var label in sample.Children.OfType<TextBlock>())label.Foreground=S("#FFF7EF");
        p.Child=new Border{CornerRadius=new CornerRadius(12),Background=new SolidColorBrush(Color.FromArgb(78,18,17,24)),Padding=new Thickness(8,4,8,4),Child=sample};outer.Children.Add(p);
        void Refresh(){ ApplyTheme();p.Background=MakeBackdrop(true); }
        var columns=new Grid{Margin=new Thickness(0,13,0,0)};
        columns.ColumnDefinitions.Add(new());columns.ColumnDefinitions.Add(new(){Width=new GridLength(15)});columns.ColumnDefinitions.Add(new());
        var visualCol=new StackPanel();var widgetCol=new StackPanel();
        Place(columns,visualCol,0);Place(columns,widgetCol,2);outer.Children.Add(columns);
        visualCol.Children.Add(ST("ФОН И ЭФФЕКТЫ",12,true));
        var pick=new WrapPanel{Margin=new Thickness(0,7,0,1)};
        foreach(var name in new[]{"Графит","Сакура","Аврора"}){
            var key=name;pick.Children.Add(SB(key,()=>{look=look with{Backdrop=key};Refresh();SaveStudio();}));
        }
        visualCol.Children.Add(pick);
        var import=new WrapPanel();
        import.Children.Add(SB("＋ Своя картинка",()=>{
            var d=new OpenFileDialog{Title=PulseLocale.T("Картинка для Pulse Island"),Filter=PulseLocale.T("Картинки")+"|*.png;*.jpg;*.jpeg;*.bmp|"+PulseLocale.T("Все файлы")+"|*.*",CheckFileExists=true,Multiselect=false};
            if(d.ShowDialog(w)!=true)return;
            try{
                var bmp=ReadWallpaper(d.FileName);
                Directory.CreateDirectory(StudioDir);
                var tmp=WallpaperFile+".new";
                using(var f=File.Create(tmp)){var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));enc.Save(f);}
                File.Move(tmp,WallpaperFile,true);
                wallpaper=bmp;look=look with{Backdrop="Своя картинка"};
                Refresh();SaveStudio();if(backdropStatus!=null)backdropStatus.Text=PulseLocale.T("Своя картинка сохранена локально.");
            }catch{if(backdropStatus!=null)backdropStatus.Text=PulseLocale.T("Не удалось открыть картинку. Нужен PNG, JPG или BMP до 15 МБ.");}
        }));
        if(wallpaper!=null)import.Children.Add(SB("Моя картинка",()=>{look=look with{Backdrop="Своя картинка"};Refresh();SaveStudio();}));
        visualCol.Children.Add(import);
        backdropStatus=ST("Картинка не загружается в интернет.",11);visualCol.Children.Add(backdropStatus);
        visualCol.Children.Add(SliderRow("Прозрачность фона",0,100,100-look.Alpha,i=>{look=look with{Alpha=100-i};Refresh();},SaveStudio));
        visualCol.Children.Add(SliderRow("Яркость картинки",0,75,look.ImageMix,i=>{look=look with{ImageMix=i};Refresh();},SaveStudio));
        visualCol.Children.Add(SliderRow("Затемнение рисунка",0,70,look.Shade,i=>{look=look with{Shade=i};Refresh();},SaveStudio));
        AddCheck(visualCol,"Перелив при раскрытии и наведении",look.Sheen,f=>{look=look with{Sheen=f};if(f)FlashBorder();else StopSheen();SaveStudio();});
        AddCheck(visualCol,"Подсветка на акцентах музыки",look.RhythmRim,f=>{look=look with{RhythmRim=f};if(!f)StopSheen();SaveStudio();}); widgetCol.Children.Add(ST("ВИДЖЕТЫ",12,true));
        AddCheck(widgetCol,"Музыка и обложка",look.Music,f=>look=look with{Music=f},true);
        AddCheck(widgetCol,"Таймер",look.Timer,f=>look=look with{Timer=f},true);
        AddCheck(widgetCol,"CPU, RAM и график",look.Load,f=>look=look with{Load=f},true);
        AddCheck(widgetCol,"Секундомер",look.Stopwatch,f=>look=look with{Stopwatch=f},true);
        AddCheck(widgetCol,"Календарь",look.Calendar,f=>look=look with{Calendar=f},true);
        AddCheck(widgetCol,"Быстрая заметка",look.Notes,f=>look=look with{Notes=f},true);
        AddCheck(widgetCol,"Фокус: 25 + 5 минут",look.Focus,f=>look=look with{Focus=f},true);
        AddCheck(widgetCol,"Прикреплённые файлы",look.Files,f=>look=look with{Files=f},true);
        AddCheck(widgetCol,"Мировые часы",look.Clocks,f=>look=look with{Clocks=f},true);
        AddCheck(widgetCol,"Сеть и системный диск",look.Health,f=>look=look with{Health=f},true); AddCheck(widgetCol,"Калькулятор",look.Calculator,f=>look=look with{Calculator=f},true);
        var lab=ST("ТЕМА ИНТЕРФЕЙСА",12,true);lab.Margin=new Thickness(0,12,0,5);widgetCol.Children.Add(lab);
        var themes=new ComboBox{MinHeight=28,ItemsSource=new[]{"Система","Тёмная","Светлая","Медь"},SelectedItem=prefs.Theme}; LocalizeChoices(themes);
        themes.SelectionChanged+=(_,_)=>{if(themes.SelectedItem is string t){prefs=prefs with{Theme=t};Persist();Refresh();}};
        widgetCol.Children.Add(themes);
        var done=SB("Готово",w.Close);done.HorizontalAlignment=HorizontalAlignment.Right;done.MinWidth=90;done.Margin=new Thickness(0,15,0,0);outer.Children.Add(done);
        w.Content=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=outer};
        return w;
    }
    static FrameworkElement SliderRow(string label,int min,int max,int value,Action<int> move,Action save){
        var p=new StackPanel{Margin=new Thickness(0,8,0,0)};
        var line=ST(PulseLocale.T(label)+" · "+value+"%",11);p.Children.Add(line);
        var s=new Slider{Minimum=min,Maximum=max,Value=value,IsSnapToTickEnabled=true,TickFrequency=1,Margin=new Thickness(0,1,0,0)};
        s.ValueChanged+=(_,_)=>{int x=(int)s.Value;line.Text=PulseLocale.T(label)+" · "+x+"%";move(x);};
        s.PreviewMouseUp+=(_,_)=>save();s.KeyUp+=(_,_)=>save();
        p.Children.Add(s);return p;
    }
    void AddCheck(Panel host,string name,bool active,Action<bool> setter,bool update=false){
        var c=new CheckBox{Content=PulseLocale.T(name),IsChecked=active,Margin=new Thickness(0,7,0,1)};
        void Change(){setter(c.IsChecked==true);if(update){ApplyWidgets();SaveStudio();}}
        c.Checked+=(_,_)=>Change();c.Unchecked+=(_,_)=>Change();host.Children.Add(c);
    }
    static BitmapSource ReadWallpaper(string filename){
        var meta=new FileInfo(filename);
        if(meta.Length<40||meta.Length>15_000_000)throw new InvalidDataException();
        using var f=File.OpenRead(filename);
        var decoder=BitmapDecoder.Create(f,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None);
        var src=decoder.Frames[0];
        if(src.PixelWidth<=0||src.PixelHeight<=0||src.PixelWidth>8192||src.PixelHeight>8192||(long)src.PixelWidth*src.PixelHeight>38_000_000)throw new InvalidDataException();
        f.Position=0;
        var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=f;
        if(src.PixelWidth>=src.PixelHeight)bmp.DecodePixelWidth=Math.Min(src.PixelWidth,1600);else bmp.DecodePixelHeight=Math.Min(src.PixelHeight,1600);
        bmp.EndInit();bmp.Freeze();return bmp;
    }
    Brush MakeBackdrop(bool isOpen){ if(look.Alpha==0)return Brushes.Transparent;
        bool light=prefs.Theme=="Светлая";
        if(prefs.Theme=="Система"){try{light=(int?)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0)==1;}catch{}}
        Color C(string s)=>(Color)ColorConverter.ConvertFromString(s);
        Color A(string s){var c=C(s);c.A=(byte)Math.Round(255*look.Alpha/100d);return c;}
        string top=light?"#F6F0F6":prefs.Theme=="Медь"?"#3A2923":"#2C2735";
        string bottom=light?"#E3D9E8":prefs.Theme=="Медь"?"#1C151D":"#111017";
        var skin=new LinearGradientBrush(A(top),A(bottom),80);
        if(look.Backdrop=="Графит"||(look.Backdrop=="Своя картинка"&&wallpaper==null)||look.ImageMix==0)return skin;
        var all=new DrawingGroup();
        var rect=new RectangleGeometry(new Rect(0,0,400,220));all.Children.Add(new GeometryDrawing(new LinearGradientBrush(C(top),C(bottom),80),null,rect));
        var art = new DrawingGroup{Opacity=look.ImageMix/100d};
        if(look.Backdrop=="Своя картинка"&&wallpaper!=null){
            art.Children.Add(new GeometryDrawing(new ImageBrush(wallpaper){Stretch=Stretch.UniformToFill},null,rect));
        }else{
            bool pink=look.Backdrop=="Сакура";
            var colors=pink?new[]{"#463769","#D3779B","#F9B3A4"}:new[]{"#101D3E","#3A7683","#90D5CA"};
            var sky=new LinearGradientBrush(C(colors[0]),C(colors[1]),84);
            art.Children.Add(new GeometryDrawing(sky,null,rect));
            void Shape(string d,string c)=>art.Children.Add(new GeometryDrawing(S(c),null,Geometry.Parse(d)));
            void Disc(double x,double y,double r,string c)=>art.Children.Add(new GeometryDrawing(S(c),null,new EllipseGeometry(new Point(x,y),r,r)));
            Disc(314,53,pink?25:16,colors[2]);
            for(int k=0;k<20;k++){double x=(k*71+16)%400,y=(k*k*7+8)%110;Disc(x,y,k%4==0?1.25:.55,pink?"#FFD5CF":"#C0F7EE");}
            if(!pink){
                Shape("M 0,65 C 92,11 139,122 268,52 C 320,27 362,30 400,13 L 400,43 C 319,78 301,73 241,95 C 139,132 103,29 0,85 Z","#6BC6AB");
                Shape("M 0,52 C 110,22 158,116 265,65 C 325,43 369,22 400,20 L 400,28 C 340,29 309,62 258,83 C 149,118 100,32 0,67 Z","#A4EADD");
            }
            Shape("M 0,159 L 50,129 L 102,146 L 157,99 L 203,126 L 243,119 L 311,169 L 359,123 L 400,147 L 400,220 L 0,220 Z",pink?"#554268":"#273D5C");
            Shape("M 0,176 L 37,151 L 79,160 L 141,170 L 207,156 L 254,176 L 298,164 L 356,184 L 400,163 L 400,220 L 0,220 Z",pink?"#28243E":"#172A45");
            if(pink){
                Shape("M 0,48 Q 39,61 60,62 Q 85,53 136,43 Q 98,58 79,69 Q 103,73 120,90 Q 90,77 65,73 Q 37,74 0,63 Z","#392940");
                for(int k=0;k<25;k++){double x=(k*29+12)%158,y=38+(k*17)%54;Disc(x,y,1.6+k%3,"#FFD0DC");}
            }
        }
        all.Children.Add(art);
        var veil=new SolidColorBrush(light?C("#EDE3EF"):C("#101016")){Opacity=look.Shade/100d};
        all.Children.Add(new GeometryDrawing(veil,null,rect));
        all.Freeze();return new DrawingBrush(all){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=BackdropView(isOpen?Math.Max(layout.Wide,layout.Compact+32):layout.Compact,isOpen?ExpandedHeight:layout.CompactHeight),Stretch=Stretch.UniformToFill,Opacity=look.Alpha/100d};
    }
        static Rect BackdropView(double panelWidth,double panelHeight){
        double aspect=Math.Clamp(panelWidth/Math.Max(1,panelHeight),.5,14);
        const double canvasWidth=400,canvasHeight=220;
        var h=Math.Min(canvasHeight,canvasWidth/aspect);var w=h*aspect;
        if(w>canvasWidth){w=canvasWidth;h=w/aspect;}
        return new Rect((canvasWidth-w)/2,(canvasHeight-h)*.42,w,h);
    }
    void AdjustBackdropCrop(){
        if(shell.Background is DrawingBrush b)b.Viewbox=BackdropView(Width,Height);
    }
    void ApplyStudioBackdrop(){
        if(musicWidget==null)return;
        shell.Background=look.Alpha==0?B("#01000000"):MakeBackdrop(open);AdjustBackdropCrop();
        if(look.Alpha==0){StopSheen();shell.BorderBrush=Brushes.Transparent;}
        else if(sheenBrush==null){
            var edgeTint=new LinearGradientBrush(B("#9692A5").Color,B("#3C3847").Color,80){Opacity=.18+.62*look.Alpha/100d};
            shell.BorderBrush=edgeTint;
        }
        bool withArt=look.Backdrop!="Графит"&&look.ImageMix>0;
        var e=new DropShadowEffect{Color=Color.FromRgb(10,9,14),BlurRadius=3,ShadowDepth=1.2,Direction=270,Opacity=.92,RenderingBias=RenderingBias.Performance};
        e.Freeze();
        var f=new DropShadowEffect{Color=Color.FromRgb(254,246,248),BlurRadius=3,ShadowDepth=1.0,Direction=270,Opacity=.85,RenderingBias=RenderingBias.Performance};
        f.Freeze();
        var shadow=text.Color.R>115?e:f;
        foreach(var label in new[]{title,artist,identity,stamp,timerText,cpuText,ramText,notice,capsuleClock})if(label!=null)label.Effect=withArt?shadow:null;
    }
    static byte CompositeAlpha(Brush brush){
        var sample=new DrawingVisual();
        using(var d=sample.RenderOpen())d.DrawRectangle(brush,null,new Rect(0,0,80,40));
        var bmp=new RenderTargetBitmap(80,40,96,96,PixelFormats.Pbgra32);bmp.Render(sample);
        var pixels=new byte[4];bmp.CopyPixels(new Int32Rect(40,20,1,1),pixels,4,0);
        return pixels[3];
    }
    void VerifyTransparency(){
        var original=look;var photo=wallpaper;
        try{
            var sample=new DrawingVisual();using(var dc=sample.RenderOpen())dc.DrawRectangle(Brushes.LemonChiffon,null,new Rect(0,0,320,120));
            var art=new RenderTargetBitmap(320,120,96,96,PixelFormats.Pbgra32);art.Render(sample);art.Freeze();wallpaper=art;
            foreach(var bg in new[]{"Графит","Сакура","Своя картинка"}){
                foreach(var mode in new[]{false,true})foreach(var alpha in new[]{0,5,20,35,70,100}){
                    look=look with{Alpha=alpha,Backdrop=bg,ImageMix=75,Shade=70};
                    var actual=CompositeAlpha(MakeBackdrop(mode));var expected=(int)Math.Round(255*alpha/100d);
                    if(Math.Abs(actual-expected)>2)throw new InvalidDataException($"Composited alpha {bg} / {mode} / {alpha}: {actual}, expected {expected}");
                }
            }
            foreach(var size in new[]{(172d,58d),(420d,58d),(650d,286d),(378d,286d)}){
                var crop=BackdropView(size.Item1,size.Item2);
                if(Math.Abs(crop.Width/crop.Height-size.Item1/size.Item2)>.001||crop.Width>400.001||crop.Height>220.001)throw new InvalidDataException("wallpaper crop ratio");
            }
        }finally{look=original;wallpaper=photo;ApplyStudioBackdrop();}
    }

    DateTime lastRhythmGlow;
    LinearGradientBrush? sheenBrush;
    Brush? restingEdge;
    void FlashBorder(){
        if(!look.Sheen||!SystemParameters.ClientAreaAnimation||musicWidget==null||look.Alpha==0)return;
        StopSheen();restingEdge=shell.BorderBrush;
        var g=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};
        g.GradientStops.Add(new GradientStop(B("#464153").Color,0));
        var soft = new GradientStop(B("#846AB4").Color,0);
        var shine=new GradientStop(B(look.Backdrop=="Сакура"?"#F5AACB":"#B4C7FF").Color,.05);
        var tail = new GradientStop(B("#6E92A8").Color,.15);
        g.GradientStops.Add(soft);g.GradientStops.Add(shine);g.GradientStops.Add(tail);g.GradientStops.Add(new GradientStop(B("#3B3446").Color,1));
        sheenBrush=g;shell.BorderBrush=g;
        soft.BeginAnimation(GradientStop.OffsetProperty,new DoubleAnimation(0,.83,TimeSpan.FromMilliseconds(820)));
        tail.BeginAnimation(GradientStop.OffsetProperty,new DoubleAnimation(.15,1,TimeSpan.FromMilliseconds(820)));
        var finish=new DoubleAnimation(.05,.95,TimeSpan.FromMilliseconds(820));finish.Completed+=(_,_)=>{if(ReferenceEquals(g,sheenBrush))StopSheen();};
        shine.BeginAnimation(GradientStop.OffsetProperty,finish);
    }
    void BeatGlow(DateTime now){if(look.RhythmRim&&now-lastRhythmGlow>TimeSpan.FromMilliseconds(1400)){lastRhythmGlow=now;FlashBorder();}}
    void StopSheen(){
        if(sheenBrush==null)return;
        var live=sheenBrush;sheenBrush=null;
        foreach(var stop in live.GradientStops)stop.BeginAnimation(GradientStop.OffsetProperty,null);
        if(ReferenceEquals(shell.BorderBrush,live)&&restingEdge!=null)shell.BorderBrush=restingEdge;
    }
    Window WidgetWindow(string title,int height){
        return PulseWindow(title,350,height+24,350,height+24,false);
    }
    Window? stopwatchWindow,calendarWindow,noteWindow;
    Action? RefreshCalendarLocale;
    void OpenStopwatch(){
        if(stopwatchWindow is {IsVisible:true}){stopwatchWindow.Activate();return;}
        var w=WidgetWindow("Секундомер",215);stopwatchWindow=w;
        var panel=new StackPanel{Margin=new Thickness(17)};
        panel.Children.Add(ST("СЕКУНДОМЕР",12,true));
        stopwatchReadout=ST(StopwatchValue(),33,true);stopwatchReadout.FontFamily=new FontFamily("Consolas");panel.Children.Add(stopwatchReadout);
        var row=new WrapPanel{Margin=new Thickness(0,10,0,0)};
        stopwatchToggle=SB(stopWatch.IsRunning?"Пауза":"Старт",()=>{if(stopWatch.IsRunning)stopWatch.Stop();else stopWatch.Start();RefreshStopwatch();});
        row.Children.Add(stopwatchToggle);row.Children.Add(SB("Сброс",()=>{stopWatch.Reset();RefreshStopwatch();}));
        panel.Children.Add(row);w.Content=panel;w.Closed+=(_,_)=>{stopwatchWindow=null;stopwatchReadout=null;stopwatchToggle=null;};w.Show();
    }
    string StopwatchValue()=>stopWatch.Elapsed.ToString(@"hh\:mm\:ss\.f",CultureInfo.InvariantCulture);
    void RefreshStopwatch(){if(stopwatchReadout!=null)stopwatchReadout.Text=StopwatchValue();if(stopwatchToggle!=null)stopwatchToggle.Content=PulseLocale.T(stopWatch.IsRunning?"Пауза":"Старт");}
    void OpenCalendar(){
        if(calendarWindow is {IsVisible:true}){calendarWindow.Activate();return;}
        var w=WidgetWindow("Календарь",307);calendarWindow=w;
        var box=new StackPanel{Margin=new Thickness(16)};
        var dateHeading=ST(DateTime.Today.ToString("D",PulseLocale.Culture),16,true);box.Children.Add(dateHeading);
        var cal=new System.Windows.Controls.Calendar{DisplayDate=DateTime.Today,SelectedDate=DateTime.Today,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,11,0,0),Language=System.Windows.Markup.XmlLanguage.GetLanguage(PulseLocale.Culture.Name),FirstDayOfWeek=PulseLocale.Culture.DateTimeFormat.FirstDayOfWeek};box.Children.Add(cal);
        cal.Loaded+=(_,_)=>{void Walk(DependencyObject root){if(root is Button btn){if(btn.Name=="PART_PreviousButton")btn.ToolTip=PulseLocale.T("Назад");if(btn.Name=="PART_NextButton")btn.ToolTip=PulseLocale.T("Вперёд");if(btn.Name is "PART_PreviousButton" or "PART_NextButton")System.Windows.Automation.AutomationProperties.SetName(btn,(string)btn.ToolTip);}for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)Walk(VisualTreeHelper.GetChild(root,i));}Walk(cal);};
        RefreshCalendarLocale=()=>{dateHeading.Text=DateTime.Today.ToString("D",PulseLocale.Culture);cal.Language=System.Windows.Markup.XmlLanguage.GetLanguage(PulseLocale.Culture.Name);cal.FirstDayOfWeek=PulseLocale.Culture.DateTimeFormat.FirstDayOfWeek;};
        w.Content=box;w.Closed+=(_,_)=>{calendarWindow=null;RefreshCalendarLocale=null;};w.Show();
    }
    void OpenNotes(){
        if(noteWindow is {IsVisible:true}){noteWindow.Activate();return;}
        var w=WidgetWindow("Заметка",314);noteWindow=w;
        var box=new StackPanel{Margin=new Thickness(16)};
        box.Children.Add(ST("БЫСТРАЯ ЗАМЕТКА",12,true));
        string current="";try{if(!test&&new FileInfo(NotesFile).Length<=25_000)current=File.ReadAllText(NotesFile);}catch{}
        var note=new TextBox{Text=current,MaxLength=4000,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Height=163,Margin=new Thickness(0,8,0,8),Padding=new Thickness(8),BorderThickness=new Thickness(1)};
        box.Children.Add(note);var state=ST("Хранится только на этом ПК. Не для паролей.",11);box.Children.Add(state);
        box.Children.Add(SB("Сохранить",()=>{try{Directory.CreateDirectory(StudioDir);File.WriteAllText(NotesFile,note.Text,Encoding.UTF8);state.Text=PulseLocale.T("Заметка сохранена.");}catch{state.Text=PulseLocale.T("Файл заметки недоступен.");}}));
        w.Content=box;w.Closed+=(_,_)=>noteWindow=null;w.Show();
    }
    void VerifyStudio(){
        var original=look;
        look=new(Alpha:36,ImageMix:65,Backdrop:"Графит",Music:false,Timer:false,Load:true,Calendar:false,Notes:false,Stopwatch:true,Focus:false,Files:false,Clocks:false,Health:false,Calculator:false);
        ApplyWidgets();
        if(musicWidget?.Visibility!=Visibility.Collapsed||timerWidget?.Visibility!=Visibility.Collapsed||loadWidget?.Visibility!=Visibility.Visible||widgetDock?.Children.Count!=1)throw new InvalidDataException("widget switches");
        if(MakeBackdrop(true) is not LinearGradientBrush b||b.GradientStops[0].Color.A!=92)throw new InvalidDataException("live alpha");
        look=look with{Backdrop="Сакура"};
        if(MakeBackdrop(true) is not DrawingBrush full||MakeBackdrop(false) is not DrawingBrush compact||full.Viewbox.Height<=compact.Viewbox.Height)throw new InvalidDataException("open and closed anime backdrop");
        var sample=Path.Combine(AppContext.BaseDirectory,"qa-wallpaper.png");
        try{
            var v=new DrawingVisual();using(var dc=v.RenderOpen()){dc.DrawRectangle(Brushes.CadetBlue,null,new Rect(0,0,160,120));}
            var img=new RenderTargetBitmap(160,120,96,96,PixelFormats.Pbgra32);img.Render(v);
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));using(var f=File.Create(sample))enc.Save(f);
            wallpaper=ReadWallpaper(sample);
            look=look with{Backdrop="Своя картинка"};
            if(wallpaper.PixelWidth!=160||MakeBackdrop(true) is not DrawingBrush||MakeBackdrop(false) is not DrawingBrush)throw new InvalidDataException("image import, including compact");
        }finally{wallpaper=null;try{File.Delete(sample);}catch{}}
        stopWatch.Start();Thread.Sleep(20);stopWatch.Stop();
        if(stopWatch.ElapsedMilliseconds<15)throw new InvalidDataException("stopwatch");
        stopWatch.Reset();
        look=original with{Backdrop="Сакура",ImageMix=63,Alpha=72};
        ApplyWidgets();ApplyTheme();
        var w=BuildStudio();
        try{
            w.ShowActivated=false;w.Show();w.UpdateLayout();
            if(w.Content is not FrameworkElement e||e.ActualWidth<400)throw new InvalidDataException("settings not displayed");
            var bmp=new RenderTargetBitmap((int)Math.Ceiling(e.ActualWidth),(int)Math.Ceiling(e.ActualHeight),96,96,PixelFormats.Pbgra32);
            bmp.Render(e);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using var f=File.Create(Path.Combine(AppContext.BaseDirectory,"Pulse-Island-Studio.png"));png.Save(f);
        }finally{w.Close();}
    }
}






