#if COMPANIONQA
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
sealed partial class Island {
 static RenderTargetBitmap BitmapOf(ImageSource img,int size=128){
  var v=new DrawingVisual();using(var dc=v.RenderOpen())dc.DrawImage(img,new Rect(0,0,size,size));
  var b=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);b.Render(v);return b;
 }
 static string PixelHash(ImageSource img){var b=BitmapOf(img,96);byte[] p=new byte[96*96*4];b.CopyPixels(p,96*4,0);if(!Enumerable.Range(0,96*96).Any(i=>p[i*4+3]>32))throw new InvalidDataException("Empty portrait");return Convert.ToHexString(SHA256.HashData(p));}
 static void SavePng(BitmapSource b,string file){using var fs=File.Create(file);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));enc.Save(fs);}
 static void Label(DrawingContext dc,string s,double x,double y,double size,Brush brush,bool bold=false){
  var tf=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,bold?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal);
  var t=new FormattedText(s,CultureInfo.GetCultureInfo("ru-RU"),FlowDirection.LeftToRight,tf,size,brush,1);
  dc.DrawText(t,new Point(x,y));
 }
 static BitmapSource ContactFrame(PulseMascot.Motion motion,double time,bool video){
  var vis=new DrawingVisual();using(var dc=vis.RenderOpen()){
   var bg=new LinearGradientBrush(Color.FromRgb(18,29,43),Color.FromRgb(9,13,22),65);dc.DrawRectangle(bg,null,new Rect(0,0,720,1080));
   var accent=new SolidColorBrush(Color.FromRgb(118,229,193));var white=new SolidColorBrush(Color.FromRgb(244,247,250));var muted=new SolidColorBrush(Color.FromRgb(160,177,196));
   Label(dc,"PULSE  /  COMPANIONS",36,29,19,accent,true);
   Label(dc,"Свои персонажи",36,60,40,white,true);
   string desc=video?motion switch{PulseMascot.Motion.Music=>"ДЕМО: ДВИЖЕНИЕ В РИТМ",PulseMascot.Motion.Typing=>"ДЕМО: ПЕЧАТЬ НА КЛАВИАТУРЕ",PulseMascot.Motion.Alert=>"ДЕМО: УВЕДОМЛЕНИЯ",PulseMascot.Motion.Thinking=>"ДЕМО: РАЗМЫШЛЕНИЕ",_=>"ДЕМО: ЭМОЦИИ"}:"11 оригинальных моделей • общий движок";
   Label(dc,desc,37,116,16,muted,true);
   var panel=new SolidColorBrush(Color.FromArgb(198,31,44,61));var outline=new Pen(new SolidColorBrush(Color.FromRgb(57,75,94)),1);
   for(int i=0;i<PulseMascot.Shapes.Length;i++){
    var pr=PulseMascot.Shapes[i];int col=i%3,row=i/3;double x=34+col*220,y=155+row*207;
    dc.DrawRoundedRectangle(panel,outline,new Rect(x,y,210,195),16,16);
    double phase=time+i*.11;double beat=motion==PulseMascot.Motion.Music?Math.Pow(Math.Max(0,Math.Sin(time*9.7)),2):0;
    var accessory=i is 2 or 10?"antenna":i is 1 or 7?"headphones":i==8?"scarf":"none";
    var img=PulseMascot.Draw(pr.Id,pr.DefaultColor,i==3?"star":i==9?"sleepy":"round",accessory,i==3?"matte":"glass",motion,phase,beat);
    dc.DrawImage(img,new Rect(x+43,y+12,124,124));
    Label(dc,pr.Name,x+17,y+143,20,white,true);
    Label(dc,"PULSE  /  "+(i+1).ToString("00"),x+17,y+169,10,muted);
   }
   dc.DrawRoundedRectangle(panel,outline,new Rect(474,776,210,195),16,16);
   Label(dc,"10 цветов",490,793,19,white,true);Label(dc,"Глаза · аксессуары",490,822,12,muted);
   for(int i=0;i<PulseMascot.Colors.Length;i++){var c=(Color)ColorConverter.ConvertFromString(PulseMascot.Colors[i].Hex);dc.DrawEllipse(new SolidColorBrush(c),null,new Point(505+(i%5)*33,860+(i/5)*38),11,11);}
   Label(dc,"Стекло / матовый",490,937,12,muted);
   Label(dc,"Прототип движка Windows • 0.40.3",36,1011,16,muted);
   dc.DrawRectangle(accent,null,new Rect(36,1047,648*(video?Math.Clamp(time/8,0,1):1),3));
  }
  var bmp=new RenderTargetBitmap(720,1080,96,96,PixelFormats.Pbgra32);bmp.Render(vis);return bmp;
 }
 internal static void RunMascotQa(string dir){
  var log=Path.Combine(dir,"mascot-qa.txt");var result=new List<string>();
  try{
   QaStudioDir=Path.GetFullPath(dir);var app=new Application();
   if(NormalizeMode(PulseMascot.Mode,false,false)!=PulseMascot.Mode||NormalizeMode("Dot",false,true)!="Dot"||NormalizeMode("Скрыть",true,false)!="Скрыть")throw new InvalidDataException("Mode normalization regression");
   var old=JsonSerializer.Deserialize<LayoutPrefs>("{}");if(old==null||old.MascotShape!="spark")throw new InvalidDataException("Old preferences no longer load");
   var prefs=new LayoutPrefs(RightMode:PulseMascot.Mode,MascotShape:"owl",MascotColor:"#E9A8CF",MascotEyes:"star",MascotAccessory:"scarf",MascotFinish:"matte");if(JsonSerializer.Deserialize<LayoutPrefs>(JsonSerializer.Serialize(prefs))!=prefs)throw new InvalidDataException("Persona selection does not persist");
   result.Add("PASS mode available without Codex; old settings retained; profile serialization");
   var ids=new HashSet<string>();int motionChecks=0;
   foreach(var shape in PulseMascot.Shapes){var first=PixelHash(PulseMascot.Draw(shape.Id,shape.DefaultColor,"round","none","glass",PulseMascot.Motion.Idle,0));
    if(!ids.Add(first))throw new InvalidDataException("Duplicate shapes");
    foreach(PulseMascot.Motion m in Enum.GetValues<PulseMascot.Motion>()){
      var a=PixelHash(PulseMascot.Draw(shape.Id,shape.DefaultColor,"round","none","glass",m,.13,.3));
      var b=PixelHash(PulseMascot.Draw(shape.Id,shape.DefaultColor,"round","none","glass",m,.81,.9));
      if(a==b)throw new InvalidDataException("Static "+shape.Id+" "+m);motionChecks++;
    }
   }
   if(ids.Count!=11||motionChecks!=132)throw new InvalidDataException("Wrong test coverage");
   var colors=PulseMascot.Colors.Select(c=>PixelHash(PulseMascot.Draw("rover",c.Hex,"round","none","glass",PulseMascot.Motion.Idle,0))).Distinct().Count();
   if(colors!=10)throw new InvalidDataException("Color palette missing values");
   foreach(var eye in PulseMascot.EyeStyles)PixelHash(PulseMascot.Draw("rover","#65D6E8",eye,"none","glass",PulseMascot.Motion.Idle,.2));
   foreach(var extra in PulseMascot.Extras)PixelHash(PulseMascot.Draw("rover","#65D6E8","round",extra,"glass",PulseMascot.Motion.Idle,.2));
   var reduced1=PixelHash(PulseMascot.Draw("rover","#65D6E8","round","none","glass",PulseMascot.Motion.Music,2,.7,false));var reduced2=PixelHash(PulseMascot.Draw("rover","#65D6E8","round","none","glass",PulseMascot.Motion.Alert,7,1,false));if(reduced1!=reduced2)throw new InvalidDataException("Reduced motion not honored");
   result.Add("PASS 11 distinct shapes, 12 animated states each, 10 colors, eye/accessory render and reduced motion");
   var w=new Island(true);w.layout=prefs;w.ApplyBadges();
   if(w.avatarButton.Visibility!=Visibility.Visible||w.rightEmoji.Visibility==Visibility.Visible||w.avatarButton.Source is not DrawingImage)throw new InvalidDataException("Mascot not visible on right side");
   w.DotEventMotion("chat-typing");
   if(SystemParameters.ClientAreaAnimation&&w.mascotMotion!=PulseMascot.Motion.Typing)throw new InvalidDataException("Keyboard event not routed");
   w.DotEventMotion("notice");if(SystemParameters.ClientAreaAnimation&&w.mascotMotion!=PulseMascot.Motion.Alert)throw new InvalidDataException("Notice event not routed");
   var before=w.avatarButton.Source;w.UpdateDotFace();if(!ReferenceEquals(w.avatarButton.Source,before))throw new InvalidDataException("Native Dot overwrote original mascot");
   w.layout=w.layout with{RightMode="Свой эмодзи"};w.ApplyBadges();if(w.avatarButton.Visibility==Visibility.Visible||w.rightEmoji.Visibility!=Visibility.Visible)throw new InvalidDataException("Emoji fallback broken");
   w.Close();result.Add("PASS actual WPF Island mode, keyboard/notification event routing, native Dot isolation, emoji fallback");
   SavePng(ContactFrame(PulseMascot.Motion.Idle,0,false),Path.Combine(dir,"Pulse-original-characters.png"));
   var frames=Path.Combine(dir,"preview-frames");Directory.CreateDirectory(frames);
   PulseMascot.Motion[] demo=[PulseMascot.Motion.Music,PulseMascot.Motion.Typing,PulseMascot.Motion.Thinking,PulseMascot.Motion.Alert,PulseMascot.Motion.Success];
   for(int i=0;i<180;i++){double time=i/24d;var m=demo[Math.Min(demo.Length-1,(int)(time/1.5))];SavePng(ContactFrame(m,time,true),Path.Combine(frames,$"frame{i:D4}.png"));}
   result.Add("PASS rendered 180 preview frames and contact sheet");File.WriteAllLines(log,result);
  }catch(Exception ex){result.Add("FAIL "+ex);File.WriteAllLines(log,result);Environment.ExitCode=1;}
 }
}
#endif

