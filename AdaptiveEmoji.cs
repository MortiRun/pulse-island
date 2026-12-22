using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

sealed partial class Island {
    static double EqHeight(int i,double meter,double wave) {
        var gains=new[]{.69,.89,1.0,.83,.64};
        return 2+16*Math.Clamp(meter,0,1)*gains[i]*(.63+.37*(.5+.5*Math.Sin(wave-i*1.3)));
    }
    static DrawingImage LiveSketch(string kind,double meter,double time){
        var g=new DrawingGroup();
        var mintBrush=new SolidColorBrush(Color.FromRgb(92,224,202));
        var letters=new SolidColorBrush(Color.FromRgb(195,166,255));
        using(var dc=g.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,30,30));
            if(kind=="auto-eq"){
                for(int i=0;i<5;i++){
                    double h=EqHeight(i,meter,time);
                    dc.DrawRoundedRectangle(mintBrush,null,new Rect(4+i*4.6,(30-h)*.5,2.8,h),1.4,1.4);
                }
            }else if(kind is "auto-headphones" or "auto-speaker"){string glyph=kind=="auto-headphones"?"🎧":"🔊";var ft=new FormattedText(glyph,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Emoji"),17+2*meter,mintBrush,1);dc.DrawText(ft,new Point((30-ft.Width)*.5,3));for(int i=0;i<3;i++){double h=EqHeight(i,meter,time)*.35;dc.DrawRoundedRectangle(mintBrush,null,new Rect(10+i*4,26-h,2,h),1,1);}}else{
                string[] decor=[PulseLocale.T("А"),PulseLocale.T("Б"),PulseLocale.T("В")];
                int ix=Math.Clamp((int)(time*3.4),0,2);double t=Math.Clamp(time*3.4-ix,0,1);
                var ft=new FormattedText(decor[ix],CultureInfo.GetCultureInfo("ru-RU"),FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),17,letters,1);
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(110,36,24,57)),new Pen(letters,1),new Rect(5,5,20,20),5,5);
                dc.PushOpacity(.65+.35*Math.Sin(Math.PI*t));
                dc.DrawText(ft,new Point((30-ft.Width)*.5,4+1.6*Math.Cos(Math.PI*t)));
                dc.Pop();
            }
        }
        g.Freeze();var img=new DrawingImage(g);img.Freeze();return img;
    }
    double liveEq;
    DateTime lastEqFrame;
    void DrawAdaptive(double signal,bool playing,DateTime now){
        liveEq+=(Math.Clamp(Math.Sqrt(signal)*1.5,0,1)-liveEq)*(signal>.015?.40:.20);
        if((now-lastEqFrame).TotalMilliseconds<40)return;
        lastEqFrame=now;
        bool run=playing&&layout.React&&SystemParameters.ClientAreaAnimation;
        Paint(leftStock,leftEmoji,layout.LeftMusic);Paint(rightStock,rightEmoji,layout.RightMusic);
        void Paint(EmojiLayer l,TextBlock emoji,string mode){
            if(l.Priority>0)return;
            if(!run||mode is not ("auto-eq" or "auto-headphones" or "auto-speaker")||emoji.Visibility!=Visibility.Visible){if(l.Adaptive){l.Adaptive=false;ClearStock(l,emoji);}return;}
            l.Adaptive=true;l.View.Source=LiveSketch(mode,liveEq,(now.Ticks%100_000_000)/1_400_000d);
            l.View.Opacity=1;emoji.Opacity=0;
        }
    }
    static void VerifyAdaptive(){
        if(EqHeight(2,.80,0)-EqHeight(2,.10,0)<4||EqHeight(0,0,12)!=2)
            throw new System.IO.InvalidDataException("Equalizer does not track output peaks");
        foreach(string style in new[]{"auto-eq","auto-keys","auto-headphones","auto-speaker"}){
            var a=LiveSketch(style,.1,0);var b=LiveSketch(style,.9,.53);
            var first=(DrawingGroup)a.Drawing;var second=(DrawingGroup)b.Drawing;
            if(first.Children.Count<3||second.Children.Count<3)throw new System.IO.InvalidDataException("Missing adaptive artwork");
        }
    }
}

