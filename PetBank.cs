using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

internal sealed record BankPet(string Revision,string Id,BitmapSource Atlas);
internal sealed class PetBank {
    static bool Hash(string? x)=>x is not null && Regex.IsMatch(x,@"\A[0-9a-f]{64}\z");
    static bool Plain(string p)=> (File.GetAttributes(p)&FileAttributes.ReparsePoint)==0;
    static string Get(JsonElement j,string key)=>j.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    internal BankPet? Current {get;private set;} internal bool IsOff {get;private set;}
    internal bool Refresh(string root){
        try {
            var marker=Path.Combine(root,"current.txt");
            if(!Plain(root)||!Plain(marker)||new FileInfo(marker).Length is <3 or >68)return false;
            var rev=File.ReadAllText(marker).Trim();
            if(rev=="off"){if(IsOff)return false;Current=null;IsOff=true;return true;} if(!Hash(rev)||rev==Current?.Revision)return false;
            var dir=Path.Combine(root,rev);
            var manifest=Path.Combine(dir,"pet.json");
            if(!Plain(dir)||!Plain(manifest)||new FileInfo(manifest).Length is <1 or >2048)return false;
            using var doc=JsonDocument.Parse(File.ReadAllBytes(manifest));
            if(doc.RootElement.ValueKind!=JsonValueKind.Object)return false;
            var j=doc.RootElement;
            var id=Get(j,"id");var sha=Get(j,"sha256");var file=Get(j,"atlas");
            if(!Regex.IsMatch(id,@"\A[a-z0-9_-]{1,72}\z",RegexOptions.CultureInvariant)||id=="default"||sha!=rev||file!="atlas.png")return false;
            var asset=Path.Combine(dir,file);
            if(!Plain(asset)||new FileInfo(asset).Length is <32 or >12000000)return false;
            byte[] bytes=File.ReadAllBytes(asset);
            if(bytes.Length is <32 or >12000000||!bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}))return false;
            if(!bytes.AsSpan(12,4).SequenceEqual("IHDR"u8))return false;
            var w=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16,4));
            var h=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20,4));
            if(w!=1536||h is not (1872 or 2288)||!string.Equals(Convert.ToHexString(SHA256.HashData(bytes)),sha,StringComparison.OrdinalIgnoreCase))return false;
            if(File.ReadAllText(marker).Trim()!=rev)return false;
            using var mem=new MemoryStream(bytes,false);
            var atlas=new PngBitmapDecoder(mem,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
            if(atlas.PixelWidth!=w||atlas.PixelHeight!=h)return false;
            atlas.Freeze();
            Current=new BankPet(rev,id,atlas);IsOff=false;
            return true;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException or InvalidOperationException or System.IO.FileFormatException){return false;}
    }
    internal void Clear(){Current=null;IsOff=false;}
}
