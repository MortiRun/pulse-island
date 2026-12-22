using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

sealed partial class Island {
    ContextMenu? settingsMenuSource;
    Window? settingsHub;
    bool testingLiveLocale=false;
    static string HubText(object? value)=>PulseLocale.T(value?.ToString()??"");
    sealed class HubLabelConverter : IValueConverter {
        public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>HubText(value);
        public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>Binding.DoNothing;
    }
    static Binding HubBind(MenuItem source,string property,bool localize=false)=>new(property){Source=source,Mode=BindingMode.OneWay,Converter=localize?new HubLabelConverter():null};
    static void LocalizeChoices(ComboBox box){
        var display=new FrameworkElementFactory(typeof(TextBlock));display.SetBinding(TextBlock.TextProperty,new Binding{Converter=new HubLabelConverter()});box.ItemTemplate=new DataTemplate{VisualTree=display};
    }
    static bool IsSoundSetting(MenuItem i)=>i.Header is "Звук таймера и фокуса" or "Выбрать звук таймера…";
    static bool AppearanceItem(MenuItem item){
        string h=item.Header as string??"";
        return h.StartsWith("Настроить островок")||h.StartsWith("Размер, положение")||h.StartsWith("Персонажи Pulse")||h.StartsWith("Коллекции Pulse")||h.StartsWith("Значок ·")||h.StartsWith("BYTE ·")||
            h is "Переместить мышью" or "Без фона и рамки" or "Тема" or "Прозрачность" or "Автоскрытие островка" or "Часы в капсуле" or "Значки реагируют на музыку" or "Реакция на клавиатуру";
    }
    IEnumerable<MenuItem> SettingsRows(bool appearance)=>settingsMenuSource?.Items.OfType<MenuItem>().Where(x=>AppearanceItem(x)==appearance)??Enumerable.Empty<MenuItem>();
    void SetupSettingsHub(ContextMenu original,MenuItem fold,MenuItem close){
        original.Items.Remove(fold); original.Items.Remove(close); settingsMenuSource=original;
        var shortMenu=new ContextMenu();
        var settings=new MenuItem{Header=PulseLocale.T("Настройки…")};
        settings.Click+=(_,_)=>OpenSettingsHub();
        fold.Header=PulseLocale.T("Развернуть / свернуть");close.Header=PulseLocale.T("Закрыть Pulse Island");
        shortMenu.Items.Add(settings);shortMenu.Items.Add(fold);shortMenu.Items.Add(close);
        ContextMenu=shortMenu;SetupPulseMenus(shortMenu);
    }
    void ActivateSetting(MenuItem original){
        if(!original.IsEnabled)return;
        if(original.IsCheckable)original.IsChecked=!original.IsChecked;
        original.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,original));
    }
    FrameworkElement SettingRow(MenuItem item){
        var row=new StackPanel{Margin=new Thickness(0,0,0,5),Tag=item};
        if(item.HasItems||ReferenceEquals(item,toastHistory)){
            var title=new TextBlock{TextWrapping=TextWrapping.Wrap}; title.SetBinding(TextBlock.TextProperty,HubBind(item,"Header",!Equals(item.Tag,"raw-notice")));
            var header=SB("",()=>{});var display=new Grid();display.ColumnDefinitions.Add(new());display.ColumnDefinitions.Add(new(){Width=GridLength.Auto});Place(display,title,0);var chevron=ST("›",15,true);chevron.Margin=new Thickness(10,0,0,0);Place(display,chevron,1);header.Content=display;header.HorizontalContentAlignment=HorizontalAlignment.Stretch;header.Margin=new Thickness(0);header.SetBinding(IsEnabledProperty,HubBind(item,"IsEnabled")); header.SetBinding(ToolTipProperty,HubBind(item,"ToolTip",true));
            var sub=new StackPanel{Margin=new Thickness(16,6,0,0),Visibility=Visibility.Collapsed};
            header.Click+=(_,_)=>{
                if(sub.Visibility==Visibility.Visible){sub.Visibility=Visibility.Collapsed;chevron.Text="›";return;}
                item.RaiseEvent(new RoutedEventArgs(MenuItem.SubmenuOpenedEvent,item));
                sub.Children.Clear();foreach(var child in item.Items.OfType<MenuItem>())sub.Children.Add(SettingRow(child));sub.Visibility=Visibility.Visible;chevron.Text="⌄";
            };
            row.Children.Add(header);row.Children.Add(sub);
        }else if(item.IsCheckable){
            var c=new CheckBox{Margin=new Thickness(8,7,8,7),VerticalContentAlignment=VerticalAlignment.Center};var label=new TextBlock{TextWrapping=TextWrapping.Wrap};label.SetBinding(TextBlock.TextProperty,HubBind(item,"Header",!Equals(item.Tag,"raw-notice")));c.Content=label;
            c.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,HubBind(item,"IsChecked"));c.SetBinding(IsEnabledProperty,HubBind(item,"IsEnabled"));c.SetBinding(ToolTipProperty,HubBind(item,"ToolTip",true));
            c.Click+=(_,_)=>{ActivateSetting(item);c.GetBindingExpression(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty)?.UpdateTarget();};row.Children.Add(c);
        }else{
            var label=new TextBlock{TextWrapping=TextWrapping.Wrap};label.SetBinding(TextBlock.TextProperty,HubBind(item,"Header",!Equals(item.Tag,"raw-notice")));
            var b=SB("",()=>ActivateSetting(item));b.Content=label;b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Margin=new Thickness(0);b.SetBinding(IsEnabledProperty,HubBind(item,"IsEnabled"));b.SetBinding(ToolTipProperty,HubBind(item,"ToolTip",true));row.Children.Add(b);
        }
        return row;
    }
    void OpenSettingsHub(){
        if(settingsHub is {IsVisible:true}){settingsHub.Activate();return;}
        settingsMenuSource?.RaiseEvent(new RoutedEventArgs(ContextMenu.OpenedEvent,settingsMenuSource));
        RefreshAlertMenu();
        var w=PulseWindow("Настройки",535,630,390,350,true);settingsHub=w;w.Content=BuildSettingsContent();w.Closed+=(_,_)=>settingsHub=null;w.Show();
    }
    Grid BuildSettingsContent(){
        var grid=new Grid{Margin=new Thickness(18,12,18,15)};
        grid.RowDefinitions.Add(new(){Height=GridLength.Auto});grid.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        var nav=new Grid{Margin=new Thickness(0,0,0,12)};nav.ColumnDefinitions.Add(new());nav.ColumnDefinitions.Add(new());
        var stack=new StackPanel();var viewer=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};viewer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=PulseStyle("PanelScrollBar");
        Button? appearanceBtn=null,featureBtn=null;
        void Select(bool appearance){
            stack.Children.Clear();viewer.ScrollToTop();
            var label=ST(appearance?"Оформление":"Виджеты и фокус",19,true);label.Margin=new Thickness(0,0,0,12);stack.Children.Add(label);
            if(!appearance){
                var music=SB("Музыка фокуса…",OpenFocusMusicOptions);var calculator=SB("Калькулятор",OpenCalculator);music.HorizontalContentAlignment=calculator.HorizontalContentAlignment=HorizontalAlignment.Left; stack.Children.Add(music);stack.Children.Add(calculator);var widgets=SB("Настроить виджеты…",OpenStudio);widgets.HorizontalContentAlignment=HorizontalAlignment.Left;stack.Children.Add(widgets);
                foreach(var item in SettingsRows(false).Where(IsSoundSetting))stack.Children.Add(SettingRow(item));
            }
            if(!appearance){
                var caption=ST("Язык интерфейса",15,true);caption.Margin=new Thickness(0,17,0,5);stack.Children.Add(caption);
                var codes=new[]{"auto","ru","en","kk"};var names=new[]{"По языку Windows","Русский","English","Қазақша"};
                var selector=new ComboBox{MinHeight=33,ItemsSource=names,SelectedIndex=Array.IndexOf(codes,PulseLocale.Preference)}; LocalizeChoices(selector);
                var status=ST("",11);selector.SelectionChanged+=(_,_)=>{
                    if(selector.SelectedIndex<0||(test&&!testingLiveLocale))return;
                    string oldLanguage=PulseLocale.Language;
                    if(PulseLocale.SetLanguage(codes[selector.SelectedIndex])){
                        RefreshLiveLocale(oldLanguage);
                        status.Text=PulseLocale.T("Язык изменён.");
                    }else status.Text=PulseLocale.T("Не удалось сохранить язык.");
                };stack.Children.Add(selector);stack.Children.Add(status);
            }
            var rows=SettingsRows(appearance).ToArray();
            bool IsCharacter(MenuItem i){string h=i.Header as string??"";return h.Contains("персонаж",StringComparison.OrdinalIgnoreCase)||h.Contains("Коллекции")||h.StartsWith("BYTE")||h.StartsWith("Значок")||h.Contains("реагируют")||h.Contains("клавиатуру");}
            bool IsSync(MenuItem i)=>i.Header is "Подключение персонажей" or "Синхронизация питомца";
            void Group(string title,IEnumerable<MenuItem> source){
                var items=source.ToArray();if(items.Length==0)return;
                var caption=ST(title,12,true);caption.Margin=new Thickness(3,12,0,7);stack.Children.Add(caption);
                foreach(var item in items)stack.Children.Add(SettingRow(item));
            }
            if(appearance){Group("Островок и оформление",rows.Where(i=>!IsCharacter(i)));Group("Персонажи и реакции",rows.Where(IsCharacter));}
            else{Group("Синхронизация с Codex",rows.Where(IsSync));Group("Уведомления",rows.Where(i=>!IsSync(i)&&!IsSoundSetting(i)));}
            if(appearanceBtn!=null&&featureBtn!=null){
                appearanceBtn.FontWeight=appearance?FontWeights.Bold:FontWeights.Normal;featureBtn.FontWeight=appearance?FontWeights.Normal:FontWeights.Bold;
                Tone(appearanceBtn,System.Windows.Controls.Control.BorderBrushProperty,appearance?Accent:Edge);Tone(featureBtn,System.Windows.Controls.Control.BorderBrushProperty,appearance?Edge:Accent);
            }
        }
        appearanceBtn=SB("Внешний вид",()=>Select(true));featureBtn=SB("Функции и интеграции",()=>Select(false));
        appearanceBtn.MinHeight=37;featureBtn.MinHeight=37;
        Place(nav,appearanceBtn,0);Place(nav,featureBtn,1);grid.Children.Add(nav);Grid.SetRow(viewer,1);grid.Children.Add(viewer);
        Select(true);return grid;
    }
}
