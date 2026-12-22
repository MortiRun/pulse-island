using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
sealed partial class Island {
    readonly DispatcherTimer builtinTimer=new(){Interval=TimeSpan.FromSeconds(4)};
    readonly BuiltinPetFollow builtinFollow=new();
    CancellationTokenSource? builtinToken;
    bool builtinRunning;
    DateTime builtinRetry;
    string BuiltinFollowFlag=>Path.Combine(StudioDir,"pulse-follow-builtin-opt-in-v1.on");
    void SetupBuiltinFollow(ContextMenu root){
        bool showOnNextSync=false;
        var menu=new MenuItem{Header="Питомец из Codex",IsCheckable=true,
          ToolTip="Читать выбор питомца в Codex. Встроенные анимации загружаются с CDN OpenAI, локальные пользовательские питомцы читаются с ПК. Облачные пользовательские питомцы и Dot здесь не подключаются."};
        var state=new MenuItem{Header="Подхват выключен",IsEnabled=false};
                var show=new MenuItem{Header="Показать подключённого питомца",IsEnabled=false};
        var group=new MenuItem{Header="Синхронизация питомца"};group.Items.Add(menu);group.Items.Add(state);group.Items.Add(show);root.Items.Add(group);
        if(test){menu.IsEnabled=false;state.Header="Тест: подключение не выполняется";return;}
        bool Available()=>companionHost||CodexPetReader.HasLocalState();
        state.Header=Available()?"Подхват выключен":"Codex не обнаружен · установи или открой Codex";
        show.Click+=(_,_)=>{
            if(builtinFollow.Image is not {} im)return;
            layout=layout with{LeftMode="Питомец BYTE"};SetFollowPet(builtinFollow.Current,im);SaveLayout();
        };
        group.SubmenuOpened+=(_,_)=>{show.IsEnabled=builtinFollow.Image!=null;if(builtinToken==null)state.Header=Available()?"Подхват выключен":"Codex не обнаружен · кнопку можно включить заранее";};
        async Task Tick(){
            var ct=builtinToken;
            if(ct==null||builtinRunning||DateTime.UtcNow<builtinRetry)return;
            if(!CodexPetReader.HasLocalState()){state.Header="Ожидаю локальные данные Codex · открой Codex и выбери питомца";return;}
            builtinRunning=true;
            try{
                bool changed=await builtinFollow.Refresh(CodexPetReader.Read,(id,img)=>{
                    if(!ReferenceEquals(ct,builtinToken)||ct.IsCancellationRequested)return;
                                        if(id!=null&&layout.LeftMode!="Скрыть"&&(showOnNextSync||layout.LeftMode!=CollectionArt.PetMode)){
                        layout=layout with{LeftMode="Питомец BYTE"};SaveLayout();
                    }
                    if(id!=null)showOnNextSync=false;
                    SetFollowPet(id,img);show.IsEnabled=img!=null;
                    state.Header=id==null?"Питомец выключен в Codex":"Питомец из Codex подключён";
                },ct.Token);
                if(!changed&&builtinFollow.UnsupportedSelection)state.Header="Этот питомец пока не поддерживается; облик не изменён"; else if(!changed&&builtinFollow.Current is null)state.Header="Нет доступного питомца";
            }catch(OperationCanceledException) when(ct.IsCancellationRequested){}
            catch(Exception e) when(e is IOException or System.Net.Http.HttpRequestException or InvalidDataException or NotSupportedException or OperationCanceledException or System.IO.FileFormatException){
                builtinRetry=DateTime.UtcNow.AddSeconds(45);
                if(ReferenceEquals(ct,builtinToken)) state.Header="Анимация недоступна, прежний вид сохранён";
            }finally{builtinRunning=false;}
        }
        void Stop(bool restore){
            var ct=builtinToken; builtinToken=null;ct?.Cancel();ct?.Dispose();builtinTimer.Stop();builtinFollow.Reset();show.IsEnabled=false;showOnNextSync=false;
            if(restore){var fallback=followOn?(privatePetBank.IsOff?null:privatePetBank.Current?.Atlas??originalPet):originalPet;layout=layout with{LeftMode=NormalizeMode(layout.LeftMode,true,fallback!=null)};SetFollowPet(null,fallback);}
        }
        void Start(){if(builtinToken!=null)return;builtinRetry=default;builtinToken=new();state.Header="Проверяется выбор в Codex";builtinTimer.Start();_=Tick();}
        menu.IsChecked=File.Exists(BuiltinFollowFlag);
        menu.Click+=(_,_)=>{
            try{
                if(menu.IsChecked){Directory.CreateDirectory(StudioDir);File.WriteAllText(BuiltinFollowFlag,"1");}
                else if(File.Exists(BuiltinFollowFlag))File.Delete(BuiltinFollowFlag);
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){menu.IsChecked=builtinToken!=null;return;}
            if(menu.IsChecked){showOnNextSync=true;Start();}else{Stop(true);state.Header="Подхват выключен";}
        };
        builtinTimer.Tick+=async (_,_)=>await Tick();
        Loaded+=(_,_)=>{if(menu.IsChecked)Start();}; Closed+=(_,_)=>Stop(false);
    }
}








