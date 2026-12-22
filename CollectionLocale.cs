using System.IO;
internal static class CollectionLocale {
    private sealed record EntryText(string EnName,string EnMotif,string EnMotion,string KkName,string KkMotif,string KkMotion);
    private static readonly Dictionary<string,EntryText> Texts=Load();
    internal static int Count=>Texts.Count;
    internal static bool Has(string id)=>Texts.ContainsKey(id);
    internal static string Name(CollectionArt.Entry e)=>PulseLocale.Language=="ru"||!Texts.TryGetValue(e.Id,out var t)?e.Name:PulseLocale.Language=="kk"?t.KkName:t.EnName;
    internal static string Motif(CollectionArt.Entry e)=>PulseLocale.Language=="ru"||!Texts.TryGetValue(e.Id,out var t)?e.Motif:PulseLocale.Language=="kk"?t.KkMotif:t.EnMotif;
    internal static string Motion(CollectionArt.Entry e)=>PulseLocale.Language=="ru"||!Texts.TryGetValue(e.Id,out var t)?e.Motion:PulseLocale.Language=="kk"?t.KkMotion:t.EnMotion;
    private static Dictionary<string,EntryText> Load(){
        var result=new Dictionary<string,EntryText>(StringComparer.Ordinal);
        foreach(var line in Data.Split('\n')){
            var v=line.TrimEnd('\r').Split('|');
            if(v.Length!=7||v.Any(string.IsNullOrWhiteSpace))throw new InvalidDataException("Invalid character translation");
            result.Add(v[0],new(v[1],v[2],v[3],v[4],v[5],v[6]));
        }
        return result;
    }
    const string Data="""
p01|Mocha|Coffee-striped kitten|Purrs and sways its tail|Мокко|Кофе түсті жолақтары бар марғау|Пырылдап, құйрығын тербетеді
p02|Pixel|Big-eared corgi|Scratches its ear and wags its tail|Пиксель|Үлкен құлақты корги|Құлағын қасып, құйрығын бұлғайды
p03|Plush|Bunny with one floppy ear|Hops and twitches its nose|Үлпек|Бір құлағы иілген қоян|Секіріп, мұрнын жыбырлатады
p04|Chip|Hamster with stuffed cheeks|Hides a seed in its cheek|Чип|Ұрты толған атжалман|Дәнді ұртына жасырады
p05|Truffle|Tricolour guinea pig|Pats its paws and squeaks|Трюфель|Үш түсті теңіз шошқасы|Табанын тыпырлатып, шиқылдайды
p06|Freckle|Piglet with a spot and snout|Grunts and curls its tail|Секпіл|Дақты, тұмсықша торай|Қорсылдап, құйрығын бұрайды
p07|Marshmallow|Curly little sheep|Bounces on the spot|Зефир|Бұйра жүнді қозы|Орнында серіппеше секіреді
p08|Button|Little goat with bangs and horns|Butts and shakes its fringe|Түйме|Кекілі мен мүйіздері бар лақ|Сүзіп, кекілін сілкілейді
p09|Waffle|Fluffy-crested duckling|Swims and flaps its wings|Вафли|Үлпілдек айдарлы үйрек балапаны|Жүзіп, қанатын қағады
p10|Spot|Puppy with an eye patch|Brings a bone|Дақ|Көз тұсында дағы бар күшік|Сүйек әкеледі
p11|Ginger|Fox cub with a white tail|Bounces and waves its fluffy tail|Жирен|Ақ құйрықты түлкішек|Секіріп, үлпілдек құйрығын бұлғайды
p12|Acorn|Squirrel with a giant tail|Circles its tail and nibbles a nut|Жаңғақ|Алып құйрықты тиін|Құйрығын айналдырып, жаңғақ кеміреді
p13|Pinecone|Hedgehog with spines and an apple|Curls into a ball|Бүр|Тікенді, алма ұстаған кірпі|Домаланып бүктеледі
p14|Bamboo|Panda with a bamboo leaf|Chews a leaf and yawns|Бамбук|Бамбук жапырағы бар панда|Жапырақ шайнап, есінейді
p15|Clover|Round-faced koala|Blinks sleepily and hugs a branch|Беде|Домалақ жүзді коала|Ұйқылы көзін жұмып, бұтақты құшақтайды
p16|Tiger Cub|Tiger with bold stripes|Stretches and growls|Жолбарыс|Айқын жолақтары бар жолбарыс|Керіліп, ырылдайды
p17|Sunshine|Lion with a radiant mane|Fluffs its mane and strides proudly|Күншуақ|Сәулелі жалды арыстан|Жалын үлпілдетіп, мақтана адымдайды
p18|Cappuccino|Fawn with antlers and white spots|Moves its ears and prances|Капучино|Мүйізді, ақ дақты бұғы төлі|Құлағын қимылдатып, секіреді
p19|Marmalade|Masked raccoon with striped tail|Spins its tail and shuffles its paws|Мармелад|Бетперделі, жолақ құйрықты жанат|Құйрығын айналдырып, табанын қимылдатады
p20|Pepper|Skunk with white stripe and tail|Fans its tail proudly|Бұрыш|Ақ жолағы мен құйрығы бар сасықкүзен|Құйрығын керіп, мақтанады
p21|Bubble|Axolotl with external gills|Waves its gills and blows bubbles|Көпіршік|Сыртқы желбезектері бар аксолотль|Желбезектерін тербеп, көпіршік үрлейді
p22|Inky|Octopus with curled tentacles|Bounces and waves its tentacles|Сия|Иілген қармалауыштары бар сегізаяқ|Секіріп, қармалауыштарын бұлғайды
p23|Splash|Long-snouted dolphin|Somersaults and splashes water|Шашырау|Ұзын тұмсықты дельфин|Аунап, су шашыратады
p24|Fin|Baby shark with triangular fin|Wags its tail and smiles|Жүзбеқанат|Үшбұрыш жүзбеқанатты кішкентай акула|Құйрығын бұлғап, күлімсірейді
p25|Shell|Turtle with patterned shell|Tucks in its head, then peeks out|Бақалшақ|Өрнекті сауытты тасбақа|Басын жасырып, қайта шығарады
p26|Coral|Crab with large claws|Clicks its claws to the beat|Маржан|Үлкен қысқышты шаян|Қысқыштарын ырғақпен тақылдатады
p27|Jellyfish|Jellyfish with glowing bell|Floats gently, waving tentacles|Медуза|Жарқыраған күмбезді медуза|Жай жүзіп, қармалауыштарын тербейді
p28|Fugu|Pufferfish with soft spines|Inflates and deflates|Фугу|Жұмсақ тікенекті шарбалық|Ісініп, қайта кішірейеді
p29|Beaver|Beaver with flat tail and teeth|Slaps its tail and gnaws a twig|Құндыз|Жалпақ құйрықты, тісті құндыз|Құйрығымен соғып, бұтақ кеміреді
p30|Seahorse|Seahorse with curled tail|Swims upright and curls its tail|Теңіз атбалығы|Иірілген құйрықты теңіз атбалығы|Тігінен жүзіп, құйрығын иіреді
p31|Hoot|Owlet with eyebrows and spotted belly|Turns its head and spreads its wings|Үкіше|Қасты, дақты қарынды үкі балапаны|Басын бұрып, қанатын жаяды
p32|Whistle|Parakeet with bright crest|Tilts and sings|Ысқырық|Жарқын айдарлы тотықұс|Еңкейіп, ән салады
p33|Pea|Titmouse with blue cap|Hops and pecks at seeds|Бұршақ|Көк төбелі шымшық|Секіріп, дән шоқиды
p34|Snowball|Penguin chick with orange feet|Slides on its belly|Қарша|Қызғылт сары аяқты пингвин балапаны|Бауырымен сырғанайды
p35|Blot|Bat with membranous wings|Flaps and hangs upside down|Дақша|Жарғақты қанатты жарқанат|Қанатын қағып, басын төмен қаратып ілінеді
p36|Honey|Bee with striped abdomen|Hovers and flutters its wings|Бал|Жолақ құрсақты ара|Қалқып, қанаттарын дірілдетеді
p37|Bead|Six-spotted ladybug|Opens its wing covers|Моншақ|Алты нүктелі қанқыз|Қанатқаптарын ашады
p38|Toffee|Butterfly with two patterned wing pairs|Dances and flaps its wings|Ириска|Екі жұп өрнекті қанатты көбелек|Билеп, қанатын қағады
p39|Leaf|Mantis with angular legs|Sways and folds its forelegs|Жапырақ|Бұрышты аяқты дәуіт|Тербеліп, алдыңғы аяқтарын бүктейді
p40|Tiny Snail|Snail with rainbow spiral shell|Crawls and hides its feelers|Ұлутас|Кемпірқосақ тәрізді шиыршықты ұлу|Жорғалап, мұртшаларын жасырады
p41|Drako|Little dragon with webbed wings|Flies and sends harmless sparks|Айдаһарша|Жарғақты қанатты айдаһар|Ұшып, зиянсыз ұшқын шашады
p42|Luna|Unicorn with a luminous horn|Dances and leaves a little star|Ай|Жарқыраған мүйізді жалғызмүйіз|Билеп, жұлдызша қалдырады
p43|Griff|Griffin with lion paws and eagle beak|Fluffs its feathers and hops|Грифф|Арыстан табанды, бүркіт тұмсықты грифон|Қауырсынын желпіп, секіреді
p44|Tyra|Dinosaur with big nose and tiny arms|Stomps and yawns dramatically|Тира|Үлкен мұрынды, кішкентай қолды динозавр|Аяғын тарсылдатып, ерекше есінейді
p45|Stego|Stegosaurus with colourful plates|Sways its tail and plates|Стего|Түрлі түсті тақташалы стегозавр|Құйрығы мен тақташаларын тербетеді
p46|Mammoth Calf|Mammoth with trunk and small tusks|Raises its trunk and flaps its ears|Мамонт төлі|Тұмсықты, кішкентай азулы мамонт|Тұмсығын көтеріп, құлағын қағады
p47|Sparkle|Magical three-tailed fox|Fans out its three tails|Ұшқын|Үш құйрықты сиқырлы түлкі|Үш құйрығын желпуішше жаяды
p48|Phoenix|Phoenix with golden fiery feathers|Spreads its flaming tail and wings|Феникс|Алтын жалынды қауырсынды феникс|Жалынды құйрығы мен қанатын жаяды
p49|Juju|Tiny transparent slime cat|Stretches and returns to shape|Жужа|Мөлдір тамшы пішінді кішкентай мысық-слизь|Созылып, қалпына келеді
p50|Frost|Shaggy snow creature with horns|Shivers and waves its paws|Қырау|Мүйізді, түкті қар мақұлығы|Қалтырап, табандарын бұлғайды
m01|Quartz|Faceted crystal with inner core|Facets shimmer|Кварц|Ішкі өзегі бар қырлы кристалл|Қырлары құбылады
m02|Orbitron|Spherical satellite with spinning rings|Rotates its orbit|Орбитрон|Айналмалы сақиналы шар тәрізді жерсерік|Орбитасын айналдырады
m03|Aqua|Glass droplet with ribbon|Waves its tail|Аква|Таспалы шыны тамшы|Құйрығын тербетеді
m04|Frost|Ice diamond with tiny arms|Turns with a glint|Қырау|Кішкентай қолды мұз гауһары|Жарқылдап бұрылады
m05|Spiral|Curved glass vortex|Twists its inner light|Спирал|Иілген шыны құйын|Ішкі жарығын шиыршықтайды
m06|Lumen|Lamp made of crystals|Pulses with soft light|Люмен|Кристалдардан жасалған шырақ|Жұмсақ жарықпен соғады
m07|Flicker|Two-petal glass flame|Flickers to music|Фликер|Екі күлтелі шыны жалын|Музыкамен жыпылықтайды
m08|Selene|Glass lunar crescent|Sways with highlights|Селена|Шыны ай орағы|Жарқылдап тербеледі
m09|Volt|Lightning with neon facets|Shudders and flashes|Вольт|Неон қырлы найзағай|Селк етіп, жарқырайды
m10|Iris|Glass flower with radiant centre|Opens its petals|Ирис|Жарқыраған ортасы бар шыны гүл|Күлтелерін ашады
m11|Retronik|Screen-headed mechanic robot|Nods and flashes its screen|Ретроник|Монитор басты механик робот|Бас изеп, экранын жыпылықтатады
m12|Flash|Small storage-device robot|Indicator blinks|Флэш|Шағын жинақтауыш робот|Индикаторы жыпылықтайды
m13|Arcade|Arcade robot with a screen|Jumps with pixel effects|Аркад|Экранды аркада роботы|Пиксель әсерімен секіреді
m14|Cassette|Cassette robot with face on tape|Tape-drive rhythm|Кассет|Таспасында беті бар кассета роботы|Таспаны жүргізгендей ырғақ жасайды
m15|Clock|Wind-up mechanical robot|Winds up and shakes its key|Клок|Бұралатын механикалық робот|Бұралып, кілтін сілкиді
m16|Chipster|Hexagonal microchip satellite|Contacts flash in sequence|Чипстер|Алтыбұрышты микрочип-жерсерік|Түйіспелері кезекпен жарқылдайды
m17|Starbit|Compact star-shaped drone|Glides and spins|Старбит|Жұлдыз пішінді шағын дрон|Қалқып, айналады
m18|Keycap|Keyboard hero with keys|Presses keys to typing rhythm|Кейкап|Пернелері бар пернетақта кейіпкері|Теру ырғағымен пернелерді басады
m19|Vend|Smiling vending-machine robot|Flashes its screen|Венд|Күлімдеген автомат робот|Экранын жыпылықтатады
m20|Quantum|Capsule robot with red dome|Bounces and waves its hand|Квант|Қызыл күмбезді капсула робот|Секіріп, қол бұлғайды
m21|Stargauge|Blue constellation compass|Needle spins|Жұлдызөлшер|Шоқжұлдыздан жасалған көк тұсбағдар|Тілі айналады
m22|Lampion|Golden magical lantern with scarf|Lights up on notifications|Лампион|Мойынорағышты алтын сиқырлы шам|Хабарландыру келгенде жанады
m23|Grimoire|Floating magic book|Opens and sways its pages|Гримуар|Қалқып тұрған сиқырлы кітап|Ашылып, парақтарын тербетеді
m24|Seed|Emerald seed spirit with leaves|Petals tremble|Дән|Жапырақты зүбәржат дән рухы|Күлтелері дірілдейді
m25|Sandglow|Amber hourglass with faceted frame|Turns over when timer rings|Құмсәуле|Қырлы жиекті кәріптас құмсағат|Таймерде аударылады
m26|Melody|Musical note with magical glow|Dances to music|Әуен|Сиқырлы жарықты музыкалық нота|Музыкаға билейді
m27|Ruby|Crystal heart with ribbon|Pulses and sparkles|Рубин|Таспалы кристалл жүрек|Соғылып, жарқырайды
m28|Cloudlet|Cloud spirit with star crown|Floats and blinks|Бұлтша|Жұлдыз тәжді бұлт рухы|Қалқып, көзін жұмады
m29|Fortune|Luminous four-leaf clover|Sways its petals|Фортуна|Жарқыраған төрт жапырақты беде|Күлтелерін тербетеді
m30|Aegis|Mystical shield with rune|Rotates its inner core|Эгида|Руналы тылсым қалқан|Ішкі өзегін айналдырады
""";
}