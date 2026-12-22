#if COMPANIONQA
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
sealed partial class Island {
    internal static void RunSettingsHubQa(string dir){
        Directory.CreateDirectory(dir);QaStudioDir=Path.GetFullPath(dir);
        try{
            Environment.SetEnvironmentVariable("PULSE_TEST_NO_COMPANIONS","1");
            PulseLocale.SetLanguage("ru");
            var app=new Application();var w=new Island(true);w.suppressAutomaticVerify=true;w.Opacity=0;
            void Need(bool b,string reason){if(!b)throw new InvalidDataException(reason);}
            var roots=w.ContextMenu.Items.OfType<MenuItem>().ToArray();
            Need(roots.Select(x=>x.Header as string).ToArray() is ["Настройки…","Развернуть / свернуть","Закрыть Pulse Island"],"only settings, collapse and close");
            var appearance=w.SettingsRows(true).ToArray();var features=w.SettingsRows(false).ToArray();
            var total=w.settingsMenuSource!.Items.OfType<MenuItem>().ToArray();
            Need(total.Length>=18&&appearance.Length>=8&&features.Length>=6,"settings source inventory incomplete");
            Need(appearance.Concat(features).Distinct().Count()==total.Length,"all old actions appear exactly once across 2 sections");
            foreach(var label in new[]{"Подключение персонажей","Синхронизация питомца","Облачко уведомлений","Звук таймера и фокуса"})Need(features.Any(x=>Equals(x.Header,label)),label+" missing");
            var fake=new MenuItem{Header="Тест",IsCheckable=true};int clicked=0;fake.Click+=(_,_)=>clicked++;
            var proxy=(StackPanel)w.SettingRow(fake);var check=(CheckBox)proxy.Children[0];
            check.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,check));Need(fake.IsChecked&&clicked==1,"checkbox proxies call existing click once");
            check.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,check));Need(!fake.IsChecked&&clicked==2,"toggle off forwarded");
            fake.IsEnabled=false;w.ActivateSetting(fake);Need(clicked==2,"disabled command ignored");
            w.VerifyCalculatorPanel();
            Need(w.widgetDock?.Children.OfType<Button>().Any(b=>b.Content is TextBlock t&&t.Text=="Калькулятор")==true,"calculator widget absent");
            w.look=w.look with{Calculator=false};w.ApplyWidgets();Need(w.widgetDock?.Children.OfType<Button>().Any(b=>b.Content is TextBlock t&&t.Text=="Калькулятор")==false,"calculator visibility switch");w.look=w.look with{Calculator=true};w.ApplyWidgets();
            foreach(var lang in new[]{"ru","en","kk"}){
                Need(PulseLocale.SetLanguage(lang),"locale test selection");
                var panel=w.BuildSettingsContent(); w.BindPalette(panel);
                panel.Background=(Brush)panel.Resources[CanvasInk];
                panel.Resources["Pulse.SecondaryButton"]=w.PulseStyle("PanelButton");
                panel.Resources[typeof(CheckBox)]=w.PulseStyle("PanelCheck");panel.Resources[typeof(ComboBox)]=w.PulseStyle("PanelCombo");panel.Resources[typeof(ComboBoxItem)]=w.PulseStyle("PanelComboItem");
                panel.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=w.PulseStyle("PanelScrollBar");
                var nav=(Grid)panel.Children[0];var viewer=(ScrollViewer)panel.Children[1];var stack=(StackPanel)viewer.Content;
                var navLabels=nav.Children.OfType<Button>().Select(b=>(string)b.Content).ToArray();
                Need(navLabels.SequenceEqual(new[]{PulseLocale.T("Внешний вид"),PulseLocale.T("Функции и интеграции")}),"two translated sections");
                void Save(string part){panel.Measure(new Size(499,545));panel.Arrange(new Rect(0,0,499,545));panel.UpdateLayout();
                    var png=new PngBitmapEncoder();var bitmap=new RenderTargetBitmap(499,545,96,96,PixelFormats.Pbgra32);bitmap.Render(panel);png.Frames.Add(BitmapFrame.Create(bitmap));using var f=File.Create(Path.Combine(dir,"settings-"+lang+"-"+part+".png"));png.Save(f);}
                Need(stack.Children.OfType<StackPanel>().Count(p=>p.Tag is MenuItem)==appearance.Length,"appearance view lost actions");Save("appearance");
                nav.Children.OfType<Button>().Last().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Need(stack.Children.OfType<ComboBox>().Single().Items.Count==4,"language dropdown missing");Need(stack.Children.OfType<StackPanel>().Count(p=>p.Tag is MenuItem)==features.Length,"features view lost actions");
                Need(stack.Children.OfType<Button>().Any(b=>Equals(b.Content,PulseLocale.T("Калькулятор"))),"calculator shortcut missing");
                Need(stack.Children.OfType<Button>().Any(b=>Equals(b.Content,PulseLocale.T("Музыка фокуса…"))),"focus shortcut missing");Save("features");
            }
            PulseLocale.SetLanguage("ru");new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();roots[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));Need(w.settingsHub is {IsVisible:true} && w.settingsHub.Owner==w,"actual settings window opened from short menu");w.settingsHub!.UpdateLayout();if(w.settingsHub.Template.FindName("PanelSurface",w.settingsHub) is FrameworkElement surface)w.CaptureWindowGlass(surface,"qa-settings-window.png");w.settingsHub.Close();Need(w.settingsHub==null,"settings closed cleanly");w.Show();w.UpdateLayout();w.VerifySideDock(dir);foreach(var lang in new[]{"ru","en","kk"}){PulseLocale.SetLanguage(lang);w.VerifyWidgetDock();}PulseLocale.SetLanguage("ru");w.VerifyPanelTheme();w.Close();app.Shutdown();File.WriteAllText(Path.Combine(dir,"result.txt"),$"PASS 3 context commands; {total.Length} retained settings, 2 sections, 3 languages, actionable checks, calculator widget + hide preference and focus settings link; dock layout in all three languages; 12 themed windows, 144 alpha checks");
        }catch(Exception e){File.WriteAllText(Path.Combine(dir,"failure.txt"),e.ToString());Environment.ExitCode=1;}
    }
}
#endif
