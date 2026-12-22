#if COMPANIONQA
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
sealed partial class Island {
    void VerifySideDock(string dir){
        void Need(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
        var area=new Rect(-1200,40,1200,800);
        var l=PlacePanel(area,90,240,new(Place:"Слева по центру"));
        var r=PlacePanel(area,90,240,new(Place:"Справа по центру"));
        Need(l.X==-1193&&r.X==-97&&l.Y==320&&r.Y==320,"Side anchors must center vertically and reserve seven pixels");
                var orig=layout;var wasOpen=open;var oldUnread=unread;
        var screen=new ScreenRect{L=-1200,T=40,R=0,B=840};var body=new ScreenRect{L=-1193,T=320,R=-1097,B=566};
        Need(AtIslandEdge(new ScreenPoint{X=-1199,Y=435},screen,body,"Слева по центру")&&!AtIslandEdge(new ScreenPoint{X=-1199,Y=100},screen,body,"Слева по центру"),"Left edge wake");
        body=new ScreenRect{L=-103,T=320,R=-7,B=566};
        Need(AtIslandEdge(new ScreenPoint{X=-1,Y=440},screen,body,"Справа по центру")&&!AtIslandEdge(new ScreenPoint{X=-1,Y=100},screen,body,"Справа по центру"),"Right edge wake");
        IEnumerable<DependencyObject> Desc(DependencyObject root){yield return root;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var x in Desc(VisualTreeHelper.GetChild(root,i)))yield return x;}
        void SelectSide(string side){
            OpenLayout();layoutWindow!.UpdateLayout();
            var picker=Desc(layoutWindow).OfType<ComboBox>().Single(x=>System.Windows.Automation.AutomationProperties.GetName(x)=="Расположение");
            Need(picker.Items.Contains(side),"Side option not present in actual settings"); if(side.StartsWith("Слева")||side.StartsWith("Справа")){picker.SelectedItem=side;layoutWindow.UpdateLayout();var slider=Desc(layoutWindow).OfType<Slider>().Single(x=>System.Windows.Automation.AutomationProperties.GetName(x)=="Ширина боковой капсулы");Need(slider.Minimum<=43,"Side width must match slim horizontal capsule (43px)");}
            picker.SelectedItem=side;layoutWindow.UpdateLayout();layoutWindow.Close();UpdateLayout();
            Need(layout.Place==side,"Settings selection not applied");
        }
        try{
            foreach(var side in new[]{"Слева по центру","Справа по центру"}){
                layout=layout with{Compact=224,CompactHeight=58,Wide=378,SideWidth=96,SideHeight=246,LeftMode=CollectionArt.PetMode,RightMode=CollectionArt.CharacterMode};ApplyBadges();SelectSide(side);
                unread=2;open=false;FinishMorph();PaintTimer();UpdateLayout();
                Need(ActualWidth<=120&&ActualHeight>=218,"Collapsed vertical capsule must be narrow and tall");
                Need(compactStats is {IsVisible:true}&&compactStats.Text.Contains("CPU")&&compactStats.Text.Contains("RAM"),"Vertical telemetry visible");
                Need(unreadBell is {IsVisible:true}&&compactCentre is {IsVisible:true},"Vertical bell and center visible");
                bool Fits(FrameworkElement x){var p=x.TransformToAncestor(shell).TransformBounds(new Rect(new Point(),x.RenderSize));return p.Left>=-1&&p.Top>=-1&&p.Right<=ActualWidth+1&&p.Bottom<=ActualHeight+1;}
                foreach(var x in new FrameworkElement[]{badge,rightHolder!,compactCentre!,unreadBell!})Need(Fits(x),"Vertical child clipped: "+x.GetType().Name);
                var work=WorkRect();Need(Math.Abs((side.StartsWith("Слева")?Left-work.Left:work.Right-Left-ActualWidth)-7)<2,"Edge anchor moved");
                                Capture("compact-"+(side.StartsWith("Слева")?"left":"right"));
                layout=layout with{SideWidth=43,SideHeight=228};PaintMorph();UpdateLayout();Position();
                PaintTimer();UpdateLayout();Need(Math.Abs(ActualWidth-43)<1&&Math.Abs(ActualHeight-228)<1,"Minimum side dimensions");Need(compactStats!.Text.Contains("CPU\n")&&compactStats.Text.Contains("RAM\n"),"Slim telemetry reflows without losing data");Capture("slim-"+(side.StartsWith("Слева")?"left":"right"));
                foreach(var x in new FrameworkElement[]{badge,rightHolder!,compactCentre!,unreadBell!})Need(Fits(x),"Minimum side child clipped: "+x.GetType().Name);
                testingNoticeBubble=true;ShowNotice("QA","Side notification");UpdateLayout();PositionNoticeBubble();
                var bubble=noticeBubbleWindow;Need(bubble is {IsVisible:true},"Side notification bubble missing");
                Need(side.StartsWith("Слева")?bubble!.Left>=Left+ActualWidth:bubble!.Left+bubble.Width<=Left,"Notification must open toward screen interior");
                DismissNoticeBubble();testingNoticeBubble=false;
                layout=layout with{SideWidth=96,SideHeight=246};PaintMorph();UpdateLayout();Position();
                open=true;FinishMorph();PaintTimer();UpdateLayout();Need(ActualWidth>=260&&ActualWidth<=360&&ActualHeight>ActualWidth&&widgetDock!.Columns==2&&detail.IsVisible&&detail.IsHitTestVisible,"Side expands into portrait interactive panel");
                Need(Math.Abs((side.StartsWith("Слева")?Left-work.Left:work.Right-Left-ActualWidth)-7)<2,"Expanded side anchor moved");
                                foreach(var button in widgetDock!.Children.OfType<Button>())Need(button.IsVisible&&Fits(button),"Portrait widget clipped");
                foreach(var button in musicWidget!.Children.OfType<StackPanel>().SelectMany(x=>x.Children.OfType<Button>()).Concat(timerWidget!.Children.OfType<StackPanel>().SelectMany(x=>x.Children.OfType<Button>())))Need(button.IsVisible&&Fits(button),"Portrait media/timer control clipped");
                Capture("expanded-"+(side.StartsWith("Слева")?"left":"right"));
                open=false;FinishMorph();PaintTimer();UpdateLayout();Need(ActualWidth<=120&&!detail.IsVisible,"Side collapses back");
            }
                        layout=layout with{Compact=342,CompactHeight=43};OpenLayout();layoutWindow!.UpdateLayout();
            var match=Desc(layoutWindow).OfType<Button>().Single(x=>Equals(x.Content,"Размеры как у верхней капсулы"));
            match.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));layoutWindow.Close();UpdateLayout();
            Need(layout.SideWidth==43&&layout.SideHeight==342&&Math.Abs(ActualWidth-43)<1&&Math.Abs(ActualHeight-342)<1,"Copy horizontal proportions into side mode");Capture("matched-top");
            layout=layout with{Compact=224,CompactHeight=58};SelectSide("Сверху по центру");open=false;FinishMorph();PaintTimer();UpdateLayout();Need(Math.Abs(ActualWidth-224)<1&&Math.Abs(ActualHeight-58)<1,"Horizontal layout restored");
        }finally{testingNoticeBubble=false;DismissNoticeBubble();layoutWindow?.Close();layout=orig;unread=oldUnread;open=wasOpen;ApplyBadges();FinishMorph();PaintTimer();Position();}
        void Capture(string name){var b=new RenderTargetBitmap((int)Math.Ceiling(ActualWidth),(int)Math.Ceiling(ActualHeight),96,96,PixelFormats.Pbgra32);b.Render(shell);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));using var f=File.Create(Path.Combine(dir,"side-"+name+".png"));enc.Save(f);}
    }
}
#endif
