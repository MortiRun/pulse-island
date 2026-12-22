using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

sealed partial class Island {
    const int AlarmClipSeconds=8;
    Window? alarmOptions;
    CheckBox? alarmEnable;
    MenuItem? countdownEnableMenu;
    bool testingAlarmPlayback;

    void SetCountdownEnabled(bool enabled){
        layout=layout with{CountdownSound=enabled};
        if(alarmEnable!=null)alarmEnable.IsChecked=enabled;
        if(countdownEnableMenu!=null)countdownEnableMenu.IsChecked=enabled;
        if(!enabled)StopAlarmAudio();
        SaveLayout();
    }
    MediaPlayer? alarmMedia;
    DispatcherTimer? alarmCutoff;
    int customAlarmOpens,builtInAlarmPlays;

    static string? LocalAlarmFile(string? value){
        if(string.IsNullOrWhiteSpace(value)||value.Length>1024||value.Length<4||
           !char.IsAsciiLetter(value[0])||value[1]!=':'||value[2]!='\\')return null;
        try{
            var full=Path.GetFullPath(value);
            var ext=Path.GetExtension(full);
            if(!ext.Equals(".wav",StringComparison.OrdinalIgnoreCase)&&!ext.Equals(".mp3",StringComparison.OrdinalIgnoreCase))return null;
            var drive=new DriveInfo(Path.GetPathRoot(full)!);
            if((drive.DriveType is not (DriveType.Fixed or DriveType.Removable))||!File.Exists(full))return null;
            return full;
        }catch{return null;}
    }

    void OpenAlarmOptions(){
        if(alarmOptions is {IsVisible:true}){alarmOptions.Activate();return;}
        var w=PulseWindow("Звук таймера и фокуса",368,218,340,196,false);
        alarmOptions=w;w.SizeToContent=SizeToContent.Height;
        var panel=new StackPanel{Margin=new Thickness(16)};
        var enable=alarmEnable=new CheckBox{Content=PulseLocale.T("Сигнал по окончании"),IsChecked=layout.CountdownSound,Margin=new Thickness(0,0,0,9)};
        Tone(enable,System.Windows.Controls.Control.ForegroundProperty,Ink);
        enable.Click+=(_,_)=>SetCountdownEnabled(enable.IsChecked==true);
        panel.Children.Add(enable);
        var selection=ST("",13,true);selection.TextTrimming=TextTrimming.CharacterEllipsis;selection.TextWrapping=TextWrapping.NoWrap;
        panel.Children.Add(selection);
        var status=ST("Первые 8 секунд файла. Музыку в плеере не останавливает.",11);
        status.Margin=new Thickness(0,6,0,0);
        void Refresh(){
            selection.Text=layout.CountdownTrack==null?PulseLocale.T("Встроенный сигнал"):Path.GetFileName(layout.CountdownTrack);
        }
        var row=new WrapPanel{Margin=new Thickness(0,9,0,6)};
        row.Children.Add(SB("Выбрать MP3 / WAV",()=>{
            var picker=new OpenFileDialog{Title=PulseLocale.T("Выбери звук таймера"),Filter=PulseLocale.T("Звук (*.mp3;*.wav)")+"|*.mp3;*.wav",CheckFileExists=true,Multiselect=false};
            if(picker.ShowDialog(w)!=true)return;
            if(LocalAlarmFile(picker.FileName) is not string path){status.Text=PulseLocale.T("Выбери MP3 или WAV на этом компьютере.");return;}
            StopAlarmAudio();layout=layout with{CountdownTrack=path};SaveLayout();Refresh();
            status.Text=PulseLocale.T("Файл выбран. Нажми «Прослушать», чтобы проверить звук.");
        }));
        row.Children.Add(SB("Прослушать",()=>StartSelectedAlarm(true,msg=>status.Text=PulseLocale.T(msg))));
        row.Children.Add(SB("Стоп",()=>{StopAlarmAudio();status.Text=PulseLocale.T("Прослушивание остановлено.");}));
        row.Children.Add(SB("Встроенный",()=>{
            StopAlarmAudio();layout=layout with{CountdownTrack=null};SaveLayout();Refresh();status.Text=PulseLocale.T("Выбран встроенный сигнал.");
        }));
        panel.Children.Add(row);panel.Children.Add(status);
        w.Content=panel;w.Closed+=(_,_)=>{alarmOptions=null;alarmEnable=null;if(alarmPreview)StopAlarmAudio();};Refresh();w.Show();
    }

    bool alarmPreview;
    void StopAlarmAudio(){
        alarmCutoff?.Stop();alarmCutoff=null;
        var player=alarmMedia;alarmMedia=null;alarmPreview=false;
        player?.Close();
        countdownChime?.Stop();
    }

    void PlayBuiltInAlarm(bool preview){
        builtInAlarmPlays++;
        if(test&&Environment.GetEnvironmentVariable("PULSE_TEST_PLAY_COUNTDOWN_SOUND")!="1")return;
        try{
            alarmPreview=preview;
            countdownChime??=new System.Media.SoundPlayer(BuildCountdownChime());
            countdownChime.Play();
        }catch{ System.Media.SystemSounds.Exclamation.Play(); }
    }

    void StartSelectedAlarm(bool preview,Action<string>? status=null){
        StopAlarmAudio();
        var custom=layout.CountdownTrack;
        void Fallback(){
            status?.Invoke("Файл недоступен или не читается. Используется встроенный сигнал.");
            if(preview||layout.CountdownSound)PlayBuiltInAlarm(preview);
        }
        if(LocalAlarmFile(custom) is not string file){
            if(custom is not null)Fallback();
            else {status?.Invoke("Встроенный сигнал.");PlayBuiltInAlarm(preview);}
            return;
        }
        var player=new MediaPlayer{Volume=.7,IsMuted=test};
        alarmMedia=player;alarmPreview=preview;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
        alarmCutoff=timer;bool opened=false;
        void Fail(){
            if(alarmMedia!=player)return;
            StopAlarmAudio();Fallback();
        }
        timer.Tick+=(_,_)=>{
            if(alarmMedia!=player){timer.Stop();return;}
            if(!opened){Fail();return;}
            StopAlarmAudio();status?.Invoke("Прослушивание завершено.");
        };
        player.MediaFailed+=(_,_)=>Fail();
        player.MediaEnded+=(_,_)=>{
            if(alarmMedia!=player)return;
            StopAlarmAudio();status?.Invoke("Прослушивание завершено.");
        };
        player.MediaOpened+=(_,_)=>{
            if(alarmMedia!=player)return;
            if(!player.HasAudio){Fail();return;}
            opened=true;customAlarmOpens++;
            timer.Stop();timer.Interval=TimeSpan.FromSeconds(AlarmClipSeconds);timer.Start();
            player.Play();status?.Invoke("Играет выбранный файл.");
        };
        try{timer.Start();player.Open(new Uri(file,UriKind.Absolute));}
        catch{Fail();}
    }
}
