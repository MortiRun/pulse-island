using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

sealed partial class Island {
    async Task VerifyCapsuleHeight(){
        void Need(bool value,string message){if(!value)throw new InvalidDataException(message);}
        static IEnumerable<Slider> Sliders(DependencyObject d){
            if(d is Slider slider) yield return slider;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(d);i++)
                foreach(var child in Sliders(VisualTreeHelper.GetChild(d,i)))yield return child;
        }
        var previous=System.Text.Json.JsonSerializer.Deserialize<LayoutPrefs>("{\"Compact\":294}");
        Need(previous is {Compact:294,CompactHeight:58},"old preferences must retain the former default");
        var low=previous! with{CompactHeight=40};
        Need(System.Text.Json.JsonSerializer.Deserialize<LayoutPrefs>(System.Text.Json.JsonSerializer.Serialize(low))==low,
            "selected compact height must survive persistence");
        var orig=layout;var wasOpen=open;var origUnread=unread;
        try {
            layout=layout with {Compact=172,LeftMode=petAtlas!=null?"Питомец BYTE":"Свой эмодзи",RightMode=avatarDisk!=null?"Dot":"Свой эмодзи",Place="Снизу по центру"};ApplyBadges();
            open=false;FinishMorph();unread=1;PaintTimer();UpdateLayout();
            Need(Math.Abs(ActualHeight-58)<1,"existing profile must keep its default height");
            OpenLayout();await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var size = Sliders(layoutWindow!).SingleOrDefault(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Высота закрытой капсулы");
            Need(size!=null,"height control is not available in the real settings window");
            foreach(var h in new[]{40,49,72}){
                size!.Value=h;await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                PaintTimer();UpdateLayout();
                Need(Math.Abs(ActualHeight-h)<1,"height slider must resize the current capsule");
                Need(Math.Abs(Top+ActualHeight-(WorkRect().Bottom-7))<2,"bottom dock moved off its edge");
                bool Fits(FrameworkElement x){
                    var rect=x.TransformToAncestor(shell).TransformBounds(new Rect(new Point(),x.RenderSize));
                    return rect.Top>=0 && rect.Bottom<=ActualHeight+.1 && rect.Left>=0 && rect.Right<=ActualWidth+.1;
                }
                Need(Fits(badge)&&Fits(rightHolder!)&&Fits(unreadBell!)&&Fits(compactCentre!),"capsule content clips at "+h);
                Need(compactStats!.IsVisible&&compactStats.Text.Contains("CPU")&&compactStats.Text.Contains("RAM"),"compact telemetry disappeared");
                Need(ActualWidth>=171&&ActualWidth<=173,"height changed the chosen width");
                if(h==40) Snap(Path.Combine(AppContext.BaseDirectory,"QA-Capsule-slim.png"));
            }
            size!.Value=40;open=true;FinishMorph();UpdateLayout();
            Need(Math.Abs(ActualHeight-ExpandedHeight)<1&&detail.IsVisible&&detail.IsHitTestVisible,"compact height must not shrink expanded panel");
            open=false;FinishMorph();UpdateLayout();Need(Math.Abs(ActualHeight-40)<1,"return to configured height after collapse");
        } finally {
            layoutWindow?.Close();layout=orig;unread=origUnread;open=wasOpen;ApplyBadges();FinishMorph();PaintTimer();
        }
    }
}
