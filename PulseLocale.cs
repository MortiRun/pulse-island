// Pulse Island locale catalog. Russian strings are stable source keys, not persisted UI values.
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

internal static class PulseLocale
{
    static string? _settingsPath;
    static string _preference = "auto";
    static string _language = "ru";
    public static string Preference => _preference;
    public static string Language => _language;
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(_language switch {"en"=>"en-US","kk"=>"kk-KZ",_=>"ru-RU"});
    public static int Count => Catalog.Count;
    static bool Valid(string? value) => value is "auto" or "ru" or "en" or "kk";
    static string Effective(string preference)
    {
        if (preference != "auto") return preference;
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return language is "en" or "kk" or "ru" ? language : "ru";
    }
    public static void Configure(string? settingsPath)
    {
        _settingsPath = settingsPath;
        var chosen = "auto";
        try
        {
            if (!string.IsNullOrWhiteSpace(settingsPath) && File.Exists(settingsPath) &&
                new FileInfo(settingsPath).Length <= 256)
            {
                var raw = File.ReadAllText(settingsPath, Encoding.UTF8).Trim();
                string? value;
                try { value = JsonSerializer.Deserialize<string>(raw); }
                catch (JsonException) { value = raw; }
                if (Valid(value)) chosen = value!;
            }
        }
        catch { /* inaccessible preferences: fall back to Windows language */ }
        _preference = chosen;
        _language = Effective(chosen);
    }
    public static bool SetLanguage(string preference) => SavePreference(preference,true);
    public static bool SaveLanguagePreference(string preference) => SavePreference(preference,false);
    static bool SavePreference(string preference,bool applyNow)
    {
        if (!Valid(preference)) return false;
        try
        {
            if (!string.IsNullOrWhiteSpace(_settingsPath))
            {
                var full = Path.GetFullPath(_settingsPath);
                var folder = Path.GetDirectoryName(full)!;
                Directory.CreateDirectory(folder);
                var temporary = full + "." + Guid.NewGuid().ToString("N") + ".new";
                try { File.WriteAllText(temporary,JsonSerializer.Serialize(preference),new UTF8Encoding(false)); File.Move(temporary, full, true); }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
            _preference = preference;
            if(applyNow) _language = Effective(preference);
            return true;
        }
        catch { return false; }
    }
    public static string T(string russian)
    {
        if (_language == "ru") return russian;
        if (Catalog.TryGetValue(russian,out var text)) return _language == "kk" ? text.Kk : text.En;
        // Only fixed internal numeric menu headers: never replace arbitrary substrings in user text.
        foreach (var pattern in NumericHeaders)
        {
            if (!russian.StartsWith(pattern.Prefix,StringComparison.Ordinal) ||
                !russian.EndsWith(pattern.Suffix,StringComparison.Ordinal)) continue;
            int length = russian.Length - pattern.Prefix.Length - pattern.Suffix.Length;
            if (length <= 0 || length > 10) continue;
            var digits = russian.AsSpan(pattern.Prefix.Length,length);
            if (int.TryParse(digits,NumberStyles.None,CultureInfo.InvariantCulture,out var value))
                return Format(pattern.Template,value);
        }
        return russian;
    }
    static readonly (string Prefix,string Suffix,string Template)[] NumericHeaders =
    {
        ("События · ","","События · {0}"),
        ("Плотность ","%","Плотность {0}%"),
        ("Значок · родные анимации (",")","Значок · родные анимации ({0})")
    };
    public static string Format(string russianTemplate,params object[] args)
    {
        var culture = Culture;
        return string.Format(culture, T(russianTemplate), args);
    }
    // Retranslate only exact catalog text (or a numbered UI format) from a known prior culture.
    // Callers must exclude user-provided text, media tags, file names and external notifications.
    static string DisplayIn(string source,(string En,string Kk) pair,string language)=>language=="kk"?pair.Kk:language=="en"?pair.En:source;
    public static string TranslateDisplay(string text,string fromLanguage)
    {
        if(fromLanguage==_language||!Valid(fromLanguage)||text.Length==0)return text;
        const string titlePrefix="Pulse Island · "; if(text.StartsWith(titlePrefix,StringComparison.Ordinal))return titlePrefix+TranslateDisplay(text[titlePrefix.Length..],fromLanguage);
        foreach(var kv in Catalog)
        {
            string old=DisplayIn(kv.Key,kv.Value,fromLanguage);
            if (old==text) return DisplayIn(kv.Key,kv.Value,_language);
        }
        foreach(var kv in Catalog)
        {
            string old=DisplayIn(kv.Key,kv.Value,fromLanguage);
            var i=old.IndexOf("{0}",StringComparison.Ordinal);
            if(i<0||old.IndexOf('{',i+3)>=0)continue;
            string prefix=old[..i],suffix=old[(i+3)..];
            if(!text.StartsWith(prefix,StringComparison.Ordinal)||!text.EndsWith(suffix,StringComparison.Ordinal))continue;
            int length=text.Length-prefix.Length-suffix.Length;
            if(length<=0||length>10)continue;
            if(int.TryParse(text.AsSpan(prefix.Length,length),NumberStyles.None,CultureInfo.InvariantCulture,out var count))
                return Format(kv.Key,count);
        }
        // Slider labels have an exact localized source prefix and a numeric suffix.
        var separator=text.LastIndexOf(" · ",StringComparison.Ordinal);
        if(separator>0){
            var numeric=text.AsSpan(separator+3).TrimEnd('%');
            if(int.TryParse(numeric,NumberStyles.None,CultureInfo.InvariantCulture,out _)){
                string head=text[..separator];
                foreach(var kv in Catalog)if(DisplayIn(kv.Key,kv.Value,fromLanguage)==head)
                    return DisplayIn(kv.Key,kv.Value,_language)+text[separator..];
            }
        }
        return text;
    }
    public static bool HasTranslation(string source) => Catalog.ContainsKey(source);
    static readonly Dictionary<string,(string En,string Kk)> Catalog = Load();
    static Dictionary<string,(string En,string Kk)> Load()
    {
        var map = new Dictionary<string,(string En,string Kk)>(StringComparer.Ordinal);
        foreach(var raw in Data.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0) continue;
            var fields = line.Split('|');
            if (fields.Length != 3 || fields.Any(string.IsNullOrWhiteSpace)) throw new InvalidDataException("Invalid locale row");
            string Decode(string value) => value.Replace("\\n","\n");
            map.Add(Decode(fields[0]),(Decode(fields[1]),Decode(fields[2])));
        }
        return map;
    }
    const string Data = """
Источник музыки|Music source|Музыка көзі
Громкость нарастает мягко. Ритм усиливается при продолжительной работе; одиночное нажатие почти не влияет.|Music fades in gently. Rhythm grows with sustained activity; a single press barely affects it.|Дыбыс біртіндеп күшейеді. Ырғақ ұзақ жұмыс кезінде күшейеді; бір рет басу оған іс жүзінде әсер етпейді.
В своих треках при активности усиливаются бас и ударные. Другой бит не добавляется.|Your tracks gain bass and percussion with activity. No extra beat is added.|Әрекет кезінде өз тректеріңіздегі бас пен соқпалы дыбыстар күшейеді. Басқа ырғақ қосылмайды.
Сохранённые композиции|Saved tracks|Сақталған композициялар
Ритм: {0}%|Rhythm: {0}%|Ырғақ: {0}%
Сеть/диск|Net/disk|Желі/диск
Настройки|Settings|Баптаулар
Внешний вид|Appearance|Сыртқы көрініс
Функции|Features|Мүмкіндіктер
Настройки Pulse|Pulse settings|Pulse баптаулары
Язык|Language|Тіл
Язык интерфейса|Interface language|Интерфейс тілі
По системе|System default|Жүйе тілі
Автоматически|Automatic|Автоматты
Перезапустите Pulse для применения языка.|Restart Pulse to apply the language.|Тілді қолдану үшін Pulse бағдарламасын қайта іске қосыңыз.
Перезапустить для применения|Restart to apply|Қолдану үшін қайта іске қосу
Русский|Русский|Русский
English|English|English
Қазақша|Қазақша|Қазақша
Аврора|Aurora|Шұғыла
Автоскрытие островка|Auto-hide island|Аралшықты автоматты жасыру
Аксессуар|Accessory|Аксессуар
Анимации реакций|Reaction animations|Реакция анимациялары
Анимация недоступна, прежний вид сохранён|Animation unavailable; previous appearance retained|Анимация қолжетімсіз, бұрынғы көрініс сақталды
Антенна|Antenna|Антенна
Аплодисменты|Applause|Қол шапалақтау
Батарея|Battery|Батарея
Бег влево|Run left|Солға жүгіру
Бег вправо|Run right|Оңға жүгіру
Без аксессуара|No accessory|Аксессуарсыз
Без названия|Untitled|Атаусыз
Без фона и рамки|No background or frame|Фонсыз және жиексіз
Будильник|Alarm|Оятқыш
Быстрая заметка|Quick note|Жылдам жазба
В работе|Working|Жұмыс үстінде
Взгляд|Gaze|Көзқарас
Вздрогнуть|Startle|Селк ету
Виджеты скрыты|Widgets hidden|Виджеттер жасырылған
ВИДЖЕТЫ|WIDGETS|ВИДЖЕТТЕР
Визор|Visor|Күнқағар
Включи трек в браузере|Play a track in the browser|Браузерде музыканы қосыңыз
Включить уведомления Windows|Enable Windows notifications|Windows хабарландыруларын қосу
Внимание|Attention|Назар аудару
Внимательно слушает|Listening closely|Мұқият тыңдап тұр
Волна|Wave|Толқын
Вперёд|Forward|Алға
Время вышло|Time is up|Уақыт аяқталды
Все темы|All themes|Барлық тақырыптар
Встроенный сигнал.|Built-in alert.|Кірістірілген сигнал.
Встроенный сигнал|Built-in alert|Кірістірілген сигнал
Встроенный|Built-in|Кірістірілген
Второе|Second|Екінші
Выбери звук таймера|Choose the timer sound|Таймер дыбысын таңдаңыз
Выбери реакцию для предпросмотра|Choose a reaction to preview|Алдын ала көру үшін реакцияны таңдаңыз
Выбери MP3 или WAV на этом компьютере.|Choose an MP3 or WAV file on this computer.|Осы компьютердегі MP3 немесе WAV файлын таңдаңыз.
Выбран встроенный сигнал.|Built-in alert selected.|Кірістірілген сигнал таңдалды.
Выбрать звук таймера…|Choose timer sound…|Таймер дыбысын таңдау…
Выбрать MP3 / WAV|Choose MP3 / WAV|MP3 / WAV таңдау
Выбрать…|Choose…|Таңдау…
Выключены. Нужен доступ Windows.|Disabled. Windows permission required.|Өшірулі. Windows рұқсаты қажет.
Выключить уведомления Windows|Disable Windows notifications|Windows хабарландыруларын өшіру
Высота закрытой капсулы|Collapsed capsule height|Жиылған капсула биіктігі
Гитара|Guitar|Гитара
Глаза|Eyes|Көздер
Готово|Done|Дайын
Графит|Graphite|Графит
До 12 ссылок. Оригиналы не копируются и не удаляются.|Up to 12 shortcuts. Original files are not copied or deleted.|12 сілтемеге дейін. Түпнұсқа файлдар көшірілмейді және жойылмайды.
Добавить файл|Add file|Файл қосу
Доступ к уведомлениям отозван.|Notification permission revoked.|Хабарландыру рұқсаты қайтарылды.
Доступ получен. Ждём новые уведомления.|Permission granted. Waiting for new notifications.|Рұқсат берілді. Жаңа хабарландырулар күтілуде.
Дубай        |Dubai        |Дубай        
Думает|Thinking|Ойланып тұр
Думаю|Thinking|Ойланып тұрмын
Желе|Jelly|Желе
ЖИВЫЕ ПЕРСОНАЖИ PULSE|LIVE PULSE CHARACTERS|PULSE ЖАНДЫ КЕЙІПКЕРЛЕРІ
Загрузка процессора и доля занятой оперативной памяти|CPU usage and RAM utilization|Процессор мен жедел жадтың жүктемесі
Закрепить|Pin|Бекіту
Закреплённые файлы|Pinned files|Бекітілген файлдар
Закрыть окно Pulse|Close Pulse window|Pulse терезесін жабу
Закрыть Pulse Island|Exit Pulse Island|Pulse Island бағдарламасынан шығу
Закрыть|Close|Жабу
Заметка сохранена.|Note saved.|Жазба сақталды.
Заметка|Note|Жазба
Заметки|Notes|Жазбалар
Затемнение рисунка|Image dimming|Суретті күңгірттеу
Звезда|Star|Жұлдыз
Звёзды|Stars|Жұлдыздар
Звук таймера и фокуса|Timer and focus alert|Таймер мен зейін дыбысы
Значки реагируют на музыку|Icons react to music|Белгішелер музыкаға жауап береді
Значок находится в приложении ChatGPT|The icon is in the ChatGPT app|Белгіше ChatGPT қолданбасында
Значок островка|Island icon|Аралшық белгішесі
Значок слева|Left icon|Сол жақ белгіше
Значок справа|Right icon|Оң жақ белгіше
Игра|Game|Ойын
Играет выбранный файл.|Playing the selected file.|Таңдалған файл ойнатылып жатыр.
Играть / пауза|Play / pause|Ойнату / кідірту
Изменения применены, но не сохранились.|Changes applied but not saved.|Өзгерістер қолданылды, бірақ сақталмады.
Искра|Spark|Ұшқын
Искры|Sparks|Ұшқындар
Использовать справа|Use on right|Оң жақта қолдану
Использовать|Use|Қолдану
История реальных замеров CPU|CPU usage history|Процессор жүктемесінің тарихы
Календарь|Calendar|Күнтізбе
Капля|Droplet|Тамшы
Картинка для Pulse Island|Image for Pulse Island|Pulse Island суреті
Картинка не загружается в интернет.|The image is not uploaded to the internet.|Сурет интернетке жүктелмейді.
Кивнуть|Nod|Бас изеу
Кит|Whale|Кит
Клавиатура|Keyboard|Пернетақта
Клавиши включаются отдельно через меню. Анимации работают без интернета.|Key reactions are enabled separately in the menu. Animations work offline.|Перне реакциялары мәзірден бөлек қосылады. Анимациялар интернетсіз жұмыс істейді.
Клавиши|Keys|Пернелер
Коллекции Pulse · питомцы и маскоты…|Pulse collections · pets and mascots…|Pulse топтамалары · үй жануарлары мен маскоттар…
Коллекции Pulse|Pulse collections|Pulse топтамалары
Колокольчик|Bell|Қоңырау
Колонка звук|Speaker sound|Динамик дыбысы
Коралл|Coral|Маржан
Короткий сигнал в конце таймера, работы и перерыва.|A short alert at the end of the timer, work and break.|Таймер, жұмыс пен үзіліс аяқталғанда қысқа сигнал беріледі.
Космо|Cosmo|Космо
Кот|Cat|Мысық
Кофе|Coffee|Кофе
Круглые|Round|Дөңгелек
Крыло|Wing|Қанат
Кубок|Trophy|Кубок
Лаванда|Lavender|Лаванда
Лайм|Lime|Лайм
Лёд|Ice|Мұз
Лиса|Fox|Түлкі
Листья|Leaves|Жапырақтар
Локальный набор Dot и питомца Pulse; универсальный облачный Dot пока не поддерживается.|Local Dot and Pulse pet assets; universal cloud Dot is not supported yet.|Жергілікті Dot және Pulse үй жануарының жинағы; әмбебап бұлттық Dot әзірше қолдау таппайды.
Лондон       |London       |Лондон       
Луна|Moon|Ай
Любопытство|Curiosity|Қызығушылық
Лягушка|Frog|Бақа
Маскот Pulse|Pulse mascot|Pulse маскоты
Матовый|Matte|Күңгірт
Медведь|Bear|Аю
Медь|Copper|Мыс
Местное время Windows|Windows local time|Windows жергілікті уақыты
Местное время|Local time|Жергілікті уақыт
Микрофон|Microphone|Микрофон
Мировые часы|World clock|Әлемдік уақыт
Можно вписать эмодзи или нажать «Выбрать».|Enter an emoji or click Choose.|Эмодзи енгізіңіз немесе «Таңдау» түймесін басыңыз.
Можно снова начать работу|Ready to resume work|Жұмысты қайта бастауға болады
Молния|Lightning|Найзағай
Монитор компьютер|Computer monitor|Компьютер мониторы
Моргнуть|Blink|Көз жұму
Моя картинка|My image|Менің суретім
Музыка и обложка|Music and cover art|Музыка және мұқаба
Музыка началась|Music started|Музыка басталды
Музыка недоступна|Music unavailable|Музыка қолжетімсіз
Музыка остановилась|Music stopped|Музыка тоқтады
Музыка|Music|Музыка
Мышь|Mouse|Тінтуір
Мята|Mint|Жалбыз
Нажми, чтобы открыть последнее событие в Pulse.|Click to open the latest event in Pulse.|Pulse бағдарламасындағы соңғы оқиғаны ашу үшін басыңыз.
Нажми, чтобы раскрыть или свернуть|Click to expand or collapse|Жаю немесе жиыру үшін басыңыз
Назад|Back|Артқа
Найдено: {0}|Found: {0}|Табылды: {0}
Наклон головы|Head tilt|Басты қисайту
Наклониться и прочитать|Lean in and read|Еңкейіп оқу
Например, кот или музыка|For example, cat or music|Мысалы, мысық немесе музыка
Настроить островок…|Customize island…|Аралшықты баптау…
Настроить персонажа Pulse…|Customize Pulse character…|Pulse кейіпкерін баптау…
Наушники музыка|Headphones music|Құлаққап музыка
Наушники|Headphones|Құлаққаптар
Не удалось открыть картинку. Нужен PNG, JPG или BMP до 15 МБ.|Could not open the image. Use PNG, JPG or BMP up to 15 MB.|Суретті ашу мүмкін болмады. Көлемі 15 МБ-тан аспайтын PNG, JPG не BMP қажет.
Не удалось подключить уведомления Windows.|Could not enable Windows notifications.|Windows хабарландыруларын қосу мүмкін болмады.
Не удалось прочитать медиасессию|Could not read the media session|Медиа сеансын оқу мүмкін болмады
Не удалось сохранить список.|Could not save the list.|Тізімді сақтау мүмкін болмады.
Непрозрачно|Opaque|Мөлдір емес
Нет активного плеера|No active player|Белсенді ойнатқыш жоқ
Нет активных адаптеров|No active adapters|Белсенді адаптерлер жоқ
Нет доступного питомца|No available pet|Қолжетімді үй жануары жоқ
Нет локальных данных Dot и питомца|No local Dot or pet data|Dot және үй жануарының жергілікті деректері жоқ
Нет сети|Offline|Желі жоқ
Нет совпадений|No matches|Сәйкестік жоқ
Нет|None|Жоқ
Ничего не найдено. Попробуй другое слово.|Nothing found. Try another word.|Ештеңе табылмады. Басқа сөз іздеп көріңіз.
Новое уведомление|New notification|Жаңа хабарландыру
Новых событий: {0}. {1}|New events: {0}. {1}|Жаңа оқиғалар: {0}. {1}
Нота музыка|Music note|Музыкалық нота
Ноутбук компьютер|Laptop computer|Ноутбук
Нравится|Like|Ұнайды
Нью-Йорк     |New York     |Нью-Йорк     
Облачко уведомлений|Notification bubble|Хабарландыру көпіршігі
Общий трафик активных адаптеров. Без IP и адресов.|Combined traffic of active adapters. No IP or addresses.|Белсенді адаптерлердің жалпы трафигі. IP және мекенжайларсыз.
Обычные эмодзи: поставь курсор в поле выше и нажми Win + точка.|Standard emoji: place the cursor in the field above and press Win + period.|Кәдімгі эмодзилер: меңзерді жоғарыдағы өріске қойып, Win + нүктені басыңыз.
Оглядывание|Look around|Жан-жағына қарау
Огонь|Fire|От
Ожидание|Idle|Күту
Ожидаю локальные данные Codex · открой Codex и выбери питомца|Waiting for local Codex data · open Codex and select a pet|Codex жергілікті деректері күтілуде · Codex-ті ашып, үй жануарын таңдаңыз
Орбит|Orbit|Орбита
Ответ|Reply|Жауап
Отдых  |Break  |Демалыс  
Открепить|Unpin|Бекітуден алу
Открой музыку в браузере|Play music in the browser|Браузерде музыканы қосыңыз
Открытая панель|Expanded panel|Жайылған панель
Открыть рабочее пространство|Open workspace|Жұмыс кеңістігін ашу
Открыть|Open|Ашу
Отмена|Cancel|Бас тарту
Отметить уведомления прочитанными|Mark notifications as read|Хабарландыруларды оқылған деп белгілеу
Отправка|Sending|Жіберілуде
Отправлено|Sent|Жіберілді
Очки|Glasses|Көзілдірік
Ошибка|Error|Қате
Панда|Panda|Панда
Папка|Folder|Қалта
Пауза|Pause|Кідірту
Первое|First|Бірінші
Первые 8 секунд файла. Музыку в плеере не останавливает.|First 8 seconds of the file. Does not stop music in the player.|Файлдың алғашқы 8 секунды. Ойнатқыштағы музыка тоқтамайды.
Перелив при раскрытии и наведении|Shimmer on expansion and hover|Жайғанда және меңзерді апарғанда жарқыл
Переместить мышью|Move with mouse|Тінтуірмен жылжыту
Перерыв|Break|Үзіліс
Персонаж Pulse: клик — реакция|Pulse character: click for a reaction|Pulse кейіпкері: реакция үшін басыңыз
Персонаж Pulse|Pulse character|Pulse кейіпкері
Персонажи Pulse…|Pulse characters…|Pulse кейіпкерлері…
Персонажи Pulse|Pulse characters|Pulse кейіпкерлері
Песок|Sand|Құм
Песочные часы|Hourglass|Құмсағат
Петропавловск |Petropavl |Петропавл 
Печатаешь|Typing|Теріп жатырсыз
Печать|Typing|Теру
Пианино|Piano|Пианино
Пингвин|Penguin|Пингвин
Питомец выключен в Codex|Pet disabled in Codex|Codex-те үй жануары өшірілген
питомец выключен|pet disabled|үй жануары өшірілген
Питомец из Codex подключён|Codex pet connected|Codex үй жануары қосылған
Питомец из Codex|Codex pet|Codex үй жануары
питомец не подключён|pet not connected|үй жануары қосылмаған
питомец подключён|pet connected|үй жануары қосылған
Питомец BYTE|BYTE pet|BYTE үй жануары
Питомец Pulse|Pulse pet|Pulse үй жануары
Питомцы: {0} · Маскоты: {1}. Работают независимо от Codex.|Pets: {0} · Mascots: {1}. Work independently of Codex.|Үй жануарлары: {0} · Маскоттар: {1}. Codex-тен тәуелсіз жұмыс істейді.
Плеер не принял команду|Player did not accept the command|Ойнатқыш пәрменді қабылдамады
Плотность {0}%|Opacity {0}%|Мөлдір еместік {0}%
Поворот взгляда · 16 направлений|Gaze turn · 16 directions|Көзқарасты бұру · 16 бағыт
Подарок|Gift|Сыйлық
Подключение персонажей|Character connection|Кейіпкерлерді қосу
Подмигивание|Wink|Көз қысу
Подмигнуть|Wink|Көз қысу
Подпрыгнуть|Hop|Секіру
Подсветка на акцентах музыки|Glow on music accents|Музыка екпініндегі жарық
Подхват выключен|Detection disabled|Автоматты анықтау өшірулі
Подхватывать Dot и питомца|Detect Dot and pet|Dot пен үй жануарын анықтау
Поиск по имени|Search by name|Атауы бойынша іздеу
Поиск эмодзи|Search emoji|Эмодзи іздеу
Покадровая анимация · 36 рисунков / 6 циклов|Frame animation · 36 drawings / 6 loops|Кадрлық анимация · 36 сурет / 6 цикл
Показать подключённого питомца|Show connected pet|Қосылған үй жануарын көрсету
Показывает новое уведомление рядом с капсулой. Колокольчик остаётся до прочтения.|Shows a new notification next to the capsule. The bell stays on until read.|Жаңа хабарландыру капсуланың жанында көрсетіледі. Қоңырау оқылғанша қалады.
Показывать заголовки уведомлений|Show notification titles|Хабарландыру тақырыптарын көрсету
Поклониться|Bow|Иілу
Покой|Idle|Тыныштық
Покрытие|Finish|Беткі жабын
Помахать|Wave|Қол бұлғау
Пора сделать перерыв|Time for a break|Үзіліс уақыты келді
Посмотреть по сторонам|Look around|Жан-жағына қарау
Потягивание|Stretch|Керілу
Появляется у края экрана под мышью и при уведомлении.|Appears near the screen edge under the mouse and on notification.|Меңзер экран шетіне барған кезде және хабарландыру түскенде пайда болады.
Праздник|Celebration|Мереке
Предпросмотр движения|Motion preview|Қозғалысты алдын ала көру
Предыдущий трек|Previous track|Алдыңғы трек
Привет|Hi|Сәлем
Приветствие|Greeting|Сәлемдесу
Призма|Prism|Призма
Прикреплённые файлы|Pinned files|Бекітілген файлдар
Приложение ChatGPT недоступно. Браузер не открываю.|The ChatGPT app is unavailable. The browser will not be opened.|ChatGPT қолданбасы қолжетімсіз. Браузер ашылмайды.
Пробуждение|Wake up|Ояну
Проверить реакцию|Test reaction|Реакцияны тексеру
Проверить сигнал Dot|Test Dot signal|Dot сигналын тексеру
Проверить уведомление (демо)|Test notification (demo)|Хабарландыруды тексеру (демо)
Проверка реакции|Testing reaction|Реакцияны тексеру
Проверка результата|Check result|Нәтижені тексеру
Проверяется выбор в Codex|Checking selection in Codex|Codex-тегі таңдау тексерілуде
Программная анимация · тестовый режим|Procedural animation · test mode|Бағдарламалық анимация · сынақ режимі
Прозрачность фона|Background transparency|Фон мөлдірлігі
Прозрачность|Transparency|Мөлдірлік
Прослушать|Preview sound|Тыңдау
Прослушивание завершено.|Preview finished.|Тыңдау аяқталды.
Прослушивание остановлено.|Preview stopped.|Тыңдау тоқтатылды.
Прыжок|Jump|Секіру
Пункты ChatGPT / Codex в меню (необязательно)|ChatGPT / Codex menu items (optional)|Мәзірдегі ChatGPT / Codex тармақтары (міндетті емес)
Пчела|Bee|Ара
Работа  |Work  |Жұмыс  
Работа|Work|Жұмыс
Радость|Joy|Қуаныш
Радуга|Rainbow|Кемпірқосақ
Развернуть / свернуть|Expand / collapse|Жаю / жиыру
Развернуть|Expand|Жаю
Свернуть|Collapse|Жию
Размер и значки|Size and icons|Өлшем және белгішелер
Размер, положение и эмодзи…|Size, position and emoji…|Өлшем, орналасу және эмодзилер…
РАЗМЕР, ПОЛОЖЕНИЕ И ЭМОДЗИ|SIZE, POSITION AND EMOJI|ӨЛШЕМ, ОРНАЛАСУ ЖӘНЕ ЭМОДЗИЛЕР
Размышление|Thinking|Ойлану
Ракета|Rocket|Зымыран
Расположение|Position|Орналасуы
Реакция значка|Icon reaction|Белгіше реакциясы
Реакция на клавиатуру|Keyboard reaction|Пернетақтаға реакция
Реакция правого значка на клик и сигнал Dot|Right icon reaction to clicks and Dot signals|Оң белгішенің басуға және Dot сигналына реакциясы
Ровер|Rover|Ровер
Роза|Rose|Раушан
Росток|Sprout|Өскін
Сакура|Sakura|Сакура
Сброс|Reset|Қалпына келтіру
Сбросить таймер|Reset timer|Таймерді қалпына келтіру
Сверху по центру|Top center|Жоғарыда, ортада
Слева по центру|Left edge, vertical|Сол жақ, тігінен
Справа по центру|Right edge, vertical|Оң жақ, тігінен
Ширина открытой боковой панели|Expanded side panel width|Ашылған бүйірлік панель ені
Размеры как у верхней капсулы|Match top capsule dimensions|Жоғарғы капсула өлшемдерімен бірдей
Ширина боковой капсулы|Side capsule width|Бүйірлік капсула ені
Высота боковой капсулы|Side capsule height|Бүйірлік капсула биіктігі
Сверху слева|Top left|Жоғарыда, сол жақта
Сверху справа|Top right|Жоғарыда, оң жақта
Светлая|Light|Ашық
Свободно: потяни капсулу с Alt или выбери «Переместить мышью» в её меню.|Free placement: drag the capsule while holding Alt or choose Move with mouse from its menu.|Еркін орналастыру: Alt пернесін ұстап, капсуланы сүйреңіз немесе мәзірден «Тінтуірмен жылжыту» тармағын таңдаңыз.
Свободно|Free placement|Еркін
Свой эмодзи|Custom emoji|Өз эмодзиі
Своя картинка сохранена локально.|Custom image saved locally.|Өз суретіңіз жергілікті сақталды.
Своя картинка|Custom image|Өз суретіңіз
Секундомер|Stopwatch|Секундомер
Сердце|Heart|Жүрек
Сеть восстановлена|Network restored|Желі қалпына келді
Сеть и диск|Network and disk|Желі және диск
Сеть и системный диск|Network and system disk|Желі және жүйелік диск
Сеть|Network|Желі
Сигнал от Dot|Dot signal|Dot сигналы
Сигнал по окончании|End alert|Аяқталу сигналы
Синее сердце|Blue heart|Көк жүрек
Синий|Blue|Көк
Синхронизация питомца|Pet synchronization|Үй жануарын синхрондау
Система|System|Жүйе
Системный диск: нет данных|System disk: no data|Жүйелік диск: дерек жоқ
Скрыть|Hide|Жасыру
Слева · питомец или эмодзи|Left · pet or emoji|Сол жақта · үй жануары немесе эмодзи
Слева · питомец|Left · pet|Сол жақта · үй жануары
слева|left|сол жақта
Следующий трек|Next track|Келесі трек
Следующий этап запускается вручную.|Start the next stage manually.|Келесі кезең қолмен іске қосылады.
Слёзы смеха|Tears of laughter|Күлкіден төгілген жас
Сменить этап|Switch stage|Кезеңді ауыстыру
Смех|Laughter|Күлкі
Сначала выбери доступный файл из списка.|First select an available file from the list.|Алдымен тізімнен қолжетімді файлды таңдаңыз.
Снег|Snow|Қар
Снизу по центру|Bottom center|Төменде, ортада
Снизу слева|Bottom left|Төменде, сол жақта
Снизу справа|Bottom right|Төменде, оң жақта
Снизу|Bottom|Төменде
Снимаю первый замер…|Taking first measurement…|Алғашқы өлшем алынуда…
Собака|Dog|Ит
Собственные модели. Работают даже без ChatGPT или Codex.|Original models. Work even without ChatGPT or Codex.|Төл модельдер. ChatGPT немесе Codex болмаса да жұмыс істейді.
События · {0}|Events · {0}|Оқиғалар · {0}
События · нет новых|Events · no new events|Оқиғалар · жаңа оқиға жоқ
Солнце|Sun|Күн
Сон|Sleep|Ұйқы
Сонные|Sleepy|Ұйқылы
Сообщение|Message|Хабар
Сохранить|Save|Сақтау
Спокойно дышать|Breathe calmly|Баяу тыныс алу
Спокойствие|Calm|Сабыр
Справа · маскот|Right · mascot|Оң жақта · маскот
Справа · Dot или эмодзи|Right · Dot or emoji|Оң жақта · Dot немесе эмодзи
справа|right|оң жақта
Ссылок: {0} из 12.|Shortcuts: {0} of 12.|Сілтемелер: 12-нің {0}-і.
Старт|Start|Бастау
Стекло|Glass|Шыны
Стоп|Stop|Тоқтату
Студия|Studio|Студия
Таймер · Время вышло|Timer · Time is up|Таймер · Уақыт аяқталды
Таймер и фокус|Timer and focus|Таймер және зейін
Таймер|Timer|Таймер
Твой островок|Your island|Сіздің аралшығыңыз
Текст за окном  /  Текст за окном  /  Текст за окном  /  Текст за окном  /  Текст за окном|Text behind the window  /  Text behind the window  /  Text behind the window  /  Text behind the window  /  Text behind the window|Терезе артындағы мәтін  /  Терезе артындағы мәтін  /  Терезе артындағы мәтін  /  Терезе артындағы мәтін  /  Терезе артындағы мәтін
Текст на рабочем столе   ·   Текст на рабочем столе|Desktop text   ·   Desktop text|Жұмыс үстеліндегі мәтін   ·   Жұмыс үстеліндегі мәтін
ТЕМА ИНТЕРФЕЙСА|INTERFACE THEME|ИНТЕРФЕЙС ТАҚЫРЫБЫ
Тема|Theme|Тақырып
Тёмная|Dark|Қараңғы
Тест: подключение не выполняется|Test: connection skipped|Сынақ: қосылым орындалмайды
Только факт нажатия. Коды клавиш и текст не используются, не сохраняются и не отправляются.|Only the occurrence of a keypress is detected. Key codes and text are not used, stored or sent.|Тек перненің басылғаны анықталады. Перне кодтары мен мәтін қолданылмайды, сақталмайды және жіберілмейді.
Убрана только ссылка.|Only the shortcut was removed.|Тек сілтеме алынды.
Уведомление|Notification|Хабарландыру
Уведомления|Notifications|Хабарландырулар
Удивиться|Be surprised|Таңдану
Удивление|Surprise|Таңдану
Улыбка|Smile|Күлімсіреу
Улыбнуться глазами|Smile with eyes|Көзбен күлімсіреу
Управляй тем, что видишь|Control what you see|Көріністі өзіңіз басқарыңыз
Ура|Hooray|Алақай
Успех|Success|Жетістік
Установить: {0} мин.|Set: {0} min|Орнату: {0} мин
Файл выбран. Нажми «Прослушать», чтобы проверить звук.|File selected. Click Preview sound to test it.|Файл таңдалды. Дыбысты тексеру үшін «Тыңдау» түймесін басыңыз.
Файл для быстрого доступа|File for quick access|Жылдам қол жеткізу файлы
Файл заметки недоступен.|Note file unavailable.|Жазба файлы қолжетімсіз.
Файл недоступен или не читается. Используется встроенный сигнал.|File unavailable or unreadable. The built-in alert is used.|Файл қолжетімсіз немесе оқылмайды. Кірістірілген сигнал қолданылады.
Файлов пока нет. Нажми «Добавить файл», чтобы закрепить ссылку.|No files yet. Click Add file to pin a shortcut.|Файлдар әзірше жоқ. Сілтемені бекіту үшін «Файл қосу» түймесін басыңыз.
Файлы|Files|Файлдар
Филин|Owl|Үкі
Фиолетовое сердце|Purple heart|Күлгін жүрек
ФОКУС   /   25 МИН · ПАУЗА 5 МИН|FOCUS   /   25 MIN · BREAK 5 MIN|ЗЕЙІН   /   25 МИН · ҮЗІЛІС 5 МИН
Фокус: 25 + 5 минут|Focus: 25 + 5 minutes|Зейін: 25 + 5 минут
Фокус|Focus|Зейін
Фон · виджеты · лёгкая анимация|Background · widgets · subtle animation|Фон · виджеттер · жеңіл анимация
ФОН И ЭФФЕКТЫ|BACKGROUND AND EFFECTS|ФОН ЖӘНЕ ӘСЕРЛЕР
Форма|Shape|Пішін
Ход завершён|Turn complete|Кезек аяқталды
Хранится только на этом ПК. Не для паролей.|Stored only on this PC. Not for passwords.|Тек осы компьютерде сақталады. Құпиясөздерге арналмаған.
Цвет|Color|Түс
Цель|Goal|Мақсат
Часовые пояса|Time zones|Уақыт белдеулері
Часы в капсуле|Clock in capsule|Капсуладағы сағат
Часы|Clock|Сағат
Читать выбор питомца в Codex. Встроенные анимации загружаются с CDN OpenAI, локальные пользовательские питомцы читаются с ПК. Облачные пользовательские питомцы и Dot здесь не подключаются.|Read the pet selection from Codex. Built-in animations come from the OpenAI CDN; local custom pets are read from this PC. Cloud custom pets and Dot are not connected here.|Codex-тегі үй жануарының таңдауын оқу. Кірістірілген анимациялар OpenAI CDN желісінен жүктеледі, жергілікті өз үй жануарлары осы компьютерден оқылады. Бұлттық өз үй жануарлары мен Dot мұнда қосылмайды.
Шар|Ball|Шар
Шарф|Scarf|Мойынорағыш
Ширина закрытой капсулы|Collapsed capsule width|Жиылған капсула ені
Эмодзи слева|Left emoji|Сол жақ эмодзи
Эмодзи справа|Right emoji|Оң жақ эмодзи
Этой сборке Windows не открыла уведомления; нужна версия MSIX.|Windows did not grant this build access to notifications; the MSIX version is required.|Windows бұл жинаққа хабарландыру рұқсатын бермеді; MSIX нұсқасы қажет.
Этот питомец пока не поддерживается; облик не изменён|This pet is not supported yet; appearance unchanged|Бұл үй жануары әзірге қолдау таппайды; көрініс өзгерген жоқ
Янтарь|Amber|Кәріптас
Яркость картинки|Image brightness|Сурет жарықтығы
BYTE · анимации Codex|BYTE · Codex animations|BYTE · Codex анимациялары
BYTE · нажми, чтобы он помахал|BYTE · click to make it wave|BYTE · қол бұлғауы үшін басыңыз
ChatGPT / Codex не обнаружен. Обычные эмодзи доступны.|ChatGPT / Codex not detected. Standard emoji are available.|ChatGPT / Codex анықталмады. Кәдімгі эмодзилер қолжетімді.
Codex · нативное приложение|Codex · native app|Codex · жергілікті қолданба
Codex · Ход завершён|Codex · Turn complete|Codex · Кезек аяқталды
Codex не обнаружен · кнопку можно включить заранее|Codex not detected · can be enabled in advance|Codex анықталмады · алдын ала қосуға болады
Codex не обнаружен · установи или открой Codex|Codex not detected · install or open Codex|Codex анықталмады · Codex-ті орнатыңыз немесе ашыңыз
Codex открывается в приложении ChatGPT|Codex opens in the ChatGPT app|Codex ChatGPT қолданбасында ашылады
CPU, RAM и график|CPU, RAM and chart|CPU, RAM және график
Dot · в ChatGPT|Dot · in ChatGPT|Dot · ChatGPT ішінде
Dot · открыть приложение ChatGPT|Dot · open ChatGPT app|Dot · ChatGPT қолданбасын ашу
Dot · Сигнал от Dot|Dot · Dot signal|Dot · Dot сигналы
Dot не подключён|Dot not connected|Dot қосылмаған
Dot подключён|Dot connected|Dot қосылған
Dot: клик — реакция; двойной клик — ChatGPT|Dot: click for a reaction; double-click for ChatGPT|Dot: басу — реакция; екі рет басу — ChatGPT
PULSE  /  СТУДИЯ|PULSE  /  STUDIO|PULSE  /  СТУДИЯ
Pulse Island · Уведомление|Pulse Island · Notification|Pulse Island · Хабарландыру
Windows не дала доступ к уведомлениям.|Windows did not grant notification permission.|Windows хабарландыру рұқсатын бермеді.
Windows не смогла открыть этот файл.|Windows could not open this file.|Windows бұл файлды аша алмады.
Windows остановила чтение уведомлений.|Windows stopped reading notifications.|Windows хабарландыруларды оқуды тоқтатты.
＋ Своя картинка|＋ Custom image|＋ Өз суретіңіз
⌨ Клавиши|⌨ Keys|⌨ Пернелер
▥ Эквалайзер|▥ Equalizer|▥ Эквалайзер
🎉 Конфетти|🎉 Confetti|🎉 Конфетти
🎧 Наушники|🎧 Headphones|🎧 Құлаққаптар
💓 Сердце|💓 Heart|💓 Жүрек
🔊 Колонка|🔊 Speaker|🔊 Динамик
🤔 Задумался|🤔 Thinking|🤔 Ойланып тұр
🥳 Праздник|🥳 Celebration|🥳 Мереке
😀 Улыбка|😀 Smile|😀 Күлімсіреу
😉 Подмигивание|😉 Wink|😉 Көз қысу
😎 Очки|😎 Glasses|😎 Көзілдірік
😕 Растерянность|😕 Confused|😕 Абдырау
😢 Слеза|😢 Tear|😢 Жас
😴 Сон|😴 Sleep|😴 Ұйқы
😺 Кот|😺 Cat|😺 Мысық
🚀 Старт|🚀 Start|🚀 Бастау
АБВ · Буквы|ABC · Letters|ӘБВ · Әріптер
Калькулятор|Calculator|Калькулятор
Фоновая музыка|Background music|Фондық музыка
Адаптивная музыка|Adaptive music|Бейімделетін музыка
Свою композицию|Custom track|Өз композицияңыз
Собственная композиция|Custom track|Өз композицияңыз
Выбрать композицию…|Choose track…|Композицияны таңдау…
Громкость|Volume|Дыбыс деңгейі
Активность|Activity|Белсенділік
Интенсивность|Intensity|Қарқын
Выключено|Off|Өшірулі
Включено|On|Қосулы
Встроенная музыка|Built-in music|Кірістірілген музыка
Без музыки|No music|Музыкасыз
Сбросить|Reset|Қалпына келтіру
Очистить|Clear|Тазалау
Удалить последний символ|Backspace|Соңғы таңбаны жою
Деление на ноль невозможно|Cannot divide by zero|Нөлге бөлуге болмайды
Не удалось сохранить язык.|Could not save language.|Тілді сақтау мүмкін болмады.
Настройки…|Settings…|Баптаулар…
Функции и интеграции|Features and integrations|Мүмкіндіктер және интеграциялар
Оформление|Appearance|Безендіру
Виджеты и фокус|Widgets and focus|Виджеттер және зейін
Синхронизация с Codex|Sync with Codex|Codex-пен синхрондау
По языку Windows|Windows language|Windows тілі бойынша
Язык сохранён. Перезапустите Pulse для применения.|Language saved. Restart Pulse to apply.|Тіл сақталды. Қолдану үшін Pulse бағдарламасын қайта іске қосыңыз.
Музыка фокуса…|Focus music…|Зейін музыкасы…
Удалить последнюю цифру|Delete last digit|Соңғы цифрды жою
Процент|Percent|Пайыз
Разделить|Divide|Бөлу
Умножить|Multiply|Көбейту
Вычесть|Subtract|Азайту
Прибавить|Add|Қосу
Изменить знак|Change sign|Таңбаны өзгерту
Десятичный разделитель|Decimal separator|Ондық бөлгіш
Равно|Equals|Тең
Результат|Result|Нәтиже
Деление на ноль|Division by zero|Нөлге бөлу
Число слишком велико|Number is too large|Сан тым үлкен
Клавиатура: Enter — равно, Backspace — удалить, Del — очистить.|Keyboard: Enter — equals, Backspace — delete, Del — clear.|Пернетақта: Enter — тең, Backspace — жою, Del — тазалау.
Калькулятор Pulse|Pulse calculator|Pulse калькуляторы
{0}: нужен локальный набор изображений.|{0}: local image assets are required.|{0}: жергілікті сурет жинағы қажет.
{0}  свободно {1:F1} из {2:F1} ГиБ|{0}  {1:F1} of {2:F1} GiB free|{0}  {2:F1} ГиБ-тың {1:F1} ГиБ бос
{0}\n\n{1}\nWindows работает {2} д {3} ч|{0}\n\n{1}\nWindows uptime: {2} d {3} h|{0}\n\n{1}\nWindows жұмыс уақыты: {2} күн {3} сағ
↓ {0:F1} КиБ/с     ↑ {1:F1} КиБ/с|↓ {0:F1} KiB/s     ↑ {1:F1} KiB/s|↓ {0:F1} КиБ/с     ↑ {1:F1} КиБ/с
Значок · родные анимации ({0})|Icon · native animations ({0})|Белгіше · төл анимациялар ({0})
Документы и медиа|Documents and media|Құжаттар және медиа
Картинки|Images|Суреттер
Все файлы|All files|Барлық файлдар
Звук|Audio|Дыбыс
 мин.| min| мин.
Адаптивный ритм|Adaptive rhythm|Бейімделетін ырғақ
Настройки музыки фокуса|Focus music settings|Зейін музыкасының баптаулары
Фоновая музыка фокуса|Focus background music|Зейінге арналған фондық музыка
Встроенная композиция|Built-in track|Кірістірілген композиция
Музыка во время работы|Music while working|Жұмыс кезіндегі музыка
Адаптивная динамика|Adaptive dynamics|Бейімделетін динамика
Свои композиции|Your tracks|Өз композицияларыңыз
Очистить список|Clear list|Тізімді тазалау
Музыка выключена|Music is off|Музыка өшірулі
Ожидание начала фокуса|Waiting for focus to start|Зейін басталуы күтілуде
Загрузка композиции…|Loading track…|Композиция жүктелуде…
Встроенная композиция играет|Playing built-in track|Кірістірілген композиция ойнатылуда
Играет своя композиция|Playing your track|Өз композицияңыз ойнатылуда
Файлы недоступны. Играет встроенная композиция.|Files unavailable. Playing the built-in track.|Файлдар қолжетімсіз. Кірістірілген композиция ойнатылады.
Не удалось воспроизвести музыку|Could not play music|Музыканы ойнату мүмкін болмады
Активность усиливает ритм. Во время паузы и перерыва музыка прекращается.|Activity strengthens the rhythm. Music stops during pauses and breaks.|Белсенділік ырғақты күшейтеді. Кідіріс пен үзіліс кезінде музыка тоқтайды.
Свои треки воспроизводятся по кругу, с мягкой динамикой громкости.|Your tracks loop with gentle volume dynamics.|Өз тректеріңіз дыбыс деңгейін біртіндеп өзгертіп, қайталанып ойнатылады.
Нажми для настройки фоновой музыки|Click to configure background music|Фондық музыканы баптау үшін басыңыз
Не удалось сохранить настройки музыки.|Could not save music settings.|Музыка баптауларын сақтау мүмкін болмады.
До 12 локальных композиций.|Up to 12 local tracks.|12 жергілікті композицияға дейін.
Выбери композиции для фокуса|Choose tracks for focus|Зейін үшін композицияларды таңдаңыз
Аудио (*.mp3;*.wav)|Audio (*.mp3;*.wav)|Аудио (*.mp3;*.wav)
 · локальный сигнал браузера| · local browser signal| · браузердің жергілікті сигналы
 слева| on left| сол жақта
 справа| on right| оң жақта
Звук (*.mp3;*.wav)|Audio (*.mp3;*.wav)|Дыбыс (*.mp3;*.wav)
м|min|м
Т|T|Т
П|B|Ү
Ф|F|З
А|A|А
Б|B|Ә
В|C|Б
Островок и оформление|Island and appearance|Аралшық және безендіру
Персонажи и реакции|Characters and reactions|Кейіпкерлер және реакциялар
Настроить виджеты…|Customize widgets…|Виджеттерді баптау…
Прозрачность и тема|Transparency and theme|Мөлдірлік және тақырып
Открыть настройки|Open settings|Баптауларды ашу
Нажми, чтобы открыть приложение последнего уведомления.|Click to open the app that sent the last notification.|Соңғы хабарландыруды жіберген қолданбаны ашу үшін басыңыз.
Дом и ферма|Home and farm|Үй және ферма
Лес и саванна|Forest and savanna|Орман және саванна
Море и река|Sea and river|Теңіз және өзен
Небо и микромир|Sky and tiny world|Аспан және шағын әлем
Мифы и древний мир|Myths and ancient world|Мифтер және көне әлем
Голографика|Holographic|Голография
Киберпиксель|Cyberpixel|Киберпиксель
Светящаяся фантазия|Glowing fantasy|Жарқыраған қиял
Язык изменён.|Language changed.|Тіл өзгертілді.
КОЛЛЕКЦИИ PULSE|PULSE COLLECTIONS|PULSE ТОПТАМАЛАРЫ
СЕКУНДОМЕР|STOPWATCH|СЕКУНДОМЕР
БЫСТРАЯ ЗАМЕТКА|QUICK NOTE|ЖЫЛДАМ ЖАЗБА
МИРОВЫЕ ЧАСЫ|WORLD CLOCK|ӘЛЕМДІК УАҚЫТ
ПРИКРЕПЛЁННЫЕ ФАЙЛЫ|PINNED FILES|БЕКІТІЛГЕН ФАЙЛДАР
СЕТЬ И СИСТЕМНЫЙ ДИСК|NETWORK AND SYSTEM DISK|ЖЕЛІ ЖӘНЕ ЖҮЙЕЛІК ДИСК
кот|cat|мысық
Музыка слева|Music on left|Музыка сол жақта
Музыка справа|Music on right|Музыка оң жақта
Клавиши слева|Keys on left|Пернелер сол жақта
Клавиши справа|Keys on right|Пернелер оң жақта
Уведомления слева|Notifications on left|Хабарландырулар сол жақта
Уведомления справа|Notifications on right|Хабарландырулар оң жақта
{0}м|{0}m|{0}м
Dot подключён, питомец подключён|Dot connected, pet connected|Dot қосылған, үй жануары қосылған
Dot подключён, питомец выключен|Dot connected, pet disabled|Dot қосылған, үй жануары өшірілген
Dot подключён, питомец не подключён|Dot connected, pet not connected|Dot қосылған, үй жануары қосылмаған
Dot не подключён, питомец подключён|Dot not connected, pet connected|Dot қосылмаған, үй жануары қосылған
Dot не подключён, питомец выключен|Dot not connected, pet disabled|Dot қосылмаған, үй жануары өшірілген
Dot не подключён, питомец не подключён|Dot not connected, pet not connected|Dot қосылмаған, үй жануары қосылмаған
""";
}
