using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

sealed partial class Island {
    static readonly (string Glyph,string Name)[] EmojiChoices=[
        ("😀","Улыбка"),("😄","Смех"),("😂","Слёзы смеха"),("😉","Подмигивание"),("😎","Очки"),("🥳","Праздник"),("🤔","Думаю"),("😴","Сон"),
        ("😺","Кот"),("🐶","Собака"),("🦊","Лиса"),("🐼","Панда"),("🐻","Медведь"),("🐸","Лягушка"),("🐧","Пингвин"),("🐝","Пчела"),
        ("🎧","Наушники музыка"),("🔊","Колонка звук"),("🎵","Нота музыка"),("🎸","Гитара"),("🎹","Пианино"),("🎙️","Микрофон"),("🔔","Колокольчик"),("💬","Сообщение"),
        ("💻","Ноутбук компьютер"),("🖥️","Монитор компьютер"),("⌨️","Клавиатура"),("🖱️","Мышь"),("⚙️","Настройки"),("🔋","Батарея"),("📡","Антенна"),("📁","Папка"),
        ("⏳","Песочные часы"),("⏰","Будильник"),("📅","Календарь"),("📌","Закрепить"),("📝","Заметка"),("✅","Готово"),("❗","Внимание"),("🚀","Ракета"),
        ("🔥","Огонь"),("⚡","Молния"),("✨","Искры"),("🌙","Луна"),("☀️","Солнце"),("🌈","Радуга"),("❄️","Снег"),("🌊","Волна"),
        ("❤️","Сердце"),("💙","Синее сердце"),("💜","Фиолетовое сердце"),("⭐","Звезда"),("🔮","Шар"),("🎮","Игра"),("🏆","Кубок"),("🎯","Цель"),
        ("👀","Глаза"),("👍","Нравится"),("👏","Аплодисменты"),("👋","Привет"),("🙌","Ура"),("🌿","Листья"),("☕","Кофе"),("🎁","Подарок")
    ];
    Window? emojiPicker;
    Action? RefreshEmojiLocale;
    void ShowEmojiPicker(bool left,Action<string> choose){
        if(emojiPicker is {IsVisible:true}){emojiPicker.Close();}
        var w=PulseWindow(left?"Эмодзи слева":"Эмодзи справа",404,380,344,324,true);
        if(layoutWindow is {IsVisible:true})w.Owner=layoutWindow;
        emojiPicker=w;
        var root=new DockPanel{Margin=new Thickness(16)};
        var title=ST(left?"Значок слева":"Значок справа",15,true);DockPanel.SetDock(title,Dock.Top);root.Children.Add(title);
        var search=new TextBox{Name="EmojiSearch",MaxLength=40,MinHeight=32,Margin=new Thickness(0,10,0,8),ToolTip=PulseLocale.T("Например, кот или музыка")};
        System.Windows.Automation.AutomationProperties.SetName(search,PulseLocale.T("Поиск эмодзи"));
        DockPanel.SetDock(search,Dock.Top);root.Children.Add(search);
        var status=ST("",11);DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);
        var grid=new UniformGrid{Name="EmojiGrid",Columns=8};
        root.Children.Add(new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        void Refresh(){
            string q=search.Text.Trim();grid.Children.Clear();
            var choices=EmojiChoices.Where(x=>q.Length==0||x.Name.Contains(q,StringComparison.CurrentCultureIgnoreCase)||PulseLocale.T(x.Name).Contains(q,StringComparison.CurrentCultureIgnoreCase)||x.Glyph.Contains(q,StringComparison.Ordinal)).ToArray();
            foreach(var (glyph,name) in choices){
                var g=glyph;
                var b=SB(glyph,()=>{choose(g);w.Close();});b.FontSize=20;b.FontFamily=new FontFamily("Segoe UI Emoji");b.MinHeight=38;b.Padding=new Thickness(2,1,2,1);b.Margin=new Thickness(2);
                b.ToolTip=PulseLocale.T(name);System.Windows.Automation.AutomationProperties.SetName(b,PulseLocale.T(name));
                grid.Children.Add(b);
            }
            status.Text=choices.Length==0?PulseLocale.T("Ничего не найдено. Попробуй другое слово."):PulseLocale.Format("Найдено: {0}",choices.Length);
        }
        RefreshEmojiLocale=Refresh;search.TextChanged+=(_,_)=>Refresh();
        search.KeyDown+=(_,e)=>{if(e.Key==Key.Enter&&grid.Children.Count==1&&grid.Children[0] is Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.Handled=true;}};
        w.Content=root;w.Closed+=(_,_)=>{if(ReferenceEquals(emojiPicker,w)){emojiPicker=null;RefreshEmojiLocale=null;}};
        w.Loaded+=(_,_)=>search.Focus();Refresh();w.Show();
    }
    void VerifyEmojiPicker(){
        string? picked=null;
        ShowEmojiPicker(true,val=>picked=val);
        var w=emojiPicker??throw new InvalidDataException("Emoji window missing");
        try{
            var dock=(DockPanel)w.Content;
            var search=dock.Children.OfType<TextBox>().Single();var grid=(UniformGrid)dock.Children.OfType<ScrollViewer>().Single().Content;
            if(grid.Children.Count!=64)throw new InvalidDataException("Incomplete built-in emoji catalogue");
            search.Text=PulseLocale.T("Кот");
            if(grid.Children.Count!=1||grid.Children[0] is not Button button)throw new InvalidDataException("Emoji search did not filter");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(picked!="😺"||emojiPicker!=null)throw new InvalidDataException("Emoji selection not committed");
        }finally{emojiPicker?.Close();}
    }
}
