using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

sealed partial class Island {
    DateTime lastAmbientRight,lastNetwork,lastMediaVisual;
    TranslateTransform? leftReactLift;
    string mediaKey="";
    string lastReactiveKind="";
    int reactiveEvents;
    void SetupReactionEvents(){
        leftReactLift=new TranslateTransform();
        badge.RenderTransform=leftReactLift;
        NetworkChange.NetworkAvailabilityChanged+=NetworkReaction;
        Closed+=(_,_)=>NetworkChange.NetworkAvailabilityChanged-=NetworkReaction;
    }
    void NetworkReaction(object? sender,NetworkAvailabilityEventArgs e){
        if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(()=>{
            if(DateTime.UtcNow-lastNetwork<TimeSpan.FromSeconds(5))return;lastNetwork=DateTime.UtcNow;
            BroadcastReaction(e.IsAvailable?"Сеть":"Нет сети",e.IsAvailable?"network-up":"network-down",3);
        });
    }
    void ReceiveSignal(string src){
        switch(src){
            case "ChatTyping":BroadcastReaction("Печатаешь","chat-typing",4);break;
            case "ChatSent":BroadcastReaction("Отправлено","chat-sent",4);break;
            case "ChatReply":BroadcastReaction("Ответ","chat-reply",7);break;
            case "DotWorking":BroadcastReaction("В работе","dot-working",20);break;
            case "DotDone":BroadcastReaction("Готово","dot-done",8);break;
            case "Dot":ShowOwnedNotice("Dot","Сигнал от Dot");break;
            case "Codex":ShowOwnedNotice("Codex","Ход завершён");break;
        }
    }
    void BroadcastReaction(string text,string kind,int seconds){
        lastReactiveKind=kind;reactiveEvents++;
        ReactBadge(kind is "chat-reply" or "dot-done");
        badgeLabel=PulseLocale.T(text);ownedReactionBadge=text;badgeUntil=DateTime.UtcNow.AddSeconds(seconds);
        if(open&&kind.StartsWith("chat-",StringComparison.Ordinal))notice.Text=PulseLocale.T(text)+PulseLocale.T(" · локальный сигнал браузера");
        else if(open&&kind.StartsWith("dot-",StringComparison.Ordinal))notice.Text=PulseLocale.T(text)+" · Dot";
        ReactLeft(kind); DotEventMotion(kind);
        switch(kind){
            case "chat-typing": PlayByte(6,3); break;
            case "chat-sent": case "dot-working": PlayByte(7,kind=="dot-working"?20:5); break;
            case "chat-reply": case "dot-done": PlayByte(8,2); break;
            case "network-down": PlayByte(5); break;
            case "network-up": PlayByte(4); break;
        }
        PaintTimer();
    }
    void ReactLeft(string kind){CollectionEvent(kind);
        if(collectionLeft||leftReactLift==null||layout.LeftMode=="Скрыть")return;
        var tint=new SolidColorBrush(B(kind=="network-down"?"#E9A499":kind=="chat-reply"||kind=="dot-done"?"#6BE2DE":"#8DB6FF").Color){Opacity=.40};
        badge.Background=tint;
        if(SystemParameters.ClientAreaAnimation){
            var anim=new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromMilliseconds(830),FillBehavior=FillBehavior.Stop};
            anim.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromPercent(0)));
            anim.KeyFrames.Add(new EasingDoubleKeyFrame(-3.1,KeyTime.FromPercent(.28),new CubicEase{EasingMode=EasingMode.EaseOut}));
            anim.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromPercent(1),new CubicEase{EasingMode=EasingMode.EaseOut}));
            leftReactLift.BeginAnimation(TranslateTransform.YProperty,anim);
            var fade=new DoubleAnimation(.40,0,TimeSpan.FromMilliseconds(1750));fade.Completed+=(_,_)=>{if(ReferenceEquals(badge.Background,tint))badge.Background=Brushes.Transparent;};
            tint.BeginAnimation(Brush.OpacityProperty,fade);
        }
    }
    void ReactSoundAccent(){
        if(collectionRight||!layout.React||rightHolder==null||!rightHolder.IsVisible||!SystemParameters.ClientAreaAnimation)return;
        if(DateTime.UtcNow-lastAmbientRight<TimeSpan.FromMilliseconds(350)||DateTime.UtcNow<badgeUntil)return;
        if(rightHolder.RenderTransform is not TransformGroup group || group.Children[0] is not ScaleTransform sw)return;
        lastAmbientRight=DateTime.UtcNow;StartStock("music"); ReactMusicProfile();
        var p=new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromMilliseconds(340),FillBehavior=FillBehavior.Stop};
        p.KeyFrames.Add(new EasingDoubleKeyFrame(1,KeyTime.FromPercent(0)));
        p.KeyFrames.Add(new EasingDoubleKeyFrame(avatarButton.Visibility==Visibility.Visible?1.045:1.14,KeyTime.FromPercent(.28),new CubicEase{EasingMode=EasingMode.EaseOut}));
        p.KeyFrames.Add(new EasingDoubleKeyFrame(1,KeyTime.FromPercent(1),new CubicEase{EasingMode=EasingMode.EaseOut}));
        sw.BeginAnimation(ScaleTransform.ScaleXProperty,p);
        sw.BeginAnimation(ScaleTransform.ScaleYProperty,p.Clone());
    }
    void ReactMediaChange(){
        string key=playing?track+"\n"+by:"";
        if(key==mediaKey)return;
        bool first=mediaKey.Length==0;
        mediaKey=key;
        if(key.Length==0||first||DateTime.UtcNow-lastMediaVisual<TimeSpan.FromSeconds(3))return;
        lastMediaVisual=DateTime.UtcNow;
        if(DateTime.UtcNow>=badgeUntil){ReactSoundAccent();ReactLeft("music");}
    }
    async Task VerifyReactive(){
        int before=reactiveEvents;
        var local=new System.Diagnostics.ProcessStartInfo(System.IO.Path.Combine(AppContext.BaseDirectory,"PulseIsland.exe")){UseShellExecute=false,CreateNoWindow=true};
        local.ArgumentList.Add("--chat-reply");
        using(var p=System.Diagnostics.Process.Start(local)){if(p!=null)await p.WaitForExitAsync();}
        await Task.Delay(140);
        if(reactiveEvents<=before||lastReactiveKind!="chat-reply"||badgeLabel!="Ответ"||leftReactLift==null)throw new System.IO.InvalidDataException("real chat-type frame routing");
        if(SystemParameters.ClientAreaAnimation && rightHolder?.RenderTransform is TransformGroup g){
            badgeUntil=DateTime.UtcNow.AddSeconds(-1);lastAmbientRight=default;
            ReactSoundAccent();await Task.Delay(95);
            if(g.Children[0] is not ScaleTransform s||s.ScaleX<(avatarButton.Visibility==Visibility.Visible?1.021:1.035))throw new System.IO.InvalidDataException("right mascot audio animation");
        }
    }
}
