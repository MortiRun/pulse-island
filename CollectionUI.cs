using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

sealed partial class Island {
    Window? collectionWindow;
    Action? RefreshCollectionLocale;
    DateTime collectionEpoch=DateTime.UtcNow, collectionStart,collectionUntil,collectionLastFrame;
    DateTime collectionLastInteraction=DateTime.UtcNow, collectionLastAudible,collectionMusicStarted;
    CollectionAction collectionMotion=CollectionAction.Idle;
    readonly CollectionCelDirector leftCel=new(),rightCel=new();
    bool collectionWasAudible,collectionWasSleeping; double collectionPreviousBeat; DateTime collectionBeatStart; int collectionBeatCount;
    bool collectionLeft=>layout.LeftMode==CollectionArt.PetMode&&CollectionArt.Select(true,layout.CollectionPet)!=null;
    bool collectionRight=>layout.RightMode==CollectionArt.CharacterMode&&CollectionArt.Select(false,layout.CollectionCharacter)!=null;
    void CollectionEvent(string kind){
        if(!layout.React||!SystemParameters.ClientAreaAnimation||(!collectionLeft&&!collectionRight))return;
        var next=CollectionMotionDesign.FromEvent(kind);
        if(next==CollectionAction.Idle)return;
        var now=DateTime.UtcNow;
        collectionLastInteraction=now;
        if(collectionWasSleeping&&next is (CollectionAction.Curious or CollectionAction.Wink)){next=CollectionAction.Wake;}
        collectionWasSleeping=false;
        if(now<collectionUntil){
            if(next==collectionMotion){
                // The browser/keyboard/notification path may report the same event twice.
                if(next==CollectionAction.Typing)collectionUntil=now.AddSeconds(CollectionMotionDesign.Duration(next));
                return;
            }
            if(CollectionMotionDesign.Priority(next)<CollectionMotionDesign.Priority(collectionMotion))return;
        }
        collectionMotion=next;collectionStart=now;collectionUntil=now.AddSeconds(CollectionMotionDesign.Duration(next));
    }
    void PaintCollection(DateTime now,bool audible,double beat,bool force=false){
        if(!collectionLeft&&!collectionRight)return;
        if(!force&&(now-collectionLastFrame).TotalMilliseconds<42)return;
        collectionLastFrame=now;
        bool animate=layout.React&&SystemParameters.ClientAreaAnimation;
        bool enabledMusic=animate&&audioMotion&&((collectionLeft&&layout.LeftMusic!="")||(collectionRight&&layout.RightMusic!=""));
        if(enabledMusic&&audible){
            collectionLastAudible=now; if(beat>.17&&collectionPreviousBeat<=.17&&(now-collectionBeatStart).TotalMilliseconds>155){collectionBeatStart=now;collectionBeatCount++;} collectionPreviousBeat=beat;
            if(!collectionWasAudible){collectionWasAudible=true;collectionMusicStarted=now;CollectionEvent("music");}
        }else if(collectionWasAudible&&(!enabledMusic||(now-collectionLastAudible).TotalMilliseconds>850)){
            collectionWasAudible=false;collectionPreviousBeat=0;collectionBeatStart=default;collectionBeatCount=0;
            if(animate&&now>=collectionUntil){
                collectionMotion=CollectionAction.MusicStop;collectionStart=now;collectionUntil=now.AddSeconds(CollectionMotionDesign.Duration(collectionMotion));
            }
        }
        bool eventNow=animate&&now<collectionUntil;
        double idleTime=Math.Max(0,(now-collectionLastInteraction).TotalSeconds);
        collectionWasSleeping=animate&&!eventNow&&!collectionWasAudible&&idleTime>=120;
        var seconds=(now-(eventNow?collectionStart:collectionEpoch)).TotalSeconds;
        void Render(bool pet,string id,Image target,string music){
            if(CollectionArt.Select(pet,id) is not {} item)return;
            bool dancing=enabledMusic&&audible&&music!="";
            var m=eventNow?collectionMotion:dancing?CollectionAction.Music:collectionWasSleeping?CollectionAction.Sleep:CollectionAction.Idle;
            double local=seconds;
            if(m==CollectionAction.Music){local=Math.Max(0,(now-collectionMusicStarted).TotalSeconds); if(CollectionFrameAtlas.Has(item)){double dt=(now-collectionBeatStart).TotalSeconds;local=dt>=.335||dt<0?0:(collectionBeatCount%2)*.34+dt;}} if(m==CollectionAction.Sleep)local=Math.Max(0,idleTime-120);
            if(m==CollectionAction.Idle&&animate&&idleTime>10&&!CollectionFrameAtlas.Has(item)){
                // Occasional small acting beats, not a looping AI wiggle.
                int n=int.Parse(item.Id[1..]);double phase=(idleTime+n*1.73)%43;
                if(phase>=38.5&&phase<40.3){m=CollectionAction.Stretch;local=phase-38.5;}
                else if(phase>=24.0&&phase<25.55){m=CollectionAction.Look;local=phase-24;}
                else if(phase>=12&&phase<13.55){m=CollectionAction.Listening;local=phase-12;}
            }
            var director=pet?leftCel:rightCel;target.Source=director.Render(item,m,now.Ticks/(double)TimeSpan.TicksPerSecond,local,animate)??CollectionArt.Draw(item,m,local,dancing?beat:0,animate);
        }
        if(collectionLeft)Render(true,layout.CollectionPet,petImage,layout.LeftMusic);
        if(collectionRight)Render(false,layout.CollectionCharacter,avatarButton,layout.RightMusic);
    }
    void SetupCollection(ContextMenu menu){
        if(CollectionArt.Items(true).Length+CollectionArt.Items(false).Length==0)return;
        var item=new MenuItem{Header="Коллекции Pulse · питомцы и маскоты…"};item.Click+=(_,_)=>OpenCollection();menu.Items.Insert(Math.Min(3,menu.Items.Count),item);
        badge.MouseEnter+=(_,_)=>{if(collectionLeft)CollectionEvent("hover");};
        badge.MouseLeftButtonUp+=(_,_)=>{if(collectionLeft)CollectionEvent("click");};
    }
    void OpenCollection(){
        if(collectionWindow is {IsVisible:true}){collectionWindow.Activate();return;}
        var w=PulseWindow("Коллекции Pulse",540,660,420,440,true);collectionWindow=w; if(test){w.ShowInTaskbar=false;w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-16000;w.Top=-16000;}
        var panel=new StackPanel{Margin=new Thickness(16)};
        panel.Children.Add(ST("КОЛЛЕКЦИИ PULSE",19,true));
        var hint=ST(PulseLocale.Format("Питомцы: {0} · Маскоты: {1}. Работают независимо от Codex.",CollectionArt.Items(true).Length,CollectionArt.Items(false).Length),12);hint.TextWrapping=TextWrapping.Wrap;panel.Children.Add(hint);
        var side=new ComboBox{MinHeight=30,Margin=new Thickness(0,6,0,4)};side.Items.Add(PulseLocale.T("Слева · питомец"));side.Items.Add(PulseLocale.T("Справа · маскот"));side.SelectedIndex=0;panel.Children.Add(side);
        var theme=new ComboBox{MinHeight=28,Margin=new Thickness(0,3,0,3)};panel.Children.Add(theme);
        var query=new TextBox{MinHeight=28,Margin=new Thickness(0,3,0,5),ToolTip=PulseLocale.T("Поиск по имени")};panel.Children.Add(query);
        var choices=new ComboBox{MinHeight=50,SelectedValuePath="Tag",Margin=new Thickness(0,3,0,5)};panel.Children.Add(choices);
        var preview=new Image{Width=176,Height=176,HorizontalAlignment=HorizontalAlignment.Center};panel.Children.Add(preview);
        var caption=ST("",13,true);caption.TextWrapping=TextWrapping.Wrap;panel.Children.Add(caption);
        var info=ST("",11);info.TextWrapping=TextWrapping.Wrap;panel.Children.Add(info);
        var moves=new ComboBox{MinHeight=28,SelectedValuePath="Tag",Margin=new Thickness(0,6,0,6)};panel.Children.Add(moves);
        var names=new[]{"Покой","Музыка","Печать","Размышление","Приветствие","Успех","Уведомление","Ошибка","Подмигивание","Оглядывание","Сон","Удивление","Потягивание","Пробуждение","Отправка","Ответ","Таймер и фокус","Сеть восстановлена","Нет сети","Внимательно слушает","Музыка началась","Музыка остановилась","Любопытство","Радость"};
        foreach(var m in Enum.GetValues<CollectionAction>())moves.Items.Add(new ComboBoxItem{Tag=m,Content=PulseLocale.T(names[(int)m])});
        moves.SelectedIndex=0;
        DateTime start=DateTime.UtcNow;CollectionArt.Entry? selected=null;bool busy=false;
        bool Pet()=>side.SelectedIndex==0;
        void Fill(bool resetTheme){
            if(busy)return;busy=true;
            var list=CollectionArt.Items(Pet());string stored=Pet()?layout.CollectionPet:layout.CollectionCharacter;
            if(resetTheme){theme.Items.Clear();theme.Items.Add(new ComboBoxItem{Content=PulseLocale.T("Все темы"),Tag=""});foreach(var t in list.Select(x=>x.Theme).Distinct())theme.Items.Add(new ComboBoxItem{Content=PulseLocale.T(t),Tag=t});theme.SelectedIndex=0;}
            var before=selected?.Id??stored;choices.Items.Clear();
            foreach(var e in list.Where(x=>(theme.SelectedIndex<=0||x.Theme==(theme.SelectedItem as ComboBoxItem)?.Tag as string)&&(query.Text.Length==0||x.Name.Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)||x.Theme.Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)||CollectionLocale.Name(x).Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)||PulseLocale.T(x.Theme).Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)||CollectionLocale.Motif(x).Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)))){
                var row=new StackPanel{Orientation=Orientation.Horizontal};
                row.Children.Add(new Image{Width=34,Height=34,Source=CollectionArt.Thumbnail(e),Margin=new Thickness(0,0,9,0)});row.Children.Add(ST(CollectionLocale.Name(e),13,true));
                choices.Items.Add(new ComboBoxItem{Tag=e.Id,Content=row});
            }
            choices.SelectedValue=before;if(choices.SelectedIndex<0&&choices.Items.Count>0)choices.SelectedIndex=0;busy=false;Pick();
        }
        void Pick(){
            if(busy)return;var id=choices.SelectedValue as string;
            selected=id==null?null:CollectionArt.Items(Pet()).FirstOrDefault(x=>x.Id==id);
            caption.Text=selected==null?PulseLocale.T("Нет совпадений"):CollectionLocale.Name(selected)+" · "+PulseLocale.T(selected.Theme);
            info.Text=selected==null?"":CollectionLocale.Motif(selected)+" · "+CollectionLocale.Motion(selected)+"\n"+PulseLocale.T(CollectionFrameAtlas.Has(selected)?"Покадровая анимация · 36 рисунков / 6 циклов":"Программная анимация · тестовый режим");
            start=DateTime.UtcNow;if(selected==null)preview.Source=null;
        }
        side.SelectionChanged+=(_,_)=>{if(busy)return;selected=null;Fill(true);};theme.SelectionChanged+=(_,_)=>Fill(false);query.TextChanged+=(_,_)=>Fill(false);choices.SelectionChanged+=(_,_)=>Pick();moves.SelectionChanged+=(_,_)=>start=DateTime.UtcNow;
        var buttons=new WrapPanel{Margin=new Thickness(0,8,0,0)};
        buttons.Children.Add(SB("Использовать",()=>{
            if(selected==null)return;
            if(Pet())layout=layout with{LeftMode=CollectionArt.PetMode,CollectionPet=selected.Id};
            else layout=layout with{RightMode=CollectionArt.CharacterMode,CollectionCharacter=selected.Id};
            ApplyBadges();DrawPet();SaveLayout();w.Close();
        }));buttons.Children.Add(SB("Закрыть",w.Close));panel.Children.Add(buttons);
        RefreshCollectionLocale=()=>{
            var sideIndex=side.SelectedIndex;var themeId=(theme.SelectedItem as ComboBoxItem)?.Tag as string;var keep=choices.SelectedValue as string;
            busy=true;
            hint.Text=PulseLocale.Format("Питомцы: {0} · Маскоты: {1}. Работают независимо от Codex.",CollectionArt.Items(true).Length,CollectionArt.Items(false).Length);
            side.Items.Clear();side.Items.Add(PulseLocale.T("Слева · питомец"));side.Items.Add(PulseLocale.T("Справа · маскот"));side.SelectedIndex=Math.Max(0,sideIndex);
            foreach(var item in theme.Items.OfType<ComboBoxItem>())item.Content=PulseLocale.T((string)item.Tag==""?"Все темы":(string)item.Tag);
            foreach(var item in moves.Items.OfType<ComboBoxItem>())item.Content=PulseLocale.T(names[(int)(CollectionAction)item.Tag]);
            // Preserve the current selection and any typed search; only rebuild labels.
            foreach(var item in choices.Items.OfType<ComboBoxItem>())if(item.Tag is string id&&CollectionArt.Items(Pet()).FirstOrDefault(x=>x.Id==id) is {} entry&&item.Content is StackPanel row&&row.Children.OfType<TextBlock>().FirstOrDefault() is TextBlock text)text.Text=CollectionLocale.Name(entry);
            busy=false;if(keep!=null)choices.SelectedValue=keep;Pick();
        };
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        void Tick(){if(selected is {} e){var m=moves.SelectedValue is CollectionAction v?v:CollectionAction.Idle;var s=(DateTime.UtcNow-start).TotalSeconds;if(m!=CollectionAction.Idle&&m!=CollectionAction.Music&&m!=CollectionAction.Sleep)s%=CollectionMotionDesign.Duration(m)+.45;preview.Source=CollectionArt.Draw(e,m,s,m==CollectionAction.Music?Math.Pow(Math.Max(0,Math.Sin(s*8)),2):0,SystemParameters.ClientAreaAnimation);}}
        timer.Tick+=(_,_)=>Tick();w.Closed+=(_,_)=>{timer.Stop();collectionWindow=null;RefreshCollectionLocale=null;};w.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Fill(true);Tick();timer.Start();w.Show();
    }
}
