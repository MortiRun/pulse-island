using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls.Primitives;

sealed class CalculatorPanel:Grid {
    readonly CalculatorEngine engine=new();
    readonly Func<string,string> translate;
    CultureInfo culture;
    readonly TextBlock expression,display;
    public string DisplayText=>display.Text;

    public CalculatorPanel(Func<string,string> localize,CultureInfo culture){
        translate=localize;this.culture=culture;
        Margin=new Thickness(16,12,16,12);Focusable=true;
        AutomationProperties.SetName(this,translate("Калькулятор Pulse"));
        RowDefinitions.Add(new RowDefinition{Height=new GridLength(20)});
        RowDefinitions.Add(new RowDefinition{Height=new GridLength(56)});
        RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        RowDefinitions.Add(new RowDefinition{Height=new GridLength(32)});
        expression=MakeText(12,false);expression.TextAlignment=TextAlignment.Right;
        expression.VerticalAlignment=VerticalAlignment.Center;
        SetRow(expression,0);Children.Add(expression);
        display=MakeText(34,true);display.FontFamily=new FontFamily("Segoe UI Variable Display, Segoe UI");display.TextAlignment=TextAlignment.Right;
        display.TextWrapping=TextWrapping.NoWrap;display.VerticalAlignment=VerticalAlignment.Center;
        AutomationProperties.SetName(display,translate("Результат"));
        var displayFrame=new Border{CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),Padding=new Thickness(12,3,12,3),Margin=new Thickness(0,2,0,7)};
        displayFrame.SetResourceReference(Border.BackgroundProperty,"Pulse.DockFill");
        displayFrame.SetResourceReference(Border.BorderBrushProperty,"Pulse.DockEdge");
        displayFrame.Child=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,Child=display};
        SetRow(displayFrame,1);Children.Add(displayFrame);
        var pad=new UniformGrid{Rows=5,Columns=4,Margin=new Thickness(-2,2,-2,0)};
        foreach(var (token,label,description,accent) in new (string,string,string,bool)[]{
            ("C","C","Очистить",false),("BS","⌫","Удалить последнюю цифру",false),("%","%","Процент",false),("/","÷","Разделить",true),
            ("7","7","7",false),("8","8","8",false),("9","9","9",false),("*","×","Умножить",true),
            ("4","4","4",false),("5","5","5",false),("6","6","6",false),("-","−","Вычесть",true),
            ("1","1","1",false),("2","2","2",false),("3","3","3",false),("+","+","Прибавить",true),
            ("+/-","±","Изменить знак",false),("0","0","0",false),(".",culture.NumberFormat.NumberDecimalSeparator,"Десятичный разделитель",false),("=","=","Равно",true)
        }){
            var b=new Button{Tag=token,Margin=new Thickness(2),Padding=new Thickness(4,2,4,2),MinHeight=34,Content=label,FontSize=19,FontWeight=FontWeights.Medium};
            b.SetResourceReference(StyleProperty,"Pulse.SecondaryButton");
            if(accent)b.SetResourceReference(Control.ForegroundProperty,"Pulse.Accent");
            if(token=="="){b.FontWeight=FontWeights.SemiBold;b.SetResourceReference(Control.BorderBrushProperty,"Pulse.Accent");}
            b.ToolTip=translate(description);AutomationProperties.SetName(b,translate(description));
            b.Click+=(_,_)=>Press(token);pad.Children.Add(b);
        }
        SetRow(pad,2);Children.Add(pad);
        var hint=MakeText(10,false);hint.Text=translate("Клавиатура: Enter — равно, Backspace — удалить, Del — очистить.");
        hint.TextWrapping=TextWrapping.Wrap;hint.VerticalAlignment=VerticalAlignment.Center;
        SetRow(hint,3);Children.Add(hint);Render();
    }
    static TextBlock MakeText(double size,bool strong){
        var t=new TextBlock{FontSize=size,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,FontFamily=new FontFamily("Segoe UI")};
        t.SetResourceReference(TextBlock.ForegroundProperty,strong?"Pulse.Ink":"Pulse.Soft");
        t.SetResourceReference(UIElement.EffectProperty,"Pulse.DockText");return t;
    }
    string NumberDisplay(string number)=>number.Replace(".",culture.NumberFormat.NumberDecimalSeparator,StringComparison.Ordinal);
    static string OperatorDisplay(string token)=>token switch {"*"=>"×","/"=>"÷","-"=>"−",_=>token};
    void Render(){
        expression.Text=engine.Pending is { } pending && engine.Accumulator.HasValue 
            ? NumberDisplay(engine.Accumulator.Value.ToString("0.############################",CultureInfo.InvariantCulture))+"  "+OperatorDisplay(pending):"";
        display.Text=engine.Error switch {"DivideByZero"=>translate("Деление на ноль"),"Overflow"=>translate("Число слишком велико"),_=>NumberDisplay(engine.Display)};
        display.SetResourceReference(TextBlock.ForegroundProperty,engine.Error is null?"Pulse.Ink":"Pulse.Accent");
        AutomationProperties.SetName(display,translate("Результат")+": "+display.Text);
    }
    public void RefreshCulture(CultureInfo newCulture){culture=newCulture;foreach(var pad in Children.OfType<UniformGrid>())foreach(var b in pad.Children.OfType<Button>())if(Equals(b.Tag,"."))b.Content=culture.NumberFormat.NumberDecimalSeparator;Render();}
    public void Press(string token){engine.Press(token);Render();}
    public static string? KeyToken(Key key)=>key switch {
        Key.Return=>"=",Key.Back=>"BS",Key.Delete=>"C",Key.F9=>"+/-",Key.Decimal=>".",Key.Add=>"+",Key.Subtract=>"-",Key.Multiply=>"*",Key.Divide=>"/", >=Key.NumPad0 and <=Key.NumPad9=>((int)key-(int)Key.NumPad0).ToString(CultureInfo.InvariantCulture),_=>null
    };
    public static string? TextToken(string text)=>text switch {
        "," or "."=>".","+"=>"+","-" or "−"=>"-","*" or "×"=>"*","/" or "÷"=>"/","="=>"=","%"=>"%",
        "c" or "C" or "с" or "С"=>"C",_=>text.Length==1&&text[0] is >= '0' and <= '9'?text:null
    };
}

