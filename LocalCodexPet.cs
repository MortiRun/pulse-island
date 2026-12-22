using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;
internal static class LocalCodexPet {
 internal static bool ValidChoice(string id)=>Regex.IsMatch(id,@"\A(?:custom:)?[a-z0-9_-]{1,72}\z",RegexOptions.CultureInvariant);
 static bool Ordinary(string p)=>(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0;
 static byte[]? ReadLimited(string path,int cap){
  if(!File.Exists(path)||!Ordinary(path))return null;
  using var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
  long n=f.Length;if(n<=0||n>cap)return null;
  var b=new byte[n];f.ReadExactly(b);return f.ReadByte()==-1?b:null;
 }
 internal static byte[]? Read(string id,string? codexHome=null){
  if(!ValidChoice(id)||id=="default")return null;
  string slug=id.StartsWith("custom:",StringComparison.Ordinal)?id[7..]:id;
  try{
   var home=codexHome??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
   var root=Path.Combine(home,"pets");
   var item=Path.Combine(root,slug);
   if(!Directory.Exists(item)||!Ordinary(home)||!Ordinary(root)||!Ordinary(item))return null;
   var manifest=ReadLimited(Path.Combine(item,"pet.json"),16384);if(manifest is null)return null;
   using var j=JsonDocument.Parse(manifest);var o=j.RootElement;
   if(o.ValueKind!=JsonValueKind.Object||!o.TryGetProperty("id",out var m)||m.ValueKind!=JsonValueKind.String||m.GetString()!=slug||
      !o.TryGetProperty("spritesheetPath",out var s)||s.ValueKind!=JsonValueKind.String)return null;
   string? asset=s.GetString();
   return asset is not null&&Regex.IsMatch(asset,@"\A[a-zA-Z0-9_-]{1,72}\.(webp|png)\z",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase)?ReadLimited(Path.Combine(item,asset),12000000):null;
  }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or ArgumentException){return null;}
 }
 internal static BitmapSource? Decode(byte[] b){
  if(b.Length is <32 or >12000000)return null;
  if(b.AsSpan(0,4).SequenceEqual("RIFF"u8))return BuiltinPetMedia.DecodeWebp(b);
  if(!b.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})||!b.AsSpan(12,4).SequenceEqual("IHDR"u8))return null;
  var w=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(16,4));var h=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(20,4));
  if(w!=1536||h is not (1872 or 2288))return null;
  using var m=new MemoryStream(b,false);
  var bmap=new PngBitmapDecoder(m,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
  if(bmap.PixelWidth!=w||bmap.PixelHeight!=h)return null;
  bmap.Freeze();return bmap;
 }
}
