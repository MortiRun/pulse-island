using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

sealed partial class Island {
    StackPanel? compactCentre;
    TextBlock? compactStats,capsuleClock;
    Button? unreadBell; TextBlock? compactArrow;
    MenuItem? readAll;
    int unread;
    string? lastWindowsSender;
    void SetupCompactMetrics(Grid header,ContextMenu menu){
        header.Children.Remove(identity);
        compactCentre=new StackPanel{VerticalAlignment=VerticalAlignment.Center,ClipToBounds=true};
        var titleRow=new Grid();
        titleRow.ColumnDefinitions.Add(new ColumnDefinition());
        titleRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        Place(titleRow,identity,0);
        capsuleClock=Txt("",11,mint);
        capsuleClock.FontFamily=new FontFamily("Consolas");
        capsuleClock.FontWeight=FontWeights.SemiBold;
        capsuleClock.Margin=new Thickness(1,0,2,0);
        capsuleClock.ToolTip=PulseLocale.T("Местное время Windows");
        capsuleClock.Effect=identity.Effect;
        capsuleClock.IsHitTestVisible=false; // Clicking time still expands the island.
        System.Windows.Automation.AutomationProperties.SetName(capsuleClock,PulseLocale.T("Местное время"));
        Place(titleRow,capsuleClock,1);
        compactCentre.Children.Add(titleRow);
        var clockSetting=new MenuItem{Header="Часы в капсуле",IsCheckable=true,IsChecked=layout.CapsuleClock};
        clockSetting.Click+=(_,_)=>{layout=layout with{CapsuleClock=clockSetting.IsChecked};PaintCompactMetrics();SaveLayout();};
        menu.Items.Add(clockSetting);
        compactStats=Txt("CPU —   RAM —",10,dim);
        compactStats.Margin=new Thickness(8,2,1,0);compactStats.FontFamily=new FontFamily("Consolas");
        compactStats.TextTrimming=TextTrimming.CharacterEllipsis;
        compactStats.ToolTip=PulseLocale.T("Загрузка процессора и доля занятой оперативной памяти");
        compactCentre.Children.Add(compactStats);Place(header,compactCentre,1);

        compactArrow=header.Children.OfType<TextBlock>().FirstOrDefault(x=>Grid.GetColumn(x)==4);
        unreadBell=Btn("🔔",ReadBell);
        unreadBell.IsTabStop=true;unreadBell.Foreground=B("#FFCB75");unreadBell.BorderBrush=B("#A17032");unreadBell.Background=B("#3A2A19");
        unreadBell.FontSize=11;unreadBell.MinWidth=23;unreadBell.MinHeight=23;
        unreadBell.Padding=new Thickness(3,1,3,1);unreadBell.Margin=new Thickness(2,0,0,0);
        unreadBell.VerticalAlignment=VerticalAlignment.Center;
        unreadBell.MouseLeftButtonUp+=(_,e)=>e.Handled=true;
        unreadBell.Visibility=Visibility.Collapsed;
        Place(header,unreadBell,4);
        readAll=new MenuItem{Header="Отметить уведомления прочитанными",IsEnabled=false};
        readAll.Click+=(_,_)=>MarkRead();menu.Items.Insert(Math.Max(0,menu.Items.Count-1),readAll);
    }
    void ReadBell(){
        if(unread<=0)return;
        var target=lastWindowsSender;
        if(target!=null){
            var pid=test&&qaNoticeLauncher!=null?qaNoticeLauncher(target):NativeWorkspace.LaunchRegistered(target);
            if(pid!=0){MarkRead();return;}
        }
        if(notices.Count>0)notice.Text=notices.Last();
        MarkRead();if(!open)Expand(true);
    }
    void MarkRead(){unread=0;lastWindowsSender=null;DismissNoticeBubble();PaintCompactMetrics();}
    void PaintCompactMetrics(){
        if(compactStats==null||unreadBell==null)return;
        var (countdown,countdownSecond)=open?(null,null):CompactCountdownText();
        var narrowCountdown=countdown!=null&&(sideHeaderActive||layout.Compact<278);
        if(capsuleClock!=null){
            bool show=layout.CapsuleClock&&!open&&!narrowCountdown;
            capsuleClock.Visibility=show?Visibility.Visible:Visibility.Collapsed;
            if(show){
                var local=DateTime.Now.ToString("HH:mm",System.Globalization.CultureInfo.InvariantCulture);
                if(capsuleClock.Text!=local)capsuleClock.Text=local;
            }
        }
        compactStats.Visibility=!open&&(look.Load||countdownSecond!=null)?Visibility.Visible:Visibility.Collapsed;
                bool slim=sideHeaderActive&&layout.SideWidth<64;
        var metrics="CPU"+(slim?"\n":" ")+(cpuOk?cpu+"%":"—")+((sideHeaderActive||layout.Compact<260)?"\nRAM":"  RAM")+(slim?"\n":" ")+(ramOk?ram+"%":"—");
        compactStats.Text=slim&&countdownSecond!=null?countdownSecond.Replace(" ","\n"):countdownSecond??metrics;
        if(countdownSecond!=null) identity.ToolTip=countdown+"\n"+countdownSecond+(look.Load?"\n"+metrics.Replace("\n","   "):"");
        else identity.ToolTip=null;
        // The brief status and the unread state are separate, so timers cannot extinguish the bell.
        if(countdown!=null){
            identity.Text=slim?countdown.Replace(" ","\n"):countdown;
            stamp.Visibility=Visibility.Collapsed;
        }else if(!open&&look.Load){
            if(alarm&&unread>0)identity.Text=PulseLocale.T("Время вышло");
            else if(playing&&!string.IsNullOrWhiteSpace(track))identity.Text=track;
            else if(DateTime.UtcNow<badgeUntil&&!string.IsNullOrWhiteSpace(badgeLabel))identity.Text=badgeLabel;
            stamp.Visibility=Visibility.Collapsed;
        }else stamp.Visibility=Visibility.Visible;
        unreadBell.Visibility=unread>0?Visibility.Visible:Visibility.Collapsed;if(compactArrow!=null)compactArrow.Visibility=unread>0?Visibility.Collapsed:Visibility.Visible;
        if(slim&&countdown==null&&playing&&!string.IsNullOrWhiteSpace(track)){identity.ToolTip=track;identity.Text="♫";} unreadBell.Content=slim?"🔔":unread<=1?"🔔":unread>=10?"🔔 +":"🔔 "+unread;
        unreadBell.ToolTip=unread>0?PulseLocale.Format("Новых событий: {0}. {1}",unread,PulseLocale.T(lastWindowsSender!=null?"Нажми, чтобы открыть приложение последнего уведомления.":"Нажми, чтобы открыть последнее событие в Pulse.")):null;
        System.Windows.Automation.AutomationProperties.SetName(unreadBell,PulseLocale.T("Уведомления"));
        if(readAll!=null)readAll.IsEnabled=unread>0;
    }
    const int CompactSignalsContract = 17; async Task VerifyCompactMetrics(){
        void Assert(bool ok,string error){if(!ok)throw new System.IO.InvalidDataException(error);}
        MarkRead(); if(open)Expand(false);await Task.Delay(550);Sample();PaintTimer();UpdateLayout();
        Assert(compactStats is {IsVisible:true}&&compactStats.Text.Contains("CPU ")&&compactStats.Text.Contains("RAM ")&&compactStats.Text.Contains('%'),"CPU/RAM hidden in capsule");
        ShowNotice("QA","Первое");ShowNotice("QA","Второе");
        badgeUntil=noticeUntil=DateTime.UtcNow.AddSeconds(-1);
        await Task.Delay(300);PaintTimer();UpdateLayout();
        var msg=compactStats!.Text;var fit=msg.Split('\n').Max(line=>new FormattedText(line,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface(compactStats.FontFamily.Source),compactStats.FontSize,dim,VisualTreeHelper.GetDpi(this).PixelsPerDip).Width); Assert(unread==2&&unreadBell is {IsVisible:true}&&Convert.ToString(unreadBell.Content)=="🔔 2"&&compactStats.ActualWidth+1>=fit,$"Unread state {unread} bell {unreadBell?.IsVisible} width {compactStats.ActualWidth} desired {fit}");
        Snap(System.IO.Path.Combine(AppContext.BaseDirectory,"QA-Compact-Unread.png"));
        unreadBell!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await Task.Delay(550);
        Assert(unread==0&&!unreadBell.IsVisible&&open&&notice.Text.EndsWith("Второе")&&notices.Count>=2,"Bell click did not mark seen and preserve history");
        Expand(false);await Task.Delay(550);
    }
}
