#if COMPANIONQA
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Globalization;
sealed partial class Island {
    internal static void RunFullLocaleQa(string dir,string language){
        Directory.CreateDirectory(dir);QaStudioDir=Path.GetFullPath(dir);
        try{
            Environment.SetEnvironmentVariable("PULSE_TEST_NO_COMPANIONS","1");
            if(!PulseLocale.SetLanguage(language))throw new InvalidDataException("Language selection failed");
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var w=new Island(true);w.suppressAutomaticVerify=true;w.Opacity=0;
            void Need(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
            static IEnumerable<DependencyObject> Walk(DependencyObject x){
                var visited=new HashSet<DependencyObject>();
                IEnumerable<DependencyObject> Visit(DependencyObject item){
                    if(!visited.Add(item))yield break;
                    yield return item;
                    foreach(var o in LogicalTreeHelper.GetChildren(item).OfType<DependencyObject>())
                        foreach(var y in Visit(o))yield return y;
                    if(item is Visual)for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)
                        foreach(var y in Visit(VisualTreeHelper.GetChild(item,i)))yield return y;
                }
                return Visit(x);
            }
            var findings=new List<string>();var allCaptions=new List<string>();
            void Scan(DependencyObject root,string panel,string? overrideLanguage=null){
                foreach(var x in Walk(root)){
                    var values=new List<string?>();
                    if(x is TextBlock t)values.Add(t.Text);if(x is Window win)values.Add(win.Title);
                    if(x is ContentControl c&&c.Content is string label)values.Add(label);
                    if(x is HeaderedContentControl h&&h.Header is string header)values.Add(header);
                    if(x is FrameworkElement f){values.Add(f.ToolTip as string);values.Add(System.Windows.Automation.AutomationProperties.GetName(f));}
                    foreach(var value in values.Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct()){
                        allCaptions.Add(panel+"|"+value);
                        if((overrideLanguage??language)=="en"&&value is not ("Русский" or "Қазақша" or "External sender · Настройки")&&System.Text.RegularExpressions.Regex.IsMatch(value!,@"[\p{IsCyrillic}]"))
                            findings.Add(panel+"|"+value);
                    }
                }
            }
            static bool Has(DependencyObject root,string text)=>Walk(root).OfType<TextBlock>().Any(x=>x.Text==text)||Walk(root).OfType<ContentControl>().Any(x=>Equals(x.Content,text));
            new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();
            w.Show();
            var labels=w.ContextMenu.Items.OfType<MenuItem>().Select(x=>x.Header as string).ToArray();
            Need(labels.SequenceEqual(new[]{PulseLocale.T("Настройки…"),PulseLocale.T("Развернуть / свернуть"),PulseLocale.T("Закрыть Pulse Island")}),"localized real context menu failed");
            void Check(Action open,Func<Window?> get,string expected){
                open();var panel=get()??throw new InvalidDataException("window missing "+expected);panel.UpdateLayout();
                Need(panel.Title.EndsWith(PulseLocale.T(expected))||Has(panel,PulseLocale.T(expected)),"missing localized "+expected);
                Scan(panel,expected);panel.Close();
            }
            w.OpenSettingsHub();var hub=w.settingsHub!;hub.UpdateLayout();Scan(hub,"settings appearance");
            var root=(Grid)hub.Content;var nav=(Grid)root.Children[0];
            nav.Children.OfType<Button>().Last().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));hub.UpdateLayout();Scan(hub,"settings features");
            foreach(var row in Walk(hub).OfType<StackPanel>().Where(x=>x.Tag is MenuItem).ToArray()){
                if(row.Children.OfType<StackPanel>().FirstOrDefault() is StackPanel sub&&sub.Visibility==Visibility.Collapsed&&row.Children.OfType<Button>().FirstOrDefault() is Button expand){expand.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));hub.UpdateLayout();}
            }
            Scan(hub,"settings expanded groups");hub.Close();
            Check(w.OpenStudio,()=>w.settingsPanel,"Студия");
            Check(w.OpenLayout,()=>w.layoutWindow,"Размер и значки");
            Check(w.OpenCollection,()=>w.collectionWindow,"Коллекции Pulse");
            Check(w.OpenMascotDesigner,()=>w.mascotDesigner,"Персонажи Pulse");
            Check(w.OpenStopwatch,()=>w.stopwatchWindow,"Секундомер");
            w.OpenCalendar();var cal=Walk(w.calendarWindow!).OfType<System.Windows.Controls.Calendar>().First();Need(cal.Language.IetfLanguageTag.StartsWith(language,StringComparison.OrdinalIgnoreCase),"calendar culture "+cal.Language.IetfLanguageTag);Scan(w.calendarWindow!,"calendar");w.calendarWindow!.Close();
            Check(w.OpenNotes,()=>w.noteWindow,"Заметка");
            Check(w.OpenFocus,()=>w.focusWindow,"Фокус");
            Check(w.OpenFocusMusicOptions,()=>w.focusMusicOptions,"Фоновая музыка");
            Check(w.OpenAlarmOptions,()=>w.alarmOptions,"Звук таймера и фокуса");
            Check(w.OpenCalculator,()=>w.calculatorWindow,"Калькулятор");
            Check(w.OpenFiles,()=>w.filesWindow,"Файлы");
            Check(w.OpenClocks,()=>w.clocksWindow,"Мировые часы");
            Check(w.OpenHealth,()=>w.healthWindow,"Сеть и диск");
            w.ShowEmojiPicker(true,_=>{});var ep=w.emojiPicker!;var search=Walk(ep).OfType<TextBox>().First(x=>x.Name=="EmojiSearch");search.Text=PulseLocale.T("Кот");Need(Walk(ep).OfType<UniformGrid>().First(x=>x.Name=="EmojiGrid").Children.Count==1,"localized emoji search");Scan(ep,"emoji picker");ep.Close();
            w.UpdateLayout();Scan(w,"expanded island");w.ShowNotice("External sender","Не переводить внешний текст");Need(w.notice.Text.Contains("Не переводить внешний текст"),"external content changed");w.MarkRead();
            w.ReceiveSignal("ChatReply");Need(w.notice.Text.Contains(PulseLocale.T("Ответ"))||w.badgeLabel==PulseLocale.T("Ответ"),"localized reaction");
            Need(CollectionLocale.Count==80&&CollectionArt.Items(true).Length==50&&CollectionArt.Items(false).Length==30,"all 80 character translations");
            foreach(var e in CollectionArt.Items(true).Concat(CollectionArt.Items(false))){Need(CollectionLocale.Has(e.Id),"missing "+e.Id);Need(language=="ru"?CollectionLocale.Name(e)==e.Name:CollectionLocale.Name(e).Length>0&&CollectionLocale.Motif(e)!=e.Motif&&CollectionLocale.Motion(e)!=e.Motion&&PulseLocale.HasTranslation(e.Theme),"localized metadata "+e.Id);}
            string tmp=Path.Combine(dir,"language.json");var previous=PulseLocale.Language;var next=previous=="en"?"kk":"en";PulseLocale.Configure(tmp);PulseLocale.SetLanguage(previous);Need(PulseLocale.SaveLanguagePreference(next)&&PulseLocale.Language==previous&&PulseLocale.Preference==next,"deferred preference service");PulseLocale.Configure(tmp);Need(PulseLocale.Language==next,"restart preference persisted");PulseLocale.SetLanguage(previous);
            w.testingLiveLocale=true;w.OpenSettingsHub();var liveHub=w.settingsHub!;var liveNav=(Grid)((Grid)liveHub.Content).Children[0];liveNav.Children.OfType<Button>().Last().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));liveHub.UpdateLayout();
            var selector=Walk(liveHub).OfType<ComboBox>().First(x=>x.Items.Count==4&&Equals(x.Items[1],"Русский"));
            w.OpenFocus();var fw=w.focusWindow!;w.OpenCalculator();var cw=w.calculatorWindow!;var calc=(CalculatorPanel)cw.Content;calc.Press("1");calc.Press(".");calc.Press("5");
            w.OpenLayout();var lw=w.layoutWindow!;w.OpenCollection();var col=w.collectionWindow!;w.OpenCalendar();var calw=w.calendarWindow!;w.OpenNotes();var notes=w.noteWindow!;var editor=Walk(notes).OfType<TextBox>().First(x=>x.AcceptsReturn);editor.Text="Настройки";
            w.OpenFocusMusicOptions();var musicOptions=w.focusMusicOptions!;w.OpenStudio();w.OpenMascotDesigner();w.OpenStopwatch();w.OpenFiles();w.OpenClocks();w.OpenHealth();w.OpenAlarmOptions();w.ShowEmojiPicker(true,_=>{});
            w.watch.Set(5);w.watch.Toggle();w.EnsureFocus();w.focusClock.Toggle();var timerBefore=w.watch.Remaining;var focusBefore=w.focusClock.Remaining;
            w.ShowNotice("External sender","Настройки");var rawExternal=w.notice.Text;
            foreach(var (code,index) in new[]{("ru",1),("en",2),("kk",3),("ru",1)}){
                selector.SelectedIndex=index;liveHub.UpdateLayout();
                Need(PulseLocale.Language==code,"live actual selector did not change language "+code);
                Need(ReferenceEquals(fw,w.focusWindow)&&ReferenceEquals(cw,w.calculatorWindow)&&ReferenceEquals(lw,w.layoutWindow)&&ReferenceEquals(col,w.collectionWindow)&&ReferenceEquals(calw,w.calendarWindow)&&ReferenceEquals(musicOptions,w.focusMusicOptions),"live switch replaced active window");
                Need(fw.Title.EndsWith(PulseLocale.T("Фокус"))&&cw.Title.EndsWith(PulseLocale.T("Калькулятор"))&&lw.Title.EndsWith(PulseLocale.T("Размер и значки")),"live switch window titles "+code);
                Need(w.watch.Running&&w.focusClock.Running&&w.watch.Remaining<=timerBefore&&w.focusClock.Remaining<=focusBefore,"countdown interrupted");
                Need(editor.Text=="Настройки"&&w.notice.Text==rawExternal,"external or user text changed");
                Need(calc.DisplayText=="1"+PulseLocale.Culture.NumberFormat.NumberDecimalSeparator+"5","calculator state or separator changed");
                Need(Walk(calw).OfType<System.Windows.Controls.Calendar>().First().Language.IetfLanguageTag.StartsWith(code,StringComparison.OrdinalIgnoreCase),"calendar not live localized");
                Need(w.widgetDock!.Children.OfType<Button>().Any(b=>b.Content is TextBlock x&&x.Text==PulseLocale.T("Калькулятор")),"widget not live translated");
                if(code=="en"){
                    foreach(var window in w.OwnedWindows.Cast<Window>().ToArray()){window.UpdateLayout();Scan(window,"live "+window.Title,code);}
                    Scan(w,"live island",code);Scan(w.ContextMenu,"live context menu",code);
                }
            }
            Need(File.ReadAllText(tmp).Contains("ru"),"actual selector preference not persisted");
            w.watch.Pause();w.focusClock.Pause();foreach(var child in w.OwnedWindows.Cast<Window>().ToArray())child.Close();
            File.WriteAllLines(Path.Combine(dir,"visible-captions.txt"),allCaptions.Distinct());File.WriteAllLines(Path.Combine(dir,"untranslated-en.txt"),findings.Distinct());Need(findings.Count==0,"remaining Cyrillic in English UI: "+string.Join("; ",findings.Distinct().Take(12)));w.Close();app.Shutdown();File.WriteAllText(Path.Combine(dir,"result.txt"),"PASS locale "+language+" real WPF windows, labels, calendar, emoji search, privacy, active timer/focus/calculator and actual language-selector RU EN KK RU");
        }catch(Exception ex){File.WriteAllText(Path.Combine(dir,"failure.txt"),ex.ToString());Environment.ExitCode=1;}
    }
}
#endif
