using System.IO;
using System.Windows;

sealed partial class Island {
    async Task VerifyCountdownDelivery(){
        void Need(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
        using(var wave=BuildCountdownChime())
        using(var player=new System.Media.SoundPlayer(wave)){player.Load(); Need(player.IsLoadCompleted&&wave.Length>20000,"WAV chime must load");}
        var savedLayout=layout; var savedLook=look;
        var savedPlaying=playing;var savedTrack=track;
        try{
            Expand(false);await Task.Delay(570);
            layout=layout with{Compact=172,CompactHeight=40,AutoHide=true,NoticeBubble=true,CapsuleClock=true};
            look=look with{Load=true};playing=true;track="QA mock media title";
            PaintMorph();
            watch.Set(1);watch.Toggle();EnsureFocus();focusClock.Toggle();
            PaintTimer();UpdateLayout();
            Need(identity.Text.Contains(watch.Display),"Normal countdown lost in compact mode");
            NeedsFocusDisplay();
            watch.Pause();PaintTimer();Need(identity.Text.Contains(watch.Display),"Paused countdown lost");
            watch.Set(0);watch.Toggle();DriveAutoHide(DateTime.UtcNow.AddMinutes(1),false,false);
            Need(!IsVisible,"QA must start with an auto-hidden island");
            testingNoticeBubble=true;
            var count=unread;
            var sounds=countdownSoundRequests;
            PaintTimer();PaintTimer();
            Need(countdownSoundRequests==sounds+1,"one short timer chime");
            Need(IsVisible&&unread==count+1&&unreadBell!.IsVisible,"Timer must wake and notify once");
            Need(bubbleSubtitle?.Text=="Время вышло","Timer bubble must show its own text");
            MarkRead();watch.Set(5);alarm=false;isBreak=false;
            lastChimeUtc=default;
            focusClock.Set(0);focusClock.Toggle();
            DriveAutoHide(DateTime.UtcNow.AddMinutes(1),false,false);
            UpdateFocus();UpdateFocus();
            Need(countdownSoundRequests==sounds+2,"one short focus chime");
            Need(IsVisible&&unread==1&&bubbleSubtitle?.Text=="Пора сделать перерыв","Focus completion should show the next action once");
            Need(isBreak&&!focusClock.Running&&focusClock.Display=="05:00","Break waits for manual start");
            MarkRead();lastChimeUtc=default;focusClock.Set(0);focusClock.Toggle(); UpdateFocus();UpdateFocus();
            Need(countdownSoundRequests==sounds+3,"one short break chime");
            Need(unread==1&&bubbleSubtitle?.Text=="Можно снова начать работу","Break completion should show the next action once");
            Need(!isBreak&&!focusClock.Running&&focusClock.Display=="25:00","Work waits for manual start");
            MarkRead();lastChimeUtc=default;layout=layout with{CountdownSound=false,NoticeBubble=false};
            watch.Set(0);watch.Toggle();PaintTimer();
            Need(countdownSoundRequests==sounds+3&&unread==1&&noticeBubbleWindow is {IsVisible:false},
                "Sound and pop-up can be disabled independently of the bell");
        }finally{
            testingNoticeBubble=false;MarkRead();RevealIsland();watch.Set(5);alarm=false;
            focusClock.Set(25);isBreak=false;focusReady=false;
            layout=savedLayout;look=savedLook;playing=savedPlaying;track=savedTrack;PaintMorph();PaintTimer();
        }
        void NeedsFocusDisplay(){
            // Compact text must be present even when the separate widget was never opened.
            Need(identity.Text.Contains(focusClock.Display)||compactStats!.Text.Contains(focusClock.Display),"Focus missing from compact capsule");
            var formatted=new System.Windows.Media.FormattedText(identity.Text,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
              new System.Windows.Media.Typeface(identity.FontFamily,identity.FontStyle,identity.FontWeight,identity.FontStretch),
              identity.FontSize,identity.Foreground,System.Windows.Media.VisualTreeHelper.GetDpi(this).PixelsPerDip);
            Need(formatted.Width<=identity.ActualWidth+1,$"Smallest capsule trims countdown: {formatted.Width} > {identity.ActualWidth}");
        }
    }
}
