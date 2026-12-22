using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
sealed partial class Island {
    readonly DispatcherTimer autoHideClock=new(){Interval=TimeSpan.FromMilliseconds(100)};
    DateTime autoHideAfter;
    bool hiddenByAutoHide;
    [DllImport("user32.dll")]static extern bool GetCursorPos(out ScreenPoint p);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr w,out ScreenRect rect);
    static bool InRect(ScreenPoint p,ScreenRect r,int padding=0) =>
        p.X>=r.L-padding&&p.X<r.R+padding&&p.Y>=r.T-padding&&p.Y<r.B+padding;
    static bool AtIslandEdge(ScreenPoint p,ScreenRect screen,ScreenRect island,bool bottom){
        if(!InRect(p,screen)||p.X<island.L-12||p.X>=island.R+12)return false;
        return bottom?p.Y>=screen.B-5:p.Y<screen.T+5;
    }
    static bool AtIslandEdge(ScreenPoint p,ScreenRect screen,ScreenRect island,string place){
        if(!IsSideDock(place))return AtIslandEdge(p,screen,island,place.StartsWith("Снизу",StringComparison.Ordinal));
        if(!InRect(p,screen)||p.Y<island.T-12||p.Y>=island.B+12)return false;
        return place=="Слева по центру"?p.X<screen.L+5:p.X>=screen.R-5;
    }
    void SetupAutoHide(ContextMenu menu){
        var item=new MenuItem{Header="Автоскрытие островка",IsCheckable=true,IsChecked=layout.AutoHide,
            ToolTip="Появляется у края экрана под мышью и при уведомлении."};
        item.Click+=(_,_)=>SetAutoHide(item.IsChecked);
        menu.Items.Insert(2,item);
        autoHideClock.Tick+=(_,_)=>PollAutoHide();
        Loaded+=(_,_)=>{if(!test&&layout.AutoHide&&!autoHideClock.IsEnabled){autoHideAfter=DateTime.UtcNow.AddSeconds(2);autoHideClock.Start();}};
        Closed+=(_,_)=>autoHideClock.Stop();
    }
    void SetAutoHide(bool on){
        layout=layout with{AutoHide=on};SaveLayout();
        if(on){autoHideAfter=DateTime.UtcNow.AddSeconds(2);if(!test)autoHideClock.Start();}
        else{autoHideClock.Stop();RevealIsland();}
    }
    void PollAutoHide(){
        var w=new WindowInteropHelper(this).Handle;
        if(w==IntPtr.Zero||!GetCursorPos(out var pos)||!GetWindowRect(w,out var body))return;
        var monitor=MonitorFromWindow(w,2);
        var info=new ScreenInfo{Size=Marshal.SizeOf<ScreenInfo>()};
        if(monitor==IntPtr.Zero||!GetMonitorInfo(monitor,ref info))return;
        var edge=AtIslandEdge(pos,info.Full,body,layout.Place);
        DriveAutoHide(DateTime.UtcNow,edge,!hiddenByAutoHide&&InRect(pos,body,3));
    }
    void DriveAutoHide(DateTime now,bool edge,bool overIsland){
        if(!layout.AutoHide)return;
        if(edge||overIsland||dragging||moving||ContextMenu?.IsOpen==true||pulsePanels.Any(w=>w.IsVisible)){
            var grace=now.AddMilliseconds(950);
            if(grace>autoHideAfter)autoHideAfter=grace;
            if(edge)RevealIsland();
            return;
        }
        if(!hiddenByAutoHide&&now>=autoHideAfter){
            hiddenByAutoHide=true;
            Hide();
        }
    }
    void RevealIsland(){
        if(!hiddenByAutoHide)return;
        hiddenByAutoHide=false;Show();Position();
    }
    void RevealForNotice(){
        if(!layout.AutoHide)return;
        var until=DateTime.UtcNow.AddSeconds(7);
        if(until>autoHideAfter)autoHideAfter=until;
        RevealIsland();
    }
}
