using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

sealed record LayoutPrefs(int Compact=224,int Wide=378,string Place="Сверху по центру",double X=0,double Y=0,string LeftMode="Свой эмодзи",string RightMode="Свой эмодзи",string LeftEmoji="✨",string RightEmoji="🔔",bool Links=true,bool React=true,string LeftMusic="auto-eq",string RightMusic="cool",string LeftKey="auto-keys",string RightKey="wink",string LeftNotice="pop",string RightNotice="rocket",bool AutoHide=false,int CompactHeight=58,bool NoticeBubble=true,bool CapsuleClock=true,bool CountdownSound=true,string? CountdownTrack=null,string MascotShape="spark",string MascotColor="#65D6E8",string MascotEyes="round",string MascotAccessory="none",string MascotFinish="glass",string CollectionPet="p01",string CollectionCharacter="m01",int SideWidth=58,int SideHeight=246,int SidePanelWidth=290);

sealed partial class Island {
    static string LayoutPath=>Path.Combine(StudioDir,"layout.json");
    LayoutPrefs layout=new();
    static readonly string[] Docks={"Сверху слева","Сверху по центру","Сверху справа","Снизу слева","Снизу по центру","Снизу справа","Слева по центру","Справа по центру","Свободно"};
    readonly TextBlock leftEmoji=new(){FontFamily=new FontFamily("Segoe UI Emoji"),FontSize=24,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
    readonly TextBlock rightEmoji=new(){FontFamily=new FontFamily("Segoe UI Emoji"),FontSize=17,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
    Border? rightHolder;
    Panel? leftHolder;
    MenuItem? workspaceLinks;
    bool armMove,dragging,layoutLoaded;
    DateTime skipHeaderUntil;
    Window? layoutWindow;
    static string CleanEmoji(string? s){
        if(string.IsNullOrWhiteSpace(s))return "";
        s=s.Trim();
        if(s.Length>32||s.Any(char.IsControl)||s.Any(c=>c is '\u202E' or '\u202D' or '\u2066' or '\u2067' or '\u2068' or '\u2069'))return "";
        var cells=StringInfo.GetTextElementEnumerator(s);
        var parts=new List<string>();
        while(cells.MoveNext()&&parts.Count<2)parts.Add(cells.GetTextElement());
        return string.Concat(parts);
    }
    void SetupLayout(ContextMenu menu,Grid header){
        layout=new(Links:false);
        if(!test)try{
            if(new FileInfo(LayoutPath).Length<=8192)layout=JsonSerializer.Deserialize<LayoutPrefs>(File.ReadAllText(LayoutPath))??layout;
        }catch{}
        layout=layout with {Compact=Math.Clamp(layout.Compact,172,420),Wide=Math.Clamp(layout.Wide,378,650),CompactHeight=Math.Clamp(layout.CompactHeight,MinCapsuleHeight,MaxCapsuleHeight),SideWidth=Math.Clamp(layout.SideWidth,40,120),SideHeight=Math.Clamp(layout.SideHeight,228,420),SidePanelWidth=Math.Clamp(layout.SidePanelWidth,268,360),
            Place=Docks.Contains(layout.Place)?layout.Place:Docks[1],X=double.IsFinite(layout.X)?Math.Clamp(layout.X,-50_000,50_000):0,Y=double.IsFinite(layout.Y)?Math.Clamp(layout.Y,-50_000,50_000):0,
            LeftMode=NormalizeMode(layout.LeftMode,true,petAtlas!=null),RightMode=NormalizeMode(layout.RightMode,false,avatarDisk!=null),LeftEmoji=CleanEmoji(layout.LeftEmoji),RightEmoji=CleanEmoji(layout.RightEmoji),MascotShape=PulseMascot.Find(layout.MascotShape).Id,MascotColor=PulseMascot.SafeColor(layout.MascotColor),MascotEyes=PulseMascot.Safe(layout.MascotEyes,PulseMascot.EyeStyles),MascotAccessory=PulseMascot.Safe(layout.MascotAccessory,PulseMascot.Extras),MascotFinish=PulseMascot.Safe(layout.MascotFinish,PulseMascot.Finishes)};
        leftHolder=badge.Child as Panel;
        leftHolder?.Children.Add(leftEmoji);leftHolder?.Children.Add(leftStock.View);
        leftEmoji.RenderTransformOrigin=new Point(.5,.9);leftEmoji.RenderTransform=nodScale;
        header.Children.Remove(avatarButton);
        var r=new Grid{ClipToBounds=false};
        avatarButton.HorizontalAlignment=HorizontalAlignment.Center;avatarButton.VerticalAlignment=VerticalAlignment.Center;
        r.Children.Add(avatarButton);r.Children.Add(rightEmoji);r.Children.Add(rightStock.View);
        rightHolder=new Border{Width=34,Height=34,Margin=new Thickness(0,0,6,0),VerticalAlignment=VerticalAlignment.Center,CornerRadius=new CornerRadius(13),Background=Brushes.Transparent,Child=r,Cursor=Cursors.Hand,RenderTransformOrigin=new Point(.5,.5)};
        var dotTransforms=new TransformGroup();dotTransforms.Children.Add(new ScaleTransform(1,1));dotTransforms.Children.Add(new TranslateTransform());rightHolder.RenderTransform=dotTransforms;
        rightHolder.LayoutTransform=rightHeightScale;
        rightHolder.ToolTip=PulseLocale.T("Значок островка");
        rightHolder.MouseEnter+=(_,_)=>PulseMascotEvent("hover"); rightHolder.MouseLeftButtonUp+=(_,e)=>{
            e.Handled=true;
            var now=DateTime.UtcNow;
            bool doubleClick=(now-lastBadgeClick).TotalMilliseconds<400;
            lastBadgeClick=now;
            ReactBadge();
            if(doubleClick&&layout.RightMode=="Dot"&&avatarDisk!=null&&layout.Links){lastBadgeClick=default;OpenWorkspace("Dot");}
        };
        Place(header,rightHolder,3);ArrangeProfileMusic();
        header.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(!armMove&&(Keyboard.Modifiers&ModifierKeys.Alt)==0)return;
            e.Handled=true;armMove=false;dragging=true;header.Cursor=Cursors.Hand;
            var before=new Point(Left,Top);
            try{
                DragMove();
                var after=new Point(Left,Top);
                if(Math.Abs(after.X-before.X)>1||Math.Abs(after.Y-before.Y)>1){
                    double center=after.X+ActualWidth/2;
                    double y=after.Y;
                    layout=layout with{Place="Свободно",X=center,Y=y}; PaintMorph();
                    SaveLayout();
                }
            }catch(InvalidOperationException){}
            finally{dragging=false; skipHeaderUntil=DateTime.UtcNow.AddMilliseconds(220);}
        };
        var arrange=new MenuItem{Header="Размер, положение и эмодзи…"};arrange.Click+=(_,_)=>OpenLayout();
        menu.Items.Insert(1,arrange);
        var move=new MenuItem{Header="Переместить мышью"};move.Click+=(_,_)=>{armMove=true;header.Cursor=Cursors.SizeAll;};
        menu.Items.Insert(2,move);var checkDot=new MenuItem{Header="Проверить сигнал Dot"};checkDot.Click+=(_,_)=>ShowOwnedNotice("Dot","Проверка реакции");menu.Items.Insert(3,checkDot); checkDot.Header="Проверить уведомление (демо)";
        if(workspaceLinks!=null)workspaceLinks.Visibility=layout.Links?Visibility.Visible:Visibility.Collapsed;
        layoutLoaded=true;
        ApplyBadges();PaintMorph();Position();
    }
    static string NormalizeMode(string mode,bool left,bool available) => mode=="Скрыть" || (left&&mode==CollectionArt.PetMode&&CollectionArt.Items(true).Length>0) || (!left&&mode==CollectionArt.CharacterMode&&CollectionArt.Items(false).Length>0) || (!left&&mode==PulseMascot.Mode) || (mode==ModeLabel(left)&&available) ? mode : "Свой эмодзи";
    static string ModeLabel(bool left)=>left?"Питомец BYTE":"Dot";
    void SaveLayout(){
        if(test)return;
        try{Directory.CreateDirectory(StudioDir);string tmp=LayoutPath+".new";File.WriteAllText(tmp,JsonSerializer.Serialize(layout));File.Move(tmp,LayoutPath,true);}catch{}
    }
    void ApplyBadges(){
        ClearStock(leftStock,leftEmoji);ClearStock(rightStock,rightEmoji);bool actual=(layout.LeftMode=="Питомец BYTE"&&petAtlas!=null)||collectionLeft;
        bool emoji=layout.LeftMode!="Скрыть"&&!actual;
        leftEmoji.Text=emoji?(layout.LeftEmoji.Length>0?layout.LeftEmoji:"✨"):"";
        leftEmoji.Visibility=emoji?Visibility.Visible:Visibility.Collapsed;
        badge.Visibility=layout.LeftMode=="Скрыть"?Visibility.Collapsed:Visibility.Visible;
        petImage.Visibility=actual?Visibility.Visible:Visibility.Collapsed;
        if(leftHolder is {Children.Count:>0})leftHolder.Children[0].Visibility=actual||emoji?Visibility.Collapsed:Visibility.Visible;
        bool avatar=layout.RightMode=="Dot"&&avatarDisk!=null;
        bool mascot=layout.RightMode==PulseMascot.Mode; avatarButton.Visibility=avatar||mascot||collectionRight?Visibility.Visible:Visibility.Collapsed; if(mascot)PaintPulseMascot(DateTime.UtcNow,false,0,true); else if(mascotWasVisible)avatarButton.Source=avatarDisk; mascotWasVisible=mascot||collectionRight; PaintCollection(DateTime.UtcNow,false,0,true);
        rightEmoji.Text=layout.RightEmoji.Length>0?layout.RightEmoji:"🔔";
        rightEmoji.Visibility=!avatar&&!mascot&&!collectionRight&&layout.RightMode!="Скрыть"?Visibility.Visible:Visibility.Collapsed;
        if(collectionLeft){
            nodScale.BeginAnimation(ScaleTransform.ScaleXProperty,null);nodScale.BeginAnimation(ScaleTransform.ScaleYProperty,null);nodScale.ScaleX=nodScale.ScaleY=1;byteBeatLift.Y=0;
            if(leftReactLift!=null){leftReactLift.BeginAnimation(TranslateTransform.YProperty,null);leftReactLift.Y=0;}
        }
        if(collectionRight&&rightHolder?.RenderTransform is TransformGroup collectionTransforms){
            var outer=(ScaleTransform)collectionTransforms.Children[0];var lift=(TranslateTransform)collectionTransforms.Children[1];
            outer.BeginAnimation(ScaleTransform.ScaleXProperty,null);outer.BeginAnimation(ScaleTransform.ScaleYProperty,null);outer.ScaleX=outer.ScaleY=1;
            lift.BeginAnimation(TranslateTransform.YProperty,null);lift.Y=0;dotBeatLean.Angle=0;dotBeatLift.Y=0;
        }
        if(rightHolder!=null){
            rightHolder.Visibility=layout.RightMode=="Скрыть"?Visibility.Collapsed:Visibility.Visible;
            rightHolder.ToolTip=PulseLocale.T(mascot?"Персонаж Pulse: клик — реакция":avatar&&layout.Links?"Dot: клик — реакция; двойной клик — ChatGPT":"Реакция значка");
        }
        if(workspaceLinks!=null)workspaceLinks.Visibility=layout.Links?Visibility.Visible:Visibility.Collapsed;
    }
    DateTime lastBadgeClick, badgeUntil;
    string badgeLabel="";
    void ReactBadge(bool incoming=false){
        if(rightHolder==null||rightHolder.Visibility!=Visibility.Visible)return;
        PulseMascotEvent("click"); badgeLabel=incoming?"● Dot":"✦";
        badgeUntil=DateTime.UtcNow.AddSeconds(incoming?7:2.2);
        PaintTimer();
        if(rightHolder.RenderTransform is not TransformGroup g || g.Children.Count<2)return;
        var scale=(ScaleTransform)g.Children[0];var lift=(TranslateTransform)g.Children[1];
        var pulse=new SolidColorBrush(B(incoming?"#48C4F3":"#9C88FF").Color){Opacity=.62};rightHolder.Background=pulse;
        rightHolder.BorderBrush=B(incoming?"#8DE7FF":"#C6B6FF");
        rightHolder.BorderThickness=new Thickness(1);
        if(!collectionRight&&layout.React&&SystemParameters.ClientAreaAnimation){
            DoubleAnimationUsingKeyFrames Motion(double start,double up,double rebound){
                var n=new DoubleAnimationUsingKeyFrames {Duration=TimeSpan.FromMilliseconds(1100),FillBehavior=FillBehavior.Stop};
                n.KeyFrames.Add(new EasingDoubleKeyFrame(start,KeyTime.FromTimeSpan(TimeSpan.Zero)));
                n.KeyFrames.Add(new EasingDoubleKeyFrame(up,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220)),new CubicEase{EasingMode=EasingMode.EaseOut}));
                n.KeyFrames.Add(new EasingDoubleKeyFrame(rebound,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(560)),new SineEase{EasingMode=EasingMode.EaseInOut}));
                n.KeyFrames.Add(new EasingDoubleKeyFrame(start,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1100)),new CubicEase{EasingMode=EasingMode.EaseOut}));
                return n;
            }
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,Motion(1,1.27,1.09));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,Motion(1,1.27,1.09));
            lift.BeginAnimation(TranslateTransform.YProperty,Motion(0,-2.8,-.7));
        }
        var fade=new DoubleAnimation(.62,0,TimeSpan.FromMilliseconds(incoming?3900:1800));
        fade.Completed+=(_,_)=>{
            if(ReferenceEquals(rightHolder.Background,pulse)){rightHolder.Background=Brushes.Transparent;rightHolder.BorderThickness=new Thickness(0);}
        };
        pulse.BeginAnimation(Brush.OpacityProperty,fade);
    }

    void OpenLayout(){
        if(layoutWindow is {IsVisible:true}){layoutWindow.Activate();return;}
        var w=PulseWindow("Размер и значки",545,685,441,420,true);
        layoutWindow=w;
        var p=new StackPanel{Margin=new Thickness(19,15,19,18)};
        p.Children.Add(ST("РАЗМЕР, ПОЛОЖЕНИЕ И ЭМОДЗИ",17,true));
        var capsuleWidth=SizeSlider("Ширина закрытой капсулы",172,420,layout.Compact,n=>{layout=layout with{Compact=n};PaintMorph();});p.Children.Add(capsuleWidth);
        var capsuleHeight=SizeSlider("Высота закрытой капсулы",MinCapsuleHeight,MaxCapsuleHeight,layout.CompactHeight,n=>{layout=layout with{CompactHeight=n};PaintMorph();});p.Children.Add(capsuleHeight); var sideWidth=SizeSlider("Ширина боковой капсулы",40,120,layout.SideWidth,n=>{layout=layout with{SideWidth=n};PaintMorph();});p.Children.Add(sideWidth);var sideHeight=SizeSlider("Высота боковой капсулы",228,420,layout.SideHeight,n=>{layout=layout with{SideHeight=n};PaintMorph();});p.Children.Add(sideHeight);var sidePanelWidth=SizeSlider("Ширина открытой боковой панели",268,360,layout.SidePanelWidth,n=>{layout=layout with{SidePanelWidth=n};PaintMorph();});p.Children.Add(sidePanelWidth);var matchTop=SB("Размеры как у верхней капсулы",()=>{((StackPanel)sideWidth).Children.OfType<Slider>().Single().Value=layout.CompactHeight;((StackPanel)sideHeight).Children.OfType<Slider>().Single().Value=Math.Max(228,layout.Compact);SaveLayout();});p.Children.Add(matchTop);void ShowSizeControls(){bool side=IsSideDock(layout.Place);capsuleWidth.Visibility=capsuleHeight.Visibility=side?Visibility.Collapsed:Visibility.Visible;sideWidth.Visibility=sideHeight.Visibility=sidePanelWidth.Visibility=matchTop.Visibility=side?Visibility.Visible:Visibility.Collapsed;}ShowSizeControls();
        var wide=SizeSlider("Открытая панель",378,650,layout.Wide,n=>{layout=layout with{Wide=n};PaintMorph();});p.Children.Add(wide);wide.Visibility=IsSideDock(layout.Place)?Visibility.Collapsed:Visibility.Visible;
        var posLab=ST("Расположение",12,true);posLab.Margin=new Thickness(0,12,0,4);p.Children.Add(posLab);
        var pos=new ComboBox{ItemsSource=Docks,SelectedItem=layout.Place,MinHeight=28};System.Windows.Automation.AutomationProperties.SetName(pos,PulseLocale.T("Расположение"));LocalizeChoices(pos);
        pos.SelectionChanged+=(_,_)=>{
            if(pos.SelectedItem is not string where)return;
            layout=where=="Свободно"? layout with{Place=where,X=Left+ActualWidth/2,Y=Top}:layout with{Place=where};
            wide.Visibility=IsSideDock(layout.Place)?Visibility.Collapsed:Visibility.Visible;ShowSizeControls();PaintMorph();UpdateLayout();Position();SaveLayout();
        };
        p.Children.Add(pos);
        var moveHint=ST("Свободно: потяни капсулу с Alt или выбери «Переместить мышью» в её меню.",11);
        moveHint.Margin=new Thickness(0,3,0,4);p.Children.Add(moveHint);
        AddIconControl(p,true);AddIconControl(p,false); p.Children.Add(SB("Настроить персонажа Pulse…",OpenMascotDesigner));
        AddCheck(p,"Реакция правого значка на клик и сигнал Dot",layout.React,val=>{layout=layout with{React=val};if(val)ReactBadge();SaveLayout();});
        AddCheck(p,"Пункты ChatGPT / Codex в меню (необязательно)",layout.Links,val=>{layout=layout with{Links=val};ApplyBadges();SaveLayout();});
        ConfigureStock(p); var buttons=new WrapPanel{Margin=new Thickness(0,10,0,0)};
        buttons.Children.Add(SB("Проверить реакцию",()=>{ReactBadge();}));
        buttons.Children.Add(SB("Готово",w.Close));p.Children.Add(buttons);
        w.Content=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=p};
        w.Closed+=(_,_)=>{SaveLayout();layoutWindow=null;};w.Show();
    }
    FrameworkElement SizeSlider(string title,int min,int max,int value,Action<int> update){
        var s=new StackPanel{Margin=new Thickness(0,9,0,0)};
        var t=ST(PulseLocale.T(title)+" · "+value,12);s.Children.Add(t);
        var bar=new Slider{Minimum=min,Maximum=max,Value=value,IsSnapToTickEnabled=true,TickFrequency=1};
        System.Windows.Automation.AutomationProperties.SetName(bar,PulseLocale.T(title));
        bar.ValueChanged+=(_,_)=>{var n=(int)bar.Value;t.Text=PulseLocale.T(title)+" · "+n;update(n);};
        bar.PreviewMouseUp+=(_,_)=>SaveLayout();bar.KeyUp+=(_,_)=>SaveLayout();
        s.Children.Add(bar);return s;
    }
    void AddIconControl(Panel p,bool left){
        var t=ST(left?"Слева · питомец или эмодзи":"Справа · Dot или эмодзи",12,true);
        t.Margin=new Thickness(0,9,0,3);p.Children.Add(t);
        var row=new WrapPanel();
        var mode=new ComboBox{SelectedValuePath="Tag",Width=135,MinHeight=27,Margin=new Thickness(0,0,7,5)};
        var available=left?petAtlas!=null:avatarDisk!=null;
        mode.Items.Add(new ComboBoxItem{Content=PulseLocale.T("Свой эмодзи"),Tag="Свой эмодзи"});
        if(available)mode.Items.Add(new ComboBoxItem{Content=PulseLocale.T(ModeLabel(left)),Tag=ModeLabel(left)}); if(!left)mode.Items.Add(new ComboBoxItem{Content=PulseLocale.T(PulseMascot.Mode),Tag=PulseMascot.Mode});
        if(CollectionArt.Items(left).Length>0)mode.Items.Add(new ComboBoxItem{Content=PulseLocale.T(left?CollectionArt.PetMode:CollectionArt.CharacterMode),Tag=left?CollectionArt.PetMode:CollectionArt.CharacterMode}); mode.Items.Add(new ComboBoxItem{Content=PulseLocale.T("Скрыть"),Tag="Скрыть"});
        mode.SelectedValue=left?layout.LeftMode:layout.RightMode;
        var edit=new TextBox{FontFamily=new FontFamily("Segoe UI Emoji"),FontSize=18,Width=82,Padding=new Thickness(4,0,4,0),MaxLength=32,Text=left?layout.LeftEmoji:layout.RightEmoji,Margin=new Thickness(0,0,7,5),ToolTip=PulseLocale.T("Можно вписать эмодзи или нажать «Выбрать».")};
        void Pick(string icon,bool custom){
            var cleaned=CleanEmoji(icon);
            if(left)layout=layout with{LeftEmoji=cleaned,LeftMode=custom?"Свой эмодзи":layout.LeftMode};
            else layout=layout with{RightEmoji=cleaned,RightMode=custom?"Свой эмодзи":layout.RightMode};
            if(custom&&(string?)mode.SelectedValue!="Свой эмодзи")mode.SelectedValue="Свой эмодзи";
            ApplyBadges();SaveLayout();
        }
        mode.SelectionChanged+=(_,_)=>{
            if(mode.SelectedItem is not ComboBoxItem {Tag:string m})return;
            if(left)layout=layout with{LeftMode=m};else layout=layout with{RightMode=m};
            ApplyBadges();DrawPet();SaveLayout();
        };
        edit.LostKeyboardFocus+=(_,_)=>{if(edit.Text!=(left?layout.LeftEmoji:layout.RightEmoji))Pick(edit.Text,true);};
        edit.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Pick(edit.Text,true);e.Handled=true;}};
        row.Children.Add(mode);row.Children.Add(edit);row.Children.Add(SB("Выбрать…",()=>ShowEmojiPicker(left,emoji=>{edit.Text=emoji;Pick(emoji,true);})));
        foreach(var icon in (left?new[]{"🦊","🎧","⚡","✨"}:new[]{"🔔","💬","🌙","🚀"})){
            var i=icon;row.Children.Add(SB(i,()=>{edit.Text=i;Pick(i,true);}));
        }
        p.Children.Add(row);
        if(!available){var hint=ST(companionHost?PulseLocale.Format("{0}: нужен локальный набор изображений.",PulseLocale.T(ModeLabel(left))):"ChatGPT / Codex не обнаружен. Обычные эмодзи доступны.",11);
            hint.TextWrapping=TextWrapping.Wrap;p.Children.Add(hint);}
    }
    [StructLayout(LayoutKind.Sequential)] struct ScreenPoint {public int X,Y;}
    [StructLayout(LayoutKind.Sequential)] struct ScreenRect {public int L,T,R,B;}
    [StructLayout(LayoutKind.Sequential)] struct ScreenInfo {public int Size;public ScreenRect Full,Work;public int Flags;}
    [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(ScreenPoint p,uint flags);
    [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr w,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetMonitorInfo(IntPtr m,ref ScreenInfo info);
    Rect WorkRect(){
        try{
            var dpi=VisualTreeHelper.GetDpi(this);
            var screen=layout.Place=="Свободно"
                ?MonitorFromPoint(new ScreenPoint{X=(int)(layout.X*dpi.DpiScaleX),Y=(int)(layout.Y*dpi.DpiScaleY)},2)
                :MonitorFromWindow(new WindowInteropHelper(this).Handle,2);
            var info=new ScreenInfo{Size=Marshal.SizeOf<ScreenInfo>()};
            if(screen!=IntPtr.Zero&&GetMonitorInfo(screen,ref info)){
                var a=info.Work;
                if(a.R>a.L&&a.B>a.T)return new Rect(a.L/dpi.DpiScaleX,a.T/dpi.DpiScaleY,(a.R-a.L)/dpi.DpiScaleX,(a.B-a.T)/dpi.DpiScaleY);
            }
        }catch{}
        return SystemParameters.WorkArea;
    }
    static Point PlacePanel(Rect a,double w,double h,LayoutPrefs cfg){
        double x,y;
        if(cfg.Place=="Свободно"){x=cfg.X-w/2;y=cfg.Y;}
        else{
            x=IsSideDock(cfg.Place)?(cfg.Place=="Слева по центру"?a.Left+7:a.Right-w-7):cfg.Place.EndsWith("слева")?a.Left+7:cfg.Place.EndsWith("справа")?a.Right-w-7:a.Left+(a.Width-w)/2;
            y=IsSideDock(cfg.Place)?a.Top+(a.Height-h)/2:cfg.Place.StartsWith("Снизу")?a.Bottom-h-7:a.Top+7;
        }
        return new Point(Math.Clamp(x,a.Left,Math.Max(a.Left,a.Right-w)),Math.Clamp(y,a.Top,Math.Max(a.Top,a.Bottom-h)));
    }
    void VerifyLayout(){
        if(avatarButton.Clip!=null||rightHolder?.Width<32)throw new InvalidDataException("avatar has padding and no mask");
        if(CleanEmoji("👩‍💻✨")!="👩‍💻✨"||CleanEmoji("🥳🐱🚀")!="🥳🐱"||CleanEmoji("a\nb")!="")throw new InvalidDataException("emoji edits");
        var area=new Rect(-1200,0,1200,800);
        var bottom=PlacePanel(area,240,55,new(Place:"Снизу справа"));
        var free=PlacePanel(area,240,55,new(Place:"Свободно",X:-500,Y:100));
        if(bottom.X!=-247||bottom.Y!=738||free.X!=-620||free.Y!=100)throw new InvalidDataException("placement and clamp");
        var old=layout;layout=layout with{LeftMode="Свой эмодзи",RightMode="Скрыть",LeftEmoji="🦊",Compact=310,Wide=460};
        ApplyBadges();PaintMorph();
        if(leftEmoji.Visibility!=Visibility.Visible||leftEmoji.Text!="🦊"||rightHolder?.Visibility!=Visibility.Collapsed||Math.Abs(Width-460)>1)throw new InvalidDataException("live badge and width choices");
        layout=old;ApplyBadges();PaintMorph();
    }
}


