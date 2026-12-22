#if COMPANIONQA
using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
static class QaLocalPet{
 internal static void Run(string home){
  try{
   var asset=Path.Combine(home,"pets","pulse-qa-only");Directory.CreateDirectory(asset);
   string manifest=Path.Combine(asset,"pet.json");
   void M(string id,string file)=>File.WriteAllText(manifest,JsonSerializer.Serialize(new {id,spritesheetPath=file}));
   var p=new byte[1536*1872*4];p[3]=255;
   var source=BitmapSource.Create(1536,1872,96,96,PixelFormats.Bgra32,null,p,1536*4);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(source));
   using(var f=File.Create(Path.Combine(asset,"sprite.png")))enc.Save(f);
   M("pulse-qa-only","sprite.png");
   var bytes=LocalCodexPet.Read("custom:pulse-qa-only",home);
   if(bytes is null||LocalCodexPet.Decode(bytes) is not {PixelWidth:1536,PixelHeight:1872})throw new Exception("decode");
   if(LocalCodexPet.Read("custom:not-saved",home)!=null)throw new Exception("wrong selection");
   M("wrong-id","sprite.png");
   if(LocalCodexPet.Read("custom:pulse-qa-only",home)!=null)throw new Exception("wrong manifest ID accepted");
   M("pulse-qa-only","../../sprite.png");
   if(LocalCodexPet.Read("custom:pulse-qa-only",home)!=null)throw new Exception("traversal accepted");
   M("pulse-qa-only","sprite.png");
   File.WriteAllText(Path.Combine(home,"result.txt"),"PASS local custom PNG loaded; other ID, missing asset and out-of-folder path rejected");
  }catch(Exception e){Environment.ExitCode=2;File.WriteAllText(Path.Combine(home,"result.txt"),"FAIL "+e.Message);}
 }
}
#endif
