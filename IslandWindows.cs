using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

sealed partial class Island {
    readonly HashSet<Window> pulsePanels=new();
    ResourceDictionary? panelTemplates;
    const string Ink="Pulse.Ink",Soft="Pulse.Soft",Accent="Pulse.Accent",Edge="Pulse.Edge",Surface="Pulse.Surface",HoverInk="Pulse.Hover",CanvasInk="Pulse.Canvas",TopInk="Pulse.Top";
    Style PulseStyle(string key)=> (Style)(panelTemplates??=ReadPulseTemplates())[key];
    static ResourceDictionary ReadPulseTemplates(){
        using var f=typeof(Island).Assembly.GetManifestResourceStream("Pulse.PanelTheme.xaml")??throw new IOException("Pulse panel theme missing");
        return (ResourceDictionary)XamlReader.Load(f);
    }
    static void Tone(FrameworkElement e,DependencyProperty p,string key)=>e.SetResourceReference(p,key);
    void BindPalette(FrameworkElement root){
        bool light=text.Color.R<100, copper=prefs.Theme=="Медь";
        string bg=light?"#F2EFEB":copper?"#231B19":"#191B24";
        string top=light?"#FBF8F3":copper?"#30231E":"#242731";
        string well=light?"#E7E2DC":copper?"#362722":"#232632";
        string hover=light?"#D9CEC5":copper?"#4E372C":"#32374A";
        var r=root.Resources;
        var inkBrush=new SolidColorBrush(text.Color);var softBrush=new SolidColorBrush(dim.Color);var accentBrush=new SolidColorBrush(mint.Color);var edgeBrush=new SolidColorBrush(line.Color); inkBrush.Freeze();softBrush.Freeze();accentBrush.Freeze();edgeBrush.Freeze();
        r[Ink]=inkBrush;r[Soft]=softBrush;r[Accent]=accentBrush;r[Edge]=edgeBrush;r[Surface]=S(well);r[HoverInk]=S(hover);
        r[CanvasInk]=S(bg);r[TopInk]=S(top);
        if(root is Window panel&&!ReferenceEquals(panel,this)){
            r["Pulse.WindowGlass"]=look.Alpha==0?S("#01000000"):MakeBackdrop(true);
            var glassEdge=new SolidColorBrush(line.Color){Opacity=.72*Math.Clamp(look.Alpha,0,100)/100d};glassEdge.Freeze();r["Pulse.GlassEdge"]=glassEdge;
            CropPanelGlass(panel);
        }
        var dockFill=new SolidColorBrush(S(well).Color){Opacity=.36*Math.Clamp(look.Alpha,0,100)/100d};dockFill.Freeze();r["Pulse.DockFill"]=dockFill;var dockHover=new SolidColorBrush(S(hover).Color){Opacity=.60*Math.Clamp(look.Alpha,0,100)/100d};dockHover.Freeze();r["Pulse.DockHover"]=dockHover;
        var dockEdge=new SolidColorBrush(line.Color){Opacity=.64*Math.Clamp(look.Alpha,0,100)/100d};dockEdge.Freeze();r["Pulse.DockEdge"]=dockEdge;
        var dockText=new System.Windows.Media.Effects.DropShadowEffect{Color=light?Colors.White:Colors.Black,BlurRadius=5,ShadowDepth=0,Opacity=.95,RenderingBias=System.Windows.Media.Effects.RenderingBias.Performance};dockText.Freeze();r["Pulse.DockText"]=dockText;
        r[SystemColors.WindowBrushKey]=S(bg);r[SystemColors.ControlBrushKey]=S(well);
        r[SystemColors.WindowTextBrushKey]=inkBrush;r[SystemColors.ControlTextBrushKey]=inkBrush;
        r[SystemColors.HighlightBrushKey]=S(hover);r[SystemColors.HighlightTextBrushKey]=inkBrush;

        r[SystemColors.InactiveSelectionHighlightBrushKey]=S(well);r[SystemColors.InactiveSelectionHighlightTextBrushKey]=inkBrush;
    }
    void CropPanelGlass(Window panel){
        if(panel.Resources["Pulse.WindowGlass"] is DrawingBrush art){
            double w=panel.ActualWidth>=64?panel.ActualWidth:panel.Width;
            double h=panel.ActualHeight>=64?panel.ActualHeight:panel.Height;
            if(double.IsFinite(w)&&double.IsFinite(h)&&h>0){var crop=BackdropView(w,h);if(art.Viewbox==crop)return;var copy=art.CloneCurrentValue();copy.Viewbox=crop;copy.Freeze();panel.Resources["Pulse.WindowGlass"]=copy;}
        }
    }
    void UpdatePanelPalette(){
        if(Resources.Contains("Pulse.SecondaryButton"))BindPalette(this);
        foreach(var w in pulsePanels.ToArray())BindPalette(w);
        if(ContextMenu is { } m&&m.Style!=null)BindPalette(m);
        if(noticeBubbleWindow is {IsVisible:true} bubble)BindPalette(bubble);
    }
    void SetupPulseMenus(ContextMenu menu){
        Resources["Pulse.SecondaryButton"]=PulseStyle("PanelButton");Resources["Pulse.CapsuleButton"]=PulseStyle("CapsuleButton"); BindPalette(this);
        BindPalette(menu);
        menu.Style=PulseStyle("IslandMenu");
        menu.Resources[typeof(MenuItem)]=PulseStyle("IslandMenuItem");
        menu.Resources[typeof(Separator)]=PulseStyle("IslandSeparator");
        menu.Opened+=(_,_)=>BindPalette(menu);
    }
    Window PulseWindow(string caption,double width,double height,double minWidth,double minHeight,bool resize){
        var w=new Window{
            Title="Pulse Island · "+PulseLocale.T(caption),Tag=PulseLocale.T(caption),Language=System.Windows.Markup.XmlLanguage.GetLanguage(PulseLocale.Culture.Name),Width=width,Height=height,MinWidth=minWidth,MinHeight=minHeight,
            Owner=this,WindowStartupLocation=WindowStartupLocation.CenterScreen,WindowStyle=WindowStyle.None,AllowsTransparency=true,
            ResizeMode=resize?ResizeMode.CanResizeWithGrip:ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=!test,Opacity=test&&suppressAutomaticVerify?0:1,
            UseLayoutRounding=true,SnapsToDevicePixels=true,Style=PulseStyle("PanelWindow")
        };
        WindowChrome.SetWindowChrome(w,new WindowChrome{CaptionHeight=42,ResizeBorderThickness=new Thickness(resize?6:0),CornerRadius=new CornerRadius(19),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
        BindPalette(w);w.SizeChanged+=(_,_)=>CropPanelGlass(w);pulsePanels.Add(w);w.Resources["Pulse.SecondaryButton"]=PulseStyle("PanelButton");w.Resources["Pulse.GlassFiles"]=PulseStyle("GlassFileList");
        foreach(var (type,key) in new (Type,string)[]{
            (typeof(Button),"PanelButton"),(typeof(TextBox),"PanelTextBox"),(typeof(CheckBox),"PanelCheck"),
            (typeof(Slider),"PanelRange"),(typeof(ComboBox),"PanelCombo"),(typeof(ComboBoxItem),"PanelComboItem"),(typeof(ListBox),"PanelList"),
            (typeof(ListBoxItem),"PanelListItem"),(typeof(Calendar),"PanelCalendar"),(typeof(System.Windows.Controls.Primitives.ScrollBar),"PanelScrollBar")
        })w.Resources[type]=PulseStyle(key);
        w.Loaded+=(_,_)=>{if(w.Template.FindName("ClosePanel",w) is Button b){b.ToolTip=PulseLocale.T("Закрыть");System.Windows.Automation.AutomationProperties.SetName(b,PulseLocale.T("Закрыть окно Pulse"));b.Click+=(_,_)=>w.Close();}};
        w.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){w.Close();e.Handled=true;}};
        w.Closed+=(_,_)=>pulsePanels.Remove(w);
        return w;
    }
    void CaptureWindowGlass(FrameworkElement panel,string filename){
        int w=(int)Math.Ceiling(panel.ActualWidth)+24,h=(int)Math.Ceiling(panel.ActualHeight)+24;
        var canvas=new DrawingVisual();
        using(var ctx=canvas.RenderOpen()){
            ctx.DrawRectangle(S("#354455"),null,new Rect(0,0,w,h));
            for(int y=4;y<h;y+=22){
                var sample=new FormattedText("Текст на рабочем столе   ·   Текст на рабочем столе",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"),FlowDirection.LeftToRight,new Typeface("Segoe UI"),13,S("#CED4E0"),1);
                ctx.DrawText(sample,new Point(2,y));
            }
            ctx.DrawRectangle(new VisualBrush(panel){Stretch=Stretch.Fill},null,new Rect(12,12,panel.ActualWidth,panel.ActualHeight));
        }
        var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);b.Render(canvas);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));using var f=File.Create(Path.Combine(AppContext.BaseDirectory,filename));png.Save(f);
    }
    void VerifyPanelTheme(){
        var old=prefs;var originalLook=look;var originalWallpaper=wallpaper;var when=new Action[]{OpenStudio,OpenLayout,OpenStopwatch,OpenCalendar,OpenNotes,OpenFocus,OpenFiles,OpenClocks,OpenHealth,OpenCalculator,OpenFocusMusicOptions,OpenSettingsHub};
        int n=0;int glassChecks=0;
        try{
            foreach(var openPanel in when)openPanel();
            if(pulsePanels.Count!=12)throw new IOException("Window inventory: "+pulsePanels.Count);
            foreach(var mode in new[]{"Тёмная","Светлая","Медь","Система"}){
                prefs=prefs with{Theme=mode};ApplyTheme();
                foreach(var w in pulsePanels.ToArray()){
                    w.UpdateLayout();
                    if(w.Owner!=this||w.WindowStyle!=WindowStyle.None||w.Template.FindName("ClosePanel",w) is not Button||
                       w.Resources[Ink] is not SolidColorBrush ink||ink.Color!=text.Color||w.Resources[Accent] is not SolidColorBrush acc||acc.Color!=mint.Color||w.Resources[CanvasInk] is not SolidColorBrush canvas||w.ActualWidth<300)
                       throw new IOException("Pulse shell verification: "+w.Title+" / "+mode);
                    var c=canvas.Color;
                    if(mode=="Светлая" ? c.R<200 : mode=="Система"?false:c.R>80)throw new IOException("Palette not propagated");
                    n++;
                }
                foreach(int alpha in new[]{0,62,100}){
                    look=originalLook with{Alpha=alpha,Backdrop="Графит"};ApplyTheme();
                    foreach(var w in pulsePanels.ToArray()){
                        w.UpdateLayout();
                        if(!w.AllowsTransparency||w.Resources["Pulse.WindowGlass"] is not Brush fill||w.Template.FindName("PanelSurface",w) is not Border plate||plate.Background!=fill||Math.Abs(CompositeAlpha(plate.Background)-(alpha==0?1:(int)Math.Round(alpha*2.55)))>1)
                            throw new IOException($"Pulse panel alpha not followed: {w.Title}/{mode}/{alpha}");
                        glassChecks++;
                    }
                }
                look=originalLook;ApplyTheme();
                if(mode is "Тёмная" or "Светлая" && settingsPanel?.Template.FindName("PanelSurface",settingsPanel) is FrameworkElement visual){
                    var b=new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth),(int)Math.Ceiling(visual.ActualHeight),96,96,PixelFormats.Pbgra32);b.Render(visual);
                    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));using var f=File.Create(Path.Combine(AppContext.BaseDirectory,mode=="Тёмная"?"panel-dark.png":"panel-light.png"));png.Save(f);
                }
                if(mode=="Тёмная"&&calendarWindow?.Template.FindName("PanelSurface",calendarWindow) is FrameworkElement cal){
                    var b=new RenderTargetBitmap((int)Math.Ceiling(cal.ActualWidth),(int)Math.Ceiling(cal.ActualHeight),96,96,PixelFormats.Pbgra32);b.Render(cal);
                    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));using var f=File.Create(Path.Combine(AppContext.BaseDirectory,"panel-calendar.png"));png.Save(f);
                }
            }
            if(glassChecks!=144)throw new IOException("Panel theme/opacity matrix incomplete");
            var drawing=new DrawingVisual();
            using(var dc=drawing.RenderOpen())dc.DrawRectangle(Brushes.SteelBlue,null,new Rect(0,0,160,110));
            var testArt=new RenderTargetBitmap(160,110,96,96,PixelFormats.Pbgra32);testArt.Render(drawing);testArt.Freeze();
            wallpaper=testArt;look=originalLook with{Alpha=62,Backdrop="Своя картинка",ImageMix=60};ApplyTheme();
            foreach(var w in pulsePanels.ToArray()){
                w.UpdateLayout();
                if(w.Resources["Pulse.WindowGlass"] is not DrawingBrush db||Math.Abs(CompositeAlpha(db)-158)>2||Math.Abs(db.Viewbox.Width/db.Viewbox.Height-w.ActualWidth/w.ActualHeight)>.02)
                   throw new IOException("Personal wallpaper did not follow "+w.Title);
            }
            if(healthWindow?.Template.FindName("PanelSurface",healthWindow) is FrameworkElement health)
                CaptureWindowGlass(health,"health-same-wallpaper.png");
            look=originalLook;wallpaper=originalWallpaper;ApplyTheme();
            if(ContextMenu is not ContextMenu menu||menu.Style!=PulseStyle("IslandMenu")||n!=48)throw new IOException("Pulse menu / theme matrix");
            var oldTarget=menu.PlacementTarget;
            try{
                menu.PlacementTarget=this;menu.IsOpen=true;menu.UpdateLayout();
                if(menu.Items.OfType<MenuItem>().Count()!=3||settingsMenuSource==null)throw new IOException("Compact menu / settings source missing");
            }finally{menu.IsOpen=false;menu.PlacementTarget=oldTarget;}
        }finally{foreach(var w in pulsePanels.ToArray())w.Close();prefs=old;look=originalLook;wallpaper=originalWallpaper;ApplyTheme();}
        if(pulsePanels.Count!=0)throw new IOException("Pulse window close cleanup");
    }
}