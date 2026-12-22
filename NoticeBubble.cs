using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

sealed partial class Island {
    Window? noticeBubbleWindow;
    Border? noticeBubbleSurface;
    TextBlock? bubbleSource,bubbleSubtitle,bubbleExtra;
    TranslateTransform? bubbleSlide;
    int bubbleBurst;
    DateTime bubbleEnd;
    readonly DispatcherTimer bubbleClock=new(){Interval=TimeSpan.FromMilliseconds(150)};

    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]
    static extern nint BubbleWindowStyle(nint hwnd,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]
    static extern nint SetBubbleWindowStyle(nint hwnd,int index,nint value);

    void SetupNoticeBubble(ContextMenu menu){
        var item=new MenuItem{Header="Облачко уведомлений",IsCheckable=true,IsChecked=layout.NoticeBubble,
            ToolTip="Показывает новое уведомление рядом с капсулой. Колокольчик остаётся до прочтения."};
        item.Click+=(_,_)=>{layout=layout with{NoticeBubble=item.IsChecked};if(!item.IsChecked)DismissNoticeBubble();SaveLayout();};
        menu.Items.Add(item);
        bubbleClock.Tick+=(_,_)=>{if(DateTime.UtcNow>=bubbleEnd)DismissNoticeBubble();};
        LocationChanged+=(_,_)=>PositionNoticeBubble();
        SizeChanged+=(_,_)=>PositionNoticeBubble();
        IsVisibleChanged+=(_,_)=>{if(!IsVisible)DismissNoticeBubble();};
        Closed+=(_,_)=>bubbleClock.Stop();
    }
    void CreateNoticeBubble(){
        var w=new Window{Owner=this,Title=PulseLocale.T("Pulse Island · Уведомление"),Width=246,Height=57,WindowStyle=WindowStyle.None,
            AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,ShowActivated=false,Topmost=true,
            ResizeMode=ResizeMode.NoResize,Focusable=false,IsHitTestVisible=false,UseLayoutRounding=true,SnapsToDevicePixels=true};
        w.SourceInitialized+=(_,_)=>{
            var hwnd=new WindowInteropHelper(w).Handle;
            const int ExStyle=-20, NoActivate=0x08000000, Transparent=0x20, ToolWindow=0x80;
            SetBubbleWindowStyle(hwnd,ExStyle,BubbleWindowStyle(hwnd,ExStyle)|(nint)(NoActivate|Transparent|ToolWindow));
        };
        var g=new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(39)});
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var icon=new Border{Width=30,Height=30,CornerRadius=new CornerRadius(10),HorizontalAlignment=HorizontalAlignment.Left,
            VerticalAlignment=VerticalAlignment.Center,Child=new System.Windows.Shapes.Path{
                Width=13,Height=14,Stretch=Stretch.Uniform,StrokeThickness=1.55,StrokeLineJoin=PenLineJoin.Round,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
                Data=Geometry.Parse("M3 9 L3 6 C3 1 11 1 11 6 L11 9 L13 11 L1 11 Z M5 13 Q7 15 9 13")
            }};
        Tone(icon,Border.BackgroundProperty,"Pulse.DockHover");Tone((FrameworkElement)icon.Child,System.Windows.Shapes.Shape.StrokeProperty,Accent);
        g.Children.Add(icon);
        TextBlock Label(double size,string tone){
            var t=new TextBlock{FontSize=size,TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.NoWrap};
            Tone(t,TextBlock.ForegroundProperty,tone);
            return t;
        }
        var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        bubbleSource=Label(13,Ink);bubbleSource.FontWeight=FontWeights.SemiBold;
        bubbleSubtitle=Label(11,Soft);bubbleSubtitle.Margin=new Thickness(0,2,0,0);
        labels.Children.Add(bubbleSource);labels.Children.Add(bubbleSubtitle);
        Grid.SetColumn(labels,1);g.Children.Add(labels);
        bubbleExtra=Label(11,Accent);bubbleExtra.VerticalAlignment=VerticalAlignment.Center;bubbleExtra.Margin=new Thickness(9,0,0,0);bubbleExtra.Visibility=Visibility.Collapsed;
        Grid.SetColumn(bubbleExtra,2);g.Children.Add(bubbleExtra);
        bubbleSlide=new TranslateTransform();
        var surface=new Border{Padding=new Thickness(10,5,10,5),CornerRadius=new CornerRadius(17),
            BorderThickness=new Thickness(1),Child=g,RenderTransform=bubbleSlide,ClipToBounds=true};
        Tone(surface,Border.BackgroundProperty,"Pulse.WindowGlass");
        Tone(surface,Border.BorderBrushProperty,"Pulse.GlassEdge");
        w.Content=surface;
        noticeBubbleWindow=w;noticeBubbleSurface=surface;
        BindPalette(w);
    }
    static string CleanBubbleLine(string value,int limit){
        var result=string.Join(" ",value.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries))
            .Where(c=>!char.IsControl(c) && c is not ('\u202E' or '\u202D' or '\u2066' or '\u2067' or '\u2068' or '\u2069')).ToArray();
        var s=new string(result);
        if(s.Length<=limit)return s;
        int n=char.IsHighSurrogate(s[limit-1])?limit-1:limit;
        return s[..n]+"…";
    }
    void PresentNoticeBubble(string source,string title){
        if(!layout.NoticeBubble||!IsVisible||(test&&!testingNoticeBubble))return;
        if(noticeBubbleWindow==null)CreateNoticeBubble();
        var w=noticeBubbleWindow!;
        var wasVisible=w.IsVisible;
        bubbleBurst=wasVisible?Math.Min(100,bubbleBurst+1):1;
        bubbleSource!.Text=CleanBubbleLine(source,88);
        if(string.IsNullOrWhiteSpace(bubbleSource.Text))bubbleSource.Text="Windows";
        var trimmed=CleanBubbleLine(title,120);
        bubbleSubtitle!.Text=trimmed.Length==0?PulseLocale.T("Новое уведомление"):trimmed;
        bubbleExtra!.Visibility=bubbleBurst>1?Visibility.Visible:Visibility.Collapsed;
        bubbleExtra.Text="+"+(bubbleBurst-1);
        PositionNoticeBubble(true);
        if(!wasVisible){
            BindPalette(w);w.Show();
            if(SystemParameters.ClientAreaAnimation){
                noticeBubbleSurface!.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(160)));
                bubbleSlide!.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(w.Top<Top?5:-5,0,TimeSpan.FromMilliseconds(180)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            }
        }
        bubbleEnd=DateTime.UtcNow.AddSeconds(5);
        bubbleClock.Start();
    }
    void PositionNoticeBubble(bool creating=false){
        var w=noticeBubbleWindow;
        if(w==null||(!w.IsVisible&&!creating)||!IsVisible)return;
        var screen=WorkRect();
        if(screen.Width<=0||screen.Height<=0)return;
        w.Width=Math.Clamp(ActualWidth,208,320);
        if(w.Width>screen.Width)w.Width=screen.Width;
                if(IsSideDock(layout.Place)){
            w.Width=Math.Min(246,screen.Width);
            var inward=layout.Place=="Слева по центру"?Left+ActualWidth+7:Left-w.Width-7;
            w.Left=Math.Clamp(inward,screen.Left,Math.Max(screen.Left,screen.Right-w.Width));
            w.Top=Math.Clamp(Top+(ActualHeight-w.Height)/2,screen.Top,Math.Max(screen.Top,screen.Bottom-w.Height));
            CropPanelGlass(w);return;
        }
        var lower=Top+ActualHeight+7;
        var upper=Top-w.Height-7;
        bool bottom=layout.Place.StartsWith("Снизу",StringComparison.Ordinal);
        double prefer=bottom?upper:lower, fallback=bottom?lower:upper;
        bool Fits(double y)=>y>=screen.Top&&y+w.Height<=screen.Bottom;
        w.Top=Math.Clamp(Fits(prefer)?prefer:Fits(fallback)?fallback:prefer,screen.Top,Math.Max(screen.Top,screen.Bottom-w.Height));
        w.Left=Math.Clamp(Left+(ActualWidth-w.Width)/2,screen.Left,Math.Max(screen.Left,screen.Right-w.Width));
        CropPanelGlass(w);
    }
    void DismissNoticeBubble(){
        bubbleClock.Stop();
        if(noticeBubbleWindow is {IsVisible:true} w)w.Hide();
        if(bubbleSubtitle!=null)bubbleSubtitle.Text="";
        if(bubbleSource!=null)bubbleSource.Text="";
        bubbleBurst=0;
    }
}
