#if COMPANIONQA
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
sealed partial class Island{
 internal static void RunPrivateSyncQa(string dir){
  QaStudioDir=Path.GetFullPath(dir);
  var result=Path.Combine(QaStudioDir,"result.txt");
  var app=new Application();
  try{
   var w=new Island(true);w.followOn=true;w.dotClips.Clear();w.avatarDisk=null;w.avatarButton.Source=null;
   var inputs=File.ReadAllLines(Path.Combine(QaStudioDir,"fixtures.txt"));
   var mark=Path.Combine(DotCloudRoot,"current.txt");
   File.WriteAllText(mark,inputs[0]);if(!w.RefreshCloudDot())throw new Exception("cold start refused Dot");
   var previous=w.avatarDisk;var first=w.dotCloudCurrent;
   File.WriteAllText(mark,inputs[1]);if(!w.RefreshCloudDot()||w.dotCloudCurrent==first||w.avatarDisk==null||ReferenceEquals(previous,w.avatarDisk))throw new Exception("live switch failed");
   if(w.dotClips.Count!=54||w.dotClips.Any(x=>w.DotImages(x.Key)?.Length!=x.Value.Count))throw new Exception("corrupt native clips");
   File.WriteAllText(mark,"invalid");if(!w.RefreshCloudDot()||w.dotCloudCurrent!=inputs[1])throw new Exception("invalid update lost current");
   if(!w.privatePetBank.Refresh(Path.Combine(QaStudioDir,"PetCloud"))||w.privatePetBank.Current is not { } pet)throw new Exception("active pet unavailable");
   w.SetFollowPet(pet.Id,pet.Atlas);if(w.petAtlas==null||w.avatarDisk==null)throw new Exception("companions not loaded together");
   w.ClearCloudDot();if(w.avatarDisk!=null||w.dotClips.Count!=0)throw new Exception("could not return to empty state");
   File.WriteAllText(result,"PASS clean start; live full Dot switch; WPF decoded 54 clips; invalid update retained; genuine active pet loaded alongside Dot; clean fallback restored");
  }catch(Exception e){Environment.ExitCode=1;File.WriteAllText(result,e.ToString());}
 }
}

#endif