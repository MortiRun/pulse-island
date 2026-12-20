using System.IO;
using Windows.Management.Deployment;
sealed partial class Island {
    static string LocalCompanionDir => Path.Combine(StudioDir,"Companions");
    static bool WorkspaceRegistered(){
        try {
            return new PackageManager().FindPackagesForUser("",NativeWorkspace.PackageFamily)
                .Any(p=>p.Id.FamilyName==NativeWorkspace.PackageFamily&&!p.IsFramework);
        } catch { return false; }
    }
    bool companionHost;
    string? CompanionAsset(string name){
        if(!companionHost)return null;
        var localPath=Path.Combine(LocalCompanionDir,name); var dotPack=Path.Combine(AppContext.BaseDirectory,"DotPack"); var dotPath=Path.Combine(dotPack,name); var useDotPack=(name=="Avatar.png"||name.StartsWith("AvatarFrames"+Path.DirectorySeparatorChar,StringComparison.Ordinal))&&File.Exists(Path.Combine(dotPack,"complete.on")); var path=useDotPack?dotPath:localPath;
        try {
            var file=new FileInfo(path);
            return file.Exists&&file.Length>0&&file.Length<=12_000_000?path:null;
        } catch { return null; }
    }
}
