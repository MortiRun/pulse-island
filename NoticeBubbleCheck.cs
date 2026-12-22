using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

sealed partial class Island {
    bool testingNoticeBubble;
    async Task VerifyNoticeBubble(){
        void Need(bool condition,string why){if(!condition)throw new InvalidDataException(why);}
        static bool HasText(DependencyObject root,string value){
            if(root is TextBlock t && t.Text.Contains(value,StringComparison.Ordinal))return true;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
                if(HasText(VisualTreeHelper.GetChild(root,i),value))return true;
            return false;
        }
        const string sample="QA guest title";
        var original=layout;var originalUnread=unread;var wasOpen=open;
        var switchItem=settingsMenuSource!.Items.OfType<MenuItem>().FirstOrDefault(i=>Equals(i.Header,"Облачко уведомлений"));
        Need(switchItem is {IsCheckable:true,IsChecked:true},"notification bubble setting missing");
        try{
            testingNoticeBubble=true;
            open=false;FinishMorph();UpdateLayout();
            var sameWidth=ActualWidth;var sameHeight=ActualHeight;
            ShowNotice("QA Sender",sample);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var popup=OwnedWindows.Cast<Window>().FirstOrDefault(w=>w.Title=="Pulse Island · Уведомление");
            Need(popup is {IsVisible:true,ShowActivated:false,ShowInTaskbar:false},"notification bubble not shown independently");
            Need(!open&&Math.Abs(ActualHeight-sameHeight)<1&&Math.Abs(ActualWidth-sameWidth)<1,"notification changed capsule size");
            Need(HasText(popup!,"QA Sender")&&!HasText(popup!,sample),"notification title opt-out ignored");
            Need(popup!.Top>=Top+ActualHeight-1&&popup.Top+popup.ActualHeight<=WorkRect().Bottom+1,"bubble failed top dock");
            await Task.Delay(260);
            Need(((FrameworkElement)popup.Content).Opacity>.95,"notification bubble entrance never completed");
            CaptureWindowGlass((FrameworkElement)popup.Content,"QA-NoticeBubble.png");
            layout=layout with{Place="Снизу по центру"};Position();
            ShowNotice("QA second","");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Need(HasText(popup,"QA second")&&HasText(popup,"+1"),"burst should update one bubble");
            Need(popup.Top+popup.ActualHeight<=Top+1,"bubble overlaps bottom-docked island");
            switchItem!.IsChecked=false;switchItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Need(!popup.IsVisible,"disable must hide bubble");
            ShowNotice("QA disabled","");
            Need(!popup.IsVisible&&unread==originalUnread+3,"disable must not suppress the bell");
            switchItem.IsChecked=true;switchItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            ShowNotice("QA expiry","");
            var stop=DateTime.UtcNow.AddSeconds(8);
            while(popup.IsVisible&&DateTime.UtcNow<stop)await Task.Delay(150);
            Need(!popup.IsVisible&&unread==originalUnread+4,"bubble must expire without clearing unread");
        }finally{
            if(switchItem!=null){switchItem.IsChecked=true;switchItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));}
            testingNoticeBubble=false;DismissNoticeBubble();layout=original;unread=originalUnread;open=wasOpen;FinishMorph();PaintTimer();
        }
    }
}
