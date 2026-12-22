
using System.IO;
using System.Text.Json;
using System.Net.Http;
using System.Windows;
using System.Windows.Media.Imaging;
static class BuiltinPetMedia{
 static readonly Dictionary<string,string> Links=JsonSerializer.Deserialize<Dictionary<string,string>>(@"{""codex"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/codex-spritesheet-v4.webp"",""dewey"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/dewey-spritesheet-v4.webp"",""fireball"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/fireball-spritesheet-v4.webp"",""hoots"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/hoots-spritesheet-v4.webp"",""rocky"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/rocky-spritesheet-v4.webp"",""seedy"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/seedy-spritesheet-v4.webp"",""stacky"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/stacky-spritesheet-v4.webp"",""bsod"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/bsod-spritesheet-v4.webp"",""null-signal"":""https://cdn.openai.com/c6d7b0d0-3abf-40b5-9d0c-ecd2b9364692/null-signal-spritesheet-v4.webp""}")!;
 internal static IReadOnlyDictionary<string,string> PublicLinks=>Links;
 internal static BitmapSource? DecodeWebp(byte[] b){
  if(b.Length is <30 or >12000000||!b.AsSpan(0,4).SequenceEqual("RIFF"u8)||!b.AsSpan(8,4).SequenceEqual("WEBP"u8))return null;
  var t=b.AsSpan(12,4);
  int w=0,h=0;
  if(t.SequenceEqual("VP8X"u8)){w=1+b[24]+(b[25]<<8)+(b[26]<<16);h=1+b[27]+(b[28]<<8)+(b[29]<<16);}
  else if(t.SequenceEqual("VP8L"u8)&&b[20]==0x2f){uint bits=System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(21,4));w=1+(int)(bits&16383);h=1+(int)((bits>>14)&16383);}
  else if(t.SequenceEqual("VP8 "u8)&&b[23]==0x9d&&b[24]==0x01&&b[25]==0x2a){w=(b[26]+(b[27]<<8))&16383;h=(b[28]+(b[29]<<8))&16383;}
  if(w!=1536||h is not (1872 or 2288))return null;
  using var m=new MemoryStream(b,false);
  var bm=BitmapDecoder.Create(m,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
  if(bm.PixelWidth!=w||bm.PixelHeight!=h)return null;
  bm.Freeze(); return bm;
 }
 internal static async Task<byte[]?> Download(string id,CancellationToken token){
  if(!Links.TryGetValue(id,out var href)||!Uri.TryCreate(href,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.IdnHost!="cdn.openai.com"||uri.Port!=443||uri.Query.Length>0||uri.UserInfo.Length>0||uri.Fragment.Length>0)return null;
  using var ct=CancellationTokenSource.CreateLinkedTokenSource(token);ct.CancelAfter(TimeSpan.FromSeconds(12));
  using var hc=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false});
  using var resp=await hc.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,ct.Token);
  if(!resp.IsSuccessStatusCode||resp.Content.Headers.ContentLength is >12000000)return null;
  using var s=await resp.Content.ReadAsStreamAsync(ct.Token);using var m=new MemoryStream();var buf=new byte[32768];int n;
  while((n=await s.ReadAsync(buf.AsMemory(),ct.Token))>0){if(m.Length+n>12000000)return null;m.Write(buf,0,n);}return m.ToArray();
 }
}
