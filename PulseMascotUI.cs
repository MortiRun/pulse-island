using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

sealed partial class Island {
 DateTime mascotEpoch=DateTime.UtcNow, mascotEventAt, mascotEventUntil,lastMascotFrame;
 PulseMascot.Motion mascotMotion=PulseMascot.Motion.Idle;
 bool mascotWasVisible;
 Window? mascotDesigner;
 void PulseMascotEvent(string kind){CollectionEvent(kind);
  if(!layout.React||layout.RightMode!=PulseMascot.Mode||!SystemParameters.ClientAreaAnimation)return;
  var next=PulseMascot.FromEvent(kind);
  if(next==PulseMascot.Motion.Typing && mascotMotion==next && DateTime.UtcNow<mascotEventUntil){mascotEventUntil=DateTime.UtcNow.AddMilliseconds(1250);return;}
  mascotMotion=next;mascotEventAt=DateTime.UtcNow;
  mascotEventUntil=mascotEventAt.AddSeconds(next switch{PulseMascot.Motion.Thinking=>5,PulseMascot.Motion.Typing=>1.25,PulseMascot.Motion.Success=>2,PulseMascot.Motion.Alert=>2.5,_=>1.4});
 }
 void PaintPulseMascot(DateTime now,bool audible,double beat,bool force=false){
  if(layout.RightMode!=PulseMascot.Mode)return;
  if(!force&&(now-lastMascotFrame).TotalMilliseconds<38)return;
  lastMascotFrame=now;
  bool animated=layout.React&&SystemParameters.ClientAreaAnimation;
  var active=animated&&now<mascotEventUntil;
  var music=animated&&audible&&audioMotion&&!string.IsNullOrEmpty(layout.RightMusic);
  var motion=active?mascotMotion:music?PulseMascot.Motion.Music:PulseMascot.Motion.Idle;
  var seconds=(now-(active?mascotEventAt:mascotEpoch)).TotalSeconds;
  avatarButton.Source=PulseMascot.Draw(layout.MascotShape,layout.MascotColor,layout.MascotEyes,layout.MascotAccessory,layout.MascotFinish,motion,seconds,music?beat:0,animated);
 }
 void SetupPulseMascot(ContextMenu menu){
  var item=new MenuItem{Header="Персонажи Pulse…"};item.Click+=(_,_)=>OpenMascotDesigner();menu.Items.Insert(Math.Min(2,menu.Items.Count),item);
 }
 void OpenMascotDesigner(){
  if(mascotDesigner is {IsVisible:true}){mascotDesigner.Activate();return;}
  var w=PulseWindow("Персонажи Pulse",478,630,390,440,true);mascotDesigner=w;
  var panel=new StackPanel{Margin=new Thickness(18,14,18,16)};
  panel.Children.Add(ST("ЖИВЫЕ ПЕРСОНАЖИ PULSE",17,true));
  var hint=ST("Собственные модели. Работают даже без ChatGPT или Codex.",11);hint.TextWrapping=TextWrapping.Wrap;panel.Children.Add(hint);
  var preview=new Image{Width=145,Height=145,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,4,0,4)};
  panel.Children.Add(preview);
  string shape=PulseMascot.Find(layout.MascotShape).Id,color=PulseMascot.SafeColor(layout.MascotColor),eyes=PulseMascot.Safe(layout.MascotEyes,PulseMascot.EyeStyles),extra=PulseMascot.Safe(layout.MascotAccessory,PulseMascot.Extras),finish=PulseMascot.Safe(layout.MascotFinish,PulseMascot.Finishes);
  var start=DateTime.UtcNow;PulseMascot.Motion selected=PulseMascot.Motion.Idle;
  ComboBox Choice(string title,(string id,string name)[] values,string current,Action<string> update){
   var label=ST(title,12,true);label.Margin=new Thickness(0,5,0,2);panel.Children.Add(label);
   var c=new ComboBox{SelectedValuePath="Tag",MinHeight=27};
   foreach(var (id,name) in values)c.Items.Add(new ComboBoxItem{Content=PulseLocale.T(name),Tag=id});
   c.SelectedValue=current;c.SelectionChanged+=(_,_)=>{if(c.SelectedValue is string val){update(val);start=DateTime.UtcNow;}};
   panel.Children.Add(c);return c;
  }
  Choice("Форма",PulseMascot.Shapes.Select(x=>(x.Id,x.Name)).ToArray(),shape,v=>shape=v);
  Choice("Цвет",PulseMascot.Colors.Select(x=>(x.Hex,x.Name)).ToArray(),color,v=>color=v);
  Choice("Глаза",[("round","Круглые"),("sleepy","Сонные"),("smile","Улыбка"),("star","Звёзды")],eyes,v=>eyes=v);
  Choice("Аксессуар",[("none","Без аксессуара"),("antenna","Антенна"),("headphones","Наушники"),("scarf","Шарф"),("visor","Визор")],extra,v=>extra=v);
  Choice("Покрытие",[("glass","Стекло"),("matte","Матовый")],finish,v=>finish=v);
  var modes=new[]{("Idle","Спокойствие"),("Music","Музыка"),("Typing","Печать"),("Thinking","Размышление"),("Greeting","Приветствие"),("Success","Успех"),("Alert","Уведомление"),("Error","Ошибка"),("Wink","Подмигивание"),("Look","Взгляд"),("Sleep","Сон"),("Surprise","Удивление")};
  Choice("Предпросмотр движения",modes,"Idle",v=>selected=Enum.TryParse<PulseMascot.Motion>(v,out var mo)?mo:PulseMascot.Motion.Idle);
  var buttons=new WrapPanel{Margin=new Thickness(0,10,0,0)};
  buttons.Children.Add(SB("Использовать справа",()=>{layout=layout with{RightMode=PulseMascot.Mode,MascotShape=shape,MascotColor=color,MascotEyes=eyes,MascotAccessory=extra,MascotFinish=finish};ApplyBadges();DrawPet();SaveLayout();w.Close();}));
  buttons.Children.Add(SB("Отмена",w.Close));panel.Children.Add(buttons);
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
  void Tick(){double s=(DateTime.UtcNow-start).TotalSeconds;preview.Source=PulseMascot.Draw(shape,color,eyes,extra,finish,selected,s,selected==PulseMascot.Motion.Music?Math.Pow(Math.Max(0,Math.Sin(s*9)),2):0,SystemParameters.ClientAreaAnimation);}
  timer.Tick+=(_,_)=>Tick();w.Closed+=(_,_)=>{timer.Stop();mascotDesigner=null;};w.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Tick();timer.Start();w.Show();
 }
}

