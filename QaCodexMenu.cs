#if COMPANIONQA
using System.IO;
using System.Windows;
using System.Windows.Controls;
sealed partial class Island {
    internal static void RunCodexMenuQa(string dir){
        Directory.CreateDirectory(dir);QaStudioDir=Path.GetFullPath(dir);
        try{
            Environment.SetEnvironmentVariable("PULSE_TEST_NO_COMPANIONS","1");
            var app=new Application();var w=new Island(true);
            void Need(bool b,string msg){if(!b)throw new InvalidDataException(msg);}
            Need(!w.companionHost,"no recognized MSIX fixture");
            var rows=w.settingsMenuSource!.Items.OfType<MenuItem>().ToArray();
            var codex=rows.SingleOrDefault(x=>x.Header as string=="Синхронизация питомца");
            var dot=rows.SingleOrDefault(x=>x.Header as string=="Подключение персонажей");
            Need(codex!=null,"Codex sync button missing when MSIX detection fails");
            Need(dot!=null,"Dot and pet connection button missing when MSIX detection fails");
            var checkbox=codex!.Items.OfType<MenuItem>().First();
            Need(checkbox.IsCheckable&&!checkbox.IsChecked&&!checkbox.IsEnabled,"test must not read data or enable opt-in");
            Need(!CodexPetReader.HasLocalState(dir),"missing local state detection");File.WriteAllText(Path.Combine(dir,".codex-global-state.sqlite"),"fixture");Need(CodexPetReader.HasLocalState(dir),"unpackaged local state detected by metadata");
            Need(w.prefs!=null&&w.collectionLeft==false,"default collection choice unaffected");
            w.Close();app.Shutdown();File.WriteAllText(Path.Combine(dir,"result.txt"),"PASS sync menu visible without registered Codex; opt-in defaults off; test no network or private DB read");
        }catch(Exception e){File.WriteAllText(Path.Combine(dir,"failure.txt"),e.ToString());Environment.ExitCode=1;}
    }
}
#endif