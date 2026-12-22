using System.Runtime.InteropServices;
using System.Buffers.Binary;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

sealed partial class Island {
    HwndSource? keySource;
    MenuItem? keysMenu;
    bool keyInputRegistered, keysEnabled;
    DateTime lastKeyAnimation,keyLabelUntil;
    int keyVisualCount;
    string? liveKeyRegistrationError;
    static string KeysPreference=>System.IO.Path.Combine(StudioDir,"keyboard-reaction.on");
    const int WmInput=0x00FF;
    const uint RidInput=0x10000003, InputSink=0x100, RemoveDevice=1, RawKeyboardType=1;
    [StructLayout(LayoutKind.Sequential)]
    struct InputDevice {public ushort Page,Usage;public uint Flags; public nint Target;}
    [StructLayout(LayoutKind.Sequential)]
    struct InputHeader {public uint Type,Size;public nint Device,Param;}
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool RegisterRawInputDevices(in InputDevice d,uint count,uint size);
    [DllImport("user32.dll",SetLastError=true)]
    static extern uint GetRawInputData(nint input,uint command,nint buffer,ref uint size,uint headerSize);

    void SetupKeyboardReactions(ContextMenu menu){
        keysEnabled=test||System.IO.File.Exists(KeysPreference);
        keysMenu=new MenuItem{Header="Реакция на клавиатуру",IsCheckable=true,IsChecked=keysEnabled,
            ToolTip="Только факт нажатия. Коды клавиш и текст не используются, не сохраняются и не отправляются."};
        keysMenu.Click+=(_,_)=>{
            var want=keysMenu.IsChecked;
            SetKeyboardInput(want);
            if(!test){
                try{
                    if(keysEnabled){System.IO.Directory.CreateDirectory(StudioDir);System.IO.File.WriteAllText(KeysPreference,"enabled");}
                    else if(System.IO.File.Exists(KeysPreference))System.IO.File.Delete(KeysPreference);
                }catch(System.IO.IOException){}
                catch(UnauthorizedAccessException){}
            }
        };
        menu.Items.Add(keysMenu);
        SourceInitialized+=(_,_)=>{ if(keysEnabled)SetKeyboardInput(true); };
        Closed+=(_,_)=>SetKeyboardInput(false);
    }
    void SetKeyboardInput(bool enabled){
        if(enabled&&keyInputRegistered)return;
        if(enabled){
            keySource=PresentationSource.FromVisual(this) as HwndSource;
            if(keySource==null||keySource.Handle==0){keysEnabled=false;if(keysMenu!=null)keysMenu.IsChecked=false;return;}
            var dev=new InputDevice{Page=1,Usage=6,Flags=InputSink,Target=keySource.Handle};
            keyInputRegistered=RegisterRawInputDevices(in dev,1,(uint)Marshal.SizeOf<InputDevice>());
            if(keyInputRegistered){keySource.AddHook(OnKeyboardInput);liveKeyRegistrationError=null;}
            else liveKeyRegistrationError="Win32 "+Marshal.GetLastWin32Error();
        }else if(keyInputRegistered){
            var dev=new InputDevice{Page=1,Usage=6,Flags=RemoveDevice,Target=0};
            RegisterRawInputDevices(in dev,1,(uint)Marshal.SizeOf<InputDevice>());
            keySource?.RemoveHook(OnKeyboardInput);keySource=null;keyInputRegistered=false;keyLabelUntil=default;
        }
        keysEnabled=keyInputRegistered;
        if(keysMenu!=null)keysMenu.IsChecked=keysEnabled;
    }
    static bool IsKeyboardDown(ReadOnlySpan<byte> packet,int headerSize){
        // Only inspect the device type and press/release bit.
        if(headerSize<8||packet.Length<headerSize+4)return false;
        if(BinaryPrimitives.ReadUInt32LittleEndian(packet)==RawKeyboardType)
            return (BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(headerSize+2,2))&1)==0;
        return false;
    }
    unsafe nint OnKeyboardInput(nint hwnd,int msg,nint w,nint l,ref bool handled){
        if(msg!=WmInput||!keysEnabled||!layout.React)return 0;
        var now=DateTime.UtcNow;
        if(now-lastKeyAnimation<TimeSpan.FromMilliseconds(580))return 0;
        int h=Marshal.SizeOf<InputHeader>();
        Span<byte> packet=stackalloc byte[96];
        uint size=(uint)packet.Length;
        bool down=false;
        fixed(byte* ptr=packet){
            var copied=GetRawInputData(l,RidInput,(nint)ptr,ref size,(uint)h);
            if(copied<=packet.Length&&copied>=h+4)down=IsKeyboardDown(packet[..(int)copied],h);
        }
        packet.Clear();
        if(down)ReactKeyboard(now);
        return 0; // Leave the real keyboard event to Windows; never swallow it.
    }
    void ReactKeyboard(DateTime now){
        if(!keysEnabled||!layout.React||now-lastKeyAnimation<TimeSpan.FromMilliseconds(580))return;
        if(layout.LeftMode=="Скрыть"&&layout.RightMode=="Скрыть")return;
        lastKeyAnimation=now;keyLabelUntil=now.AddMilliseconds(1450);keyVisualCount++; StartStock("key"); DotEventMotion("chat-typing");
        // Do not overwrite active Dot/Codex or timer statuses when someone types.
        if(DateTime.UtcNow>=badgeUntil){
            if(DateTime.UtcNow>=byteStateUntil||byteState==7)PlayByte(7);
            ReactLeft("keys");
            if(!collectionRight&&rightHolder is {IsVisible:true}&&rightHolder.RenderTransform is TransformGroup g){
                var spring=(ScaleTransform)g.Children[0];var lift=(TranslateTransform)g.Children[1];
                if(SystemParameters.ClientAreaAnimation){
                    var motion=new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromMilliseconds(460),FillBehavior=FillBehavior.Stop};
                    motion.KeyFrames.Add(new EasingDoubleKeyFrame(1,KeyTime.FromPercent(0)));
                    motion.KeyFrames.Add(new EasingDoubleKeyFrame(1.22,KeyTime.FromPercent(.30),new CubicEase{EasingMode=EasingMode.EaseOut}));
                    motion.KeyFrames.Add(new EasingDoubleKeyFrame(1,KeyTime.FromPercent(1),new CubicEase{EasingMode=EasingMode.EaseInOut}));
                    spring.BeginAnimation(ScaleTransform.ScaleXProperty,motion);
                    spring.BeginAnimation(ScaleTransform.ScaleYProperty,motion.Clone());
                    var y=new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromMilliseconds(460),FillBehavior=FillBehavior.Stop};
                    y.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromPercent(0)));
                    y.KeyFrames.Add(new EasingDoubleKeyFrame(-2.1,KeyTime.FromPercent(.30),new CubicEase{EasingMode=EasingMode.EaseOut}));
                    y.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromPercent(1),new CubicEase{EasingMode=EasingMode.EaseInOut}));
                    lift.BeginAnimation(TranslateTransform.YProperty,y);
                }
                var tint=new SolidColorBrush(B("#73D7E9").Color){Opacity=.58};
                rightHolder.Background=tint;rightHolder.BorderBrush=B("#85EAFF");rightHolder.BorderThickness=new Thickness(1);
                var fade=new DoubleAnimation(.58,0,TimeSpan.FromMilliseconds(1150));
                fade.Completed+=(_,_)=>{if(ReferenceEquals(rightHolder.Background,tint)){rightHolder.Background=Brushes.Transparent;rightHolder.BorderThickness=new Thickness(0);}};
                tint.BeginAnimation(Brush.OpacityProperty,fade);
            }
        }
        PaintTimer();
    }
    async Task VerifyKeys(){
        void Need(bool v,string label){if(!v)throw new System.IO.InvalidDataException(label);}
        Need(keyInputRegistered,"Windows raw keyboard registration failed: "+liveKeyRegistrationError);
        var d=new byte[Marshal.SizeOf<InputHeader>()+16];var h=Marshal.SizeOf<InputHeader>();
        Need(!IsKeyboardDown(d,h),"mouse must not trigger keyboard animation");
        d[0]=1;
        Need(IsKeyboardDown(d,h),"key down not detected");
        d[h+2]=1;Need(!IsKeyboardDown(d,h),"key release should not trigger");
        Need(!IsKeyboardDown(d.AsSpan(0,4),h),"short raw event");
        var old=layout;layout=layout with {LeftMode="Свой эмодзи",RightMode="Свой эмодзи",LeftEmoji="🦊",RightEmoji="✨",React=true};ApplyBadges();
        try{
            lastKeyAnimation=default;badgeUntil=default;var n=keyVisualCount;ReactKeyboard(DateTime.UtcNow);ReactKeyboard(DateTime.UtcNow);
            Need(keyVisualCount==n+1&&keyLabelUntil>DateTime.UtcNow&&stamp.Text=="⌨ Клавиши","keyboard visual and debounce");
            await Task.Delay(130);
            Need(leftEmoji.IsVisible&&rightEmoji.IsVisible&&rightHolder?.BorderThickness.Left==1,"both emojis receive keyboard reaction");
            if(SystemParameters.ClientAreaAnimation){
                Need(leftReactLift is {Y:<-0.3}&&rightHolder?.RenderTransform is TransformGroup g&&g.Children[0] is ScaleTransform s&&s.ScaleX>1.07,"both emoji transforms");
            }
            var held=keyVisualCount;SetKeyboardInput(false);ReactKeyboard(DateTime.UtcNow.AddSeconds(1));Need(keyVisualCount==held,"keyboard off must not animate");
            SetKeyboardInput(true);Need(keyInputRegistered,"re-enable keyboard registration");
        } finally {layout=old;ApplyBadges();keyLabelUntil=default;}
    }
}