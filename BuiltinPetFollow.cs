
using System.IO;
using System.Windows.Media.Imaging;
internal sealed class BuiltinPetFollow {
 internal string? Current {get; private set;} internal bool UnsupportedSelection {get; private set;}
 internal BitmapSource? Image {get; private set;}
 internal void Reset(){Current=null;Image=null;}
 internal async Task<bool> Refresh(Func<ActiveCodexPet?> read,Action<string?,BitmapSource?> apply,CancellationToken ct){
  var selection=await Task.Run(read,ct);
  UnsupportedSelection=false; if(selection is null||selection.Id==Current)return false;
  if(selection.Id=="default"){Current=selection.Id;Image=null;apply(null,null);return true;}
  bool builtin=BuiltinPetMedia.PublicLinks.ContainsKey(selection.Id);
  var bytes=builtin?await BuiltinPetMedia.Download(selection.Id,ct):await Task.Run(()=>LocalCodexPet.Read(selection.Id),ct); if(!builtin&&bytes is null){UnsupportedSelection=true;return false;}
  var rechecked=await Task.Run(read,ct);
  if(rechecked!=selection||ct.IsCancellationRequested)return false; if(bytes is null)throw new InvalidDataException("Builtin atlas response unavailable");
  var b=LocalCodexPet.Decode(bytes);
  if(b is null)throw new InvalidDataException("Builtin atlas format unsupported");
  Current=selection.Id;Image=b;apply(Current,b);return true;
 }
}








