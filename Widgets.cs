using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

sealed partial class Island {
    readonly Countdown focusClock=new();
    bool isBreak, focusReady;
    TextBlock? focusFace,clockFace,healthFace;
    Button? focusGo;
    Window? focusWindow,filesWindow,clocksWindow,healthWindow;
    static string FilesPath => Path.Combine(StudioDir,"pinned-files.json");
    List<string> pinned=new();
    bool pinsRead;
    static bool IsPinnedFile(string? p) {
        if(string.IsNullOrWhiteSpace(p)||p.Length>1024||p.StartsWith(@"\\")||!Path.IsPathFullyQualified(p))return false;
        var ext=Path.GetExtension(p).ToLowerInvariant();
        return ext is ".pdf" or ".txt" or ".md" or ".csv" or ".docx" or ".xlsx" or ".pptx" or ".jpg" or ".jpeg" or ".png" or ".webp" or ".mp4" or ".mp3" or ".wav";
    }
    void ReadPins(){
        if(pinsRead)return;pinsRead=true;
        if(test)return;
        try{if(new FileInfo(FilesPath).Length>25_000)return;
            pinned=(JsonSerializer.Deserialize<List<string>>(File.ReadAllText(FilesPath))??new()).Where(IsPinnedFile).Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToList();
        }catch{}
    }
    bool SavePins(){
        if(test)return true;
        try{
            Directory.CreateDirectory(StudioDir);
            var tmp=FilesPath+".new";File.WriteAllText(tmp,JsonSerializer.Serialize(pinned));File.Move(tmp,FilesPath,true);return true;
        }catch{return false;}
    }
    void EnsureFocus(){if(!focusReady){focusClock.Set(25);focusReady=true;EnsureFocusMusic();}}
    void AdvanceFocus(){
        EnsureFocus();StopFocusMusic();isBreak=!isBreak;focusClock.Set(isBreak?5:25);
    }
    void OpenFocus(){
        if(focusWindow is {IsVisible:true}){focusWindow.Activate();return;}
        EnsureFocus();
        var w=WidgetWindow("Фокус",295);w.SizeToContent=SizeToContent.Height;focusWindow=w;
        var p=new StackPanel{Margin=new Thickness(16)};
        p.Children.Add(ST("ФОКУС   /   25 МИН · ПАУЗА 5 МИН",12,true));
        focusFace=ST("",25,true);focusFace.FontFamily=new System.Windows.Media.FontFamily("Consolas");focusFace.Margin=new Thickness(0,7,0,0);p.Children.Add(focusFace);
        var row=new WrapPanel{Margin=new Thickness(0,11,0,4)};
        focusGo=SB("Старт",()=>{focusClock.Toggle();UpdateFocus();});row.Children.Add(focusGo);
        row.Children.Add(SB("Сброс",()=>{focusClock.Reset();UpdateFocus();}));
        row.Children.Add(SB("Сменить этап",()=>{AdvanceFocus();UpdateFocus();}));
        p.Children.Add(row);p.Children.Add(ST("Следующий этап запускается вручную.",11));p.Children.Add(FocusMusicShortcut());
        w.Content=p;w.Closed+=(_,_)=>{focusWindow=null;focusFace=null;focusGo=null;focusMusicShortcutStatus=null;focusMusicShortcutActivity=null;};UpdateFocus();w.Show();
    }
    void UpdateFocus(){
        if(!focusReady)return;
        if(focusClock.Running&&focusClock.Remaining==TimeSpan.Zero){
            var finished=isBreak?"Можно снова начать работу":"Пора сделать перерыв";
            AdvanceFocus();EndCountdown("Фокус",finished);
        }
        if(focusFace!=null)focusFace.Text=PulseLocale.T(isBreak?"Отдых":"Работа")+"  "+focusClock.Display;
        if(focusGo!=null)focusGo.Content=PulseLocale.T(focusClock.Running?"Пауза":"Старт");UpdateFocusMusic();
    }
    void OpenFiles(){
        if(filesWindow is {IsVisible:true}){filesWindow.Activate();return;}
        ReadPins();
        var w=PulseWindow("Файлы",350,240,350,180,false); w.SizeToContent=SizeToContent.Height; w.MaxHeight=410;filesWindow=w;
        var p=new StackPanel{Margin=new Thickness(16)};
        p.Children.Add(ST("ПРИКРЕПЛЁННЫЕ ФАЙЛЫ",13,true));
        var emptyNotice=ST("Файлов пока нет. Нажми «Добавить файл», чтобы закрепить ссылку.",12);
        emptyNotice.Name="FilesEmptyNotice";emptyNotice.Margin=new Thickness(0,10,0,12);p.Children.Add(emptyNotice);
        var rows=new ListBox{Name="PinnedFileRows",MaxHeight=176,Padding=new Thickness(0),BorderThickness=new Thickness(0),Background=System.Windows.Media.Brushes.Transparent,Margin=new Thickness(0,7,0,9)};
        rows.SetResourceReference(StyleProperty,"Pulse.GlassFiles");
        System.Windows.Automation.AutomationProperties.SetName(rows,PulseLocale.T("Закреплённые файлы"));
        p.Children.Add(rows);
        var status=ST("До 12 ссылок. Оригиналы не копируются и не удаляются.",11);
        void Render(){
                        var selected=Selected();
            rows.Items.Clear();
            foreach(var file in pinned){
                var name=ST(Path.GetFileName(file),12,true);name.TextWrapping=TextWrapping.NoWrap;name.TextTrimming=TextTrimming.CharacterEllipsis;
                var item=new ListBoxItem{Content=name,ToolTip=file,Tag=file};
                System.Windows.Automation.AutomationProperties.SetName(item,name.Text);
                rows.Items.Add(item);
                if(file==selected)rows.SelectedItem=item;
            }
            rows.Visibility=rows.Items.Count==0?Visibility.Collapsed:Visibility.Visible;
            emptyNotice.Visibility=rows.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
        }
        string? Selected()=> (rows.SelectedItem as ListBoxItem)?.Tag as string;
        void OpenSelected(){
            var chosen=Selected();
            if(!IsPinnedFile(chosen)||!File.Exists(chosen)){status.Text=PulseLocale.T("Сначала выбери доступный файл из списка.");return;}
            try{Process.Start(new ProcessStartInfo(chosen!){UseShellExecute=true});}
            catch{status.Text=PulseLocale.T("Windows не смогла открыть этот файл.");}
        }
        rows.MouseDoubleClick+=(_,_)=>OpenSelected();
        var actions=new WrapPanel();
        actions.Children.Add(SB("Добавить файл",()=>{
            var d=new OpenFileDialog{Title=PulseLocale.T("Файл для быстрого доступа"),Filter=PulseLocale.T("Документы и медиа")+"|*.pdf;*.txt;*.md;*.csv;*.docx;*.xlsx;*.pptx;*.jpg;*.jpeg;*.png;*.webp;*.mp4;*.mp3;*.wav",CheckFileExists=true,Multiselect=true};
            if(d.ShowDialog(w)!=true)return;
            foreach(var f in d.FileNames)if(pinned.Count<12&&IsPinnedFile(f)&&!pinned.Contains(f,StringComparer.OrdinalIgnoreCase))pinned.Add(f);
            Render();status.Text=SavePins()?PulseLocale.Format("Ссылок: {0} из 12.",pinned.Count):PulseLocale.T("Не удалось сохранить список.");
        }));
        var openButton=SB("Открыть",OpenSelected); actions.Children.Add(openButton);
        var detachButton=SB("Открепить",()=>{
            if(Selected() is string item){pinned.Remove(item);Render();status.Text=PulseLocale.T(SavePins()?"Убрана только ссылка.":"Не удалось сохранить список.");}
        }); actions.Children.Add(detachButton); openButton.IsEnabled=false;detachButton.IsEnabled=false;rows.SelectionChanged+=(_,_)=>openButton.IsEnabled=detachButton.IsEnabled=rows.SelectedItem!=null;
        p.Children.Add(actions);p.Children.Add(status);Render();w.Content=p;w.Closed+=(_,_)=>filesWindow=null;w.Show();
    }
    static string ClockString(DateTimeOffset utc,string zone,string title){
        try{var local=TimeZoneInfo.ConvertTime(utc,TimeZoneInfo.FindSystemTimeZoneById(zone));return PulseLocale.T(title).TrimEnd()+"    "+local.ToString("t",PulseLocale.Culture)+"   "+local.ToString("d",PulseLocale.Culture);}
        catch{return PulseLocale.T(title).TrimEnd()+"    —";}
    }
    void OpenClocks(){
        if(clocksWindow is {IsVisible:true}){clocksWindow.Activate();return;}
        var w=PulseWindow("Мировые часы",390,258,350,235,true);clocksWindow=w;
        var p=new StackPanel{Margin=new Thickness(16)};
        p.Children.Add(ST("МИРОВЫЕ ЧАСЫ",13,true));
        clockFace=ST("",16,true);clockFace.Margin=new Thickness(0,9,0,0);clockFace.FontFamily=new System.Windows.Media.FontFamily("Consolas");p.Children.Add(clockFace);
        w.Content=p;w.Closed+=(_,_)=>{clocksWindow=null;clockFace=null;};WriteClocks();w.Show();
    }
    void WriteClocks(){
        if(clockFace==null)return;
        var utc=DateTimeOffset.UtcNow;
        clockFace.Text=ClockString(utc,"West Asia Standard Time","Петропавловск ")+"\n"+
           ClockString(utc,"GMT Standard Time","Лондон       ")+"\n"+
           ClockString(utc,"Eastern Standard Time","Нью-Йорк     ")+"\n"+
           ClockString(utc,"Arabian Standard Time","Дубай        ");
    }
    static (long Rx,long Tx,int Count) NetCounters(){
        long rx=0,tx=0;int n=0;
        try{
            foreach(var card in NetworkInterface.GetAllNetworkInterfaces().Where(c=>c.OperationalStatus==OperationalStatus.Up&&c.NetworkInterfaceType!=NetworkInterfaceType.Loopback&&c.NetworkInterfaceType!=NetworkInterfaceType.Tunnel)){
                try{var s=card.GetIPStatistics();rx+=s.BytesReceived;tx+=s.BytesSent;n++;}catch{}
            }
        }catch{}
        return(rx,tx,n);
    }
    DateTime healthCheck;
    (long Rx,long Tx,int Count) lastNet;
    void OpenHealth(){
        if(healthWindow is {IsVisible:true}){healthWindow.Activate();return;}
        var w=WidgetWindow("Сеть и диск",271);healthWindow=w;
        var p=new StackPanel{Margin=new Thickness(16)};
        p.Children.Add(ST("СЕТЬ И СИСТЕМНЫЙ ДИСК",13,true));
        healthFace=ST("",15,true);healthFace.Margin=new Thickness(0,9,0,0);p.Children.Add(healthFace);
        var foot=ST("Общий трафик активных адаптеров. Без IP и адресов.",11);foot.Margin=new Thickness(0,11,0,0);p.Children.Add(foot);
        healthCheck=default;lastNet=default;
        w.Content=p;w.Closed+=(_,_)=>{healthWindow=null;healthFace=null;};WriteHealth();w.Show();
    }
    void WriteHealth(){
        if(healthFace==null)return;
        var now=DateTime.UtcNow;var delta=(now-healthCheck).TotalSeconds;
        if(delta<1.0)return;
        var cur=NetCounters();
        var net=cur.Count==0?PulseLocale.T("Нет активных адаптеров"):lastNet.Count!=cur.Count||delta>8||cur.Rx<lastNet.Rx||cur.Tx<lastNet.Tx?PulseLocale.T("Снимаю первый замер…"):PulseLocale.Format("↓ {0:F1} КиБ/с     ↑ {1:F1} КиБ/с",(cur.Rx-lastNet.Rx)/delta/1024,(cur.Tx-lastNet.Tx)/delta/1024);
        healthCheck=now;lastNet=cur;
        var space=PulseLocale.T("Системный диск: нет данных");
        try{var disk=new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
            if(disk.IsReady)space=PulseLocale.Format("{0}  свободно {1:F1} из {2:F1} ГиБ",disk.Name,disk.AvailableFreeSpace/1073741824.0,disk.TotalSize/1073741824.0);
        }catch{}
        var up=TimeSpan.FromMilliseconds(Environment.TickCount64);
        healthFace.Text=PulseLocale.Format("{0}\n\n{1}\nWindows работает {2} д {3} ч",net,space,up.Days,up.Hours);
    }
    void VerifyNewWidgets(){
        EnsureFocus();
        if(focusClock.Display!="25:00")throw new InvalidDataException("focus 25 minutes");
        AdvanceFocus();if(focusClock.Display!="05:00")throw new InvalidDataException("focus 5 minute break");AdvanceFocus();
        if(IsPinnedFile(@"C:\example\run.ps1")||IsPinnedFile(@"\\server\share\sample.pdf")||!IsPinnedFile(@"C:\example\manual.pdf"))throw new InvalidDataException("file type filters");
        if(ClockString(new DateTimeOffset(2026,7,1,15,0,0,TimeSpan.Zero),"Eastern Standard Time","NY").Contains("—")||!ClockString(new DateTimeOffset(2026,7,1,15,0,0,TimeSpan.Zero),"Eastern Standard Time","NY").Contains("11:00"))throw new InvalidDataException("clock conversion");
        _=NetCounters();
    }
}
