using System.Windows;
using System.Windows.Media;
using System.Globalization;

internal static class PulseMascot {
 internal const string Mode="Персонаж Pulse";
 internal enum Motion { Idle, Music, Typing, Thinking, Greeting, Success, Alert, Error, Wink, Look, Sleep, Surprise }
 internal sealed record Preset(string Id,string Name,string Path,string DefaultColor);
 internal static readonly Preset[] Shapes=[
 new("spark","Искра","M 65,8 C 83,30 110,32 109,65 C 108,93 91,110 64,110 C 36,110 19,91 20,67 C 20,45 34,31 47,25 L 44,49 C 58,42 66,28 65,8 Z","#65D6E8"),
 new("orbit","Орбит","M 64,15 C 94,15 110,36 110,64 C 110,94 90,111 64,111 C 37,111 18,92 18,64 C 18,36 38,15 64,15 Z","#8295EC"),
 new("rover","Ровер","M 34,22 Q 20,22 18,41 L 18,84 Q 18,104 39,106 L 89,106 Q 110,104 110,84 L 110,41 Q 108,22 94,22 Z","#F0B65D"),
 new("prism","Призма","M 64,10 L 105,32 L 112,72 L 91,105 L 50,114 L 18,86 L 18,43 Z","#AA8DF5"),
 new("droplet","Капля","M 64,9 C 72,29 105,45 108,70 C 112,95 91,113 64,113 C 36,113 18,95 20,72 C 22,47 60,25 64,9 Z","#65D6E8"),
 new("sprout","Росток","M 64,29 C 94,25 106,47 107,72 C 109,98 88,111 63,111 C 35,111 20,94 20,69 C 20,43 38,31 64,29 Z","#B9DF79"),
 new("manta","Крыло","M 64,28 C 79,30 85,46 118,35 C 114,67 100,96 75,105 Q 64,120 53,105 C 28,96 14,67 10,35 C 43,46 49,30 64,28 Z","#E9A8CF"),
 new("jelly","Желе","M 64,18 C 96,18 110,43 109,68 L 107,94 Q 103,111 90,100 Q 79,117 64,102 Q 49,117 38,100 Q 25,111 21,94 L 19,68 C 18,43 32,18 64,18 Z","#76E5C1"),
 new("whale","Кит","M 18,68 C 18,40 37,25 66,25 C 92,25 103,43 105,62 L 117,49 Q 121,64 110,75 Q 110,100 69,108 Q 18,110 18,68 Z","#8295EC"),
 new("owl","Филин","M 23,20 L 47,35 Q 63,28 81,35 L 105,20 L 110,63 C 112,92 92,110 64,110 C 36,110 16,93 18,63 Z","#C8A47B"),
 new("capsule","Космо","M 64,12 C 94,12 105,32 105,59 L 105,80 C 105,101 89,116 64,116 C 39,116 23,101 23,80 L 23,59 C 23,32 34,12 64,12 Z","#D3DCE8")
 ];
 internal static readonly (string Name,string Hex)[] Colors=[("Мята","#76E5C1"),("Лёд","#65D6E8"),("Синий","#8295EC"),("Лаванда","#AA8DF5"),("Роза","#E9A8CF"),("Коралл","#F98981"),("Янтарь","#F0B65D"),("Лайм","#B9DF79"),("Песок","#C8A47B"),("Снег","#D3DCE8")];
 internal static readonly string[] EyeStyles=["round","sleepy","smile","star"];
 internal static readonly string[] Extras=["none","antenna","headphones","scarf","visor"];
 internal static readonly string[] Finishes=["glass","matte"];
 private static readonly Dictionary<string,Geometry> Geometries=Shapes.ToDictionary(x=>x.Id,x=>{var g=Geometry.Parse(x.Path);g.Freeze();return g;});
 internal static Preset Find(string? id)=>Shapes.FirstOrDefault(x=>x.Id==id)??Shapes[0];
 internal static string SafeColor(string? hex)=>Colors.Any(x=>x.Hex==hex)?hex!:Shapes[0].DefaultColor;
 internal static string Safe(string? v,string[] choices)=>choices.Contains(v)?v!:choices[0];
 static Color Tone(Color c,double f)=>Color.FromRgb((byte)Math.Clamp(c.R*f,0,255),(byte)Math.Clamp(c.G*f,0,255),(byte)Math.Clamp(c.B*f,0,255));
 static Brush Brush(Color c)=>new SolidColorBrush(c);
 static Brush Hex(string value)=>Brush((Color)ColorConverter.ConvertFromString(value));
 static double Frac(double v)=>v-Math.Floor(v);
 static Geometry Path(string data){var g=Geometry.Parse(data);g.Freeze();return g;}
 internal static Motion FromEvent(string k)=>k switch {
  "chat-typing"=>Motion.Typing,"chat-sent"=>Motion.Look,"dot-working"=>Motion.Thinking,"dot-done" or "chat-reply" or "timer" or "codex"=>Motion.Success,
  "notice"=>Motion.Alert,"network-down"=>Motion.Error,"network-up"=>Motion.Greeting,"hover"=>Motion.Look,"click"=>Motion.Wink,_=>Motion.Idle};
 internal static DrawingImage Draw(string shape,string color,string eyes,string accessory,string finish,Motion motion,double seconds,double beat=0,bool animate=true) {
  var preset=Find(shape); var c=(Color)ColorConverter.ConvertFromString(SafeColor(color));eyes=Safe(eyes,EyeStyles);accessory=Safe(accessory,Extras);finish=Safe(finish,Finishes);
  seconds=double.IsFinite(seconds)?Math.Max(0,seconds):0;beat=double.IsFinite(beat)?Math.Clamp(beat,0,1):0;
  if(!animate){motion=Motion.Idle;seconds=0;beat=0;}
  double t=seconds, wave=2*Math.PI*t, s=Math.Sin(wave), bob=animate?1.3*Math.Sin(wave*.75):0, turn=0, sx=1,sy=1, gl=0, blink=1,gaze=0, mouth=0;
  double envelope=Math.Sin(Math.PI*Frac(t/1.25));
  switch(motion){
   case Motion.Idle: sy+=.018*Math.Sin(wave*.7);if(animate&&Frac(t/3.9)>.94)blink=.16;break;
   case Motion.Music: bob-=4*beat;turn=3.2*s*beat;sy-=.065*beat;sx+=.045*beat;mouth=.5;gl=beat;break;
   case Motion.Typing: turn=2*s;gaze=2;sx+=.025*Math.Abs(s);sy-=.027*Math.Abs(s);gl=.35;break;
   case Motion.Thinking: turn=-7*envelope;gaze=2.5*s;blink=.76;mouth=-.4;gl=.45;break;
   case Motion.Greeting: turn=9*s*envelope;bob-=3*envelope;mouth=.65;gl=.5;break;
   case Motion.Success: bob-=8*Math.Abs(Math.Sin(Math.PI*t));turn=4*s;mouth=1;gl=.8;break;
   case Motion.Alert: sy+=.07*envelope;sx-=.04*envelope;bob-=4*envelope;mouth=.8;gl=1;break;
   case Motion.Error: turn=6*Math.Sin(wave*2.4)*envelope;blink=.65;mouth=-1;gl=.5;break;
   case Motion.Wink: blink=1;turn=5*envelope;mouth=.9;break;
   case Motion.Look: gaze=3.5*s;turn=5*s;break;
   case Motion.Sleep: blink=.12;sy+=.035*s;bob=1.5*s;mouth=-.25;break;
   case Motion.Surprise: blink=1.25;sy+=.10*envelope;sx-=.045*envelope;mouth=1;gl=.75;break;
  }
  var group=new DrawingGroup();using(var dc=group.Open()){
   dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,128,128));
   if(gl>.03){var halo=Color.FromArgb((byte)(24+35*gl),c.R,c.G,c.B);dc.DrawEllipse(Brush(halo),null,new Point(64,67),50+3*gl,48+3*gl);}
   dc.PushTransform(new TranslateTransform(0,bob));dc.PushTransform(new RotateTransform(turn,64,65));dc.PushTransform(new ScaleTransform(sx,sy,64,65));
   if(preset.Id=="orbit"){dc.PushTransform(new RotateTransform(-19,64,69));dc.DrawEllipse(null,new Pen(Brush(Tone(c,1.1)),3.1),new Point(64,69),58,23);dc.Pop();}
   if(preset.Id=="sprout"){dc.DrawGeometry(Brush(Tone(c,.9)),new Pen(Hex("#284B40"),1.6),Path("M 64,34 C 45,29 34,20 34,11 C 51,10 64,18 64,34 Z M 64,33 C 65,15 79,9 94,12 C 90,28 76,33 64,33 Z")); }
   Brush body=finish=="glass"?new RadialGradientBrush{GradientOrigin=new Point(.27,.18),Center=new Point(.46,.45),RadiusX=.73,RadiusY=.8,GradientStops=new GradientStopCollection{new GradientStop(Tone(c,1.22),0),new GradientStop(c,.53),new GradientStop(Tone(c,.55),1)}}:new LinearGradientBrush(c,Tone(c,.68),55);
   dc.DrawGeometry(body,new Pen(Brush(Tone(c,.48)),2.0),Geometries[preset.Id]);
   if(preset.Id=="prism"){dc.DrawGeometry(Brush(Color.FromArgb(45,255,255,255)),null,Path("M 64,10 L 105,32 L 77,48 L 18,43 Z"));dc.DrawGeometry(Brush(Color.FromArgb(45,0,0,0)),null,Path("M 77,48 L 112,72 L 91,105 L 50,114 Z"));}
   if(preset.Id=="rover"){dc.DrawRoundedRectangle(Brush(Tone(c,.48)),null,new Rect(41,12,46,12),5,5);dc.DrawRectangle(Brush(Tone(c,1.18)),null,new Rect(51,14,26,3));}
   if(preset.Id=="capsule"){dc.DrawRoundedRectangle(Brush(Tone(c,.55)),null,new Rect(43,101,42,8),4,4);}
   if(preset.Id=="whale"){dc.DrawEllipse(Brush(Color.FromArgb(78,255,255,255)),null,new Point(82,40),9,4);}
   if(finish=="glass"){dc.DrawEllipse(Brush(Color.FromArgb(95,255,255,255)),null,new Point(43,37),10,5);dc.DrawEllipse(Brush(Color.FromArgb(42,255,255,255)),null,new Point(30,50),3,5);}
   // Consistent instrument-panel face, legible at a 34 px icon.
   var panel=new Rect(36,53,56,33); if(preset.Id=="manta")panel=new Rect(39,55,50,30);
   dc.DrawRoundedRectangle(Hex("#152634"),new Pen(Brush(Color.FromArgb(155,255,255,255)),1.15),panel,15,15);
   dc.DrawRoundedRectangle(Brush(Color.FromArgb(50,c.R,c.G,c.B)),null,new Rect(panel.X+4,panel.Y+3,panel.Width-8,6),3,3);
   var eyeBrush=Hex("#E6FAFF");double x1=51+gaze,x2=77+gaze,y=67, ry=eyes=="sleepy"?2.6:eyes=="smile"?2.8:5.4;
   for(int i=0;i<2;i++){var x=i==0?x1:x2;var height=Math.Max(.9,ry*blink*(motion==Motion.Wink&&i==0?.18:1));
    if(eyes=="star"&&height>3){dc.DrawGeometry(eyeBrush,null,Path(FormattableString.Invariant($"M {x},{y-6} L {x+2},{y-2} L {x+6},{y} L {x+2},{y+2} L {x},{y+6} L {x-2},{y+2} L {x-6},{y} L {x-2},{y-2} Z")));}
    else if((eyes=="smile"||motion==Motion.Success)&&height>1.9){var g=Path(FormattableString.Invariant($"M {x-5},{y+2} Q {x},{y-6} {x+5},{y+2}"));dc.DrawGeometry(null,new Pen(eyeBrush,2.6){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},g);}
    else dc.DrawEllipse(eyeBrush,null,new Point(x,y),4.15,height);
   }
   if(motion==Motion.Surprise||motion==Motion.Alert)dc.DrawEllipse(eyeBrush,null,new Point(64,77),2.2,2.7);
   else dc.DrawGeometry(null,new Pen(eyeBrush,1.4){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},Path(FormattableString.Invariant($"M 60,77 Q 64,{77+3*mouth} 68,77")));
   dc.DrawEllipse(Brush(Color.FromArgb(140,240,139,154)),null,new Point(43,77),2.1,1.2);dc.DrawEllipse(Brush(Color.FromArgb(140,240,139,154)),null,new Point(85,77),2.1,1.2);
   switch(accessory){
    case "antenna":dc.DrawLine(new Pen(Hex("#243850"),3),new Point(64,27),new Point(64,12));dc.DrawEllipse(Hex("#F0B65D"),new Pen(Hex("#3C3543"),1.2),new Point(64,10),5,5);break;
    case "headphones":dc.DrawGeometry(null,new Pen(Hex("#263547"),5){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},Path("M 27,67 C 20,23 108,23 101,67"));dc.DrawRoundedRectangle(Hex("#DEE9F4"),new Pen(Hex("#263547"),2),new Rect(20,63,14,25),6,6);dc.DrawRoundedRectangle(Hex("#DEE9F4"),new Pen(Hex("#263547"),2),new Rect(94,63,14,25),6,6);break;
    case "scarf":dc.DrawGeometry(Hex("#FB8C82"),new Pen(Hex("#693E4A"),1.2),Path("M 36,92 Q 64,106 93,92 L 91,101 Q 79,106 69,104 L 80,118 L 68,119 L 62,105 Q 47,105 35,99 Z"));break;
    case "visor":dc.DrawRoundedRectangle(Brush(Color.FromArgb(60,116,233,255)),new Pen(Hex("#A9EFF6"),1.5),new Rect(33,50,62,39),16,16);break;
   }
   dc.Pop();dc.Pop();dc.Pop();
   if(motion is Motion.Thinking or Motion.Typing or Motion.Success or Motion.Alert or Motion.Surprise){
    var p=motion==Motion.Alert?Hex("#FFBF74"):Hex("#F5E8FF");double move=Frac(t*1.1);
    for(int i=0;i<3;i++){double a=(move+i/3d)*2*Math.PI;double x=64+54*Math.Cos(a), yy=65+46*Math.Sin(a);dc.DrawEllipse(p,null,new Point(x,yy),1.2+1.4*Math.Abs(Math.Sin(a)),1.2+1.4*Math.Abs(Math.Sin(a)));}
   }
  }
  group.Freeze(); var img=new DrawingImage(group);img.Freeze();return img;
 }
}

