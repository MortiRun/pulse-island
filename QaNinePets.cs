#if COMPANIONQA
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
static class QaNinePets {
 internal static void Run(string report) {
  var rows = new List<string>();
  string[] ids = ["codex","dewey","fireball","hoots","rocky","seedy","stacky","bsod","null-signal"];
  foreach(var id in ids){
   try{
    var bytes=BuiltinPetMedia.Download(id,CancellationToken.None).GetAwaiter().GetResult();
    var img=bytes is null?null:LocalCodexPet.Decode(bytes);
    if(img is null || img.PixelWidth!=1536 || img.PixelHeight!=1872)throw new Exception("invalid atlas");
    int[] counts=[6,8,8,4,5,8,6,6,6]; for(int row=0;row<9;row++)for(int col=0;col<counts[row];col++){ var frame=new CroppedBitmap(img,new System.Windows.Int32Rect(col*192,row*208,192,208));
    var rgba=new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0);
    byte[] pixels=new byte[192*208*4];rgba.CopyPixels(pixels,192*4,0);
    if(!Enumerable.Range(0,192*208).Any(i=>pixels[i*4+3]>32))throw new Exception("empty frame"); }
    rows.Add("PASS "+id+" 9 animation rows "+bytes!.Length);
   }catch(Exception e){rows.Add("FAIL "+id+" "+e.GetType().Name);}
  }
  try {
 var follow=new BuiltinPetFollow();
 ActiveCodexPet selection=new("hoots",null);
 int calls=0; string? applied=null;
 void Apply(string? id,BitmapSource? image){calls++; applied=id; if(id is not null && image is null)throw new Exception("missing image");}
 bool R()=>follow.Refresh(()=>selection,Apply,CancellationToken.None).GetAwaiter().GetResult();
 if(!R()||applied!="hoots"||calls!=1||R())throw new Exception("select / duplicate");
 selection=new("null-signal",null);
 if(!R()||applied!="null-signal"||calls!=2)throw new Exception("switch");
 selection=new("custom:pulse-not-present-qa",null);
 if(R()||!follow.UnsupportedSelection||applied!="null-signal"||calls!=2)throw new Exception("fallback");
 selection=new("default",null);
 if(!R()||applied!=null||follow.Image!=null||calls!=3)throw new Exception("off");
 rows.Add("PASS switch, duplicate, unsupported fallback, and off");
}catch(Exception e){rows.Add("FAIL follow transitions "+e.Message);}
File.WriteAllLines(report,rows);Environment.ExitCode=rows.All(x=>x.StartsWith("PASS "))?0:1;
 }
}
#endif
