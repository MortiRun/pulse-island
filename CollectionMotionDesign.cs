using System.Globalization;

internal enum CollectionAction { Idle, Music, Typing, Thinking, Greeting, Success, Alert, Error, Wink, Look, Sleep, Surprise, Stretch, Wake, Sent, Reply, Timer, Reconnect, Offline, Listening, MusicStart, MusicStop, Curious, Happy }
internal static class CollectionMotionDesign {
    internal readonly record struct Pose(double X,double Y,double Angle,double ScaleX,double ScaleY,double Cue);
    readonly record struct Character(double Travel,double Height,double Turn,double Softness,double Pace,int Direction,bool Float,bool Robotic,bool Pixel);
    static Character Profile(CollectionArt.Entry e) {
        int n=int.Parse(e.Id[1..],CultureInfo.InvariantCulture);
        bool pet=e.Id[0]=='p', pixel=e.Style.Contains("pixel",StringComparison.OrdinalIgnoreCase)||e.Theme.Contains("пиксел",StringComparison.OrdinalIgnoreCase);
        bool swim=pet&&n is 21 or 22 or 23 or 24 or 27 or 28 or 30;
        bool fly=pet&&n is 31 or 32 or 33 or 35 or 36 or 37 or 38 or 41 or 43 or 48;
        bool robot=!pet&&n is >=11 and <=20;
        bool flo=!pet&&!robot||swim||fly;
        double height=pet&&n is 3 or 7 or 11 or 18 or 42?1.27:pet&&n is 13 or 15 or 25 or 40 or 46?.56:1;
        double softness=robot?.24:!pet&&n is 1 or 4 or 9?.32:pet&&n is 22 or 27 or 28 or 49?1.1:.72;
        return new(0.77+(n%5)*.10,height,0.76+(n%7)*.08,softness,.86+(n%6)*.055,n%2==0?-1:1,flo,robot,pixel);
    }
    internal static CollectionAction FromEvent(string k)=>k switch {
        "keys" or "chat-typing"=>CollectionAction.Typing, "chat-sent"=>CollectionAction.Sent,
        "dot-working"=>CollectionAction.Thinking, "chat-reply"=>CollectionAction.Reply, "dot-done"=>CollectionAction.Success,
        "timer"=>CollectionAction.Timer, "codex"=>CollectionAction.Happy,"notice" or "notification"=>CollectionAction.Alert,
        "network-down"=>CollectionAction.Offline,"network-up"=>CollectionAction.Reconnect,
        "hover"=>CollectionAction.Curious,"click"=>CollectionAction.Wink,"music"=>CollectionAction.MusicStart,
        _=>CollectionAction.Idle
    };
    internal static double Duration(CollectionAction a)=>a switch {
        CollectionAction.Idle=>4,CollectionAction.Music=>2,CollectionAction.Sleep=>3.6,CollectionAction.Typing=>1.25,
        CollectionAction.Thinking=>5,CollectionAction.Alert=>2.8,CollectionAction.Offline=>2.5,
        CollectionAction.Timer=>2.6,CollectionAction.Reconnect=>2.1,CollectionAction.Reply=>2.1,
        CollectionAction.Stretch=>1.8,CollectionAction.Wake=>1.8,CollectionAction.Greeting=>1.6,_=>1.55
    };
    internal static int Priority(CollectionAction a)=>a switch {
        CollectionAction.Timer=>6,CollectionAction.Alert or CollectionAction.Offline=>5,
        CollectionAction.Reply or CollectionAction.Success or CollectionAction.Happy or CollectionAction.Reconnect=>4,
        CollectionAction.Thinking or CollectionAction.Sent=>3,CollectionAction.Typing=>2,_=>1
    };
    static double Ease(double t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}
    static double Line(double t,params (double Time,double Value)[] keys){
        if(t<=keys[0].Time)return keys[0].Value;
        for(int i=1;i<keys.Length;i++)if(t<=keys[i].Time){var a=keys[i-1];var b=keys[i];return a.Value+(b.Value-a.Value)*Ease((t-a.Time)/(b.Time-a.Time));}
        return keys[^1].Value;
    }
    internal static Pose Sample(CollectionArt.Entry e,CollectionAction a,double seconds,double beat,bool animate) {
        if(!animate)return new(0,0,0,1,1,0);
        var p=Profile(e);double t=double.IsFinite(seconds)?Math.Max(0,seconds):0;
        double u=Math.Clamp(t/Duration(a),0,1),b=double.IsFinite(beat)?Math.Clamp(beat,0,1):0;
        double x=0,y=0,r=0,s=0,c=0;
        // Quiet holds, anticipatory poses, follow-through and a clean return to rest.
        switch(a){
            case CollectionAction.Idle: 
                if(p.Float)y=-1.25*(1-Math.Cos(2*Math.PI*t/(4.8*p.Pace)));
                else s=.008*Math.Sin(2*Math.PI*t/(3.8*p.Pace));
                break;
            case CollectionAction.Music:
                if(b>.015){double swing=Math.Sin(2*Math.PI*t/(.91*p.Pace))*b;x=3.8*swing;r=4.2*swing;y=-b*(p.Float?4:7)*p.Height;s=-(p.Float?.014:.04)*b;c=b*.75;}
                break;
            case CollectionAction.Typing:{
                double tap=t/(.28*p.Pace);tap-=Math.Floor(tap);
                double hit=Line(tap,(0,0),(.19,1),(.42,.32),(.65,0),(1,0));
                y=2.7*hit;r=3.2*hit;s=-.035*hit;x=1.1*hit;c=hit;break;}
            case CollectionAction.Thinking:
                r=Line(u,(0,0),(.09,-2),(.24,10),(.58,10),(.75,4),(1,0));
                x=Line(u,(0,0),(.24,-4),(.58,-4),(1,0));c=Line(u,(0,0),(.24,1),(.72,1),(1,0));break;
            case CollectionAction.Greeting:
                y=Line(u,(0,0),(.13,3),(.33,-11),(.55,0),(.68,2),(1,0));r=Line(u,(0,0),(.33,-6),(.53,7),(.75,-4),(1,0));c=Math.Sin(Math.PI*u);break;
            case CollectionAction.Success:
            case CollectionAction.Happy:
                y=Line(u,(0,0),(.12,4),(.29,-15),(.45,2),(.57,-7),(.72,0),(1,0));s=Line(u,(0,0),(.12,-.065),(.29,.04),(.45,-.045),(.65,0),(1,0));r=Line(u,(0,0),(.29,-6),(.57,7),(1,0));c=Line(u,(0,0),(.24,1),(.70,.65),(1,0));break;
            case CollectionAction.Alert:
                y=Line(u,(0,0),(.08,-7),(.20,0),(.29,-3),(.45,0),(1,0));r=Line(u,(0,0),(.15,-8),(.42,-8),(.66,3),(1,0));c=Line(u,(0,0),(.1,1),(.75,1),(1,0));break;
            case CollectionAction.Error:
            case CollectionAction.Offline:
                r=Line(u,(0,0),(.10,5),(.22,-7),(.32,4),(.44,-2),(.65,8),(.85,8),(1,0));s=Line(u,(0,0),(.5,-.04),(.8,-.04),(1,0));c=Line(u,(0,0),(.22,1),(.8,.85),(1,0));break;
            case CollectionAction.Wink:
                r=Line(u,(0,0),(.22,-8),(.58,-8),(.76,3),(1,0));x=Line(u,(0,0),(.22,3),(.58,3),(1,0));c=Math.Sin(Math.PI*u);break;
            case CollectionAction.Look:
            case CollectionAction.Curious:
                r=Line(u,(0,0),(.16,-2),(.35,9),(.62,9),(.8,-2),(1,0));x=Line(u,(0,0),(.35,3.8),(.62,3.8),(1,0));c=a==CollectionAction.Curious?.65*Math.Sin(Math.PI*u):0;break;
            case CollectionAction.Sleep:{
                double breath=Math.Sin(2*Math.PI*t/3.6);
                s=-.035+.011*breath;y=1.7;c=.35+.25*(1+breath);break;}
            case CollectionAction.Surprise:
                y=Line(u,(0,0),(.10,-13),(.33,-5),(.55,2),(1,0));s=Line(u,(0,0),(.1,.045),(.55,-.025),(1,0));c=Math.Sin(Math.PI*u);break;
            case CollectionAction.Stretch:
                x=Line(u,(0,0),(.25,-3),(.5,4),(.72,2),(1,0));s=Line(u,(0,0),(.15,-.045),(.50,.065),(.68,.065),(1,0));r=Line(u,(0,0),(.4,-6),(.7,4),(1,0));c=.4*Math.Sin(Math.PI*u);break;
            case CollectionAction.Wake:
                y=Line(u,(0,2),(.15,3),(.34,-8),(.53,1),(.75,-2),(1,0));r=Line(u,(0,0),(.2,-7),(.45,5),(1,0));s=Line(u,(0,-.035),(.34,.05),(1,0));c=Math.Sin(Math.PI*u);break;
            case CollectionAction.Sent:
                x=Line(u,(0,0),(.12,-3),(.29,7),(.48,3),(.7,0),(1,0));r=Line(u,(0,0),(.12,6),(.29,-9),(.65,0),(1,0));y=Line(u,(0,0),(.25,-4),(.62,0),(1,0));c=Line(u,(0,0),(.26,1),(.9,0),(1,0));break;
            case CollectionAction.Reply:
                y=Line(u,(0,0),(.15,-5),(.30,0),(.45,-8),(.61,2),(1,0));r=Line(u,(0,0),(.28,8),(.48,-5),(.69,0),(1,0));c=Math.Sin(Math.PI*u);break;
            case CollectionAction.Timer:
                y=Line(u,(0,0),(.12,4),(.28,-12),(.42,0),(.53,-8),(.68,0),(1,0));r=Line(u,(0,0),(.24,8),(.42,-8),(.56,5),(.75,0),(1,0));c=Line(u,(0,0),(.12,1),(.79,1),(1,0));break;
            case CollectionAction.Reconnect:
                r=Line(u,(0,0),(.26,-7),(.48,5),(1,0));y=Line(u,(0,0),(.32,-9),(.52,0),(.65,-3),(1,0));c=Line(u,(0,0),(.32,1),(.76,.6),(1,0));break;
            case CollectionAction.Listening:
                x=Line(u,(0,0),(.22,2),(.67,2),(1,0));r=Line(u,(0,0),(.22,6),(.67,6),(1,0));c=.7*Math.Sin(Math.PI*u);break;
            case CollectionAction.MusicStart:
                y=Line(u,(0,0),(.16,3),(.36,-9),(.56,0),(.76,-4),(1,0));r=Line(u,(0,0),(.36,-8),(.76,5),(1,0));c=Math.Sin(Math.PI*u);break;
            case CollectionAction.MusicStop:
                r=Line(u,(0,0),(.2,4),(.4,-3),(.62,1),(1,0));y=Line(u,(0,0),(.18,2),(.49,-2),(1,0));c=.55*Math.Sin(Math.PI*u);break;
        }
        x*=p.Travel*p.Direction;y*=p.Height;r*=p.Turn*p.Direction;s*=p.Softness;
        if(p.Robotic){x=Math.Round(x/1.5)*1.5;y=Math.Round(y/1.5)*1.5;r=Math.Round(r/2)*2;}
        if(p.Pixel){x=Math.Round(x/2.5)*2.5;y=Math.Round(y/2.5)*2.5;r=0;s=0;}
        return new(x,y,r,1-s*.55,1+s,Math.Clamp(c,0,1));
    }
    internal static string? AuthoredPose(CollectionAction a)=>a switch {
        CollectionAction.Happy or CollectionAction.Reply or CollectionAction.Timer=> "Success",
        CollectionAction.Wake=>null,CollectionAction.MusicStart=> "Music",
        CollectionAction.Listening or CollectionAction.Curious=> "Thinking",
        _=>a.ToString()
    };
}
