using System.Globalization;

/// <summary>A decimal-only, immediate-execution calculator. No evaluation of text or arbitrary code.</summary>
sealed class CalculatorEngine {
    public string Display { get; private set; } = "0";
    public string? Error { get; private set; }
    public string? Pending { get; private set; }
    public decimal? Accumulator { get; private set; }
    string? repeatOperation;
    decimal repeatOperand;
    bool waiting = true;

    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    static string Format(decimal x) => x.ToString("0.############################", Invariant);
    decimal Value => decimal.Parse(Display, NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint, Invariant);
    void Reset(){
        Display="0";Error=null;Pending=null;Accumulator=null;repeatOperation=null;repeatOperand=0;waiting=true;
    }
    void Fail(string error){Reset();Error=error;}
    static decimal Evaluate(decimal a,string op,decimal b)=>op switch {
        "+"=>a+b, "-"=>a-b, "*"=>a*b, "/"=>a/b, _=>a
    };
    public void Press(string token){
        if(token=="C"){Reset();return;}
        if(Error!=null){
            if(token is "." || token.Length==1&&token[0] is >= '0' and <= '9') Reset();
            else return;
        }
        try {
            if(token.Length==1&&token[0] is >= '0' and <= '9' || token=="."){
                if(waiting) {
                    Display="0";waiting=false;repeatOperation=null;
                }
                if(token=="."){if(!Display.Contains('.'))Display+=".";return;}
                if(Display=="0" || Display=="-0") Display=(Display[0]=='-'?"-":"")+token;
                else if(Display.Count(char.IsDigit)<26) Display+=token;
                return;
            }
            switch(token){
                case "BS":
                    if(!waiting) {
                        Display=Display.Length>1?Display[..^1]:"0";
                        if(Display=="-")Display="0";
                    }
                    return;
                case "+/-":
                    if(waiting&&Pending!=null){Display="-0";waiting=false;}
                    else if(Display.StartsWith('-'))Display=Display[1..];
                    else Display="-"+Display;
                    repeatOperation=null;
                    if(Pending==null)waiting=false;
                    return;
                case "%":
                    if(waiting&&Pending!=null)return;
                    decimal value=Value/100m;
                    if(Pending is "+" or "-" && Accumulator.HasValue)value=Accumulator.Value*value;
                    Display=Format(value);waiting=false;repeatOperation=null;return;
                case "+" or "-" or "*" or "/":
                    if(Pending!=null&&!waiting)Display=Format(Evaluate(Accumulator??Value,Pending,Value));
                    Accumulator=Value;Pending=token;waiting=true;repeatOperation=null;return;
                case "=":
                    if(Pending!=null){
                        var a=Accumulator??Value;var b=Value;
                        var op=Pending;
                        Display=Format(Evaluate(a,op,b));
                        repeatOperation=op;repeatOperand=b;Pending=null;Accumulator=null;waiting=true;
                    } else if(repeatOperation!=null) Display=Format(Evaluate(Value,repeatOperation,repeatOperand));
                    else waiting=true;
                    return;
            }
        }catch(DivideByZeroException){Fail("DivideByZero");}
        catch(OverflowException){Fail("Overflow");}
        catch(FormatException){Fail("Overflow");}
    }
}
