using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

sealed partial class Island {
    Button DockButton(string label,Action action,string? hint=null){
        var b=Btn(label,action);
        b.ToolTip=PulseLocale.T(hint??label); Tone(b,System.Windows.Controls.Control.BackgroundProperty,"Pulse.DockFill"); Tone(b,System.Windows.Controls.Control.BorderBrushProperty,"Pulse.DockEdge");var caption=new TextBlock{Text=PulseLocale.T(label=="Сеть и диск"?"Сеть/диск":label),TextTrimming=TextTrimming.None};Tone(caption,UIElement.EffectProperty,"Pulse.DockText");b.Content=caption;
        b.Margin=new Thickness(2);
        b.Padding=new Thickness(4,4,4,4);
        b.MinHeight=29;
        b.FontSize=11.5;
        b.FontWeight=FontWeights.SemiBold;
        System.Windows.Automation.AutomationProperties.SetName(b,PulseLocale.T(hint??label));
        return b;
    }
    void FitDockColumns(){
        if(widgetDock==null)return;
        int max=IsSideDock(layout.Place)?2:widgetDock.Children.Count>=8?4:Math.Max(layout.Wide,layout.Compact+32)>=620?7:4;
        int columns=Math.Clamp(widgetDock.Children.Count,1,max);
        if(widgetDock.Columns!=columns)widgetDock.Columns=columns;
    }
    void VerifyWidgetDock(){
        if(widgetDock==null||widgetSurface==null)throw new InvalidDataException("Missing dedicated widget surface");
        var save=look;var original=prefs;var savedLayout=layout;var restoreOpen=open;
        try {
            look=look with{Alpha=0,Music=true,Timer=true,Load=true,Stopwatch=true,Calendar=true,Notes=true,Focus=true,Files=true,Clocks=true,Health=true,Calculator=true};
            open=true;ApplyWidgets();FinishMorph();
            foreach(string theme in new[]{"Тёмная","Светлая","Медь","Система"}){
                prefs=original with{Theme=theme};ApplyTheme();
                foreach(int width in new[]{378,650}){
                    layout=layout with{Compact=224,Wide=width};PaintMorph();UpdateLayout();
                    if(widgetSurface.Background is not SolidColorBrush { Color.A:0 }||
                       widgetSurface.Opacity!=1||detail.Opacity<.998||widgetDock.Children.Count!=8||
                       widgetDock.Columns!=4)
                        throw new InvalidDataException("Dock surface transparent or wrong wrap");
                    if(shell.Background is null||CompositeAlpha(shell.Background)>1)
                        throw new InvalidDataException("Global transparency changed by widget shelf");
                    var all=widgetDock.Children.OfType<Button>().ToArray();
                    var bounds=new Rect[all.Length];
                    var screen=new Rect(0,0,ActualWidth-1,ActualHeight-1);
                    for(int i=0;i<all.Length;i++){
                        var b=all[i];bounds[i]=b.TransformToAncestor(shell).TransformBounds(new Rect(0,0,b.ActualWidth,b.ActualHeight));
                        if (b.Background is null || CompositeAlpha(b.Background)!=0 || b.Content is not TextBlock {Effect: not null})throw new InvalidDataException("Button fill or label ignored alpha");var caption=((TextBlock)b.Content).Text; var ft=new FormattedText(caption,CultureInfo.GetCultureInfo("ru-RU"),FlowDirection.LeftToRight,new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),b.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                        if(!b.IsVisible||b.ActualWidth<b.Padding.Left+b.Padding.Right+ft.Width+1||b.ActualHeight<28||!screen.Contains(bounds[i])||bounds.Take(i).Any(prior=>prior.IntersectsWith(bounds[i])))
                            throw new InvalidDataException($"Widget clipped or overlapped ({PulseLocale.Language}/{theme}/{width}/{caption}); bounds={bounds[i]}; width={b.ActualWidth:F1}; label={ft.Width:F1}");
                    }
                    if(theme=="Тёмная"&&width==378||theme=="Светлая"&&width==650)CaptureDockProof($"{(width==378?"narrow":"wide")}.png");
                    VerifyCapsuleButtons(0);look=look with{Alpha=62};ApplyTheme();UpdateLayout();VerifyCapsuleButtons(57);
                    if(widgetSurface.Background is not SolidColorBrush {Color.A:0}||CompositeAlpha(shell.Background)!=158||
                        all.Any(b=>b.Background is null||CompositeAlpha(b.Background) is <50 or >65))
                        throw new InvalidDataException("Dock does not follow shell transparency");
                    if(theme=="Тёмная"&&width==378||theme=="Светлая"&&width==650)CaptureDockProof($"{(width==378?"narrow":"wide")}-normal.png");
                    look=look with{Alpha=0};ApplyTheme();UpdateLayout();
                }
            }
        }finally{look=save;prefs=original;layout=savedLayout;open=restoreOpen;ApplyWidgets();ApplyTheme();FinishMorph();}
    }
    void VerifyCapsuleButtons(int expectedAlpha){
        if(musicWidget==null||timerWidget==null||widgetDock==null)throw new InvalidDataException("Missing capsule groups");
        var media=musicWidget.Children.OfType<StackPanel>().SelectMany(p=>p.Children.OfType<Button>()).ToArray();
        var timer=timerWidget.Children.OfType<StackPanel>().SelectMany(p=>p.Children.OfType<Button>()).ToArray();
        var dock=widgetDock.Children.OfType<Button>().ToArray();
        if(media.Length!=3||timer.Length!=5||dock.Length!=8)throw new InvalidDataException($"Capsule group count {media.Length}/{timer.Length}/{dock.Length}");
        foreach(var button in media.Concat(timer).Concat(dock))
            if(button.Background is null||Math.Abs(CompositeAlpha(button.Background)-expectedAlpha)>1||button.Style!=Resources["Pulse.CapsuleButton"])
                throw new InvalidDataException($"Opaque or inconsistent capsule button: {button.Content}");
    }
    void CaptureDockProof(string name){
        int w=(int)Math.Ceiling(ActualWidth)+28,h=(int)Math.Ceiling(ActualHeight)+28;
        var v=new DrawingVisual();
        using(var dc=v.RenderOpen()){
            dc.DrawRectangle(B("#56636F"),null,new Rect(0,0,w,h));
            for(int y=5;y<h;y+=19){var t=new FormattedText("Текст за окном  /  Текст за окном  /  Текст за окном  /  Текст за окном  /  Текст за окном",CultureInfo.GetCultureInfo("ru-RU"),FlowDirection.LeftToRight,new Typeface("Segoe UI"),14,B("#DEE9EF"),1);dc.DrawText(t,new Point(3,y));}
            dc.DrawRectangle(new VisualBrush(shell){Stretch=Stretch.Fill},null,new Rect(14,14,ActualWidth,ActualHeight));
        }
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bitmap.Render(v);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using var output=File.Create(Path.Combine(AppContext.BaseDirectory,"QA-widget-dock-"+name));png.Save(output);
    }
}
