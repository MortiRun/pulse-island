using System.IO;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
sealed partial class Island {
    readonly DispatcherTimer followTimer = new(){ Interval=TimeSpan.FromSeconds(2) };
    readonly PetBank privatePetBank=new();
    BitmapSource? originalDot,originalPet;
    bool followOn;
    string FollowFlag=>Path.Combine(StudioDir,"codex-appearance-follow.on");
    void SetupCodexFollow(ContextMenu menu){

        originalDot=avatarDisk;originalPet=petAtlas;
        var row=new MenuItem{Header="Подхватывать Dot и питомца",IsCheckable=true,IsChecked=File.Exists(FollowFlag)};
        var state=new MenuItem{Header="Нет локальных данных Dot и питомца",IsEnabled=false};
        var submenu=new MenuItem{Header="Подключение персонажей",ToolTip="Локальный набор Dot и питомца Pulse; универсальный облачный Dot пока не поддерживается."};
        submenu.Items.Add(row);submenu.Items.Add(state);menu.Items.Add(submenu);if(test){row.IsChecked=false;row.IsEnabled=false;state.Header="Тест: подключение не выполняется";return;}
        followOn=row.IsChecked;
        void Refresh(){
            if(!followOn)return;
            RefreshCloudDot();
            if(privatePetBank.Refresh(Path.Combine(StudioDir,"PetCloud"))){
                if(builtinToken==null&&privatePetBank.Current is {} pet)SetFollowPet(pet.Id,pet.Atlas);
                else if(builtinToken==null&&privatePetBank.IsOff)SetFollowPet(null,null);
            }
            string dot=dotCloudCurrent!=null?"Dot подключён":"Dot не подключён";
            string petStatus=privatePetBank.Current!=null?"питомец подключён":privatePetBank.IsOff?"питомец выключен":"питомец не подключён";
            state.Header=$"{dot}, {petStatus}";
        }
        row.Click+=(_,_)=>{
            try{
                if(row.IsChecked){Directory.CreateDirectory(StudioDir);File.WriteAllText(FollowFlag,"1");}
                else if(File.Exists(FollowFlag))File.Delete(FollowFlag);
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){row.IsChecked=followOn;return;}
            followOn=row.IsChecked;
            if(followOn){followTimer.Start();Refresh();}
            else{followTimer.Stop();privatePetBank.Clear();if(builtinToken==null)SetFollowPet(null,originalPet);ClearCloudDot();state.Header="Подхват выключен";}
        };
        followTimer.Tick+=(_,_)=>Refresh();
        Loaded+=(_,_)=>{if(followOn){followTimer.Start();Refresh();}};
        Closed+=(_,_)=>{followOn=false;followTimer.Stop();};
    }
    void SetFollowPet(string? id,BitmapSource? img){
        petAtlas=img;byteStateUntil=bytePreviewUntil=default;bytePreview=-1;
        frames.Clear();lastFrameKey=-1;petImage.Source=null;
        byteNeutralAvailable=img!=null&&ByteCellHasInk(0,6);
        ApplyBadges();DrawPet();
    }
}


