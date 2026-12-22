using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

sealed partial class Island {
    void VerifyCapsuleClock(){
        void Need(bool value,string reason){if(!value)throw new InvalidDataException(reason);}
        static TextBlock? FindClock(DependencyObject root){
            if(root is TextBlock t&&AutomationProperties.GetName(t)=="Местное время")return t;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
                if(FindClock(VisualTreeHelper.GetChild(root,i)) is {} result)return result;
            return null;
        }
        var original=layout;var origOpen=open;int origUnread=unread;
        var menu=settingsMenuSource!.Items.OfType<MenuItem>().FirstOrDefault(i=>Equals(i.Header,"Часы в капсуле"));
        Need(menu is {IsCheckable:true,IsChecked:true},"compact clock toggle missing or default off");
        try{
            open=false;layout=layout with{Compact=172,CompactHeight=40,
                LeftMode=petAtlas!=null?"Питомец BYTE":"Свой эмодзи",RightMode=avatarDisk!=null?"Dot":"Свой эмодзи"};
            ApplyBadges();FinishMorph();unread=1;Sample();PaintTimer();UpdateLayout();
            var clock=FindClock(shell);Need(clock is {IsVisible:true},"no clock in actual capsule");
            var before=DateTime.Now.ToString("HH:mm",CultureInfo.InvariantCulture);
            PaintTimer();
            var after=DateTime.Now.ToString("HH:mm",CultureInfo.InvariantCulture);
            Need(clock!.Text==before||clock.Text==after,"clock differs from current local time");
            var required=new FormattedText(clock.Text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface(clock.FontFamily,clock.FontStyle,clock.FontWeight,clock.FontStretch),clock.FontSize,clock.Foreground,VisualTreeHelper.GetDpi(clock).PixelsPerDip).Width;
            var bounds=clock.TransformToAncestor(shell).TransformBounds(new Rect(new Point(),clock.RenderSize));
            var center=compactCentre!.TransformToAncestor(shell).TransformBounds(new Rect(new Point(),compactCentre.RenderSize));
            Need(clock.ActualWidth+1>=required&&bounds.Right<=center.Right+1&&bounds.Top>=0&&bounds.Bottom<=ActualHeight,"narrow capsule truncates clock");
            Need(compactStats is {IsVisible:true}&&compactStats.Text.Contains("CPU")&&compactStats.Text.Contains("RAM")&&unreadBell is {IsVisible:true},"clock displaces metrics or bell");
            Snap(Path.Combine(AppContext.BaseDirectory,"QA-Capsule-Clock-Slim.png"));
            menu!.IsChecked=false;menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));UpdateLayout();
            Need(!clock.IsVisible&&compactStats is {IsVisible:true}&&unreadBell is {IsVisible:true},"turning off clock must leave metrics and bell");
            menu.IsChecked=true;menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));UpdateLayout();
            Need(clock.IsVisible,"clock cannot be re-enabled");
            open=true;FinishMorph();PaintTimer();UpdateLayout();
            Need(!clock.IsVisible&&detail.IsVisible&&Math.Abs(ActualHeight-ExpandedHeight)<1,"compact-only clock affects expanded panel");
        }finally{
            if(menu!=null){menu.IsChecked=true;menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));}
            layout=original;unread=origUnread;open=origOpen;ApplyBadges();FinishMorph();PaintTimer();
        }
    }
}
