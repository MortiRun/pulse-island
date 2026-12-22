using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Media3D;

sealed partial class Island {
    // This refreshes display properties of the existing windows and controls, not their
    // data objects, persisted settings, text editors, media metadata or command IDs.
    // Reusing the actual Island instance preserves timers, focus audio and animation state.
    void RefreshLiveLocale(string fromLanguage){
        if(fromLanguage==PulseLocale.Language)return;
        var culture=CultureInfo.GetCultureInfo(PulseLocale.Language switch{"en"=>"en-US","kk"=>"kk-KZ",_=>"ru-RU"});
        var xml=XmlLanguage.GetLanguage(culture.IetfLanguageTag);
        var visited=new HashSet<DependencyObject>();
        string ConvertText(string value)=>PulseLocale.TranslateDisplay(value,fromLanguage);
        void Change(DependencyObject target,DependencyProperty property){
            if(BindingOperations.IsDataBound(target,property)){
                BindingOperations.GetBindingExpressionBase(target,property)?.UpdateTarget();
                return;
            }
            if(target.GetValue(property) is string old && old.Length>0){
                var updated=ConvertText(old);
                if(!string.Equals(old,updated,StringComparison.Ordinal))target.SetCurrentValue(property,updated);
            }
        }
        void Visit(DependencyObject? d){
            if(d==null||!visited.Add(d)||ReferenceEquals(d,settingsMenuSource))return;
            // These controls show external titles/senders and user-generated text; their
            // application-owned states are repainted explicitly by the normal paint methods.
            if(ReferenceEquals(d,title)||ReferenceEquals(d,artist)||ReferenceEquals(d,identity)||
               ReferenceEquals(d,notice)||ReferenceEquals(d,bubbleSource)||ReferenceEquals(d,bubbleSubtitle))return;
            if(d is FrameworkElement fe){
                Change(fe,AutomationProperties.NameProperty);
                Change(fe,AutomationProperties.HelpTextProperty);
                if(fe is ListBox {Name:"PinnedFileRows"})return;
                Change(fe,FrameworkElement.ToolTipProperty);
            }else if(d is FrameworkContentElement fce){
                Change(fce,FrameworkContentElement.ToolTipProperty);
            }
            if(d is Window win){Change(win,Window.TitleProperty);if(win.Owner==this&&win.Tag is string)Change(win,FrameworkElement.TagProperty);}
            if(d is TextBlock tb&&tb.Inlines.Count<=1)Change(tb,TextBlock.TextProperty);
            if(d is Run run)Change(run,Run.TextProperty);
            // Do not change TextBox.Text, ItemsSource, SelectedValue, Tag, data
            // contexts, raw menu source headers or string-based selection keys.
            if(d is ButtonBase or System.Windows.Controls.Label)Change(d,ContentControl.ContentProperty);
            if(d is ComboBoxItem {Tag:not null})Change(d,ContentControl.ContentProperty);
            if(d is MenuItem)Change(d,HeaderedItemsControl.HeaderProperty);
            if(d is GroupBox)Change(d,HeaderedContentControl.HeaderProperty);
            if(d is FrameworkElement||d is FrameworkContentElement)
                foreach(var child in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>().ToArray())Visit(child);
            if(d is Visual||d is Visual3D){
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(d);i++)Visit(VisualTreeHelper.GetChild(d,i));
            }
        }
        Language=xml;
        Visit(this);
        Visit(ContextMenu);
        foreach(var window in OwnedWindows.Cast<Window>().ToArray()){
            window.Language=xml;window.UpdateLayout();Visit(window);
        }
        // Repaint only the normal live labels. These calls do not reset the
        // existing countdowns or music engine, or replace the current window.
        RefreshOwnedNoticeLocale(fromLanguage);RefreshCollectionLocale?.Invoke();RefreshCalendarLocale?.Invoke();RefreshEmojiLocale?.Invoke();RefreshFocusLocale?.Invoke();if(calculatorWindow?.Content is CalculatorPanel calculator)calculator.RefreshCulture(PulseLocale.Culture);
        PaintTimer();PaintMedia();UpdateFocus();WriteClocks();healthCheck=default;WriteHealth();WriteFocusMusicStatus();
        UpdateLayout();
        foreach(var window in OwnedWindows.Cast<Window>().ToArray())window.UpdateLayout();
    }
}
