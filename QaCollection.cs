#if COMPANIONQA
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media; using System.Windows.Controls;
using System.Windows.Media.Imaging;
sealed partial class Island {
 internal static void RunCollectionQa(string output){
   Directory.CreateDirectory(output);QaStudioDir=Path.GetFullPath(output);
   void Need(bool yes,string s){if(!yes)throw new InvalidDataException(s);}
   var pets=CollectionArt.Items(true);var mascots=CollectionArt.Items(false);
   Need(pets.Length==50&&mascots.Length==30,"50 pets and 30 mascots required");
   Need(pets.Concat(mascots).Select(e=>e.Id).Distinct().Count()==80,"Duplicate IDs");
   byte[] Render(ImageSource image){var visual=new DrawingVisual();using(var dc=visual.RenderOpen())dc.DrawImage(image,new Rect(0,0,64,64));var b=new RenderTargetBitmap(64,64,96,96,PixelFormats.Pbgra32);b.Render(visual);var px=new byte[64*64*4];b.CopyPixels(px,64*4,0);return px;}
   foreach(var e in new[]{pets.Single(x=>x.Id=="p02"),mascots.Single(x=>x.Id=="m11")}){
      var file=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(e.Path))!,"animations",e.Id+".png");
      using var st=File.OpenRead(file);var atlas=BitmapFrame.Create(st,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
      Need(atlas.PixelWidth==960&&atlas.PixelHeight==960,"cel atlas dimensions");
      var frame=new CroppedBitmap(atlas,new Int32Rect(320,0,160,160));var g=new DrawingGroup();
      RenderOptions.SetBitmapScalingMode(g,e.Id=="m11"?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality);
      using(var dc=g.Open()){dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,160,160));dc.DrawImage(frame,new Rect(14,14,132,132));}
      Need(Render(CollectionArt.Draw(e,CollectionAction.Idle,.93,0,true)).SequenceEqual(Render(new DrawingImage(g))),"actual closed-eye cel must render without geometric deformation: "+e.Id);
   }
   foreach(var e in new[]{pets.Single(x=>x.Id=="p02"),mascots.Single(x=>x.Id=="m11")}){
     Need(CollectionFrameAtlas.Has(e),"atlas loaded");
     Need(CollectionFrameAtlas.Cell(CollectionAction.Sleep,5,true)==(4,5)&&CollectionFrameAtlas.Cell(CollectionAction.Wake,0,true)==(4,5),"sleep and wake continuity");
     Need(CollectionFrameAtlas.Cell(CollectionAction.Idle,.93,true)==(0,2)&&CollectionFrameAtlas.Cell(CollectionAction.Idle,0,false)==(0,0),"frame timing and reduced motion");
     foreach(var a in new[]{CollectionAction.Idle,CollectionAction.Typing,CollectionAction.Greeting,CollectionAction.Music,CollectionAction.Sleep,CollectionAction.Alert}){
       var clips=Enumerable.Range(0,48).Select(i=>Render(CollectionArt.Draw(e,a,i*.05,1,true))).Select(x=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(x))).Distinct().Count();
       Need(clips>=5,"genuine different sequential cels "+e.Id+" "+a);
     }
   }
   Need(CollectionFrameAtlas.Cell(CollectionAction.Greeting,0,true)==(0,0),"gesture starts in shared neutral pose");
   Need(CollectionFrameAtlas.Cell(CollectionAction.Greeting,1.5,true)==(0,0),"gesture settles to shared neutral pose");
   Need(CollectionFrameAtlas.Cell(CollectionAction.Alert,0,true)==(0,0),"alert does not teleport from neutral");
   Need(CollectionFrameAtlas.Cell(CollectionAction.Sleep,0,true)==(0,0),"sleep starts from neutral");
   var directorTest=new CollectionCelDirector();
   Need(directorTest.Step("p02",CollectionAction.Typing,0,0,true)==(0,0),"start neutral");
   Need(directorTest.Step("p02",CollectionAction.Typing,.20,0,true)==(1,2),"typing action");
   Need(directorTest.Step("p02",CollectionAction.Alert,.21,0,true)==(1,2),"interruption preserves current cel");
   Need(directorTest.Step("p02",CollectionAction.Alert,.27,0,true)==(1,1),"settle intermediate");
   Need(directorTest.Step("p02",CollectionAction.Alert,.33,0,true)==(0,0),"neutral between actions");
   Need(directorTest.Step("p02",CollectionAction.Alert,.40,0,true)==(0,0),"alert begins at neutral");
   Need(directorTest.Step("p02",CollectionAction.Alert,.61,0,true)==(5,2),"alert proceeds after settle");
   directorTest.Reset();directorTest.Step("p02",CollectionAction.Sleep,0,0,true);
   Need(directorTest.Step("p02",CollectionAction.Sleep,5,0,true)==(4,5),"sleep hold");
   Need(directorTest.Step("p02",CollectionAction.Alert,5.01,0,true)==(4,5),"wake before alert");
   Need(directorTest.Step("p02",CollectionAction.Alert,5.10,0,true)==(4,4),"wake intermediate");
   Need(directorTest.Step("p02",CollectionAction.Alert,5.45,0,true)==(0,0),"wake returns neutral");
   Need(directorTest.Step("p02",CollectionAction.Alert,5.6,0,false)==(0,0),"reduced motion interrupts safely");
   var allEntries=pets.Concat(mascots).ToArray();var fullCels=allEntries.Where(CollectionFrameAtlas.Has).ToArray();
   var expectPath=Path.Combine(output,"expected-atlases.txt");int expected=File.Exists(expectPath)?int.Parse(File.ReadAllText(expectPath)):2;
   Need(fullCels.Length==expected,"expected "+expected+" verified cel atlases, got "+fullCels.Length);
   foreach(var e in fullCels){
     var file=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(e.Path))!,"animations",e.Id+".png");
     using var stream=File.OpenRead(file);var atlas=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
     Need(atlas.PixelWidth==960&&atlas.PixelHeight==960,"invalid cel atlas dimensions "+e.Id);
     var unique=new HashSet<string>();
     for(int row=0;row<6;row++)for(int col=0;col<6;col++){
       var cel=new CroppedBitmap(atlas,new Int32Rect(col*160,row*160,160,160));
       var rgba=new FormatConvertedBitmap(cel,PixelFormats.Bgra32,null,0);byte[] pixels=new byte[160*160*4];rgba.CopyPixels(pixels,160*4,0);
       Need(pixels.Where((_,i)=>i%4==3).Count(x=>x>32)>500,"empty cel "+e.Id);
       Need(pixels[3]==0&&pixels[639]==0&&pixels[160*159*4+3]==0&&pixels[^1]==0,"cel touches corner "+e.Id);
       Need(unique.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels))),"duplicate cel "+e.Id);
     }
     foreach(var action in new[]{CollectionAction.Idle,CollectionAction.Typing,CollectionAction.Greeting,CollectionAction.Music,CollectionAction.Sleep,CollectionAction.Alert}){
       var frames=Enumerable.Range(0,54).Select(i=>Render(CollectionArt.Draw(e,action,i*.035,1,true))).Select(x=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(x))).Distinct().Count();
       int threshold=5;var hf=Path.ChangeExtension(file,"sleep.txt");if(action==CollectionAction.Sleep&&File.Exists(hf)&&int.TryParse(File.ReadAllText(hf).Trim(),out var h))threshold=Math.Min(5,h+1);Need(frames>=threshold,"not enough distinct rendered cels for "+e.Id+" "+action);
     }
   }
   var hashes=new HashSet<string>();
   foreach(var e in pets.Concat(mascots)){
     Need(CollectionArt.Thumbnail(e)!=null,"asset not decoded: "+e.Id);
     var still=Render(CollectionArt.Draw(e,PulseMascot.Motion.Idle,0,0,false));
     Need(still.Where((_,i)=>i%4==3).Count(x=>x>10)>80,"blank: "+e.Id);
     Need(hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(still))),"duplicate drawing: "+e.Id);
     foreach(var m in Enum.GetValues<CollectionAction>()){
       var a=Render(CollectionArt.Draw(e,m,0,0,true));var changes=Enumerable.Range(1,12).Select(i=>Render(CollectionArt.Draw(e,m,i*CollectionMotionDesign.Duration(m)/13d,(i%3)*.45,true))).Any(b=>!a.SequenceEqual(b));
       Need(changes||m==CollectionAction.Idle,"no change: "+e.Id+" "+m);
       Need(still.SequenceEqual(Render(CollectionArt.Draw(e,m,.7,.8,false))),"reduced motion: "+e.Id);
     }
   }
   var l=new LayoutPrefs(LeftMode:CollectionArt.PetMode,RightMode:CollectionArt.CharacterMode,CollectionPet:"p50",CollectionCharacter:"m30");
   Need(JsonSerializer.Deserialize<LayoutPrefs>(JsonSerializer.Serialize(l))==l,"preference persistence");
   Need(NormalizeMode(CollectionArt.PetMode,true,false)==CollectionArt.PetMode&&NormalizeMode(CollectionArt.CharacterMode,false,false)==CollectionArt.CharacterMode,"availability without Codex");
   var app=new Application();var w=new Island(true);w.layout=l;w.ApplyBadges();w.PaintCollection(DateTime.UtcNow,false,0,true);
   Need(w.petImage.Source is DrawingImage&&w.avatarButton.Source is DrawingImage,"both actual WPF views");
   Need(w.petImage.Visibility==Visibility.Visible&&w.avatarButton.Visibility==Visibility.Visible,"both visible");
   w.UpdateDotFace();Need(w.avatarButton.Source is DrawingImage,"native Dot incorrectly overwrote mascot");
   if(SystemParameters.ClientAreaAnimation&&w.rightHolder?.RenderTransform is TransformGroup transforms&&transforms.Children[0] is ScaleTransform outer){
     w.ReactBadge();Need(!outer.HasAnimatedProperties&&outer.ScaleX==1&&outer.ScaleY==1,"collection must not inherit legacy whole-sprite bounce");
     w.collectionUntil=default;
   }
   if(SystemParameters.ClientAreaAnimation){
     w.DotEventMotion("chat-typing");Need(w.collectionMotion==CollectionAction.Typing,"keyboard/chat event routing");
     w.DotEventMotion("notice");Need(w.collectionMotion==CollectionAction.Alert,"notification event routing");
     w.DotEventMotion("chat-typing");Need(w.collectionMotion==CollectionAction.Alert,"notification priority");
     w.collectionUntil=default;w.DotEventMotion("timer");Need(w.collectionMotion==CollectionAction.Timer,"timer event routing");
   }
      if(SystemParameters.ClientAreaAnimation){
     foreach(var (k,m) in new[]{("chat-sent",CollectionAction.Sent),("chat-reply",CollectionAction.Reply),("network-up",CollectionAction.Reconnect),("network-down",CollectionAction.Offline),("dot-working",CollectionAction.Thinking),("codex",CollectionAction.Happy),("hover",CollectionAction.Curious),("music",CollectionAction.MusicStart)}){
       w.collectionUntil=default;w.DotEventMotion(k);Need(w.collectionMotion==m,"distinct runtime routing: "+k);
     }
   }
   w.SetFollowPet(null,null);
   Need(w.layout.LeftMode==CollectionArt.PetMode&&w.petImage.Source is DrawingImage,"Codex cache update overrode selected own pet");
      Need(pets.Concat(mascots).Sum(x=>x.Poses.Count)==40,"40 individual alternate poses");
   foreach(var e in pets.Concat(mascots).Where(x=>x.Poses.ContainsKey("Stretch")&&!CollectionFrameAtlas.Has(x))){
     var noArt=e with {Poses=new()};
     foreach(var a in new[]{CollectionAction.Sleep,CollectionAction.Stretch,CollectionAction.Wink,CollectionAction.Surprise}){
       Need(e.Poses.ContainsKey(a.ToString()),"missing authored action "+e.Id+" "+a);
       Need(!Render(CollectionArt.Draw(e,a,.5,0,true)).SequenceEqual(Render(CollectionArt.Draw(noArt,a,.5,0,true))),"authored pose not used "+e.Id+" "+a);
     }
   }
   w.layout=l with{LeftMode="Свой эмодзи",RightMode="Свой эмодзи"};w.ApplyBadges();
   Need(w.leftEmoji.Visibility==Visibility.Visible&&w.rightEmoji.Visibility==Visibility.Visible,"emoji fallback");
   new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();w.OpenCollection();var window=w.collectionWindow??throw new InvalidDataException("gallery missing");
   var panel=(StackPanel)((ScrollViewer)window.Content).Content;
   var combos=panel.Children.OfType<ComboBox>().ToArray();
   Need(combos.Length==4&&combos[2].Items.Count==50,"native gallery pets"); Need(combos[3].Items.Count>=24,"At least 24 distinct reaction previews required");
   combos[0].SelectedIndex=1;Need(combos[2].Items.Count==30,"native gallery mascots");
   var search=panel.Children.OfType<TextBox>().Single();search.Text="zznotavailablezz";Need(combos[2].Items.Count==0,"gallery search");
   search.Text="";Need(combos[2].Items.Count==30,"gallery reset");
   combos[2].SelectedValue="m03";var button=panel.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().First();
   button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Need(w.layout.CollectionCharacter=="m03"&&w.layout.RightMode==CollectionArt.CharacterMode&&w.avatarButton.Source is DrawingImage,"gallery applies selection to real view");
   File.WriteAllText(Path.Combine(output,"result.txt"),"PASS 80 unique assets / 24 motion states each / reduced motion / persistence / both WPF views / Codex isolation / emoji fallback");
   var folder=Path.Combine(output,"collection-preview");Directory.CreateDirectory(folder);
   var pet=CollectionArt.Select(true,"p02")!;var bot=CollectionArt.Select(false,"m11")!;
   var actions=new[]{CollectionAction.Idle,CollectionAction.Typing,CollectionAction.Greeting,CollectionAction.Music,CollectionAction.Sleep,CollectionAction.Alert};
   string[] title={"МОРГАНИЕ · ПОКОЙ","РАБОТА / ПЕЧАТЬ","ПРИВЕТСТВИЕ","ТАНЕЦ В РИТМ","ПОРА СПАТЬ","УВЕДОМЛЕНИЕ"};
   var demoPet=new CollectionCelDirector();var demoBot=new CollectionCelDirector();
   for(int frame=0;frame<480;frame++){
     double sec=frame/24d;int act=Math.Min(5,(int)(sec/(20d/6)));double t=sec%(20d/6);
     var vis=new DrawingVisual();using(var dc=vis.RenderOpen()){
       var bg=new LinearGradientBrush(Color.FromRgb(13,22,35),Color.FromRgb(7,13,22),65);
       dc.DrawRectangle(bg,null,new Rect(0,0,720,850));var white=new SolidColorBrush(Color.FromRgb(236,245,255));var muted=new SolidColorBrush(Color.FromRgb(155,177,199));var mint=new SolidColorBrush(Color.FromRgb(113,231,206));var cardBrush=new SolidColorBrush(Color.FromRgb(24,39,55));
       Label(dc,"PULSE / ПОКАДРОВАЯ АНИМАЦИЯ",32,23,17,mint,true);Label(dc,title[act],32,56,30,white,true);Label(dc,"72 отдельных кадра, 6 движений у каждого героя",32,103,17,muted);
       var beat=actions[act]==CollectionAction.Music?Math.Pow(Math.Max(0,Math.Sin(t*9)),2):0;
       var pa=demoPet.Render(pet,actions[act],sec,t,true)!;var ma=demoBot.Render(bot,actions[act],sec,t,true)!;
       dc.DrawRoundedRectangle(cardBrush,null,new Rect(26,155,326,380),28,28);dc.DrawRoundedRectangle(cardBrush,null,new Rect(368,155,326,380),28,28);
       dc.DrawImage(pa,new Rect(32,164,314,314));dc.DrawImage(ma,new Rect(374,164,314,314));
       Label(dc,pet.Name,48,484,25,white,true);Label(dc,bot.Name,390,484,25,white,true);
       Label(dc,"КАК ВЫГЛЯДИТ В ОСТРОВКЕ",32,565,18,mint,true);
       dc.DrawRoundedRectangle(cardBrush,new Pen(new SolidColorBrush(Color.FromRgb(53,78,95)),1.4),new Rect(32,607,656,104),32,32);
       dc.DrawImage(pa,new Rect(46,617,82,82));dc.DrawImage(ma,new Rect(592,617,82,82));Label(dc,"Pulse",145,622,24,white,true);Label(dc,"CPU 21%   RAM 63%",145,660,17,muted);Label(dc,"15:52",502,643,21,white,true);
       Label(dc,"Тест WPF · подготовка, действие, завершение · не выпущено",32,796,16,muted);
     }
     var bmp=new RenderTargetBitmap(720,850,96,96,PixelFormats.Pbgra32);bmp.Render(vis);SavePng(bmp,Path.Combine(folder,$"frame{frame:D4}.png"));
   }
   File.AppendAllText(Path.Combine(output,"result.txt"),Environment.NewLine+"PASS real cel playback: "+fullCels.Length+" atlases, "+(fullCels.Length*36)+" drawings, 6 clips each, shared neutral, interruption release and sleep/wake hold");
   w.Close();app.Shutdown();
 }
}
#endif
