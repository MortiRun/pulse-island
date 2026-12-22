using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.IO;

sealed partial class Island {
    Window? calculatorWindow;
    void OpenCalculator(){
        if(calculatorWindow is {IsVisible:true}){calculatorWindow.Activate();return;}
        var window=PulseWindow(PulseLocale.T("Калькулятор"),370,434,370,434,false);
        calculatorWindow=window;
        var panel=new CalculatorPanel(PulseLocale.T,PulseLocale.Culture);
        window.Content=panel;
        window.PreviewKeyDown+=(_,e)=>{
            if((Keyboard.Modifiers&(ModifierKeys.Control|ModifierKeys.Alt|ModifierKeys.Windows))!=ModifierKeys.None)return;
            if(CalculatorPanel.KeyToken(e.Key) is string token){panel.Press(token);e.Handled=true;}
        };
        window.PreviewTextInput+=(_,e)=>{
            if(CalculatorPanel.TextToken(e.Text) is string token){panel.Press(token);e.Handled=true;}
        };
        window.Loaded+=(_,_)=>{if(!test)panel.Focus();};
        window.Closed+=(_,_)=>calculatorWindow=null;
        window.Show();
    }
    void VerifyCalculatorPanel(){
        var panel=new CalculatorPanel(s=>s,CultureInfo.GetCultureInfo("ru-RU"));
        foreach(string s in new[]{"2","+","3","="})panel.Press(s);
        if(panel.DisplayText!="5")throw new InvalidDataException("Calculator operation failed");
        foreach(string s in new[]{"C","8","/","0","="})panel.Press(s);
        if(panel.DisplayText!="Деление на ноль")throw new InvalidDataException("Calculator error handling failed");
        if(CalculatorPanel.KeyToken(Key.Return)!="="||CalculatorPanel.TextToken(",")!=".")throw new InvalidDataException("Calculator keyboard mapping failed");
        panel.Measure(new Size(350,385));panel.Arrange(new Rect(0,0,350,385));panel.UpdateLayout();
    }
}
