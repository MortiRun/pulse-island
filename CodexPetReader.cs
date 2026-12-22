using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

internal sealed record ActiveCodexPet(string Id, Uri? Asset);
internal static class CodexPetReader {
    const string Sql="SELECT scope,key,value FROM settings WHERE key IN ('last-observed-cloud-pet-selection-v1','cloud-pet-artwork-cache') AND length(value)<=524288 LIMIT 65";
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)]string p,out IntPtr d,int f,IntPtr v);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr d,[MarshalAs(UnmanagedType.LPUTF8Str)]string q,int l,out IntPtr s,IntPtr t);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr s);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text(IntPtr s,int i);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_column_bytes(IntPtr s,int i);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr s);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr d);
    static string Col(IntPtr s,int i){var p=sqlite3_column_text(s,i);var n=sqlite3_column_bytes(s,i);return p!=IntPtr.Zero&&n is >0 and <=524288?Marshal.PtrToStringUTF8(p,n)??"":"";}
    static string? Str(JsonElement j,string k)=>j.ValueKind==JsonValueKind.Object&&j.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString():null;
    // Metadata-only detection in this Windows user's standard Codex home. Do not scan other profiles.
    internal static bool HasLocalState(string? codexHome=null){
        try{
            var home=codexHome??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
            var f=new FileInfo(Path.Combine(home,".codex-global-state.sqlite"));
            return f.Exists&&f.Length>0&&(f.Attributes&FileAttributes.ReparsePoint)==0;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){return false;}
    }
    internal static ActiveCodexPet? Read(){
        var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex",".codex-global-state.sqlite");
        IntPtr db=0, st=0;
        try{
            if(!File.Exists(path)||sqlite3_open_v2(path,out db,1,0)!=0||sqlite3_prepare_v2(db,Sql,-1,out st,IntPtr.Zero)!=0)return null;
            var rows=new List<(string scope,string name,string value)>();int rc;
            while((rc=sqlite3_step(st))==100&&rows.Count<64)rows.Add((Col(st,0),Col(st,1),Col(st,2)));
            if(rc!=101)return null;
            var matches=new HashSet<ActiveCodexPet>();
            foreach(var g in rows.GroupBy(r=>r.scope,StringComparer.Ordinal)){
                var a=g.Where(r=>r.name=="cloud-pet-artwork-cache").ToArray();
                var s=g.Where(r=>r.name=="last-observed-cloud-pet-selection-v1").ToArray();
                if(a.Length!=1||s.Length!=1)continue;
                try{
                    using var art=JsonDocument.Parse(a[0].value); using var select=JsonDocument.Parse(s[0].value);
                    var av=art.RootElement;var sv=select.RootElement;
                    var account=Str(av,"accountId");var user=Str(av,"userId");
                    if(account==null||user==null||sv.ValueKind!=JsonValueKind.Object)continue;
                    foreach(var kv in sv.EnumerateObject()){
                        using var scope=JsonDocument.Parse(kv.Name);var k=scope.RootElement;
                        if(k.ValueKind!=JsonValueKind.Array||k.GetArrayLength()!=2||k[0].ValueKind!=JsonValueKind.String||k[1].ValueKind!=JsonValueKind.String||k[0].GetString()!=account||k[1].GetString()!=user)continue;
                        var id=kv.Value.ValueKind==JsonValueKind.String?kv.Value.GetString():null;
                        if(id==null||!LocalCodexPet.ValidChoice(id))continue;
                        if(id=="default"){matches.Add(new(id,null));continue;}

                        if(BuiltinPetMedia.PublicLinks.TryGetValue(id,out var official)){matches.Add(new(id,new Uri(official)));continue;} matches.Add(new(id,null));

                    }
                }catch(JsonException){}
            }
            return matches.Count==1?matches.Single():null;
        }catch(Exception e) when(e is DllNotFoundException or EntryPointNotFoundException or IOException or UnauthorizedAccessException){return null;}
        finally{if(st!=0)sqlite3_finalize(st);if(db!=0)sqlite3_close(db);}
    }
}


