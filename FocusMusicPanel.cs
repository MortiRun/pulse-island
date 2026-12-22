using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;



sealed partial class Island {
    FocusMusicPrefs focusMusicPrefs=new();
    bool focusMusicLoaded;
    FocusMusicPlayback? focusAudio;
    readonly FocusIntensity focusIntensity=new();
    long focusActivitySample;
    Window? focusMusicOptions;
    Action? RefreshFocusLocale;
    TextBlock? focusMusicShortcutStatus,focusMusicPanelStatus;
    ProgressBar? focusMusicActivity,focusMusicShortcutActivity;
    static string FocusMusicSettingsFile=>Path.Combine(StudioDir,"focus-music.json");
    static string FocusMusicCache=>Path.Combine(StudioDir,"FocusMusic");
    [StructLayout(LayoutKind.Sequential)]
    struct FocusLastInput {public uint Size,Tick;}
    [DllImport("user32.dll")]
    [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool GetLastInputInfo(ref FocusLastInput info);
    static double SystemIdleSeconds(){
        // Reads the OS timestamp of the most recent input, not the input itself.
        // Unsigned subtraction also handles the Windows 32-bit tick rollover.
        try{
            var i=new FocusLastInput{Size=(uint)Marshal.SizeOf<FocusLastInput>()};
            if(GetLastInputInfo(ref i))return Math.Min(120,unchecked((uint)Environment.TickCount-i.Tick)/1000d);
        }catch{}
        return 120;
    }
    void EnsureFocusMusic(){
        if(focusMusicLoaded)return;focusMusicLoaded=true;
        Closed+=(_,_)=>StopFocusMusic();
        if(test)return;
        try{
            if(new FileInfo(FocusMusicSettingsFile).Length>20000)return;
            var loaded=JsonSerializer.Deserialize<FocusMusicPrefs>(File.ReadAllText(FocusMusicSettingsFile));
            if(loaded!=null)focusMusicPrefs=loaded with {
                Volume=Math.Clamp(loaded.Volume,0,100),
                Tracks=(loaded.Tracks??[]).Where(ValidTrackSyntax).Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToArray()
            };
        }catch{}
    }
    static bool ValidTrackSyntax(string? path){
        if(string.IsNullOrWhiteSpace(path)||path.Length<4||path.Length>1024||!char.IsAsciiLetter(path[0])||path[1]!=':'||path[2]!='\\')return false;
        try{return Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".wav";}catch{return false;}
    }
    bool SaveFocusMusic(){
        if(test)return true;
        try{
            Directory.CreateDirectory(StudioDir);var temp=FocusMusicSettingsFile+".new";
            File.WriteAllText(temp,JsonSerializer.Serialize(focusMusicPrefs));File.Move(temp,FocusMusicSettingsFile,true);return true;
        }catch{return false;}
    }
    void StopFocusMusic(){
        focusAudio?.Dispose();focusAudio=null;focusActivitySample=0;focusIntensity.Tick(false,0,0);
    }
    void UpdateFocusMusic(){
        EnsureFocusMusic();
        bool working=focusClock.Running&&!isBreak&&focusClock.Remaining>TimeSpan.Zero;
        if(!working||!focusMusicPrefs.Enabled||test){StopFocusMusic();WriteFocusMusicStatus();return;}
        if(focusAudio==null){
            focusAudio=new();focusAudio.Mix(focusMusicPrefs.Volume/100d,0,focusMusicPrefs.Adaptive);
            focusAudio.Start(FocusMusicCache,focusMusicPrefs.SelectedTracks());
        }
        long now=Stopwatch.GetTimestamp();
        double elapsed=focusActivitySample==0?.25:Stopwatch.GetElapsedTime(focusActivitySample,now).TotalSeconds;
        focusActivitySample=now;
        var level=focusIntensity.Tick(true,focusMusicPrefs.Adaptive?SystemIdleSeconds():120,elapsed);
        focusAudio.Mix(focusMusicPrefs.Volume/100d,level,focusMusicPrefs.Adaptive);
        WriteFocusMusicStatus();
    }
    void WriteFocusMusicStatus(){
        if(focusMusicShortcutStatus==null&&focusMusicPanelStatus==null&&focusMusicActivity==null)return;
        string msg=!focusMusicPrefs.Enabled?PulseLocale.T("Музыка выключена"):(focusAudio?.Status??FocusMusicPlayback.PlaybackStatus.Silent) switch {
            FocusMusicPlayback.PlaybackStatus.Loading=>PulseLocale.T("Загрузка композиции…"),
            FocusMusicPlayback.PlaybackStatus.BuiltIn=>focusAudio!.CustomFallback?PulseLocale.T("Файлы недоступны. Играет встроенная композиция."):PulseLocale.T("Встроенная композиция играет"),
            FocusMusicPlayback.PlaybackStatus.Custom=>PulseLocale.T("Играет своя композиция"),
            FocusMusicPlayback.PlaybackStatus.Unavailable=>PulseLocale.T("Не удалось воспроизвести музыку"),
            _=>PulseLocale.T("Ожидание начала фокуса")
        };
        if((focusAudio?.Status is FocusMusicPlayback.PlaybackStatus.BuiltIn or FocusMusicPlayback.PlaybackStatus.Custom)&&focusMusicPrefs.Adaptive)msg+=" · "+PulseLocale.Format("Ритм: {0}%",(int)Math.Round(focusIntensity.Level*100));
        if(focusMusicShortcutStatus!=null)focusMusicShortcutStatus.Text=msg;
        if(focusMusicPanelStatus!=null)focusMusicPanelStatus.Text=msg;
        double activity=focusMusicPrefs.Adaptive?focusIntensity.Level*100:0;
        if(focusMusicActivity!=null)focusMusicActivity.Value=activity;
        if(focusMusicShortcutActivity!=null)focusMusicShortcutActivity.Value=activity;
    }
    FrameworkElement FocusMusicShortcut(){
        var p=new StackPanel{Margin=new Thickness(0,8,0,0)};
        var open=SB(PulseLocale.T("Фоновая музыка"),OpenFocusMusicOptions);
        open.ToolTip=PulseLocale.T("Нажми для настройки фоновой музыки");p.Children.Add(open);
        focusMusicShortcutStatus=ST("",11);p.Children.Add(focusMusicShortcutStatus);focusMusicShortcutActivity=Bar();focusMusicShortcutActivity.Margin=new Thickness(0,6,0,0);p.Children.Add(focusMusicShortcutActivity);WriteFocusMusicStatus();
        return p;
    }
    void OpenFocusMusicOptions(){
        if(focusMusicOptions is {IsVisible:true}){focusMusicOptions.Activate();return;}
        EnsureFocus();
        var w=PulseWindow(PulseLocale.T("Фоновая музыка"),390,390,350,300,false);focusMusicOptions=w;w.SizeToContent=SizeToContent.Height;w.MaxHeight=Math.Max(420,SystemParameters.WorkArea.Height-40);
        var p=new StackPanel{Margin=new Thickness(16)};
        var enabled=new CheckBox{Content=PulseLocale.T("Музыка во время работы"),IsChecked=focusMusicPrefs.Enabled,Margin=new Thickness(0,0,0,9)};
        Tone(enabled,System.Windows.Controls.Control.ForegroundProperty,Ink);p.Children.Add(enabled);
        var adaptive=new CheckBox{Content=PulseLocale.T("Адаптивная динамика"),IsChecked=focusMusicPrefs.Adaptive,Margin=new Thickness(0,0,0,8)};
        Tone(adaptive,System.Windows.Controls.Control.ForegroundProperty,Ink);p.Children.Add(adaptive);
        p.Children.Add(ST(PulseLocale.T("Громкость нарастает мягко. Ритм усиливается при продолжительной работе; одиночное нажатие почти не влияет."),11));
        var activity=focusMusicActivity=Bar();activity.Margin=new Thickness(0,6,0,10);p.Children.Add(activity);
        var volumeRow=new DockPanel{Margin=new Thickness(0,0,0,10)};
        var volumeText=ST("",12,true);DockPanel.SetDock(volumeText,Dock.Right);volumeRow.Children.Add(volumeText);
        var v=new Slider{Minimum=0,Maximum=100,Value=focusMusicPrefs.Volume,TickFrequency=5,Margin=new Thickness(0,0,12,0)};
        v.ToolTip=PulseLocale.T("Громкость");System.Windows.Automation.AutomationProperties.SetName(v,PulseLocale.T("Громкость"));volumeRow.Children.Add(v);
        p.Children.Add(ST(PulseLocale.T("Громкость"),12,true));p.Children.Add(volumeRow);
        p.Children.Add(ST("Источник музыки",12,true));var source=new ComboBox{ItemsSource=new[]{"Встроенная композиция","Свои композиции"},SelectedIndex=focusMusicPrefs.BuiltInSelected()?0:1,MinHeight=32,Margin=new Thickness(0,5,0,8)};LocalizeChoices(source);p.Children.Add(source);
        var selection=ST("",13,true);selection.TextWrapping=TextWrapping.Wrap;p.Children.Add(selection);
        var detail=ST(PulseLocale.T("В своих треках при активности усиливаются бас и ударные. Другой бит не добавляется."),11);detail.Margin=new Thickness(0,5,0,3);p.Children.Add(detail);
        var row=new WrapPanel{Margin=new Thickness(0,7,0,4)};
        var feedback=ST(PulseLocale.T("До 12 локальных композиций."),11);
        void Refresh(){
            volumeText.Text=focusMusicPrefs.Volume.ToString()+"%";
            var playlist=focusMusicPrefs.Tracks??[];
            selection.Text=playlist.Length==0?PulseLocale.T("Встроенная композиция"):PulseLocale.T("Сохранённые композиции")+" ("+playlist.Length.ToString()+"): "+string.Join(", ",playlist.Take(2).Select(x=>Path.GetFileName(x)))+(playlist.Length>2?" …":"");
            selection.ToolTip=playlist.Length==0?null:string.Join("\n",playlist.Select(x=>Path.GetFileName(x)));
        }
        void Store(bool restart){
            if(!SaveFocusMusic())feedback.Text=PulseLocale.T("Не удалось сохранить настройки музыки.");
            if(restart)StopFocusMusic();
            UpdateFocusMusic();Refresh();
        }
        bool switching=false;
        source.SelectionChanged+=(_,_)=>{if(switching||source.SelectedIndex<0)return;if(source.SelectedIndex==1&&(focusMusicPrefs.Tracks?.Length??0)==0){feedback.Text=PulseLocale.T("Выбери MP3 или WAV на этом компьютере.");switching=true;source.SelectedIndex=0;switching=false;return;}focusMusicPrefs=focusMusicPrefs with{UseBuiltIn=source.SelectedIndex==0};Store(true);};
        enabled.Click+=(_,_)=>{focusMusicPrefs=focusMusicPrefs with{Enabled=enabled.IsChecked==true};Store(true);};
        adaptive.Click+=(_,_)=>{focusMusicPrefs=focusMusicPrefs with{Adaptive=adaptive.IsChecked==true};Store(false);};
        v.ValueChanged+=(_,_)=>{focusMusicPrefs=focusMusicPrefs with{Volume=(int)Math.Round(v.Value)};Store(false);};
        row.Children.Add(SB(PulseLocale.T("Выбрать MP3 / WAV"),()=>{
            var dialog=new OpenFileDialog{Title=PulseLocale.T("Выбери композиции для фокуса"),Filter=PulseLocale.T("Аудио (*.mp3;*.wav)")+"|*.mp3;*.wav",CheckFileExists=true,Multiselect=true};
            if(dialog.ShowDialog(w)!=true)return;
            var files=dialog.FileNames.Select(LocalAlarmFile).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToArray();
            if(files.Length==0){feedback.Text=PulseLocale.T("Выбери MP3 или WAV на этом компьютере.");return;}
            focusMusicPrefs=focusMusicPrefs with{Tracks=files,UseBuiltIn=false};switching=true;source.SelectedIndex=1;switching=false;feedback.Text=PulseLocale.T("До 12 локальных композиций.");Store(true);
        }));
        row.Children.Add(SB(PulseLocale.T("Очистить список"),()=>{focusMusicPrefs=focusMusicPrefs with{Tracks=[],UseBuiltIn=true};switching=true;source.SelectedIndex=0;switching=false;feedback.Text=PulseLocale.T("До 12 локальных композиций.");Store(true);}));
        p.Children.Add(row);p.Children.Add(feedback);
        focusMusicPanelStatus=ST("",12,true);focusMusicPanelStatus.Margin=new Thickness(0,12,0,0);p.Children.Add(focusMusicPanelStatus);
        w.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};w.Closed+=(_,_)=>{focusMusicOptions=null;focusMusicPanelStatus=null;focusMusicActivity=null;RefreshFocusLocale=null;};
        RefreshFocusLocale=Refresh;Refresh();WriteFocusMusicStatus();w.Show();
    }
}