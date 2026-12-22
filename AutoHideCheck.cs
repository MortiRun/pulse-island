using System.IO;
using System.Windows;
using System.Windows.Controls;
sealed partial class Island {
    void VerifyAutoHideSwitch(){
        var item=settingsMenuSource!.Items.OfType<MenuItem>().SingleOrDefault(x=>Equals(x.Header,"Автоскрытие островка"));
        if(item is not {IsCheckable:true,IsChecked:false})throw new InvalidDataException("autohide switch must exist and default off");
        var screen=new ScreenRect{L=-1920,T=0,R=0,B=1080};
        var panel=new ScreenRect{L=-1110,T=7,R=-810,B=49};
        if(!AtIslandEdge(new ScreenPoint{X=-1000,Y=2},screen,panel,false)||
            AtIslandEdge(new ScreenPoint{X=-600,Y=2},screen,panel,false)||
            AtIslandEdge(new ScreenPoint{X=-1000,Y=7},screen,panel,false)||
            !AtIslandEdge(new ScreenPoint{X=-1000,Y=1077},screen,panel,true))
            throw new InvalidDataException("edge hit or monitor bounds incorrect");
        var now=DateTime.UtcNow;
        item.IsChecked=true;item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        DriveAutoHide(now.AddSeconds(3),false,false);
        if(IsVisible)throw new InvalidDataException("enabled island must hide");
        DriveAutoHide(now.AddSeconds(4),true,false);
        if(!IsVisible||ShowActivated)throw new InvalidDataException("edge hover must reveal without activating");
        DriveAutoHide(now.AddSeconds(6),false,false);
        if(IsVisible)throw new InvalidDataException("leave edge should hide again");
        ShowNotice("Windows","Проверка автоскрытия");
        if(!IsVisible||autoHideAfter<DateTime.UtcNow.AddSeconds(6))throw new InvalidDataException("notification must reveal for seven seconds");
        DriveAutoHide(DateTime.UtcNow.AddSeconds(3),false,false);
        if(!IsVisible)throw new InvalidDataException("notification must stay visible");
        DriveAutoHide(DateTime.UtcNow.AddSeconds(8),false,false);
        if(IsVisible)throw new InvalidDataException("notification grace should end");
        item.IsChecked=false;item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        DriveAutoHide(DateTime.UtcNow.AddMinutes(2),false,false);
        if(!IsVisible||layout.AutoHide)throw new InvalidDataException("disabling autohide must show and pin the island");
    }
}
