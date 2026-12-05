using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Localization. Turkish is the original language; English, Arabic, Russian, Hindi
/// and Chinese can be chosen in Settings. Arabic is shaped and laid out right-to-left and
/// Hindi gets basic vowel-sign reordering, because legacy uGUI text does no shaping.</summary>
public static class Loc
{
    public static readonly string[] Codes = { "tr", "en", "ar", "ru", "hi", "zh" };
    public static readonly string[] NativeNames = { "Türkçe", "English", "العربية", "Русский", "हिन्दी", "中文" };

    public static string Lang { get; private set; } = "tr";
    public static event System.Action Changed;

    static Font font;
    static readonly Dictionary<string, Font> fontCache = new Dictionary<string, Font>();

    struct Binding { public Text text; public string key; }
    static readonly List<Binding> bindings = new List<Binding>();

    public static void Init()
    {
        Lang = PlayerPrefs.GetString("lang", "tr");
        if (System.Array.IndexOf(Codes, Lang) < 0) Lang = "tr";
        font = FontFor(Lang);
    }

    public static void Set(string code)
    {
        if (System.Array.IndexOf(Codes, code) < 0) return;
        Lang = code;
        PlayerPrefs.SetString("lang", code);
        PlayerPrefs.Save();
        font = FontFor(code);
        for (int i = bindings.Count - 1; i >= 0; i--)
        {
            var b = bindings[i];
            if (b.text == null) { bindings.RemoveAt(i); continue; }
            b.text.text = T(b.key);
        }
        Changed?.Invoke();
    }

    public static Font Font => font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    public static Font FontForLanguage(string code) => FontFor(code);

    /// <summary>Gives a static label its text now and keeps it updated on language change.</summary>
    public static void Bind(Text t, string key)
    {
        if (t == null) return;
        t.text = T(key);
        bindings.Add(new Binding { text = t, key = key });
    }

    public static string T(string key, params object[] args)
    {
        string raw = Lookup(Lang, key) ?? Lookup("en", key) ?? key;
        string s = args != null && args.Length > 0 ? string.Format(System.Globalization.CultureInfo.InvariantCulture, raw, args) : raw;
        return Shape(s, Lang);
    }

    public static string Shape(string s, string lang)
    {
        if (lang == "ar") return ArabicShaper.Visual(s);
        if (lang == "hi") return HindiFix(s);
        return s;
    }

    static string Lookup(string lang, string key)
    {
        if (!Table.TryGetValue(lang, out var d)) return null;
        return d.TryGetValue(key, out var v) ? v : null;
    }

    // ------------------------------------------------------------------ fonts

    static Font FontFor(string lang)
    {
        if (fontCache.TryGetValue(lang, out var f) && f != null) return f;
        f = null;
        string[] wanted = null;
        switch (lang)
        {
            case "zh": wanted = new[] { "CJK", "DroidSansFallback", "MiSans", "HarmonyOS", "Hei" }; break;
            case "hi": wanted = new[] { "Devanagari", "Hindi", "Mangal", "Nirmala" }; break;
            case "ar": wanted = new[] { "NaskhArabic", "SansArabic", "Arabic", "Tahoma", "Arial" }; break;
            case "ru": wanted = new[] { "Roboto", "Arial", "DroidSans" }; break;
        }
        if (wanted != null)
        {
            try
            {
                var installed = Font.GetOSInstalledFontNames();
                foreach (var w in wanted)
                {
                    foreach (var name in installed)
                    {
                        if (name.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (name.IndexOf("Bold", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        f = Font.CreateDynamicFontFromOSFont(new[] { name, "Roboto", "Arial" }, 64);
                        break;
                    }
                    if (f != null) break;
                }
            }
            catch { f = null; }
        }
        if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        fontCache[lang] = f;
        return f;
    }

    // ------------------------------------------------------------------ Hindi

    /// <summary>The short-i vowel sign (ि) is written after its consonant but shown before
    /// it; move it in front of the consonant (or consonant cluster joined by virama).</summary>
    static string HindiFix(string s)
    {
        var c = new List<char>(s);
        for (int i = 1; i < c.Count; i++)
        {
            if (c[i] != 'ि') continue;
            int j = i - 1; // the consonant
            while (j >= 2 && c[j - 1] == '्') j -= 2; // clusters like क्त
            c.RemoveAt(i);
            c.Insert(j, 'ि');
        }
        return new string(c.ToArray());
    }

    // ------------------------------------------------------------------ strings

    static Dictionary<string, Dictionary<string, string>> table;

    static Dictionary<string, Dictionary<string, string>> Table
    {
        get
        {
            if (table == null) BuildTable();
            return table;
        }
    }

    static void Add(string lang, params string[] kv)
    {
        var d = new Dictionary<string, string>();
        for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
        table[lang] = d;
    }

    static void BuildTable()
    {
        table = new Dictionary<string, Dictionary<string, string>>();
        Add("tr",
            "play", "OYNA", "play_lv", "OYNA  SEVİYE {0}", "levels", "SEVİYELER", "settings", "AYARLAR",
            "best", "EN İYİ  {0}", "subtitle", "Şekillendir. Sığdır. Patlat!",
            "help", "Tabancayı sürükle, pilot oraya koşar\nAteş etmek için şekle dokun\nKalıba sığdır: ne kadar doldurursan o kadar puan",
            "lv", "SEVİYE {0}", "combo", "KOMBO x{0}", "fits", "SIĞIYOR  %{0}", "tight", "DAR  %{0}  (-%20)", "overflow", "TAŞIYOR!",
            "info", "DÜŞÜŞ {0}sn  •  SERTLİK x{1}", "overdrive", "AŞIRI GÜÇ!", "timer", "{0}   SIĞAN {1}/{2}",
            "tut_drag", "TABANCAYI SÜRÜKLE", "tut_fire", "ATEŞ İÇİN ŞEKLE DOKUN",
            "perfect", "MÜKEMMEL!", "great", "HARİKA!", "good", "İYİ", "fitsw", "SIĞDI", "tightfit", "DAR GEÇİŞ -%20",
            "overflow_fb", "TAŞTI!", "empty", "BOŞ", "level_banner", "SEVİYE {0}", "time_attack", "ZAMANA KARŞI",
            "time_sub", "{0} SANİYE • {1} ŞEKİL SIĞDIR", "filled", "%{0} dolu", "gold", "ALTIN x2",
            "paused", "DURAKLATILDI", "resume", "DEVAM", "menu", "MENÜ", "complete", "SEVİYE {0}\nTAMAMLANDI!",
            "score", "SKOR  {0}", "accuracy", "İSABET  %{0}", "next", "SONRAKİ", "gameover", "OYUN BİTTİ", "retry", "TEKRAR",
            "back", "GERİ", "language", "DİL", "sound", "SES", "vibration", "TİTREŞİM", "on", "AÇIK", "off", "KAPALI",
            "power", "GÜÇ", "recharge", "DOLUYOR");
        Add("en",
            "play", "PLAY", "play_lv", "PLAY  LV {0}", "levels", "LEVELS", "settings", "SETTINGS",
            "best", "BEST  {0}", "subtitle", "Shape it. Fit it. Blast it!",
            "help", "Drag the gun, the pilot hurries it there\nTouch the shape to fire\nFit it in the hole: the more you fill, the more you score",
            "lv", "LV {0}", "combo", "COMBO x{0}", "fits", "FITS  {0}%", "tight", "TIGHT  {0}%  (-20%)", "overflow", "OVERFLOW!",
            "info", "FALL {0}s  •  HARDNESS x{1}", "overdrive", "OVERDRIVE!", "timer", "{0}   FIT {1}/{2}",
            "tut_drag", "DRAG THE GUN", "tut_fire", "TOUCH THE SHAPE TO FIRE",
            "perfect", "PERFECT!", "great", "GREAT!", "good", "GOOD", "fitsw", "FITS", "tightfit", "TIGHT FIT -20%",
            "overflow_fb", "OVERFLOW!", "empty", "EMPTY", "level_banner", "LEVEL {0}", "time_attack", "TIME ATTACK",
            "time_sub", "{0} SECONDS • FIT {1} SHAPES", "filled", "{0}% filled", "gold", "GOLD x2",
            "paused", "PAUSED", "resume", "RESUME", "menu", "MENU", "complete", "LEVEL {0}\nCOMPLETE!",
            "score", "SCORE  {0}", "accuracy", "ACCURACY  {0}%", "next", "NEXT", "gameover", "GAME OVER", "retry", "RETRY",
            "back", "BACK", "language", "LANGUAGE", "sound", "SOUND", "vibration", "VIBRATION", "on", "ON", "off", "OFF",
            "power", "POWER", "recharge", "CHARGING");
        Add("ru",
            "play", "ИГРАТЬ", "play_lv", "ИГРАТЬ  УР {0}", "levels", "УРОВНИ", "settings", "НАСТРОЙКИ",
            "best", "РЕКОРД  {0}", "subtitle", "Вырежи. Вставь. Взорви!",
            "help", "Перетащи пушку — пилот быстро отнесёт её туда\nКоснись фигуры, чтобы стрелять\nВставь в форму: чем больше заполнишь, тем больше очков",
            "lv", "УР {0}", "combo", "КОМБО x{0}", "fits", "ВХОДИТ  {0}%", "tight", "ТЕСНО  {0}%  (-20%)", "overflow", "НЕ ВЛЕЗАЕТ!",
            "info", "ПАДЕНИЕ {0}с  •  ТВЁРДОСТЬ x{1}", "overdrive", "ПЕРЕГРУЗКА!", "timer", "{0}   ВОШЛО {1}/{2}",
            "tut_drag", "ПЕРЕТАЩИ ПУШКУ", "tut_fire", "КОСНИСЬ ФИГУРЫ ДЛЯ ВЫСТРЕЛА",
            "perfect", "ИДЕАЛЬНО!", "great", "ОТЛИЧНО!", "good", "ХОРОШО", "fitsw", "ВОШЛО", "tightfit", "ВПРИТЫК -20%",
            "overflow_fb", "НЕ ВЛЕЗЛО!", "empty", "ПУСТО", "level_banner", "УРОВЕНЬ {0}", "time_attack", "НА ВРЕМЯ",
            "time_sub", "{0} СЕКУНД • ВСТАВЬ {1} ФИГУР", "filled", "заполнено {0}%", "gold", "ЗОЛОТО x2",
            "paused", "ПАУЗА", "resume", "ПРОДОЛЖИТЬ", "menu", "МЕНЮ", "complete", "УРОВЕНЬ {0}\nПРОЙДЕН!",
            "score", "СЧЁТ  {0}", "accuracy", "ТОЧНОСТЬ  {0}%", "next", "ДАЛЕЕ", "gameover", "ИГРА ОКОНЧЕНА", "retry", "ЕЩЁ РАЗ",
            "back", "НАЗАД", "language", "ЯЗЫК", "sound", "ЗВУК", "vibration", "ВИБРАЦИЯ", "on", "ВКЛ", "off", "ВЫКЛ",
            "power", "МОЩНОСТЬ", "recharge", "ЗАРЯДКА");
        Add("zh",
            "play", "开始", "play_lv", "开始  第{0}关", "levels", "关卡", "settings", "设置",
            "best", "最高分  {0}", "subtitle", "塑形，嵌入，爆破！",
            "help", "拖动激光枪，驾驶员会快步把它带过去\n点击图形即可射击\n把图形放进模具：填得越满，得分越高",
            "lv", "第{0}关", "combo", "连击 x{0}", "fits", "可放入  {0}%", "tight", "偏紧  {0}%  (-20%)", "overflow", "溢出！",
            "info", "下落 {0}秒  •  硬度 x{1}", "overdrive", "超载！", "timer", "{0}   放入 {1}/{2}",
            "tut_drag", "拖动激光枪", "tut_fire", "点击图形射击",
            "perfect", "完美！", "great", "很棒！", "good", "不错", "fitsw", "放入", "tightfit", "勉强放入 -20%",
            "overflow_fb", "溢出！", "empty", "空", "level_banner", "第{0}关", "time_attack", "限时挑战",
            "time_sub", "{0}秒 • 放入{1}个图形", "filled", "填充 {0}%", "gold", "黄金 x2",
            "paused", "已暂停", "resume", "继续", "menu", "菜单", "complete", "第{0}关\n完成！",
            "score", "得分  {0}", "accuracy", "准确度  {0}%", "next", "下一关", "gameover", "游戏结束", "retry", "重试",
            "back", "返回", "language", "语言", "sound", "声音", "vibration", "振动", "on", "开", "off", "关",
            "power", "功率", "recharge", "充能中");
        Add("hi",
            "play", "खेलें", "play_lv", "खेलें  स्तर {0}", "levels", "स्तर", "settings", "सेटिंग्स",
            "best", "सर्वश्रेष्ठ  {0}", "subtitle", "आकार दो। फिट करो। उड़ा दो!",
            "help", "बंदूक को खींचें, पायलट उसे तेज़ी से वहाँ ले जाता है\nफायर करने के लिए आकृति को छुएं\nसाँचे में फिट करें: जितना भरेंगे, उतने अंक",
            "lv", "स्तर {0}", "combo", "कॉम्बो x{0}", "fits", "फिट  {0}%", "tight", "तंग  {0}%  (-20%)", "overflow", "बाहर निकल रहा है!",
            "info", "गिरना {0}से  •  कठोरता x{1}", "overdrive", "ओवरड्राइव!", "timer", "{0}   फिट {1}/{2}",
            "tut_drag", "बंदूक को खींचें", "tut_fire", "फायर के लिए आकृति छुएं",
            "perfect", "शानदार!", "great", "बहुत बढ़िया!", "good", "अच्छा", "fitsw", "फिट", "tightfit", "तंग फिट -20%",
            "overflow_fb", "बाहर निकला!", "empty", "खाली", "level_banner", "स्तर {0}", "time_attack", "समय चुनौती",
            "time_sub", "{0} सेकंड • {1} आकृतियाँ फिट करें", "filled", "{0}% भरा", "gold", "सोना x2",
            "paused", "रुका हुआ", "resume", "जारी रखें", "menu", "मेनू", "complete", "स्तर {0}\nपूरा!",
            "score", "स्कोर  {0}", "accuracy", "सटीकता  {0}%", "next", "अगला", "gameover", "खेल खत्म", "retry", "फिर से",
            "back", "वापस", "language", "भाषा", "sound", "ध्वनि", "vibration", "कंपन", "on", "चालू", "off", "बंद",
            "power", "शक्ति", "recharge", "चार्ज हो रहा");
        Add("ar",
            "play", "العب", "play_lv", "العب  المستوى {0}", "levels", "المستويات", "settings", "الإعدادات",
            "best", "الأفضل  {0}", "subtitle", "شكل. أدخل. فجر!",
            "help", "اسحب المسدس وسيحمله الطيار إلى هناك بسرعة\nالمس الشكل لإطلاق الشعاع\nأدخله في القالب: كلما ملأت أكثر زادت النقاط",
            "lv", "المستوى {0}", "combo", "سلسلة x{0}", "fits", "مناسب  {0}%", "tight", "ضيق  {0}%  -20%", "overflow", "يفيض!",
            "info", "السقوط {0}ث  •  الصلابة x{1}", "overdrive", "طاقة قصوى!", "timer", "{0}   أدخل {1}/{2}",
            "tut_drag", "اسحب المسدس", "tut_fire", "المس الشكل لإطلاق الشعاع",
            "perfect", "ممتاز!", "great", "رائع!", "good", "جيد", "fitsw", "دخل", "tightfit", "دخول ضيق -20%",
            "overflow_fb", "فاض!", "empty", "فارغ", "level_banner", "المستوى {0}", "time_attack", "تحدي الوقت",
            "time_sub", "{0} ثانية • أدخل {1} أشكال", "filled", "ممتلئ {0}%", "gold", "ذهبي x2",
            "paused", "متوقف مؤقتا", "resume", "متابعة", "menu", "القائمة", "complete", "المستوى {0}\nاكتمل!",
            "score", "النتيجة  {0}", "accuracy", "الدقة  {0}%", "next", "التالي", "gameover", "انتهت اللعبة", "retry", "أعد المحاولة",
            "back", "رجوع", "language", "اللغة", "sound", "الصوت", "vibration", "الاهتزاز", "on", "تشغيل", "off", "إيقاف",
            "power", "القوة", "recharge", "شحن");

        // ---- game modes (Blast / Craft) ----
        More("tr", "blast_play", "BLAST MODU  SEVİYE {0}", "craft_play", "CRAFT MODU  SEVİYE {0}", "tab_blast", "BLAST", "tab_craft", "CRAFT",
            "craft_banner", "CRAFT • SEVİYE {0}", "craft_sub", "{0} ŞEKİL • HER BİRİ %{1}", "craft_info", "ŞEKİL {0}/{1}  •  BAŞARI %{2}",
            "craft_score", "BAŞARI  %{0}", "craft_hint", "ŞEKLE BASILI TUT: IŞIN KENARI TAKİP EDER", "craft_fail", "BAŞARI %{0} — EN AZ %50 GEREKLİ");
        More("en", "blast_play", "BLAST MODE  LV {0}", "craft_play", "CRAFT MODE  LV {0}", "tab_blast", "BLAST", "tab_craft", "CRAFT",
            "craft_banner", "CRAFT • LEVEL {0}", "craft_sub", "{0} SHAPES • {1}% EACH", "craft_info", "SHAPE {0}/{1}  •  SUCCESS {2}%",
            "craft_score", "SUCCESS  {0}%", "craft_hint", "HOLD THE SHAPE: THE BEAM TRACES THE EDGE", "craft_fail", "SUCCESS {0}% — NEED 50%");
        More("ru", "blast_play", "РЕЖИМ BLAST  УР {0}", "craft_play", "РЕЖИМ CRAFT  УР {0}", "tab_blast", "BLAST", "tab_craft", "CRAFT",
            "craft_banner", "CRAFT • УРОВЕНЬ {0}", "craft_sub", "{0} ФИГУР • ПО {1}%", "craft_info", "ФИГУРА {0}/{1}  •  УСПЕХ {2}%",
            "craft_score", "УСПЕХ  {0}%", "craft_hint", "УДЕРЖИВАЙ ФИГУРУ: ЛУЧ ИДЁТ ПО КРАЮ", "craft_fail", "УСПЕХ {0}% — НУЖНО 50%");
        More("zh", "blast_play", "爆破模式  第{0}关", "craft_play", "工艺模式  第{0}关", "tab_blast", "爆破", "tab_craft", "工艺",
            "craft_banner", "工艺 • 第{0}关", "craft_sub", "{0}个图形 • 每个{1}%", "craft_info", "图形 {0}/{1}  •  成功率 {2}%",
            "craft_score", "成功率  {0}%", "craft_hint", "按住图形：光束沿边缘切割", "craft_fail", "成功率 {0}% — 需要50%");
        More("hi", "blast_play", "ब्लास्ट मोड  स्तर {0}", "craft_play", "क्राफ्ट मोड  स्तर {0}", "tab_blast", "ब्लास्ट", "tab_craft", "क्राफ्ट",
            "craft_banner", "क्राफ्ट • स्तर {0}", "craft_sub", "{0} आकृतियाँ • हर एक {1}%", "craft_info", "आकृति {0}/{1}  •  सफलता {2}%",
            "craft_score", "सफलता  {0}%", "craft_hint", "आकृति को दबाए रखें: किरण किनारे पर चलेगी", "craft_fail", "सफलता {0}% — 50% चाहिए");
        More("ar", "blast_play", "وضع التفجير  المستوى {0}", "craft_play", "وضع الصياغة  المستوى {0}", "tab_blast", "تفجير", "tab_craft", "صياغة",
            "craft_banner", "صياغة • المستوى {0}", "craft_sub", "{0} أشكال • لكل منها {1}%", "craft_info", "الشكل {0}/{1}  •  النجاح {2}%",
            "craft_score", "النجاح  {0}%", "craft_hint", "اضغط على الشكل: الشعاع يتبع الحافة", "craft_fail", "النجاح {0}% — المطلوب 50%");

        // ---- economy, market, inventory, sound ----
        More("tr", "market", "MARKET", "inventory", "ENVANTER", "player_lv", "OYUNCU SV. {0}", "eq_line", "BLAST: {0}   •   CRAFT: {1}",
            "blast_title", "BLAST", "craft_title", "CRAFT", "mode_lv", "SEVİYE {0}", "earn_gold", "+{0} ALTIN", "earn_xp", "+{0} XP",
            "level_up", "SEVİYE ATLADIN!", "music", "MÜZİK", "effects", "EFEKTLER", "overheat", "AŞIRI ISINDI!",
            "st_width", "Işın genişliği", "st_damage", "Hasar", "st_od", "Overdrive", "st_charge", "Şarj süresi", "st_range", "Güç aralığı",
            "none", "yok", "sec", "{0} sn", "special", "ÖZEL ETKİ", "auto", "otomatik", "owned", "SAHİPSİN", "req_lv", "SV. {0} GEREKLİ",
            "price", "{0} ALTIN", "locked_lv", "KİLİTLİ • SV. {0}", "no_gold", "YETERSİZ ALTIN ({0})", "buy", "SATIN AL • {0}",
            "equip_blast", "BLAST'TA KUŞAN", "equip_craft", "CRAFT'TA KUŞAN", "equipped_blast", "✓ BLAST'TA", "equipped_craft", "✓ CRAFT'TA");
        More("en", "market", "MARKET", "inventory", "INVENTORY", "player_lv", "PLAYER LV {0}", "eq_line", "BLAST: {0}   •   CRAFT: {1}",
            "blast_title", "BLAST", "craft_title", "CRAFT", "mode_lv", "LEVEL {0}", "earn_gold", "+{0} GOLD", "earn_xp", "+{0} XP",
            "level_up", "LEVEL UP!", "music", "MUSIC", "effects", "EFFECTS", "overheat", "OVERHEATED!",
            "st_width", "Beam width", "st_damage", "Damage", "st_od", "Overdrive", "st_charge", "Recharge", "st_range", "Power range",
            "none", "none", "sec", "{0} s", "special", "SPECIAL", "auto", "auto", "owned", "OWNED", "req_lv", "NEEDS LV {0}",
            "price", "{0} GOLD", "locked_lv", "LOCKED • LV {0}", "no_gold", "NOT ENOUGH GOLD ({0})", "buy", "BUY • {0}",
            "equip_blast", "EQUIP FOR BLAST", "equip_craft", "EQUIP FOR CRAFT", "equipped_blast", "✓ BLAST", "equipped_craft", "✓ CRAFT");
        More("ru", "market", "МАГАЗИН", "inventory", "ИНВЕНТАРЬ", "player_lv", "ИГРОК УР {0}", "eq_line", "BLAST: {0}   •   CRAFT: {1}",
            "blast_title", "BLAST", "craft_title", "CRAFT", "mode_lv", "УРОВЕНЬ {0}", "earn_gold", "+{0} ЗОЛОТА", "earn_xp", "+{0} XP",
            "level_up", "НОВЫЙ УРОВЕНЬ!", "music", "МУЗЫКА", "effects", "ЭФФЕКТЫ", "overheat", "ПЕРЕГРЕВ!",
            "st_width", "Ширина луча", "st_damage", "Урон", "st_od", "Перегрузка", "st_charge", "Перезарядка", "st_range", "Мощность",
            "none", "нет", "sec", "{0} с", "special", "ОСОБЫЙ ЭФФЕКТ", "auto", "авто", "owned", "ЕСТЬ", "req_lv", "НУЖЕН УР {0}",
            "price", "{0} ЗОЛОТА", "locked_lv", "ЗАКРЫТО • УР {0}", "no_gold", "МАЛО ЗОЛОТА ({0})", "buy", "КУПИТЬ • {0}",
            "equip_blast", "ДЛЯ BLAST", "equip_craft", "ДЛЯ CRAFT", "equipped_blast", "✓ BLAST", "equipped_craft", "✓ CRAFT");
        More("zh", "market", "商店", "inventory", "背包", "player_lv", "玩家等级 {0}", "eq_line", "爆破: {0}   •   工艺: {1}",
            "blast_title", "爆破", "craft_title", "工艺", "mode_lv", "第{0}关", "earn_gold", "+{0} 金币", "earn_xp", "+{0} 经验",
            "level_up", "升级了！", "music", "音乐", "effects", "音效", "overheat", "过热！",
            "st_width", "光束宽度", "st_damage", "伤害", "st_od", "超载", "st_charge", "充能时间", "st_range", "功率范围",
            "none", "无", "sec", "{0}秒", "special", "特殊效果", "auto", "自动", "owned", "已拥有", "req_lv", "需要等级 {0}",
            "price", "{0} 金币", "locked_lv", "未解锁 • 等级 {0}", "no_gold", "金币不足 ({0})", "buy", "购买 • {0}",
            "equip_blast", "装备到爆破", "equip_craft", "装备到工艺", "equipped_blast", "✓ 爆破", "equipped_craft", "✓ 工艺");
        More("hi", "market", "बाज़ार", "inventory", "इन्वेंटरी", "player_lv", "खिलाड़ी स्तर {0}", "eq_line", "ब्लास्ट: {0}   •   क्राफ्ट: {1}",
            "blast_title", "ब्लास्ट", "craft_title", "क्राफ्ट", "mode_lv", "स्तर {0}", "earn_gold", "+{0} सोना", "earn_xp", "+{0} XP",
            "level_up", "स्तर बढ़ा!", "music", "संगीत", "effects", "इफ़ेक्ट", "overheat", "ज़्यादा गरम!",
            "st_width", "किरण चौड़ाई", "st_damage", "नुकसान", "st_od", "ओवरड्राइव", "st_charge", "चार्ज समय", "st_range", "शक्ति सीमा",
            "none", "नहीं", "sec", "{0} से", "special", "विशेष प्रभाव", "auto", "स्वचालित", "owned", "आपके पास है", "req_lv", "स्तर {0} चाहिए",
            "price", "{0} सोना", "locked_lv", "बंद • स्तर {0}", "no_gold", "सोना कम है ({0})", "buy", "खरीदें • {0}",
            "equip_blast", "ब्लास्ट में लगाएँ", "equip_craft", "क्राफ्ट में लगाएँ", "equipped_blast", "✓ ब्लास्ट", "equipped_craft", "✓ क्राफ्ट");
        More("ar", "market", "المتجر", "inventory", "المخزون", "player_lv", "مستوى اللاعب {0}", "eq_line", "تفجير: {0}   •   صياغة: {1}",
            "blast_title", "تفجير", "craft_title", "صياغة", "mode_lv", "المستوى {0}", "earn_gold", "+{0} ذهب", "earn_xp", "+{0} XP",
            "level_up", "مستوى جديد!", "music", "الموسيقى", "effects", "المؤثرات", "overheat", "سخونة زائدة!",
            "st_width", "عرض الشعاع", "st_damage", "الضرر", "st_od", "الطاقة القصوى", "st_charge", "الشحن", "st_range", "نطاق القوة",
            "none", "لا يوجد", "sec", "{0} ث", "special", "تأثير خاص", "auto", "تلقائي", "owned", "تملكه", "req_lv", "يلزم المستوى {0}",
            "price", "{0} ذهب", "locked_lv", "مقفل • المستوى {0}", "no_gold", "ذهب غير كاف ({0})", "buy", "شراء • {0}",
            "equip_blast", "جهز للتفجير", "equip_craft", "جهز للصياغة", "equipped_blast", "✓ تفجير", "equipped_craft", "✓ صياغة");

        // ---- abilities ----
        More("tr", "tab_guns", "SİLAHLAR", "tab_abilities", "YETENEKLER", "st_speed", "Hız", "ab_how", "NASIL KULLANILIR",
            "ab_usage", "Envanterde silahına tak. Oyunda sağdaki\nikona dokun: kullan. Basılı tut: açıklama.",
            "have", "SENDE: {0}", "buy_pack", "SATIN AL • {0} ADET • {1}", "pack_price", "{0} ADET • {1} ALTIN",
            "ab_empty", "Henüz yeteneğin yok.\nMarketteki YETENEKLER sekmesinden alabilirsin.",
            "admin_ab_tap", "ADMIN: Butona dokun, paket ücretsiz eklensin",
            "rapid_on", "2x ATIŞ!", "warp_on", "2x ZAMAN!", "joker_fb", "JOKER!", "bot_on", "BOT DEVREDE!",
            "ab_rapid_name", "2x Atış Hızı", "ab_rapid_desc", "5 saniye boyunca ışın 2 kat\nhızlı ve güçlü keser.",
            "ab_joker_name", "Joker", "ab_joker_desc", "O anki şekil kusursuz kesilir ve\ndoğrudan deliğe düşer. 1 hak gider.",
            "ab_timewarp_name", "2x Zaman", "ab_timewarp_desc", "8 saniye boyunca oyun 2 kat hızlı\nakar; yavaş düşüşleri hızlandırır.",
            "ab_bot_name", "Yardımcı Bot", "ab_bot_desc", "Seviye boyunca bot silah taşan\nyerleri keser, senin kestiğin\nyerden uzak durur.");
        More("en", "tab_guns", "GUNS", "tab_abilities", "ABILITIES", "st_speed", "Speed", "ab_how", "HOW TO USE",
            "ab_usage", "Attach it to a gun in the inventory. In game,\ntap the icon on the right: use. Hold: info.",
            "have", "YOU HAVE: {0}", "buy_pack", "BUY • {0} PCS • {1}", "pack_price", "{0} PCS • {1} GOLD",
            "ab_empty", "No abilities yet.\nGet some in the ABILITIES tab of the market.",
            "admin_ab_tap", "ADMIN: tap the button to add a free pack",
            "rapid_on", "2x FIRE!", "warp_on", "2x TIME!", "joker_fb", "JOKER!", "bot_on", "BOT ON!",
            "ab_rapid_name", "2x Fire Rate", "ab_rapid_desc", "For 5 seconds the beam cuts\ntwice as fast and strong.",
            "ab_joker_name", "Joker", "ab_joker_desc", "The current shape is cut perfectly\nand drops straight in. Uses 1 charge.",
            "ab_timewarp_name", "2x Time", "ab_timewarp_desc", "For 8 seconds the game runs\ntwice as fast; skips slow falls.",
            "ab_bot_name", "Helper Bot", "ab_bot_desc", "For the whole level a bot gun trims\nthe overflow, staying away from\nwhere you are cutting.");
        More("ru", "tab_guns", "ПУШКИ", "tab_abilities", "УМЕНИЯ", "st_speed", "Скорость", "ab_how", "КАК ИСПОЛЬЗОВАТЬ",
            "ab_usage", "Прикрепи к пушке в инвентаре. В игре нажми\nзначок справа: применить. Удерживай: описание.",
            "have", "ЕСТЬ: {0}", "buy_pack", "КУПИТЬ • {0} ШТ • {1}", "pack_price", "{0} ШТ • {1} ЗОЛОТА",
            "ab_empty", "Пока нет умений.\nКупи их во вкладке УМЕНИЯ в магазине.",
            "admin_ab_tap", "ADMIN: нажми кнопку, набор добавится бесплатно",
            "rapid_on", "2x ОГОНЬ!", "warp_on", "2x ВРЕМЯ!", "joker_fb", "ДЖОКЕР!", "bot_on", "БОТ В ДЕЛЕ!",
            "ab_rapid_name", "2x Скорострельность", "ab_rapid_desc", "5 секунд луч режет вдвое\nбыстрее и сильнее.",
            "ab_joker_name", "Джокер", "ab_joker_desc", "Текущая фигура вырезается идеально\nи сразу падает в форму. −1 заряд.",
            "ab_timewarp_name", "2x Время", "ab_timewarp_desc", "8 секунд игра идёт вдвое\nбыстрее; медленные падения быстрее.",
            "ab_bot_name", "Бот-помощник", "ab_bot_desc", "Весь уровень бот срезает лишнее,\nдержась подальше от места,\nгде режешь ты.");
        More("zh", "tab_guns", "武器", "tab_abilities", "技能", "st_speed", "速度", "ab_how", "使用方法",
            "ab_usage", "在背包中装到武器上。游戏中点击右侧图标\n即可使用，长按查看说明。",
            "have", "拥有：{0}", "buy_pack", "购买 • {0}个 • {1}", "pack_price", "{0}个 • {1} 金币",
            "ab_empty", "还没有技能。\n去商店的技能页购买。",
            "admin_ab_tap", "管理员：点击按钮免费添加一组",
            "rapid_on", "2倍射速！", "warp_on", "2倍时间！", "joker_fb", "百搭！", "bot_on", "机器人启动！",
            "ab_rapid_name", "2倍射速", "ab_rapid_desc", "5 秒内光束切割\n速度和力量翻倍。",
            "ab_joker_name", "百搭牌", "ab_joker_desc", "当前图形被完美切好\n并直接落入孔中。消耗 1 次。",
            "ab_timewarp_name", "2倍时间", "ab_timewarp_desc", "8 秒内游戏速度翻倍，\n跳过缓慢的下落。",
            "ab_bot_name", "助手机器人", "ab_bot_desc", "整个关卡中机器人枪会切除\n溢出部分，并避开你正在\n切割的位置。");
        More("hi", "tab_guns", "बंदूकें", "tab_abilities", "क्षमताएँ", "st_speed", "गति", "ab_how", "कैसे इस्तेमाल करें",
            "ab_usage", "इन्वेंटरी में बंदूक पर लगाएँ। खेल में दाईं ओर\nआइकन छुएँ: इस्तेमाल। दबाए रखें: जानकारी।",
            "have", "आपके पास: {0}", "buy_pack", "खरीदें • {0} • {1}", "pack_price", "{0} नग • {1} सोना",
            "ab_empty", "अभी कोई क्षमता नहीं।\nबाज़ार के क्षमताएँ टैब से लें।",
            "admin_ab_tap", "एडमिन: बटन छुएँ, पैक मुफ़्त मिलेगा",
            "rapid_on", "2x फायर!", "warp_on", "2x समय!", "joker_fb", "जोकर!", "bot_on", "बॉट चालू!",
            "ab_rapid_name", "2x फायर रेट", "ab_rapid_desc", "5 सेकंड तक किरण दोगुनी\nतेज़ और ताकतवर काटती है।",
            "ab_joker_name", "जोकर", "ab_joker_desc", "मौजूदा आकृति बिल्कुल सही कटकर\nसीधे छेद में गिरती है। 1 बार घटता है।",
            "ab_timewarp_name", "2x समय", "ab_timewarp_desc", "8 सेकंड तक खेल दोगुना\nतेज़ चलता है।",
            "ab_bot_name", "सहायक बॉट", "ab_bot_desc", "पूरे स्तर में बॉट बंदूक बाहर निकला\nहिस्सा काटती है और आपके काटने\nकी जगह से दूर रहती है।");
        More("ar", "tab_guns", "الأسلحة", "tab_abilities", "القدرات", "st_speed", "السرعة", "ab_how", "طريقة الاستخدام",
            "ab_usage", "ركبها على سلاح في المخزون\nالمس الأيقونة يمينا للاستخدام واضغط مطولا للشرح",
            "have", "لديك: {0}", "buy_pack", "شراء • {0} • {1}", "pack_price", "{0} قطع • {1} ذهب",
            "ab_empty", "لا توجد قدرات بعد\nاشترها من تبويب القدرات في المتجر",
            "admin_ab_tap", "المشرف: المس الزر لإضافة حزمة مجانا",
            "rapid_on", "إطلاق 2x!", "warp_on", "وقت 2x!", "joker_fb", "جوكر!", "bot_on", "الروبوت يعمل!",
            "ab_rapid_name", "سرعة إطلاق 2x", "ab_rapid_desc", "لمدة 5 ثوان يقص الشعاع\nبضعف السرعة والقوة",
            "ab_joker_name", "الجوكر", "ab_joker_desc", "يقص الشكل الحالي بإتقان\nويسقط مباشرة في الفتحة",
            "ab_timewarp_name", "وقت 2x", "ab_timewarp_desc", "لمدة 8 ثوان تجري اللعبة\nبضعف السرعة",
            "ab_bot_name", "روبوت مساعد", "ab_bot_desc", "طوال المستوى يقص سلاح الروبوت\nالأجزاء الزائدة بعيدا عن\nمكان قصك");

        More("tr", "player_level", "OYUNCU SEVİYESİ", "xp_line", "{0} / {1} XP", "slow_on", "YAVAŞ ZAMAN!", "ab_slowtime_name", "2x Zaman Yavaşlatma", "ab_slowtime_desc", "8 saniye boyunca her şey yarı\nhızda akar; rahatça kesersin.", "g_girdap_name", "Girdap", "g_girdap_tag", "Sarmal ışın", "g_girdap_desc", "Birbirine dolanan iki ışın teli;\naynı yerde tuttukça genişler.", "g_girdap_fx", "Aynı noktada tuttukça kesim\nalanı %50'ye kadar büyür.", "g_meteor_name", "Meteor", "g_meteor_tag", "Kuyruklu ateş", "g_meteor_desc", "Alevli kuyruklu ışın; her 0.4 sn'de\nbir meteor çarpar.", "g_meteor_fx", "0.4 sn'de bir geniş patlama\n(2.2x alan).", "g_nester_name", "Neşter", "g_nester_tag", "Cerrahi lazer", "g_nester_desc", "Kıl inceliğinde beyaz ışın;\nşeklin kendisine neredeyse zarar vermez.", "g_nester_fx", "Şeklin içinde ışın 5 kat zayıf.\nİnce detaylar için ideal.", "g_sonik_name", "Sonik", "g_sonik_tag", "Ses dalgası", "g_sonik_desc", "Dalga dalga ilerleyen ses ışını;\nuzaklaştıkça genişler.", "g_sonik_fx", "Uzaktaki hedeflerde kesim\nalanı %60'a kadar büyür.", "g_kamci_name", "Kamçı", "g_kamci_tag", "Savrulan ışın", "g_kamci_desc", "Kamçı gibi sağa sola savrulan\nışın; geniş bir şeridi süpürür.", "g_kamci_fx", "Işın kendiliğinden yana savrulup\ndaha geniş alan keser.", "g_kuasar_name", "Kuasar", "g_kuasar_tag", "Yıldız çekirdeği", "g_kuasar_desc", "Altın çift sarmal ve parlak çekirdek;\nuzun süren aşırı güç.", "g_kuasar_fx", "Overdrive 8 sn, güç 2.5x'e\nkadar çıkar.", "g_toksik_name", "Toksik", "g_toksik_tag", "Asit ışını", "g_toksik_desc", "Yeşil asit damlatan ışın;\ndeğdiği yer bir süre erimeye devam eder.", "g_toksik_fx", "Asit 1 sn boyunca geniş bir\nalanı eritmeye devam eder.", "g_foton_name", "Foton", "g_foton_tag", "Işık mermileri", "g_foton_desc", "Peş peşe ışık mermileri atar;\nen hızlı tabanca.", "g_foton_fx", "Çok yüksek hız: ışın hedefe\nanında ulaşır ve hızla döner.", "g_firtina_name", "Fırtına", "g_firtina_tag", "Üçlü yıldırım", "g_firtina_desc", "Aynı anda üç şimşek fırlatır;\nçevredeki kenarlara dallanır.", "g_firtina_fx", "Her vuruşta 3 ek sekme\n(her biri %35 hasar).", "g_galaksi_name", "Galaksi", "g_galaksi_tag", "Kozmik ışın", "g_galaksi_desc", "Nebula renklerinde, yıldız saçan\nefsanevi ışın.", "g_galaksi_fx", "Tüm puanlar +%35,\nkazanılan altın +%20.");
        More("en", "player_level", "PLAYER LEVEL", "xp_line", "{0} / {1} XP", "slow_on", "SLOW TIME!", "ab_slowtime_name", "2x Slow Time", "ab_slowtime_desc", "For 8 seconds everything runs at\nhalf speed; cut at your leisure.", "g_girdap_name", "Vortex", "g_girdap_tag", "Spiral beam", "g_girdap_desc", "Two twisting beam strands;\nit widens while you hold still.", "g_girdap_fx", "Holding one spot grows the cut\narea by up to 50%.", "g_meteor_name", "Meteor", "g_meteor_tag", "Fiery comet", "g_meteor_desc", "A flaming comet beam; a meteor\nslams in every 0.4 s.", "g_meteor_fx", "A wide blast every 0.4 s\n(2.2x area).", "g_nester_name", "Scalpel", "g_nester_tag", "Surgical laser", "g_nester_desc", "A hair-thin white beam that barely\nharms the shape itself.", "g_nester_fx", "5x weaker inside the shape.\nPerfect for fine details.", "g_sonik_name", "Sonic", "g_sonik_tag", "Sound wave", "g_sonik_desc", "A pulsing sound beam that\nwidens with distance.", "g_sonik_fx", "Far targets get up to 60%\nwider cuts.", "g_kamci_name", "Whip", "g_kamci_tag", "Lashing beam", "g_kamci_desc", "Lashes left and right like a whip,\nsweeping a wide strip.", "g_kamci_fx", "The beam sways by itself and\ncuts a wider area.", "g_kuasar_name", "Quasar", "g_kuasar_tag", "Star core", "g_kuasar_desc", "A golden double helix with a bright\ncore; long overdrive.", "g_kuasar_fx", "Overdrive 8 s, power up\nto 2.5x.", "g_toksik_name", "Toxic", "g_toksik_tag", "Acid beam", "g_toksik_desc", "Drips green acid; what it touches\nkeeps melting for a while.", "g_toksik_fx", "Acid keeps melting a wide\nspot for 1 s.", "g_foton_name", "Photon", "g_foton_tag", "Light bullets", "g_foton_desc", "Fires streams of light bullets;\nthe fastest gun.", "g_foton_fx", "Very high speed: the beam reaches\nand turns almost instantly.", "g_firtina_name", "Storm", "g_firtina_tag", "Triple lightning", "g_firtina_desc", "Throws three bolts at once that\nfork to nearby edges.", "g_firtina_fx", "3 extra bounces per hit\n(35% damage each).", "g_galaksi_name", "Galaxy", "g_galaksi_tag", "Cosmic beam", "g_galaksi_desc", "A legendary beam in nebula\ncolours, scattering stars.", "g_galaksi_fx", "All points +35%,\ngold earned +20%.");
        More("ru", "player_level", "УРОВЕНЬ ИГРОКА", "xp_line", "{0} / {1} XP", "slow_on", "ЗАМЕДЛЕНИЕ!", "ab_slowtime_name", "2x Замедление", "ab_slowtime_desc", "8 секунд всё идёт вдвое\nмедленнее; режь спокойно.", "g_girdap_name", "Вихрь", "g_girdap_tag", "Спиральный луч", "g_girdap_desc", "Две закрученные нити луча;\nрасширяется, если держать на месте.", "g_girdap_fx", "Удержание в одной точке\nрасширяет рез до 50%.", "g_meteor_name", "Метеор", "g_meteor_tag", "Огненная комета", "g_meteor_desc", "Пылающий луч; каждые 0.4 с\nпадает метеор.", "g_meteor_fx", "Широкий взрыв каждые 0.4 с\n(2.2x площадь).", "g_nester_name", "Скальпель", "g_nester_tag", "Хирургический лазер", "g_nester_desc", "Тонкий как волос луч, почти\nне вредит самой фигуре.", "g_nester_fx", "Внутри фигуры в 5 раз слабее.\nИдеален для деталей.", "g_sonik_name", "Соник", "g_sonik_tag", "Звуковая волна", "g_sonik_desc", "Пульсирующий звуковой луч,\nшире на расстоянии.", "g_sonik_fx", "Дальние цели режутся\nшире до 60%.", "g_kamci_name", "Хлыст", "g_kamci_tag", "Хлещущий луч", "g_kamci_desc", "Хлещет влево-вправо, выметая\nширокую полосу.", "g_kamci_fx", "Луч сам раскачивается и\nрежет шире.", "g_kuasar_name", "Квазар", "g_kuasar_tag", "Звёздное ядро", "g_kuasar_desc", "Золотая двойная спираль и яркое\nядро; долгая перегрузка.", "g_kuasar_fx", "Перегрузка 8 с, мощность\nдо 2.5x.", "g_toksik_name", "Токсик", "g_toksik_tag", "Кислотный луч", "g_toksik_desc", "Капает кислотой; задетое место\nещё долго плавится.", "g_toksik_fx", "Кислота плавит широкое\nместо ещё 1 с.", "g_foton_name", "Фотон", "g_foton_tag", "Световые пули", "g_foton_desc", "Стреляет потоком световых пуль;\nсамая быстрая пушка.", "g_foton_fx", "Очень высокая скорость: луч\nдостаёт и поворачивает мгновенно.", "g_firtina_name", "Буря", "g_firtina_tag", "Тройная молния", "g_firtina_desc", "Бьёт тремя молниями сразу,\nветвящимися к краям.", "g_firtina_fx", "3 доп. отскока за удар\n(по 35% урона).", "g_galaksi_name", "Галактика", "g_galaksi_tag", "Космический луч", "g_galaksi_desc", "Легендарный луч цветов туманности,\nрассыпающий звёзды.", "g_galaksi_fx", "Все очки +35%,\nзолото +20%.");
        More("zh", "player_level", "玩家等级", "xp_line", "{0} / {1} 经验", "slow_on", "时间减速！", "ab_slowtime_name", "2倍减速", "ab_slowtime_desc", "8 秒内一切以半速进行，\n从容切割。", "g_girdap_name", "漩涡", "g_girdap_tag", "螺旋光束", "g_girdap_desc", "两股缠绕的光束，\n停在一处越久越宽。", "g_girdap_fx", "停在同一点时切割范围\n最多扩大 50%。", "g_meteor_name", "流星", "g_meteor_tag", "火焰彗星", "g_meteor_desc", "燃烧的彗星光束，\n每 0.4 秒砸下一颗流星。", "g_meteor_fx", "每 0.4 秒一次大范围爆炸\n（2.2 倍范围）。", "g_nester_name", "手术刀", "g_nester_tag", "手术激光", "g_nester_desc", "细如发丝的白色光束，\n几乎不伤图形本身。", "g_nester_fx", "在图形内部弱 5 倍，\n最适合精细部分。", "g_sonik_name", "音波", "g_sonik_tag", "声波", "g_sonik_desc", "脉动的声波光束，\n距离越远越宽。", "g_sonik_fx", "远处目标切割范围\n最多扩大 60%。", "g_kamci_name", "长鞭", "g_kamci_tag", "鞭打光束", "g_kamci_desc", "像鞭子一样左右甩动，\n扫过宽阔区域。", "g_kamci_fx", "光束自动摆动，\n切割范围更宽。", "g_kuasar_name", "类星体", "g_kuasar_tag", "星核", "g_kuasar_desc", "金色双螺旋与明亮核心，\n超载持续更久。", "g_kuasar_fx", "超载 8 秒，功率\n最高 2.5x。", "g_toksik_name", "毒液", "g_toksik_tag", "酸液光束", "g_toksik_desc", "滴落绿色酸液，\n碰到的地方会持续融化。", "g_toksik_fx", "酸液继续融化大片区域\n1 秒。", "g_foton_name", "光子", "g_foton_tag", "光弹", "g_foton_desc", "连续发射光弹，\n最快的枪。", "g_foton_fx", "极高速度：光束几乎瞬间\n到达并转向。", "g_firtina_name", "风暴", "g_firtina_tag", "三重闪电", "g_firtina_desc", "同时放出三道闪电，\n分叉到附近边缘。", "g_firtina_fx", "每次命中额外弹射 3 次\n（各 35% 伤害）。", "g_galaksi_name", "银河", "g_galaksi_tag", "宇宙光束", "g_galaksi_desc", "星云色彩的传奇光束，\n洒落点点星光。", "g_galaksi_fx", "所有得分 +35%，\n金币 +20%。");
        More("hi", "player_level", "खिलाड़ी स्तर", "xp_line", "{0} / {1} XP", "slow_on", "धीमा समय!", "ab_slowtime_name", "2x धीमा समय", "ab_slowtime_desc", "8 सेकंड तक सब कुछ आधी\nगति से चलता है।", "g_girdap_name", "भँवर", "g_girdap_tag", "सर्पिल किरण", "g_girdap_desc", "दो लिपटी किरणें; एक जगह\nरोकने पर चौड़ी होती हैं।", "g_girdap_fx", "एक जगह रोकने पर कटाई\n50% तक बढ़ती है।", "g_meteor_name", "उल्का", "g_meteor_tag", "आग का धूमकेतु", "g_meteor_desc", "जलती किरण; हर 0.4 से\nएक उल्का गिरता है।", "g_meteor_fx", "हर 0.4 से बड़ा विस्फोट\n(2.2x क्षेत्र)।", "g_nester_name", "नश्तर", "g_nester_tag", "सर्जिकल लेज़र", "g_nester_desc", "बाल जितनी पतली किरण,\nआकृति को लगभग नुकसान नहीं।", "g_nester_fx", "आकृति के अंदर 5 गुना कमज़ोर।\nबारीक काम के लिए।", "g_sonik_name", "सोनिक", "g_sonik_tag", "ध्वनि तरंग", "g_sonik_desc", "धड़कती ध्वनि किरण,\nदूरी पर चौड़ी होती है।", "g_sonik_fx", "दूर के लक्ष्य पर कटाई\n60% तक चौड़ी।", "g_kamci_name", "चाबुक", "g_kamci_tag", "लहराती किरण", "g_kamci_desc", "चाबुक की तरह दाएँ-बाएँ लहराकर\nचौड़ी पट्टी साफ़ करती है।", "g_kamci_fx", "किरण खुद लहराती है और\nज़्यादा क्षेत्र काटती है।", "g_kuasar_name", "क्वासर", "g_kuasar_tag", "तारा कोर", "g_kuasar_desc", "सुनहरी दोहरी सर्पिल और चमकीला\nकोर; लंबा ओवरड्राइव।", "g_kuasar_fx", "ओवरड्राइव 8 से, शक्ति\n2.5x तक।", "g_toksik_name", "टॉक्सिक", "g_toksik_tag", "अम्ल किरण", "g_toksik_desc", "हरा अम्ल टपकाती है; छुई जगह\nकुछ देर पिघलती रहती है।", "g_toksik_fx", "अम्ल 1 से तक चौड़ी जगह\nपिघलाता रहता है।", "g_foton_name", "फोटॉन", "g_foton_tag", "प्रकाश गोलियाँ", "g_foton_desc", "प्रकाश गोलियों की धारा;\nसबसे तेज़ बंदूक।", "g_foton_fx", "बहुत तेज़: किरण तुरंत\nपहुँचती और घूमती है।", "g_firtina_name", "तूफ़ान", "g_firtina_tag", "तिहरी बिजली", "g_firtina_desc", "एक साथ तीन बिजलियाँ जो पास के\nकिनारों तक फैलती हैं।", "g_firtina_fx", "हर वार पर 3 अतिरिक्त उछाल\n(हर एक 35%)।", "g_galaksi_name", "आकाशगंगा", "g_galaksi_tag", "ब्रह्मांडीय किरण", "g_galaksi_desc", "नीहारिका रंगों की पौराणिक\nकिरण, तारे बिखेरती है।", "g_galaksi_fx", "सभी अंक +35%,\nसोना +20%।");
        More("ar", "player_level", "مستوى اللاعب", "xp_line", "{0} / {1} XP", "slow_on", "إبطاء الوقت!", "ab_slowtime_name", "إبطاء الوقت 2x", "ab_slowtime_desc", "لمدة 8 ثوان يجري كل شيء\nبنصف السرعة", "g_girdap_name", "الدوامة", "g_girdap_tag", "شعاع حلزوني", "g_girdap_desc", "خيطان ملتفان من الشعاع\nيتسع عند الثبات", "g_girdap_fx", "الثبات في نقطة يوسع القص\nحتى 50%", "g_meteor_name", "النيزك", "g_meteor_tag", "مذنب ناري", "g_meteor_desc", "شعاع ملتهب يسقط نيزكا\nكل 0.4 ث", "g_meteor_fx", "انفجار واسع كل 0.4 ث\nمساحة 2.2x", "g_nester_name", "المشرط", "g_nester_tag", "ليزر جراحي", "g_nester_desc", "شعاع رفيع كالشعرة\nلا يكاد يضر الشكل", "g_nester_fx", "أضعف 5 مرات داخل الشكل\nمثالي للتفاصيل", "g_sonik_name", "سونيك", "g_sonik_tag", "موجة صوتية", "g_sonik_desc", "شعاع صوتي نابض\nيتسع مع المسافة", "g_sonik_fx", "الأهداف البعيدة تقص\nأوسع حتى 60%", "g_kamci_name", "السوط", "g_kamci_tag", "شعاع متأرجح", "g_kamci_desc", "يتأرجح كالسوط يمينا ويسارا\nويكنس شريطا عريضا", "g_kamci_fx", "الشعاع يتأرجح وحده\nويقص مساحة أوسع", "g_kuasar_name", "الكوازار", "g_kuasar_tag", "نواة نجمية", "g_kuasar_desc", "حلزون ذهبي مزدوج ونواة\nساطعة وطاقة قصوى طويلة", "g_kuasar_fx", "طاقة قصوى 8 ث\nوقوة حتى 2.5x", "g_toksik_name", "السام", "g_toksik_tag", "شعاع حمضي", "g_toksik_desc", "يقطر حمضا أخضر\nفيستمر الذوبان", "g_toksik_fx", "الحمض يذيب منطقة واسعة\nلمدة 1 ث", "g_foton_name", "الفوتون", "g_foton_tag", "رصاص ضوئي", "g_foton_desc", "يطلق سيلا من الرصاص الضوئي\nأسرع مسدس", "g_foton_fx", "سرعة عالية جدا\nيصل ويستدير فورا", "g_firtina_name", "العاصفة", "g_firtina_tag", "برق ثلاثي", "g_firtina_desc", "يطلق ثلاث صواعق معا\nتتفرع إلى الحواف", "g_firtina_fx", "3 ارتدادات إضافية لكل ضربة\nكل منها 35%", "g_galaksi_name", "المجرة", "g_galaksi_tag", "شعاع كوني", "g_galaksi_desc", "شعاع أسطوري بألوان السديم\nينثر النجوم", "g_galaksi_fx", "كل النقاط +35%\nالذهب +20%");

        More("tr", "tab_chars", "KARAKTER", "tab_skins", "SKİN", "tab_upgrades", "YÜKSELT", "up_title", "Silah yükseltmeleri", "up_power", "Işın yoğunluğu", "up_power_d", "Her seviye +%15 hasar", "up_width", "Geniş ışın", "up_width_d", "Her seviye +%10 genişlik", "up_speed", "Hızlı mekanizma", "up_speed_d", "Her seviye +%10 hız", "up_overdrive", "Güç çekirdeği", "up_overdrive_d", "Her seviye +1 sn overdrive", "up_doubleshot", "Çift atış", "up_doubleshot_d", "İkinci paralel ışın", "up_none", "ALINMADI", "free", "ÜCRETSİZ", "equipped", "KUŞANILDI", "equip", "KUŞAN", "ch_how", "PİLOT", "ch_usage", "Tabancanın arkasında durur, onu sen\nsürüklersin. Savaşçı botların ateşinden kaçır.", "sk_desc", "Namlunun üstüne çizilen 2D desen.\nTek alınır, istediğin silaha takılır.", "sk_usage", "Envanterde Blast ya da Craft\nsilahına tak; oyunda namluda görünür.", "skin_empty", "Henüz skinin yok.\nMarketteki SKİN sekmesinden alabilirsin.", "char_down", "PİLOTUN DÜŞTÜ!", "ch_zip_name", "Zıp", "ch_zip_desc", "Anten uçlu, iri gözlü yeşil uzaylı.\nHer pilotun ilk dostu.", "ch_bulut_name", "Bulut", "ch_bulut_desc", "Üç gözlü, yumuşacık mavi uzaylı.\nHer şeyi görür.", "ch_ahtapot_name", "Ahtapot", "ch_ahtapot_desc", "Tek gözlü, dokunaçlı pembe uzaylı.\nSekiz kolla tutunur.", "ch_kask_name", "Kaşif", "ch_kask_desc", "Cam kasklı uzay kaşifi.\nHer görevde hazır.", "ch_ates_name", "Ateş", "ch_ates_desc", "Alev perçemli turuncu uzaylı.\nHızlı ve sıcakkanlı.", "ch_kral_name", "Kral", "ch_kral_desc", "Taçlı mor uzaylı hükümdar.\nGalaksinin efendisi.", "sk_alev_name", "Alev", "sk_kamuflaj_name", "Kamuflaj", "sk_zebra_name", "Zebra", "sk_yildiz_name", "Yıldızlı Gece", "sk_neon_name", "Neon", "sk_karbon_name", "Karbon", "sk_varak_name", "Altın Varak", "sk_nebula_name", "Nebula");
        More("en", "tab_chars", "PILOTS", "tab_skins", "SKINS", "tab_upgrades", "UPGRADE", "up_title", "Gun upgrades", "up_power", "Beam intensity", "up_power_d", "+15% damage per level", "up_width", "Wide beam", "up_width_d", "+10% width per level", "up_speed", "Quick mechanism", "up_speed_d", "+10% speed per level", "up_overdrive", "Power core", "up_overdrive_d", "+1 s overdrive per level", "up_doubleshot", "Double shot", "up_doubleshot_d", "A second parallel beam", "up_none", "NOT BOUGHT", "free", "FREE", "equipped", "EQUIPPED", "equip", "EQUIP", "ch_how", "PILOT", "ch_usage", "Rides behind the gun as you drag it.\nKeep it away from fighter bot shots.", "sk_desc", "A 2D pattern painted on the barrel.\nBuy once, put it on any gun.", "sk_usage", "In the inventory put it on your Blast\nor Craft gun; it shows on the barrel.", "skin_empty", "No skins yet.\nGet some in the SKINS tab of the market.", "char_down", "YOUR PILOT IS DOWN!", "ch_zip_name", "Zip", "ch_zip_desc", "Big-eyed green alien with antennae.\nEvery pilot's first friend.", "ch_bulut_name", "Cloud", "ch_bulut_desc", "Soft blue alien with three eyes.\nSees everything.", "ch_ahtapot_name", "Octo", "ch_ahtapot_desc", "One-eyed pink alien with tentacles.\nHolds on tight.", "ch_kask_name", "Explorer", "ch_kask_desc", "Space explorer in a glass helmet.\nReady for any mission.", "ch_ates_name", "Blaze", "ch_ates_desc", "Orange alien with a flame tuft.\nFast and hot-blooded.", "ch_kral_name", "King", "ch_kral_desc", "Crowned purple alien ruler.\nLord of the galaxy.", "sk_alev_name", "Flames", "sk_kamuflaj_name", "Camo", "sk_zebra_name", "Zebra", "sk_yildiz_name", "Starry Night", "sk_neon_name", "Neon", "sk_karbon_name", "Carbon", "sk_varak_name", "Gold Leaf", "sk_nebula_name", "Nebula");
        More("ru", "tab_chars", "ПИЛОТЫ", "tab_skins", "СКИНЫ", "tab_upgrades", "УЛУЧШ.", "up_title", "Улучшения пушки", "up_power", "Мощность луча", "up_power_d", "+15% урона за уровень", "up_width", "Широкий луч", "up_width_d", "+10% ширины за уровень", "up_speed", "Быстрый механизм", "up_speed_d", "+10% скорости за уровень", "up_overdrive", "Ядро энергии", "up_overdrive_d", "+1 с перегрузки за уровень", "up_doubleshot", "Двойной выстрел", "up_doubleshot_d", "Второй параллельный луч", "up_none", "НЕ КУПЛЕНО", "free", "БЕСПЛАТНО", "equipped", "ВЫБРАН", "equip", "ВЫБРАТЬ", "ch_how", "ПИЛОТ", "ch_usage", "Едет за пушкой, когда ты её тянешь.\nУводи его от выстрелов ботов.", "sk_desc", "2D узор на стволе.\nКупи один раз, ставь на любую пушку.", "sk_usage", "В инвентаре поставь на пушку для\nBlast или Craft; он виден на стволе.", "skin_empty", "Скинов пока нет.\nКупи их во вкладке СКИНЫ.", "char_down", "ПИЛОТ ПОВЕРЖЕН!", "ch_zip_name", "Зип", "ch_zip_desc", "Глазастый зелёный пришелец с антеннами.\nПервый друг пилота.", "ch_bulut_name", "Облачко", "ch_bulut_desc", "Мягкий синий пришелец с тремя глазами.\nВидит всё.", "ch_ahtapot_name", "Осьминог", "ch_ahtapot_desc", "Одноглазый розовый пришелец\nс щупальцами.", "ch_kask_name", "Исследователь", "ch_kask_desc", "Космический исследователь\nв стеклянном шлеме.", "ch_ates_name", "Пламя", "ch_ates_desc", "Оранжевый пришелец с огненным чубом.\nБыстрый и горячий.", "ch_kral_name", "Король", "ch_kral_desc", "Фиолетовый пришелец в короне.\nВластелин галактики.", "sk_alev_name", "Пламя", "sk_kamuflaj_name", "Камуфляж", "sk_zebra_name", "Зебра", "sk_yildiz_name", "Звёздная ночь", "sk_neon_name", "Неон", "sk_karbon_name", "Карбон", "sk_varak_name", "Сусальное золото", "sk_nebula_name", "Туманность");
        More("zh", "tab_chars", "角色", "tab_skins", "皮肤", "tab_upgrades", "升级", "up_title", "武器升级", "up_power", "光束强度", "up_power_d", "每级伤害 +15%", "up_width", "宽光束", "up_width_d", "每级宽度 +10%", "up_speed", "快速机构", "up_speed_d", "每级速度 +10%", "up_overdrive", "能量核心", "up_overdrive_d", "每级超载 +1 秒", "up_doubleshot", "双发", "up_doubleshot_d", "第二道平行光束", "up_none", "未购买", "free", "免费", "equipped", "已装备", "equip", "装备", "ch_how", "驾驶员", "ch_usage", "跟随你拖动的激光枪。\n别让战斗机器人打中它。", "sk_desc", "画在枪管上的 2D 图案。\n买一次，可装到任意武器。", "sk_usage", "在背包中装到爆破或工艺武器上，\n游戏中显示在枪管上。", "skin_empty", "还没有皮肤。\n去商店的皮肤页购买。", "char_down", "驾驶员倒下了！", "ch_zip_name", "小绿", "ch_zip_desc", "大眼睛、带触角的绿色外星人。\n每位驾驶员的第一个伙伴。", "ch_bulut_name", "云朵", "ch_bulut_desc", "三只眼的软萌蓝色外星人。\n什么都看得见。", "ch_ahtapot_name", "章鱼", "ch_ahtapot_desc", "独眼带触手的粉色外星人。\n抓得很牢。", "ch_kask_name", "探险家", "ch_kask_desc", "戴玻璃头盔的太空探险家。\n随时出发。", "ch_ates_name", "火焰", "ch_ates_desc", "顶着火苗的橙色外星人。\n又快又热情。", "ch_kral_name", "国王", "ch_kral_desc", "戴王冠的紫色外星统治者。\n银河之主。", "sk_alev_name", "火焰", "sk_kamuflaj_name", "迷彩", "sk_zebra_name", "斑马", "sk_yildiz_name", "星夜", "sk_neon_name", "霓虹", "sk_karbon_name", "碳纤维", "sk_varak_name", "金箔", "sk_nebula_name", "星云");
        More("hi", "tab_chars", "पायलट", "tab_skins", "स्किन", "tab_upgrades", "अपग्रेड", "up_title", "बंदूक अपग्रेड", "up_power", "किरण तीव्रता", "up_power_d", "हर स्तर +15% नुकसान", "up_width", "चौड़ी किरण", "up_width_d", "हर स्तर +10% चौड़ाई", "up_speed", "तेज़ तंत्र", "up_speed_d", "हर स्तर +10% गति", "up_overdrive", "ऊर्जा कोर", "up_overdrive_d", "हर स्तर +1 से ओवरड्राइव", "up_doubleshot", "दोहरा शॉट", "up_doubleshot_d", "दूसरी समानांतर किरण", "up_none", "नहीं खरीदा", "free", "मुफ़्त", "equipped", "लगा है", "equip", "लगाएँ", "ch_how", "पायलट", "ch_usage", "बंदूक खींचने पर उसके पीछे चलता है।\nलड़ाकू बॉट की गोलियों से बचाएँ।", "sk_desc", "नली पर बना 2D पैटर्न।\nएक बार खरीदें, किसी भी बंदूक पर लगाएँ।", "sk_usage", "इन्वेंटरी में ब्लास्ट या क्राफ्ट बंदूक\nपर लगाएँ; नली पर दिखेगा।", "skin_empty", "अभी कोई स्किन नहीं।\nबाज़ार के स्किन टैब से लें।", "char_down", "आपका पायलट गिर गया!", "ch_zip_name", "ज़िप", "ch_zip_desc", "एंटीना वाला बड़ी आँखों का हरा एलियन।\nहर पायलट का पहला दोस्त।", "ch_bulut_name", "बादल", "ch_bulut_desc", "तीन आँखों वाला नरम नीला एलियन।\nसब कुछ देखता है।", "ch_ahtapot_name", "ऑक्टो", "ch_ahtapot_desc", "एक आँख और तंबुओं वाला गुलाबी\nएलियन।", "ch_kask_name", "खोजी", "ch_kask_desc", "काँच के हेलमेट वाला अंतरिक्ष खोजी।\nहर मिशन को तैयार।", "ch_ates_name", "ज्वाला", "ch_ates_desc", "लौ की कलगी वाला नारंगी एलियन।\nतेज़ और जोशीला।", "ch_kral_name", "राजा", "ch_kral_desc", "मुकुट वाला बैंगनी एलियन शासक।\nआकाशगंगा का स्वामी।", "sk_alev_name", "ज्वाला", "sk_kamuflaj_name", "कैमो", "sk_zebra_name", "ज़ेबरा", "sk_yildiz_name", "तारों भरी रात", "sk_neon_name", "नियॉन", "sk_karbon_name", "कार्बन", "sk_varak_name", "सोने का वर्क", "sk_nebula_name", "नीहारिका");
        More("ar", "tab_chars", "الطيارون", "tab_skins", "الأشكال", "tab_upgrades", "ترقية", "up_title", "ترقيات السلاح", "up_power", "شدة الشعاع", "up_power_d", "ضرر +15% لكل مستوى", "up_width", "شعاع عريض", "up_width_d", "عرض +10% لكل مستوى", "up_speed", "آلية سريعة", "up_speed_d", "سرعة +10% لكل مستوى", "up_overdrive", "نواة الطاقة", "up_overdrive_d", "طاقة قصوى +1 ث لكل مستوى", "up_doubleshot", "طلقة مزدوجة", "up_doubleshot_d", "شعاع ثان مواز", "up_none", "لم يشتر", "free", "مجانا", "equipped", "مجهز", "equip", "جهز", "ch_how", "الطيار", "ch_usage", "يسير خلف المسدس عندما تسحبه\nأبعده عن طلقات الروبوتات المقاتلة", "sk_desc", "نقش ثنائي الأبعاد على الماسورة\nيشترى مرة ويركب على أي سلاح", "sk_usage", "ركبه في المخزون على سلاح التفجير\nأو الصياغة ليظهر على الماسورة", "skin_empty", "لا توجد أشكال بعد\nاشترها من تبويب الأشكال", "char_down", "سقط طيارك!", "ch_zip_name", "زيب", "ch_zip_desc", "كائن أخضر بعيون كبيرة وقرون استشعار\nأول صديق لكل طيار", "ch_bulut_name", "غيمة", "ch_bulut_desc", "كائن أزرق ناعم بثلاث عيون\nيرى كل شيء", "ch_ahtapot_name", "أخطبوط", "ch_ahtapot_desc", "كائن وردي بعين واحدة ومجسات\nيتمسك بقوة", "ch_kask_name", "المستكشف", "ch_kask_desc", "مستكشف فضاء بخوذة زجاجية\nجاهز لكل مهمة", "ch_ates_name", "لهب", "ch_ates_desc", "كائن برتقالي بخصلة لهب\nسريع ومتحمس", "ch_kral_name", "الملك", "ch_kral_desc", "حاكم بنفسجي يرتدي تاجا\nسيد المجرة", "sk_alev_name", "لهب", "sk_kamuflaj_name", "تمويه", "sk_zebra_name", "حمار وحشي", "sk_yildiz_name", "ليلة مرصعة", "sk_neon_name", "نيون", "sk_karbon_name", "كربون", "sk_varak_name", "ورق ذهب", "sk_nebula_name", "سديم");

        More("tr", "hint_workers", "İŞÇİ BOTLAR!", "hint_workers_sub", "Kestiğini geri örüyorlar: ışınla vur!", "hint_fighters", "SAVAŞÇI BOTLAR!", "hint_fighters_sub", "Pilotuna ışın sıkıyorlar: kırmızı çizgiden kaç ya da bota dokun!");
        More("en", "hint_workers", "WORKER BOTS!", "hint_workers_sub", "They weld back what you cut: zap them!", "hint_fighters", "FIGHTER BOTS!", "hint_fighters_sub", "They beam your pilot: dodge the red line or tap a bot!");
        More("ru", "hint_workers", "БОТЫ-РАБОЧИЕ!", "hint_workers_sub", "Они чинят то, что ты срезал: бей лучом!", "hint_fighters", "БОЕВЫЕ БОТЫ!", "hint_fighters_sub", "Бьют лучом по пилоту: уйди с красной линии или нажми на бота!");
        More("zh", "hint_workers", "工人机器人！", "hint_workers_sub", "它们会焊回你切掉的部分：用光束打它们！", "hint_fighters", "战斗机器人！", "hint_fighters_sub", "它们用光束射击驾驶员：躲开红线或点击机器人！");
        More("hi", "hint_workers", "मज़दूर बॉट!", "hint_workers_sub", "ये काटा हुआ हिस्सा जोड़ते हैं: किरण से मारें!", "hint_fighters", "लड़ाकू बॉट!", "hint_fighters_sub", "ये पायलट पर किरण चलाते हैं: लाल रेखा से हटें या बॉट छुएँ!");
        More("ar", "hint_workers", "روبوتات عاملة!", "hint_workers_sub", "تعيد لحام ما قصصته: اضربها بالشعاع!", "hint_fighters", "روبوتات مقاتلة!", "hint_fighters_sub", "تطلق شعاعا على طيارك: ابتعد عن الخط الأحمر أو المس الروبوت!");
        More("tr", "tab_outfits", "KIYAFET", "wear", "GİY", "up_title", "Yükseltmeler (sadece Blast)", "of_usage", "Pilotun bu kıyafetle oyunda görünür.\nHer iki modda geçerli.", "of_orijinal_name", "Orijinal", "of_orijinal_desc", "Pilotunun kendi doğal görünümü.", "of_astronot_name", "Astronot", "of_astronot_desc", "Beyaz uzay giysisi, turuncu kemer\nve sırt çantası.", "of_kahraman_name", "Süper Kahraman", "of_kahraman_desc", "Mavi kostüm, göğüste amblem,\nmaske ve dalgalanan pelerin.", "of_ninja_name", "Ninja", "of_ninja_desc", "Siyah kıyafet, kırmızı kemer ve\nuçuşan alın bandı.", "of_korsan_name", "Korsan", "of_korsan_desc", "Çizgili gömlek, bandana ve\ngöz bandı.", "of_kovboy_name", "Kovboy", "of_kovboy_desc", "Geniş kenarlı şapka ve\nderi yelek.", "of_bilim_name", "Bilim İnsanı", "of_bilim_desc", "Beyaz önlük ve alnında\nlaboratuvar gözlüğü.", "of_smokin_name", "Smokin", "of_smokin_desc", "Siyah takım, beyaz gömlek ve\nkırmızı papyon.", "of_viking_name", "Viking", "of_viking_desc", "Boynuzlu miğfer ve kürk yaka.");
        More("en", "tab_outfits", "OUTFITS", "wear", "WEAR", "up_title", "Upgrades (Blast only)", "of_usage", "Your pilot wears it during play.\nWorks in both modes.", "of_orijinal_name", "Original", "of_orijinal_desc", "Your pilot's own natural look.", "of_astronot_name", "Astronaut", "of_astronot_desc", "White space suit, orange belt\nand a backpack.", "of_kahraman_name", "Superhero", "of_kahraman_desc", "Blue suit with an emblem, a mask\nand a flowing cape.", "of_ninja_name", "Ninja", "of_ninja_desc", "Black outfit, red belt and a\nfluttering headband.", "of_korsan_name", "Pirate", "of_korsan_desc", "Striped shirt, bandana and\nan eye patch.", "of_kovboy_name", "Cowboy", "of_kovboy_desc", "Wide-brimmed hat and a\nleather vest.", "of_bilim_name", "Scientist", "of_bilim_desc", "White lab coat and goggles\non the forehead.", "of_smokin_name", "Tuxedo", "of_smokin_desc", "Black suit, white shirt and\na red bow tie.", "of_viking_name", "Viking", "of_viking_desc", "Horned helmet and a fur collar.");
        More("ru", "tab_outfits", "ОДЕЖДА", "wear", "НАДЕТЬ", "up_title", "Улучшения (только Blast)", "of_usage", "Пилот носит это в игре.\nДействует в обоих режимах.", "of_orijinal_name", "Оригинал", "of_orijinal_desc", "Естественный вид твоего пилота.", "of_astronot_name", "Астронавт", "of_astronot_desc", "Белый скафандр, оранжевый пояс\nи рюкзак.", "of_kahraman_name", "Супергерой", "of_kahraman_desc", "Синий костюм с эмблемой, маска\nи развевающийся плащ.", "of_ninja_name", "Ниндзя", "of_ninja_desc", "Чёрный костюм, красный пояс\nи повязка на лбу.", "of_korsan_name", "Пират", "of_korsan_desc", "Полосатая рубашка, бандана\nи повязка на глаз.", "of_kovboy_name", "Ковбой", "of_kovboy_desc", "Широкополая шляпа и\nкожаный жилет.", "of_bilim_name", "Учёный", "of_bilim_desc", "Белый халат и очки\nна лбу.", "of_smokin_name", "Смокинг", "of_smokin_desc", "Чёрный костюм, белая рубашка\nи красная бабочка.", "of_viking_name", "Викинг", "of_viking_desc", "Рогатый шлем и меховой воротник.");
        More("zh", "tab_outfits", "服装", "wear", "穿上", "up_title", "升级（仅爆破模式）", "of_usage", "驾驶员在游戏中穿着它，\n两种模式都有效。", "of_orijinal_name", "原装", "of_orijinal_desc", "驾驶员本来的样子。", "of_astronot_name", "宇航员", "of_astronot_desc", "白色宇航服、橙色腰带\n和背包。", "of_kahraman_name", "超级英雄", "of_kahraman_desc", "带徽章的蓝色战衣、面罩\n和飘扬的披风。", "of_ninja_name", "忍者", "of_ninja_desc", "黑色装束、红腰带\n和飘动的头带。", "of_korsan_name", "海盗", "of_korsan_desc", "条纹衬衫、头巾\n和眼罩。", "of_kovboy_name", "牛仔", "of_kovboy_desc", "宽边帽和皮背心。", "of_bilim_name", "科学家", "of_bilim_desc", "白大褂和额头上的护目镜。", "of_smokin_name", "燕尾服", "of_smokin_desc", "黑西装、白衬衫\n和红领结。", "of_viking_name", "维京人", "of_viking_desc", "带角头盔和毛皮领。");
        More("hi", "tab_outfits", "पोशाक", "wear", "पहनें", "up_title", "अपग्रेड (सिर्फ़ ब्लास्ट)", "of_usage", "खेल में पायलट इसे पहनता है।\nदोनों मोड में लागू।", "of_orijinal_name", "मूल", "of_orijinal_desc", "आपके पायलट का अपना रूप।", "of_astronot_name", "अंतरिक्ष यात्री", "of_astronot_desc", "सफ़ेद स्पेस सूट, नारंगी बेल्ट\nऔर बैकपैक।", "of_kahraman_name", "सुपरहीरो", "of_kahraman_desc", "प्रतीक वाला नीला सूट, मास्क\nऔर लहराता केप।", "of_ninja_name", "निंजा", "of_ninja_desc", "काली पोशाक, लाल बेल्ट\nऔर माथे की पट्टी।", "of_korsan_name", "समुद्री डाकू", "of_korsan_desc", "धारीदार कमीज़, बंदाना\nऔर आँख पट्टी।", "of_kovboy_name", "काउबॉय", "of_kovboy_desc", "चौड़ी टोपी और\nचमड़े की जैकेट।", "of_bilim_name", "वैज्ञानिक", "of_bilim_desc", "सफ़ेद लैब कोट और माथे\nपर चश्मा।", "of_smokin_name", "टक्सीडो", "of_smokin_desc", "काला सूट, सफ़ेद कमीज़\nऔर लाल बो टाई।", "of_viking_name", "वाइकिंग", "of_viking_desc", "सींग वाला हेलमेट और फ़र कॉलर।");
        More("ar", "tab_outfits", "الملابس", "wear", "ارتد", "up_title", "الترقيات (التفجير فقط)", "of_usage", "يرتديه طيارك أثناء اللعب\nفي كلا الوضعين", "of_orijinal_name", "الأصلي", "of_orijinal_desc", "مظهر طيارك الطبيعي", "of_astronot_name", "رائد فضاء", "of_astronot_desc", "بدلة فضاء بيضاء وحزام برتقالي\nوحقيبة ظهر", "of_kahraman_name", "بطل خارق", "of_kahraman_desc", "بدلة زرقاء بشعار وقناع\nوعباءة", "of_ninja_name", "نينجا", "of_ninja_desc", "زي أسود وحزام أحمر\nوعصابة جبين", "of_korsan_name", "قرصان", "of_korsan_desc", "قميص مخطط وباندانا\nورقعة عين", "of_kovboy_name", "راعي بقر", "of_kovboy_desc", "قبعة عريضة وسترة جلدية", "of_bilim_name", "عالم", "of_bilim_desc", "معطف مختبر أبيض ونظارات\nعلى الجبين", "of_smokin_name", "بدلة سهرة", "of_smokin_desc", "بدلة سوداء وقميص أبيض\nوربطة عنق حمراء", "of_viking_name", "فايكنغ", "of_viking_desc", "خوذة بقرون وياقة فرو");
        More("tr", "tab_chars", "RENK", "ch_how", "PİLOT", "ch_zip_name", "Orman Yeşili", "ch_zip_desc", "Zıp'ın doğal rengi.", "ch_bulut_name", "Gök Mavisi", "ch_bulut_desc", "Zıp'ı buz mavisine boyar.", "ch_ahtapot_name", "Şeker Pembe", "ch_ahtapot_desc", "Zıp'ı tatlı bir pembeye boyar.", "ch_kask_name", "Nane", "ch_kask_desc", "Zıp'ı serin bir nane yeşiline boyar.", "ch_ates_name", "Turuncu Alev", "ch_ates_desc", "Zıp'ı sıcak bir turuncuya boyar.", "ch_kral_name", "Kraliyet Moru", "ch_kral_desc", "Zıp'ı asil bir mora boyar.", "of_kask_name", "Uzay Kaskı", "of_kask_desc", "Zıp'ın başını saran cam kask.", "of_alev_name", "Alev Saç", "of_alev_desc", "Zıp'ın başında yanan bir alev perçemi.", "of_tac_name", "Kral Tacı", "of_tac_desc", "Mücevherli altın taç.", "ch_usage", "Pilotun Zıp bu renkle oyunda görünür.\nKıyafetler bu rengin üstüne giyilir.");
        More("en", "tab_chars", "COLOUR", "ch_how", "PILOT", "ch_zip_name", "Forest Green", "ch_zip_desc", "Zip's natural colour.", "ch_bulut_name", "Sky Blue", "ch_bulut_desc", "Paints Zip ice blue.", "ch_ahtapot_name", "Candy Pink", "ch_ahtapot_desc", "Paints Zip a sweet pink.", "ch_kask_name", "Mint", "ch_kask_desc", "Paints Zip a cool mint green.", "ch_ates_name", "Blaze Orange", "ch_ates_desc", "Paints Zip a warm orange.", "ch_kral_name", "Royal Purple", "ch_kral_desc", "Paints Zip a noble purple.", "of_kask_name", "Space Helmet", "of_kask_desc", "A glass helmet around Zip's head.", "of_alev_name", "Flame Hair", "of_alev_desc", "A burning tuft of flame on top.", "of_tac_name", "King's Crown", "of_tac_desc", "A golden crown with a jewel.", "ch_usage", "Your pilot Zip shows in this colour.\nOutfits are worn on top of it.");
        More("ru", "tab_chars", "ЦВЕТ", "ch_how", "ПИЛОТ", "ch_zip_name", "Лесной зелёный", "ch_zip_desc", "Родной цвет Зипа.", "ch_bulut_name", "Небесно-синий", "ch_bulut_desc", "Красит Зипа в ледяной синий.", "ch_ahtapot_name", "Конфетно-розовый", "ch_ahtapot_desc", "Красит Зипа в нежно-розовый.", "ch_kask_name", "Мятный", "ch_kask_desc", "Красит Зипа в мятный.", "ch_ates_name", "Огненно-оранжевый", "ch_ates_desc", "Красит Зипа в тёплый оранжевый.", "ch_kral_name", "Королевский пурпур", "ch_kral_desc", "Красит Зипа в благородный фиолетовый.", "of_kask_name", "Космический шлем", "of_kask_desc", "Стеклянный шлем вокруг головы.", "of_alev_name", "Огненные волосы", "of_alev_desc", "Горящий чуб пламени.", "of_tac_name", "Королевская корона", "of_tac_desc", "Золотая корона с камнем.", "ch_usage", "Пилот Зип будет этого цвета.\nОдежда надевается поверх.");
        More("zh", "tab_chars", "颜色", "ch_how", "驾驶员", "ch_zip_name", "森林绿", "ch_zip_desc", "小绿本来的颜色。", "ch_bulut_name", "天空蓝", "ch_bulut_desc", "把小绿变成冰蓝色。", "ch_ahtapot_name", "糖果粉", "ch_ahtapot_desc", "把小绿变成甜甜的粉色。", "ch_kask_name", "薄荷绿", "ch_kask_desc", "把小绿变成清凉的薄荷色。", "ch_ates_name", "火焰橙", "ch_ates_desc", "把小绿变成温暖的橙色。", "ch_kral_name", "皇家紫", "ch_kral_desc", "把小绿变成高贵的紫色。", "of_kask_name", "太空头盔", "of_kask_desc", "包住头部的玻璃头盔。", "of_alev_name", "火焰发型", "of_alev_desc", "头顶燃烧的火苗。", "of_tac_name", "国王王冠", "of_tac_desc", "镶宝石的金色王冠。", "ch_usage", "驾驶员小绿以这个颜色出现，\n服装穿在上面。");
        More("hi", "tab_chars", "रंग", "ch_how", "पायलट", "ch_zip_name", "वन हरा", "ch_zip_desc", "ज़िप का असली रंग।", "ch_bulut_name", "आसमानी नीला", "ch_bulut_desc", "ज़िप को बर्फ़ीला नीला बनाता है।", "ch_ahtapot_name", "कैंडी गुलाबी", "ch_ahtapot_desc", "ज़िप को मीठा गुलाबी बनाता है।", "ch_kask_name", "पुदीना", "ch_kask_desc", "ज़िप को ठंडा पुदीना हरा बनाता है।", "ch_ates_name", "ज्वाला नारंगी", "ch_ates_desc", "ज़िप को गर्म नारंगी बनाता है।", "ch_kral_name", "शाही बैंगनी", "ch_kral_desc", "ज़िप को शाही बैंगनी बनाता है।", "of_kask_name", "अंतरिक्ष हेलमेट", "of_kask_desc", "सिर के चारों ओर काँच का हेलमेट।", "of_alev_name", "आग के बाल", "of_alev_desc", "सिर पर जलती लौ।", "of_tac_name", "राजा का मुकुट", "of_tac_desc", "रत्न जड़ा सोने का मुकुट।", "ch_usage", "पायलट ज़िप इस रंग में दिखेगा।\nपोशाक इसके ऊपर पहनी जाती है।");
        More("ar", "tab_chars", "اللون", "ch_how", "الطيار", "ch_zip_name", "أخضر الغابة", "ch_zip_desc", "لون زيب الطبيعي", "ch_bulut_name", "أزرق السماء", "ch_bulut_desc", "يلون زيب بالأزرق الجليدي", "ch_ahtapot_name", "وردي الحلوى", "ch_ahtapot_desc", "يلون زيب بالوردي", "ch_kask_name", "نعناعي", "ch_kask_desc", "يلون زيب بالأخضر النعناعي", "ch_ates_name", "برتقالي اللهب", "ch_ates_desc", "يلون زيب بالبرتقالي الدافئ", "ch_kral_name", "بنفسجي ملكي", "ch_kral_desc", "يلون زيب بالبنفسجي الملكي", "of_kask_name", "خوذة فضاء", "of_kask_desc", "خوذة زجاجية حول الرأس", "of_alev_name", "شعر اللهب", "of_alev_desc", "خصلة لهب مشتعلة", "of_tac_name", "تاج الملك", "of_tac_desc", "تاج ذهبي بجوهرة", "ch_usage", "يظهر الطيار زيب بهذا اللون\nوتلبس الملابس فوقه");
        // Blast: the points cut for leftover excess depends on how much is left
        More("tr", "tight_n", "DAR  %{0}  (-%{1})", "tightfit_n", "DAR GEÇİŞ -%{0}");
        More("en", "tight_n", "TIGHT  {0}%  (-{1}%)", "tightfit_n", "TIGHT FIT -{0}%");
        More("ru", "tight_n", "ТЕСНО  {0}%  (-{1}%)", "tightfit_n", "ВПРИТЫК -{0}%");
        More("zh", "tight_n", "偏紧  {0}%  (-{1}%)", "tightfit_n", "勉强放入 -{0}%");
        More("hi", "tight_n", "तंग  {0}%  (-{1}%)", "tightfit_n", "तंग फिट -{0}%");
        More("ar", "tight_n", "ضيق  {0}%  -{1}%", "tightfit_n", "دخول ضيق -{0}%");
        // the pilot is now Kenney's astronaut alien: skin names and helmet outfits follow it
        More("tr", "ch_zip_name", "Nane Yeşili", "ch_kask_name", "Limon Sarısı", "ch_kask_desc", "Zıp'ı parlak bir limon sarısına boyar.", "of_kask_name", "Altın Kask", "of_kask_desc", "Kaskın çerçevesi altın olur,\ntepesinde ışıklı bir anten.", "of_alev_name", "Alevli Kask", "of_alev_desc", "Kaskın üstünden yükselen alevler.", "of_tac_desc", "Kaskın üstünde mücevherli altın taç.", "of_bilim_desc", "Beyaz önlük ve kaskın üstünde\nlaboratuvar gözlüğü.");
        More("en", "ch_zip_name", "Mint Green", "ch_kask_name", "Lemon Yellow", "ch_kask_desc", "Paints Zip a bright lemon yellow.", "of_kask_name", "Golden Helmet", "of_kask_desc", "A gold helmet rim and a\nblinking antenna on top.", "of_alev_name", "Flame Helmet", "of_alev_desc", "Flames rising from the helmet.", "of_tac_desc", "A golden crown with a jewel\non the helmet.", "of_bilim_desc", "White lab coat and goggles\non the helmet.");
        More("ru", "ch_zip_name", "Мятно-зелёный", "ch_kask_name", "Лимонный", "ch_kask_desc", "Красит Зипа в ярко-лимонный.", "of_kask_name", "Золотой шлем", "of_kask_desc", "Золотой обод шлема и\nантенна с огоньком.", "of_alev_name", "Огненный шлем", "of_alev_desc", "Пламя над шлемом.", "of_tac_desc", "Золотая корона с камнем\nна шлеме.", "of_bilim_desc", "Белый халат и очки\nна шлеме.");
        More("zh", "ch_zip_name", "薄荷绿", "ch_kask_name", "柠檬黄", "ch_kask_desc", "把小绿变成明亮的柠檬黄。", "of_kask_name", "黄金头盔", "of_kask_desc", "金色头盔边框，\n顶上有闪灯天线。", "of_alev_name", "火焰头盔", "of_alev_desc", "从头盔上升起的火焰。", "of_tac_desc", "头盔上镶宝石的金色王冠。", "of_bilim_desc", "白大褂和头盔上的护目镜。");
        More("hi", "ch_zip_name", "पुदीना हरा", "ch_kask_name", "नींबू पीला", "ch_kask_desc", "ज़िप को चमकीला नींबू पीला बनाता है।", "of_kask_name", "सुनहरा हेलमेट", "of_kask_desc", "सुनहरा हेलमेट किनारा और\nऊपर चमकता एंटीना।", "of_alev_name", "ज्वाला हेलमेट", "of_alev_desc", "हेलमेट से उठती लपटें।", "of_tac_desc", "हेलमेट पर रत्न जड़ा\nसोने का मुकुट।", "of_bilim_desc", "सफ़ेद लैब कोट और हेलमेट\nपर चश्मा।");
        More("ar", "ch_zip_name", "أخضر نعناعي", "ch_kask_name", "أصفر ليموني", "ch_kask_desc", "يلون زيب بالأصفر الليموني", "of_kask_name", "خوذة ذهبية", "of_kask_desc", "إطار خوذة ذهبي\nوهوائي مضيء", "of_alev_name", "خوذة اللهب", "of_alev_desc", "لهب يتصاعد من الخوذة", "of_tac_desc", "تاج ذهبي بجوهرة فوق الخوذة", "of_bilim_desc", "معطف مختبر أبيض ونظارات\nفوق الخوذة");
        // skins now cover the whole gun
        More("tr", "sk_desc", "Silahın tamamını kaplayan 2D desen.\nTek alınır, istediğin silaha takılır.", "sk_usage", "Envanterde Blast ya da Craft silahına\ntak; oyunda silahın tamamında görünür.");
        More("en", "sk_desc", "A 2D pattern that covers the whole gun.\nBuy once, put it on any gun.", "sk_usage", "In the inventory put it on your Blast\nor Craft gun; it covers the whole gun.");
        More("ru", "sk_desc", "2D узор на всей пушке.\nКупи один раз, ставь на любую пушку.", "sk_usage", "В инвентаре поставь на пушку для\nBlast или Craft; он покрывает всю пушку.");
        More("zh", "sk_desc", "覆盖整把武器的 2D 图案。\n买一次，可装到任意武器。", "sk_usage", "在背包中装到爆破或工艺武器上，\n游戏中覆盖整把武器。");
        More("hi", "sk_desc", "पूरी बंदूक पर चढ़ने वाला 2D पैटर्न।\nएक बार खरीदें, किसी भी बंदूक पर लगाएँ।", "sk_usage", "इन्वेंटरी में ब्लास्ट या क्राफ्ट बंदूक\nपर लगाएँ; पूरी बंदूक पर दिखेगा।");
        More("ar", "sk_desc", "نقش ثنائي الأبعاد يغطي السلاح كله\nيشترى مرة ويركب على أي سلاح", "sk_usage", "ركبه في المخزون على سلاح التفجير\nأو الصياغة ليغطي السلاح كله");
        // profile / level details, gold shop, market grid
        More("tr", "player_detail", "OYUNCU DETAYI", "pd_level", "Oyuncu seviyesi", "pd_xp", "Deneyim", "pd_next", "Sonraki seviyeye {0} XP", "pd_levels", "SEVİYE DETAYI", "pd_blast", "Blast bölümü", "pd_craft", "Craft bölümü", "pd_best", "En iyi skor", "pd_gold", "Altın", "pd_guns", "Silahlar", "pd_outfits", "Kıyafetler", "pd_skins", "Silah desenleri", "close", "KAPAT", "gold_shop", "ALTIN SATIN AL", "gold_pack", "{0} Altın", "gold_bonus", "+%{0} bonus", "buy_now", "SATIN AL", "cancel", "İPTAL", "gold_soon", "Altın satın alma çok yakında geliyor!", "gold_pick", "Bir altın paketi seç", "grid_tap", "Ayrıntılar için bir öğeye dokun");
        More("en", "player_detail", "PLAYER DETAILS", "pd_level", "Player level", "pd_xp", "Experience", "pd_next", "{0} XP to next level", "pd_levels", "LEVEL DETAILS", "pd_blast", "Blast stage", "pd_craft", "Craft stage", "pd_best", "Best score", "pd_gold", "Gold", "pd_guns", "Guns", "pd_outfits", "Outfits", "pd_skins", "Gun skins", "close", "CLOSE", "gold_shop", "BUY GOLD", "gold_pack", "{0} Gold", "gold_bonus", "+{0}% bonus", "buy_now", "BUY", "cancel", "CANCEL", "gold_soon", "Buying gold is coming soon!", "gold_pick", "Pick a gold pack", "grid_tap", "Tap an item for details");
        More("ru", "player_detail", "ИГРОК", "pd_level", "Уровень игрока", "pd_xp", "Опыт", "pd_next", "До след. уровня: {0} XP", "pd_levels", "УРОВНИ", "pd_blast", "Этап Blast", "pd_craft", "Этап Craft", "pd_best", "Лучший счёт", "pd_gold", "Золото", "pd_guns", "Оружие", "pd_outfits", "Костюмы", "pd_skins", "Скины оружия", "close", "ЗАКРЫТЬ", "gold_shop", "КУПИТЬ ЗОЛОТО", "gold_pack", "{0} золота", "gold_bonus", "+{0}% бонус", "buy_now", "КУПИТЬ", "cancel", "ОТМЕНА", "gold_soon", "Покупка золота скоро появится!", "gold_pick", "Выберите набор золота", "grid_tap", "Нажмите на предмет, чтобы узнать больше");
        More("zh", "player_detail", "玩家详情", "pd_level", "玩家等级", "pd_xp", "经验", "pd_next", "距下一级 {0} XP", "pd_levels", "关卡详情", "pd_blast", "Blast 关卡", "pd_craft", "Craft 关卡", "pd_best", "最高分", "pd_gold", "金币", "pd_guns", "武器", "pd_outfits", "服装", "pd_skins", "武器皮肤", "close", "关闭", "gold_shop", "购买金币", "gold_pack", "{0} 金币", "gold_bonus", "+{0}% 奖励", "buy_now", "购买", "cancel", "取消", "gold_soon", "金币购买即将推出！", "gold_pick", "选择一个金币包", "grid_tap", "点击物品查看详情");
        More("hi", "player_detail", "खिलाड़ी विवरण", "pd_level", "खिलाड़ी स्तर", "pd_xp", "अनुभव", "pd_next", "अगले स्तर तक {0} XP", "pd_levels", "स्तर विवरण", "pd_blast", "Blast स्तर", "pd_craft", "Craft स्तर", "pd_best", "सर्वश्रेष्ठ स्कोर", "pd_gold", "सोना", "pd_guns", "हथियार", "pd_outfits", "पोशाकें", "pd_skins", "हथियार स्किन", "close", "बंद करें", "gold_shop", "सोना खरीदें", "gold_pack", "{0} सोना", "gold_bonus", "+{0}% बोनस", "buy_now", "खरीदें", "cancel", "रद्द करें", "gold_soon", "सोना खरीदना जल्द आ रहा है!", "gold_pick", "एक सोना पैक चुनें", "grid_tap", "विवरण के लिए किसी आइटम को छुएं");
        More("ar", "player_detail", "تفاصيل اللاعب", "pd_level", "مستوى اللاعب", "pd_xp", "الخبرة", "pd_next", "{0} XP للمستوى التالي", "pd_levels", "تفاصيل المستوى", "pd_blast", "مرحلة Blast", "pd_craft", "مرحلة Craft", "pd_best", "أفضل نتيجة", "pd_gold", "ذهب", "pd_guns", "الأسلحة", "pd_outfits", "الأزياء", "pd_skins", "أشكال الأسلحة", "close", "إغلاق", "gold_shop", "شراء الذهب", "gold_pack", "{0} ذهب", "gold_bonus", "+{0}% مكافأة", "buy_now", "شراء", "cancel", "إلغاء", "gold_soon", "شراء الذهب قريبًا!", "gold_pick", "اختر حزمة ذهب", "grid_tap", "المس عنصرًا لرؤية التفاصيل");
        More("tr", "leaderboard", "SIRALAMALAR", "lb_title", "SIRALAMALAR", "lb_player", "Oyuncu", "lb_score", "Skor", "lb_loading", "Yükleniyor…", "lb_error", "Sıralamaya bağlanılamadı. İnternet bağlantını kontrol edip YENİLE'ye dokun.", "lb_empty", "Henüz skor yok. İlk sen ol!", "lb_soon", "Sıralamalar çok yakında!", "lb_mine", "Senin sıran: #{0}   ·   En iyi: {1}", "lb_mine_norank", "En iyi skorun: {0}", "lb_you", "(sen)", "lb_as_pgs", "Google Play Games: {0}", "lb_as_guest", "Misafir olarak: {0}", "lb_refresh", "YENİLE", "pgs_signin", "GİRİŞ YAP", "achievements", "BAŞARIMLAR", "guest", "Oyuncu", "buy_wait", "Google Play açılıyor…", "buy_ok", "Altın hesabına eklendi!", "buy_cancel", "Satın alma iptal edildi.", "buy_fail", "Satın alma tamamlanamadı. Tekrar dene.", "buy_pending", "Ödeme bekleniyor; onaylanınca altın eklenecek.", "store_off", "Mağaza şu an kullanılamıyor.");
        More("en", "leaderboard", "LEADERBOARD", "lb_title", "LEADERBOARD", "lb_player", "Player", "lb_score", "Score", "lb_loading", "Loading…", "lb_error", "Could not reach the leaderboard. Check your connection and tap REFRESH.", "lb_empty", "No scores yet. Be the first!", "lb_soon", "Leaderboard coming soon!", "lb_mine", "Your rank: #{0}   ·   Best: {1}", "lb_mine_norank", "Your best score: {0}", "lb_you", "(you)", "lb_as_pgs", "Google Play Games: {0}", "lb_as_guest", "Playing as guest: {0}", "lb_refresh", "REFRESH", "pgs_signin", "SIGN IN", "achievements", "ACHIEVEMENTS", "guest", "Player", "buy_wait", "Opening Google Play…", "buy_ok", "Gold added to your account!", "buy_cancel", "Purchase cancelled.", "buy_fail", "Purchase failed. Please try again.", "buy_pending", "Payment pending; gold is added once it is approved.", "store_off", "The store is not available right now.");
        More("ru", "leaderboard", "РЕЙТИНГ", "lb_title", "РЕЙТИНГ", "lb_player", "Игрок", "lb_score", "Счёт", "lb_loading", "Загрузка…", "lb_error", "Не удалось загрузить рейтинг. Проверьте интернет и нажмите ОБНОВИТЬ.", "lb_empty", "Пока нет результатов. Будьте первым!", "lb_soon", "Рейтинг скоро появится!", "lb_mine", "Ваше место: #{0}   ·   Рекорд: {1}", "lb_mine_norank", "Ваш рекорд: {0}", "lb_you", "(вы)", "lb_as_pgs", "Google Play Игры: {0}", "lb_as_guest", "Гость: {0}", "lb_refresh", "ОБНОВИТЬ", "pgs_signin", "ВОЙТИ", "achievements", "ДОСТИЖЕНИЯ", "guest", "Игрок", "buy_wait", "Открываем Google Play…", "buy_ok", "Золото зачислено!", "buy_cancel", "Покупка отменена.", "buy_fail", "Покупка не удалась. Попробуйте ещё раз.", "buy_pending", "Платёж ожидает подтверждения; золото придёт после него.", "store_off", "Магазин сейчас недоступен.");
        More("zh", "leaderboard", "排行榜", "lb_title", "排行榜", "lb_player", "玩家", "lb_score", "分数", "lb_loading", "加载中…", "lb_error", "无法连接排行榜。请检查网络后点击刷新。", "lb_empty", "还没有分数，快来成为第一名！", "lb_soon", "排行榜即将推出！", "lb_mine", "你的排名：#{0}   ·   最高分：{1}", "lb_mine_norank", "你的最高分：{0}", "lb_you", "（你）", "lb_as_pgs", "Google Play 游戏：{0}", "lb_as_guest", "游客：{0}", "lb_refresh", "刷新", "pgs_signin", "登录", "achievements", "成就", "guest", "玩家", "buy_wait", "正在打开 Google Play…", "buy_ok", "金币已到账！", "buy_cancel", "购买已取消。", "buy_fail", "购买失败，请重试。", "buy_pending", "付款待处理，确认后将发放金币。", "store_off", "商店暂时不可用。");
        More("hi", "leaderboard", "लीडरबोर्ड", "lb_title", "लीडरबोर्ड", "lb_player", "खिलाड़ी", "lb_score", "स्कोर", "lb_loading", "लोड हो रहा है…", "lb_error", "लीडरबोर्ड से कनेक्ट नहीं हो सका। इंटरनेट जांचें और रिफ्रेश दबाएं।", "lb_empty", "अभी कोई स्कोर नहीं। पहले बनें!", "lb_soon", "लीडरबोर्ड जल्द आ रहा है!", "lb_mine", "आपकी रैंक: #{0}   ·   सर्वश्रेष्ठ: {1}", "lb_mine_norank", "आपका सर्वश्रेष्ठ स्कोर: {0}", "lb_you", "(आप)", "lb_as_pgs", "Google Play Games: {0}", "lb_as_guest", "मेहमान: {0}", "lb_refresh", "रिफ्रेश", "pgs_signin", "साइन इन", "achievements", "उपलब्धियां", "guest", "खिलाड़ी", "buy_wait", "Google Play खुल रहा है…", "buy_ok", "सोना आपके खाते में जुड़ गया!", "buy_cancel", "खरीद रद्द हुई।", "buy_fail", "खरीद विफल रही। फिर कोशिश करें।", "buy_pending", "भुगतान लंबित है; स्वीकृत होने पर सोना मिलेगा।", "store_off", "स्टोर अभी उपलब्ध नहीं है।");
        More("ar", "leaderboard", "الترتيب", "lb_title", "الترتيب", "lb_player", "اللاعب", "lb_score", "النتيجة", "lb_loading", "جارٍ التحميل…", "lb_error", "تعذر الاتصال بلوحة الترتيب. تحقق من الاتصال واضغط تحديث.", "lb_empty", "لا توجد نتائج بعد. كن الأول!", "lb_soon", "لوحة الترتيب قريبًا!", "lb_mine", "ترتيبك: #{0}   ·   الأفضل: {1}", "lb_mine_norank", "أفضل نتيجة لك: {0}", "lb_you", "(أنت)", "lb_as_pgs", "ألعاب Google Play: {0}", "lb_as_guest", "زائر: {0}", "lb_refresh", "تحديث", "pgs_signin", "تسجيل الدخول", "achievements", "الإنجازات", "guest", "لاعب", "buy_wait", "جارٍ فتح Google Play…", "buy_ok", "تمت إضافة الذهب إلى حسابك!", "buy_cancel", "تم إلغاء الشراء.", "buy_fail", "فشل الشراء. حاول مرة أخرى.", "buy_pending", "الدفع قيد الانتظار؛ سيضاف الذهب بعد الموافقة.", "store_off", "المتجر غير متاح حاليًا.");
        // new abilities
        More("tr", "ab_mega_name", "Dev Işın", "ab_mega_desc", "6 saniye boyunca ışın çok\ndaha geniş keser.", "ab_precision_name", "Hassas Kesim", "ab_precision_desc", "8 saniye boyunca şeklin kendisi\nhasar almaz. (Blast)", "ab_emp_name", "Şok Dalgası", "ab_emp_desc", "Ekrandaki tüm botları tek\nseferde düşürür. (Blast)", "ab_shield_name", "Kalkan", "ab_shield_desc", "10 saniye boyunca savaş botlarının\natışları sana işlemez. (Blast)", "mega_on", "DEV IŞIN!", "prec_on", "HASSAS KESİM!", "emp_on", "ŞOK DALGASI!", "emp_none", "Ekranda bot yok", "shield_on", "KALKAN AÇIK!");
        More("en", "ab_mega_name", "Mega Beam", "ab_mega_desc", "For 6 seconds the beam cuts\nmuch wider.", "ab_precision_name", "Precision Cut", "ab_precision_desc", "For 8 seconds the shape itself\ntakes no damage. (Blast)", "ab_emp_name", "Shockwave", "ab_emp_desc", "Knocks out every bot on the\nscreen at once. (Blast)", "ab_shield_name", "Shield", "ab_shield_desc", "For 10 seconds fighter bot shots\ncan't hurt you. (Blast)", "mega_on", "MEGA BEAM!", "prec_on", "PRECISION!", "emp_on", "SHOCKWAVE!", "emp_none", "No bots on screen", "shield_on", "SHIELD UP!");
        More("ru", "ab_mega_name", "Мега-луч", "ab_mega_desc", "6 секунд луч режет\nнамного шире.", "ab_precision_name", "Точный рез", "ab_precision_desc", "8 секунд сама фигура\nне получает урона. (Blast)", "ab_emp_name", "Ударная волна", "ab_emp_desc", "Сбивает сразу всех ботов\nна экране. (Blast)", "ab_shield_name", "Щит", "ab_shield_desc", "10 секунд выстрелы боевых\nботов не ранят тебя. (Blast)", "mega_on", "МЕГА-ЛУЧ!", "prec_on", "ТОЧНЫЙ РЕЗ!", "emp_on", "УДАРНАЯ ВОЛНА!", "emp_none", "Ботов на экране нет", "shield_on", "ЩИТ!");
        More("zh", "ab_mega_name", "巨型光束", "ab_mega_desc", "6 秒内光束切割\n范围大幅变宽。", "ab_precision_name", "精准切割", "ab_precision_desc", "8 秒内形状本身\n不受伤害。（爆破）", "ab_emp_name", "冲击波", "ab_emp_desc", "一次击倒屏幕上的\n所有机器人。（爆破）", "ab_shield_name", "护盾", "ab_shield_desc", "10 秒内战斗机器人的\n射击伤不到你。（爆破）", "mega_on", "巨型光束！", "prec_on", "精准切割！", "emp_on", "冲击波！", "emp_none", "屏幕上没有机器人", "shield_on", "护盾开启！");
        More("hi", "ab_mega_name", "मेगा किरण", "ab_mega_desc", "6 सेकंड तक किरण बहुत\nचौड़ा काटती है।", "ab_precision_name", "सटीक कट", "ab_precision_desc", "8 सेकंड तक आकृति को\nकोई नुकसान नहीं। (ब्लास्ट)", "ab_emp_name", "शॉकवेव", "ab_emp_desc", "स्क्रीन के सभी बॉट एक\nसाथ गिरा देता है। (ब्लास्ट)", "ab_shield_name", "ढाल", "ab_shield_desc", "10 सेकंड तक लड़ाकू बॉट के\nवार असर नहीं करते। (ब्लास्ट)", "mega_on", "मेगा किरण!", "prec_on", "सटीक कट!", "emp_on", "शॉकवेव!", "emp_none", "स्क्रीन पर कोई बॉट नहीं", "shield_on", "ढाल चालू!");
        More("ar", "ab_mega_name", "شعاع عملاق", "ab_mega_desc", "لمدة 6 ثوانٍ يقطع الشعاع\nأعرض بكثير", "ab_precision_name", "قطع دقيق", "ab_precision_desc", "لمدة 8 ثوانٍ لا يتضرر الشكل\nنفسه (التفجير)", "ab_emp_name", "موجة صدمة", "ab_emp_desc", "تُسقط كل الروبوتات على الشاشة\nدفعة واحدة (التفجير)", "ab_shield_name", "درع", "ab_shield_desc", "لمدة 10 ثوانٍ لا تؤذيك طلقات\nالروبوتات المقاتلة (التفجير)", "mega_on", "شعاع عملاق!", "prec_on", "قطع دقيق!", "emp_on", "موجة صدمة!", "emp_none", "لا روبوتات على الشاشة", "shield_on", "الدرع مفعّل!");
        // v17 gun skins
        More("tr", "sk_dijital_name", "Dijital Kamuflaj", "sk_kaplan_name", "Kaplan", "sk_buz_name", "Buz Kristali", "sk_petek_name", "Petek Zırh", "sk_devre_name", "Devre Kartı", "sk_lav_name", "Lav", "sk_ejder_name", "Ejderha Pulu", "sk_holo_name", "Hologram");
        More("en", "sk_dijital_name", "Digital Camo", "sk_kaplan_name", "Tiger", "sk_buz_name", "Ice Crystal", "sk_petek_name", "Hex Armor", "sk_devre_name", "Circuit Board", "sk_lav_name", "Lava", "sk_ejder_name", "Dragon Scale", "sk_holo_name", "Hologram");
        More("ru", "sk_dijital_name", "Цифровой камуфляж", "sk_kaplan_name", "Тигр", "sk_buz_name", "Ледяной кристалл", "sk_petek_name", "Сотовая броня", "sk_devre_name", "Микросхема", "sk_lav_name", "Лава", "sk_ejder_name", "Драконья чешуя", "sk_holo_name", "Голограмма");
        More("zh", "sk_dijital_name", "数码迷彩", "sk_kaplan_name", "猛虎", "sk_buz_name", "冰晶", "sk_petek_name", "蜂巢装甲", "sk_devre_name", "电路板", "sk_lav_name", "熔岩", "sk_ejder_name", "龙鳞", "sk_holo_name", "全息");
        More("hi", "sk_dijital_name", "डिजिटल कैमो", "sk_kaplan_name", "बाघ", "sk_buz_name", "बर्फ़ क्रिस्टल", "sk_petek_name", "हेक्स कवच", "sk_devre_name", "सर्किट बोर्ड", "sk_lav_name", "लावा", "sk_ejder_name", "ड्रैगन शल्क", "sk_holo_name", "होलोग्राम");
        More("ar", "sk_dijital_name", "تمويه رقمي", "sk_kaplan_name", "نمر", "sk_buz_name", "كريستال جليدي", "sk_petek_name", "درع سداسي", "sk_devre_name", "لوحة دوائر", "sk_lav_name", "حمم", "sk_ejder_name", "حراشف التنين", "sk_holo_name", "هولوغرام");
        // v18 astronaut outfits
        More("tr", "of_kasif_name", "Uzay Kâşifi", "of_kasif_desc", "Klasik beyaz uzay giysisi,\nyan lambalar ve anten.", "of_turuncu_name", "Fırlatma Ekibi", "of_turuncu_desc", "Turuncu fırlatma tulumu ve\nbeyaz basınçlı kask.", "of_ay_name", "Ay Yürüyüşçüsü", "of_ay_desc", "Altın vizör, beyaz kabuk ve\ntozlu ay botları.", "of_mars_name", "Mars Kolonisti", "of_mars_desc", "Pas rengi giysi, çift kafa\nlambası ve Mars tozu.", "of_muhendis_name", "İstasyon Mühendisi", "of_muhendis_desc", "Mavi tulum, kafa lambası,\ntelsiz ve iş eldivenleri.", "of_buz_name", "Buz Gezgini", "of_buz_desc", "Kapitone yalıtımlı giysi ve\nkabarık termal başlık.", "of_derin_name", "Derin Uzay", "of_derin_desc", "Koyu zırhlı kask ve parlayan\ncamgöbeği hatlar.", "of_nebula_name", "Nebula Kâşifi", "of_nebula_desc", "Yıldızlı mor giysi ve kaskın\netrafında gezegen halkası.", "of_jetpack_name", "Jetpack Pilotu", "of_jetpack_desc", "Yarış şeritli kask ve sırtında\nçift motorlu jetpack.", "of_gunes_name", "Güneş Kalkanı", "of_gunes_desc", "Altın folyo giysi, altın vizör\nve güneş paneli kanatları.", "of_komutan_name", "Görev Komutanı", "of_komutan_desc", "Kırmızı komutan şeritleri, altın\nyaka ve çift anten.", "of_galaksi_name", "Galaksi Muhafızı", "of_galaksi_desc", "Siyah-altın zırh, tepe sorgucu\nve parlayan vizör.");
        More("en", "of_kasif_name", "Space Explorer", "of_kasif_desc", "Classic white spacesuit,\nside lamps and an antenna.", "of_turuncu_name", "Launch Crew", "of_turuncu_desc", "Orange launch suit and a\nwhite pressure helmet.", "of_ay_name", "Moonwalker", "of_ay_desc", "Gold visor, white shell and\ndusty moon boots.", "of_mars_name", "Mars Colonist", "of_mars_desc", "Rust suit, twin headlamps\nand Martian dust.", "of_muhendis_name", "Station Engineer", "of_muhendis_desc", "Blue overalls, headlamp,\nradio and work gloves.", "of_buz_name", "Ice Ranger", "of_buz_desc", "Quilted insulated suit and a\npuffy thermal hood.", "of_derin_name", "Deep Space", "of_derin_desc", "Dark armoured helmet with\nglowing cyan lines.", "of_nebula_name", "Nebula Voyager", "of_nebula_desc", "Starry purple suit and a planet\nring around the helmet.", "of_jetpack_name", "Jetpack Pilot", "of_jetpack_desc", "Racing-stripe helmet and a\ntwin-engine jetpack.", "of_gunes_name", "Solar Shield", "of_gunes_desc", "Gold foil suit, gold visor and\nsolar panel wings.", "of_komutan_name", "Mission Commander", "of_komutan_desc", "Red commander stripes, gold\ncollar and twin antennas.", "of_galaksi_name", "Galaxy Guardian", "of_galaksi_desc", "Black and gold armour, a crest\nand a glowing visor.");
        More("ru", "of_kasif_name", "Исследователь", "of_kasif_desc", "Классический белый скафандр,\nбоковые фонари и антенна.", "of_turuncu_name", "Стартовый экипаж", "of_turuncu_desc", "Оранжевый стартовый костюм\nи белый гермошлем.", "of_ay_name", "Лунопроходец", "of_ay_desc", "Золотой визор, белый корпус\nи пыльные лунные ботинки.", "of_mars_name", "Колонист Марса", "of_mars_desc", "Ржавый скафандр, два фонаря\nи марсианская пыль.", "of_muhendis_name", "Инженер станции", "of_muhendis_desc", "Синий комбинезон, фонарь,\nрация и рабочие перчатки.", "of_buz_name", "Ледовый рейнджер", "of_buz_desc", "Стёганый утеплённый костюм\nи пухлый термокапюшон.", "of_derin_name", "Дальний космос", "of_derin_desc", "Тёмный бронешлем со\nсветящимися голубыми линиями.", "of_nebula_name", "Странник туманности", "of_nebula_desc", "Звёздный фиолетовый костюм\nи кольцо вокруг шлема.", "of_jetpack_name", "Пилот джетпака", "of_jetpack_desc", "Шлем с гоночными полосами\nи двухмоторный джетпак.", "of_gunes_name", "Солнечный щит", "of_gunes_desc", "Костюм из золотой фольги,\nзолотой визор и панели.", "of_komutan_name", "Командир миссии", "of_komutan_desc", "Красные полосы командира,\nзолотой ворот и две антенны.", "of_galaksi_name", "Страж галактики", "of_galaksi_desc", "Чёрно-золотая броня, гребень\nи светящийся визор.");
        More("zh", "of_kasif_name", "太空探险家", "of_kasif_desc", "经典白色宇航服，\n侧灯和天线。", "of_turuncu_name", "发射机组", "of_turuncu_desc", "橙色发射服和\n白色加压头盔。", "of_ay_name", "月球漫步者", "of_ay_desc", "金色面罩、白色外壳\n和沾满月尘的靴子。", "of_mars_name", "火星殖民者", "of_mars_desc", "铁锈色宇航服、双头灯\n和火星尘埃。", "of_muhendis_name", "空间站工程师", "of_muhendis_desc", "蓝色工装、头灯、\n对讲机和工作手套。", "of_buz_name", "冰原游侠", "of_buz_desc", "绗缝保温服和\n蓬松的保暖头罩。", "of_derin_name", "深空", "of_derin_desc", "深色装甲头盔，\n发光的青色线条。", "of_nebula_name", "星云旅者", "of_nebula_desc", "星空紫色宇航服，\n头盔外环绕行星环。", "of_jetpack_name", "喷气背包飞行员", "of_jetpack_desc", "赛车条纹头盔和\n双引擎喷气背包。", "of_gunes_name", "太阳盾", "of_gunes_desc", "金箔宇航服、金色面罩\n和太阳能板翅膀。", "of_komutan_name", "任务指挥官", "of_komutan_desc", "红色指挥官条纹、\n金色领圈和双天线。", "of_galaksi_name", "银河守护者", "of_galaksi_desc", "黑金装甲、头冠\n和发光面罩。");
        More("hi", "of_kasif_name", "अंतरिक्ष खोजी", "of_kasif_desc", "क्लासिक सफ़ेद स्पेससूट,\nसाइड लैंप और एंटीना।", "of_turuncu_name", "लॉन्च दल", "of_turuncu_desc", "नारंगी लॉन्च सूट और\nसफ़ेद प्रेशर हेलमेट।", "of_ay_name", "चंद्र यात्री", "of_ay_desc", "सुनहरा वाइज़र, सफ़ेद खोल\nऔर धूल भरे चंद्र जूते।", "of_mars_name", "मंगल उपनिवेशी", "of_mars_desc", "जंग रंग का सूट, दो हेडलैंप\nऔर मंगल की धूल।", "of_muhendis_name", "स्टेशन इंजीनियर", "of_muhendis_desc", "नीला ओवरऑल, हेडलैंप,\nरेडियो और दस्ताने।", "of_buz_name", "बर्फ़ रेंजर", "of_buz_desc", "रज़ाईदार इंसुलेटेड सूट\nऔर फूला थर्मल हुड।", "of_derin_name", "गहरा अंतरिक्ष", "of_derin_desc", "गहरा कवच हेलमेट और\nचमकती नीली रेखाएँ।", "of_nebula_name", "नेबुला यात्री", "of_nebula_desc", "तारों भरा बैंगनी सूट और\nहेलमेट पर ग्रह-वलय।", "of_jetpack_name", "जेटपैक पायलट", "of_jetpack_desc", "रेसिंग धारियों वाला हेलमेट\nऔर दो इंजन वाला जेटपैक।", "of_gunes_name", "सौर कवच", "of_gunes_desc", "सुनहरी पन्नी का सूट, सुनहरा\nवाइज़र और सौर पंख।", "of_komutan_name", "मिशन कमांडर", "of_komutan_desc", "लाल कमांडर धारियाँ, सुनहरा\nकॉलर और दो एंटीना।", "of_galaksi_name", "आकाशगंगा रक्षक", "of_galaksi_desc", "काला-सुनहरा कवच, कलगी\nऔर चमकता वाइज़र।");
        More("ar", "of_kasif_name", "مستكشف الفضاء", "of_kasif_desc", "بدلة فضاء بيضاء كلاسيكية\nمع مصابيح جانبية وهوائي", "of_turuncu_name", "طاقم الإطلاق", "of_turuncu_desc", "بدلة إطلاق برتقالية\nوخوذة ضغط بيضاء", "of_ay_name", "سائر القمر", "of_ay_desc", "واقٍ ذهبي وغلاف أبيض\nوأحذية قمرية مغبرة", "of_mars_name", "مستوطن المريخ", "of_mars_desc", "بدلة بلون الصدأ ومصباحان\nوغبار المريخ", "of_muhendis_name", "مهندس المحطة", "of_muhendis_desc", "أفرول أزرق ومصباح رأس\nولاسلكي وقفازات", "of_buz_name", "حارس الجليد", "of_buz_desc", "بدلة عازلة مبطنة\nوغطاء حراري منفوش", "of_derin_name", "الفضاء العميق", "of_derin_desc", "خوذة مدرعة داكنة\nبخطوط سماوية مضيئة", "of_nebula_name", "رحّالة السديم", "of_nebula_desc", "بدلة بنفسجية مرصعة بالنجوم\nوحلقة كوكب حول الخوذة", "of_jetpack_name", "طيار الحقيبة النفاثة", "of_jetpack_desc", "خوذة بخطوط سباق\nوحقيبة نفاثة بمحركين", "of_gunes_name", "درع الشمس", "of_gunes_desc", "بدلة رقائق ذهبية وواقٍ ذهبي\nوأجنحة ألواح شمسية", "of_komutan_name", "قائد المهمة", "of_komutan_desc", "خطوط قائد حمراء وياقة ذهبية\nوهوائيان", "of_galaksi_name", "حارس المجرة", "of_galaksi_desc", "درع أسود وذهبي وعُرف\nوواقٍ مضيء");
        // ---- admin build only ----
        More("tr", "admin_level_tap", "ADMIN: Kilitli seviyeye dokun, açılsın", "admin_gun_tap", "ADMIN: Kilitli silah için butona dokun, ücretsiz açılsın");
        More("en", "admin_level_tap", "ADMIN: tap a locked level to unlock it", "admin_gun_tap", "ADMIN: tap the button to unlock this gun for free");
        More("ru", "admin_level_tap", "ADMIN: нажми на закрытый уровень, чтобы открыть", "admin_gun_tap", "ADMIN: нажми кнопку, чтобы открыть пушку бесплатно");
        More("zh", "admin_level_tap", "管理员：点击锁定的关卡即可解锁", "admin_gun_tap", "管理员：点击按钮免费解锁此枪");
        More("hi", "admin_level_tap", "एडमिन: बंद स्तर को छुएँ, वह खुल जाएगा", "admin_gun_tap", "एडमिन: बटन छुएँ, बंदूक मुफ़्त में खुल जाएगी");
        More("ar", "admin_level_tap", "المشرف: المس المستوى المقفل لفتحه", "admin_gun_tap", "المشرف: المس الزر لفتح هذا المسدس مجانا");

        // ---- beam guns: name, tagline, description, special effect ----
        More("tr",
            "g_standard_name", "Standart", "g_standard_tag", "Klasik ışın", "g_standard_desc", "Dengeli, güvenilir başlangıç tabancası.\nHer işe yarar.", "g_standard_fx", "Özel etki yok. Tüm güç kademelerini\nkullanır.",
            "g_nisanci_name", "Nişancı", "g_nisanci_tag", "Lazer iğnesi", "g_nisanci_desc", "İnce ve keskin ışın; detaylı kenarları\ntaşırmadan oyar.", "g_nisanci_fx", "Taşma payı +1 hücre. %90 ve üstü\nsığarsa +%15 puan.",
            "g_plazma_name", "Plazma Hortumu", "g_plazma_tag", "Geniş ağızlı top", "g_plazma_desc", "Geniş, sıcak plazma akışı; kaba\nparçaları hızla yontar.", "g_plazma_fx", "Geniş kesim: büyük alanlar hızlı gider,\nince köşeler dikkat ister.",
            "g_ikiz_name", "İkiz Namlu", "g_ikiz_tag", "Çift ışın", "g_ikiz_desc", "İki paralel ışın atar; uzun kenarları\ntek geçişte temizler.", "g_ikiz_fx", "Her ışın 0.6x hasar, ikisi 1.2x.\nCraft'ta iki noktadan keser.",
            "g_kriyo_name", "Kriyo", "g_kriyo_tag", "Buz ışını", "g_kriyo_desc", "Vurduğu kenarları dondurur, parçanın\ndüşüşünü yavaşlatır.", "g_kriyo_fx", "Işın parçaya değerken düşüş\n%30 yavaşlar.",
            "g_pulsar_name", "Pulsar", "g_pulsar_tag", "Darbe tabancası", "g_pulsar_desc", "Sürekli ışın yerine ritmik, güçlü\ndarbeler gönderir.", "g_pulsar_fx", "0.25 sn'de bir 3x güçte darbe.",
            "g_tesla_name", "Tesla", "g_tesla_tag", "Yıldırım bobini", "g_tesla_desc", "Zikzak yıldırım atar, yakındaki\nkenarlara sekerek dallanır.", "g_tesla_fx", "Ana vuruşa ek 2 sekme\n(her biri %40 hasar).",
            "g_kor_name", "Kor", "g_kor_tag", "Alev püskürtücü", "g_kor_desc", "Alev dili kenarları kızdırır; kesim\nışın çekilince de sürer.", "g_kor_fx", "Kızgın kenar 0.5 sn daha aşınır.\nIsı barı biterse 2 sn kilit.",
            "g_prizma_name", "Prizma", "g_prizma_tag", "Gökkuşağı ışını", "g_prizma_desc", "Işığı renklere ayırır; basılı\ntuttukça güçlenir.", "g_prizma_fx", "Güç 2 sn'de 0.5x'ten 2.0x'e çıkar,\nbırakınca sıfırlanır. Enerji barı yok.",
            "g_karadelik_name", "Kara Delik", "g_karadelik_tag", "Boşluk topu", "g_karadelik_desc", "Siyah çekirdekli ışını kırıntıları\nnamluya geri emer.", "g_karadelik_fx", "Overdrive 6 sn, şarj 12 sn.\nEmilen her 10 kırıntı +1 puan.",
            "g_midas_name", "Midas", "g_midas_tag", "Altın tabanca", "g_midas_desc", "İşlemeli altın kaplama, prestij\nsilahı. Altın ışınla keser.", "g_midas_fx", "Tüm puanlar +%25. Mükemmel\nkesimde altın yağmuru ve +5 altın.");
        More("en",
            "g_standard_name", "Standard", "g_standard_tag", "Classic beam", "g_standard_desc", "A balanced, reliable starter gun.\nGood at everything.", "g_standard_fx", "No special effect. Uses every\npower step.",
            "g_nisanci_name", "Marksman", "g_nisanci_tag", "Laser needle", "g_nisanci_desc", "A thin, sharp beam that carves\ndetailed edges without overflow.", "g_nisanci_fx", "+1 cell overflow allowance.\n+15% points on a 90%+ fit.",
            "g_plazma_name", "Plasma Hose", "g_plazma_tag", "Wide-mouth cannon", "g_plazma_desc", "A wide, hot plasma stream that\nchews through rough pieces.", "g_plazma_fx", "Wide cut: big areas go fast,\nthin corners need care.",
            "g_ikiz_name", "Twin Barrel", "g_ikiz_tag", "Double beam", "g_ikiz_desc", "Fires two parallel beams; clears\nlong edges in one pass.", "g_ikiz_fx", "Each beam 0.6x damage, both 1.2x.\nIn Craft it cuts at two points.",
            "g_kriyo_name", "Cryo", "g_kriyo_tag", "Ice beam", "g_kriyo_desc", "Freezes the edges it hits and\nslows the falling piece.", "g_kriyo_fx", "While the beam touches the piece,\nit falls 30% slower.",
            "g_pulsar_name", "Pulsar", "g_pulsar_tag", "Pulse gun", "g_pulsar_desc", "Sends strong rhythmic pulses\ninstead of a steady beam.", "g_pulsar_fx", "A 3x pulse every 0.25 s.",
            "g_tesla_name", "Tesla", "g_tesla_tag", "Lightning coil", "g_tesla_desc", "Fires zigzag lightning that forks\nto nearby edges.", "g_tesla_fx", "2 extra bounces per hit\n(40% damage each).",
            "g_kor_name", "Ember", "g_kor_tag", "Flamethrower", "g_kor_desc", "A tongue of flame heats the edges;\nthey keep burning afterwards.", "g_kor_fx", "Hot edges erode 0.5 s longer.\nEmpty heat bar = 2 s lock.",
            "g_prizma_name", "Prism", "g_prizma_tag", "Rainbow beam", "g_prizma_desc", "Splits light into colours and\ngets stronger while held.", "g_prizma_fx", "Power climbs 0.5x → 2.0x in 2 s,\nresets on release. No energy bar.",
            "g_karadelik_name", "Black Hole", "g_karadelik_tag", "Void cannon", "g_karadelik_desc", "Its black-core beam sucks the\ncrumbs back into the barrel.", "g_karadelik_fx", "Overdrive 6 s, recharge 12 s.\n+1 point per 10 crumbs eaten.",
            "g_midas_name", "Midas", "g_midas_tag", "Golden gun", "g_midas_desc", "Engraved gold plating, a prestige\nweapon. Cuts with a golden beam.", "g_midas_fx", "All points +25%. Perfect cuts\nrain gold and give +5 gold.");
        More("ru",
            "g_standard_name", "Стандарт", "g_standard_tag", "Классический луч", "g_standard_desc", "Надёжная стартовая пушка.\nПодходит для всего.", "g_standard_fx", "Без особого эффекта. Все\nуровни мощности.",
            "g_nisanci_name", "Снайпер", "g_nisanci_tag", "Лазерная игла", "g_nisanci_desc", "Тонкий острый луч режет детали\nбез перелива.", "g_nisanci_fx", "+1 клетка допуска.\n+15% очков при 90%+.",
            "g_plazma_name", "Плазмомёт", "g_plazma_tag", "Широкое сопло", "g_plazma_desc", "Широкая горячая струя плазмы\nбыстро срезает грубые куски.", "g_plazma_fx", "Широкий рез: большие площади\nбыстро, тонкие углы — осторожно.",
            "g_ikiz_name", "Двустволка", "g_ikiz_tag", "Двойной луч", "g_ikiz_desc", "Два параллельных луча чистят\nдлинные края за проход.", "g_ikiz_fx", "Каждый луч 0.6x, вместе 1.2x.\nВ Craft режет в двух точках.",
            "g_kriyo_name", "Крио", "g_kriyo_tag", "Ледяной луч", "g_kriyo_desc", "Замораживает края и замедляет\nпадение фигуры.", "g_kriyo_fx", "Пока луч касается фигуры,\nона падает на 30% медленнее.",
            "g_pulsar_name", "Пульсар", "g_pulsar_tag", "Импульсная пушка", "g_pulsar_desc", "Вместо ровного луча бьёт\nритмичными импульсами.", "g_pulsar_fx", "Импульс 3x каждые 0.25 с.",
            "g_tesla_name", "Тесла", "g_tesla_tag", "Катушка молний", "g_tesla_desc", "Зигзаг-молния ветвится\nна соседние края.", "g_tesla_fx", "2 доп. отскока за удар\n(по 40% урона).",
            "g_kor_name", "Жар", "g_kor_tag", "Огнемёт", "g_kor_desc", "Пламя раскаляет края, и они\nпродолжают гореть.", "g_kor_fx", "Края горят ещё 0.5 с.\nПерегрев — блок на 2 с.",
            "g_prizma_name", "Призма", "g_prizma_tag", "Радужный луч", "g_prizma_desc", "Раскладывает свет на цвета и\nусиливается, пока держишь.", "g_prizma_fx", "Мощность 0.5x → 2.0x за 2 с,\nсброс при отпускании. Без шкалы.",
            "g_karadelik_name", "Чёрная дыра", "g_karadelik_tag", "Пушка пустоты", "g_karadelik_desc", "Луч с чёрным ядром втягивает\nкрошки обратно в ствол.", "g_karadelik_fx", "Перегрузка 6 с, заряд 12 с.\n+1 очко за 10 крошек.",
            "g_midas_name", "Мидас", "g_midas_tag", "Золотая пушка", "g_midas_desc", "Гравированное золото, престижное\nоружие с золотым лучом.", "g_midas_fx", "Все очки +25%. Идеальный рез —\nзолотой дождь и +5 золота.");
        More("zh",
            "g_standard_name", "标准枪", "g_standard_tag", "经典光束", "g_standard_desc", "平衡可靠的入门激光枪，\n什么都能做。", "g_standard_fx", "无特殊效果，\n可使用所有功率档位。",
            "g_nisanci_name", "神射手", "g_nisanci_tag", "激光针", "g_nisanci_desc", "细而锋利的光束，\n切割细节不溢出。", "g_nisanci_fx", "溢出容差 +1 格；\n放入度 90% 以上得分 +15%。",
            "g_plazma_name", "等离子喷管", "g_plazma_tag", "宽口炮", "g_plazma_desc", "宽大炽热的等离子流，\n快速削去粗糙部分。", "g_plazma_fx", "宽切割：大面积很快，\n细角需要小心。",
            "g_ikiz_name", "双管枪", "g_ikiz_tag", "双光束", "g_ikiz_desc", "发射两道平行光束，\n一次清理长边。", "g_ikiz_fx", "每道光束 0.6x，合计 1.2x；\n工艺模式中两点同时切割。",
            "g_kriyo_name", "冷冻枪", "g_kriyo_tag", "冰冻光束", "g_kriyo_desc", "冻结击中的边缘，\n让图形下落变慢。", "g_kriyo_fx", "光束接触图形时，\n下落速度降低 30%。",
            "g_pulsar_name", "脉冲星", "g_pulsar_tag", "脉冲枪", "g_pulsar_desc", "不是持续光束，\n而是有节奏的强力脉冲。", "g_pulsar_fx", "每 0.25 秒一次 3x 脉冲。",
            "g_tesla_name", "特斯拉", "g_tesla_tag", "闪电线圈", "g_tesla_desc", "发射之字形闪电，\n分叉到附近边缘。", "g_tesla_fx", "每次命中额外弹射 2 次\n（各 40% 伤害）。",
            "g_kor_name", "余烬", "g_kor_tag", "火焰喷射器", "g_kor_desc", "火舌烧热边缘，\n光束移开后仍在燃烧。", "g_kor_fx", "灼热边缘多侵蚀 0.5 秒；\n热量耗尽锁定 2 秒。",
            "g_prizma_name", "棱镜", "g_prizma_tag", "彩虹光束", "g_prizma_desc", "把光分成七色，\n按住越久越强。", "g_prizma_fx", "2 秒内功率从 0.5x 升到 2.0x，\n松开归零。无能量条。",
            "g_karadelik_name", "黑洞", "g_karadelik_tag", "虚空炮", "g_karadelik_desc", "黑色核心的光束\n把碎屑吸回枪管。", "g_karadelik_fx", "超载 6 秒，充能 12 秒；\n每吸收 10 个碎屑 +1 分。",
            "g_midas_name", "迈达斯", "g_midas_tag", "黄金枪", "g_midas_desc", "雕花镀金的荣耀武器，\n用金色光束切割。", "g_midas_fx", "所有得分 +25%；完美切割\n下金雨并 +5 金币。");
        More("hi",
            "g_standard_name", "स्टैंडर्ड", "g_standard_tag", "क्लासिक किरण", "g_standard_desc", "संतुलित, भरोसेमंद शुरुआती बंदूक।\nहर काम के लिए।", "g_standard_fx", "कोई विशेष प्रभाव नहीं।\nसभी शक्ति स्तर।",
            "g_nisanci_name", "निशानेबाज़", "g_nisanci_tag", "लेज़र सुई", "g_nisanci_desc", "पतली, तेज़ किरण बारीक किनारे\nबिना बाहर निकले काटती है।", "g_nisanci_fx", "+1 सेल छूट।\n90%+ फिट पर +15% अंक।",
            "g_plazma_name", "प्लाज़्मा होज़", "g_plazma_tag", "चौड़े मुँह की तोप", "g_plazma_desc", "चौड़ी, गरम प्लाज़्मा धारा\nमोटे टुकड़े जल्दी काटती है।", "g_plazma_fx", "चौड़ा कट: बड़े हिस्से जल्दी,\nपतले कोनों में सावधानी।",
            "g_ikiz_name", "जुड़वाँ नली", "g_ikiz_tag", "दोहरी किरण", "g_ikiz_desc", "दो समानांतर किरणें लंबे\nकिनारे एक बार में साफ़ करती हैं।", "g_ikiz_fx", "हर किरण 0.6x, दोनों 1.2x।\nक्राफ्ट में दो जगह काटती है।",
            "g_kriyo_name", "क्रायो", "g_kriyo_tag", "बर्फ़ किरण", "g_kriyo_desc", "किनारों को जमा देती है और\nटुकड़े का गिरना धीमा करती है।", "g_kriyo_fx", "किरण छूते समय टुकड़ा\n30% धीमा गिरता है।",
            "g_pulsar_name", "पल्सर", "g_pulsar_tag", "पल्स गन", "g_pulsar_desc", "लगातार किरण के बजाय तेज़\nलयबद्ध झटके भेजती है।", "g_pulsar_fx", "हर 0.25 से में 3x झटका।",
            "g_tesla_name", "टेस्ला", "g_tesla_tag", "बिजली कुंडली", "g_tesla_desc", "टेढ़ी-मेढ़ी बिजली पास के\nकिनारों तक फैलती है।", "g_tesla_fx", "हर वार पर 2 अतिरिक्त उछाल\n(हर एक 40% नुकसान)।",
            "g_kor_name", "अंगारा", "g_kor_tag", "आग फेंकने वाला", "g_kor_desc", "लौ किनारों को गरम करती है,\nवे बाद में भी जलते हैं।", "g_kor_fx", "गरम किनारे 0.5 से और घिसते हैं।\nगर्मी खत्म = 2 से लॉक।",
            "g_prizma_name", "प्रिज़्म", "g_prizma_tag", "इंद्रधनुष किरण", "g_prizma_desc", "रोशनी को रंगों में बाँटती है,\nदबाए रखने पर ताकत बढ़ती है।", "g_prizma_fx", "2 से में 0.5x से 2.0x,\nछोड़ने पर रीसेट। ऊर्जा पट्टी नहीं।",
            "g_karadelik_name", "ब्लैक होल", "g_karadelik_tag", "शून्य तोप", "g_karadelik_desc", "काले कोर वाली किरण टुकड़ों\nको नली में वापस खींचती है।", "g_karadelik_fx", "ओवरड्राइव 6 से, चार्ज 12 से।\nहर 10 टुकड़ों पर +1 अंक।",
            "g_midas_name", "मिडास", "g_midas_tag", "सोने की बंदूक", "g_midas_desc", "नक्काशीदार सोने की परत,\nशान का हथियार।", "g_midas_fx", "सभी अंक +25%। परफेक्ट कट पर\nसोने की बारिश और +5 सोना।");
        More("ar",
            "g_standard_name", "قياسي", "g_standard_tag", "شعاع كلاسيكي", "g_standard_desc", "مسدس بداية متوازن وموثوق\nيصلح لكل شيء", "g_standard_fx", "لا تأثير خاص\nيستخدم كل مستويات القوة",
            "g_nisanci_name", "القناص", "g_nisanci_tag", "إبرة ليزر", "g_nisanci_desc", "شعاع رفيع وحاد يقص التفاصيل\nدون أن يفيض", "g_nisanci_fx", "سماح خلية إضافية\nنقاط +15% عند ملاءمة 90%+",
            "g_plazma_name", "خرطوم البلازما", "g_plazma_tag", "مدفع عريض الفوهة", "g_plazma_desc", "تيار بلازما عريض وساخن\nيقص القطع الخشنة بسرعة", "g_plazma_fx", "قص عريض: المساحات الكبيرة أسرع\nوالزوايا الرفيعة تحتاج حذرا",
            "g_ikiz_name", "الماسورة المزدوجة", "g_ikiz_tag", "شعاع مزدوج", "g_ikiz_desc", "يطلق شعاعين متوازيين\nينظفان الحواف الطويلة", "g_ikiz_fx", "كل شعاع 0.6x ومعا 1.2x\nفي الصياغة يقص من نقطتين",
            "g_kriyo_name", "كريو", "g_kriyo_tag", "شعاع الجليد", "g_kriyo_desc", "يجمد الحواف ويبطئ\nسقوط القطعة", "g_kriyo_fx", "عندما يلمس الشعاع القطعة\nتسقط أبطأ بنسبة 30%",
            "g_pulsar_name", "بلسار", "g_pulsar_tag", "مسدس النبض", "g_pulsar_desc", "يرسل نبضات قوية منتظمة\nبدل الشعاع المستمر", "g_pulsar_fx", "نبضة 3x كل 0.25 ث",
            "g_tesla_name", "تسلا", "g_tesla_tag", "ملف البرق", "g_tesla_desc", "برق متعرج يتفرع\nإلى الحواف القريبة", "g_tesla_fx", "ارتدادان إضافيان لكل ضربة\nكل منهما 40% ضرر",
            "g_kor_name", "الجمر", "g_kor_tag", "قاذف اللهب", "g_kor_desc", "اللهب يسخن الحواف\nفتستمر في الاحتراق", "g_kor_fx", "الحواف الساخنة تتآكل 0.5 ث أكثر\nنفاد الحرارة = قفل 2 ث",
            "g_prizma_name", "المنشور", "g_prizma_tag", "شعاع قوس قزح", "g_prizma_desc", "يفرق الضوء إلى ألوان\nويقوى كلما ضغطت", "g_prizma_fx", "القوة من 0.5x إلى 2.0x خلال 2 ث\nوتعود عند الإفلات",
            "g_karadelik_name", "الثقب الأسود", "g_karadelik_tag", "مدفع الفراغ", "g_karadelik_desc", "شعاع بنواة سوداء يمتص\nالفتات إلى الماسورة", "g_karadelik_fx", "طاقة قصوى 6 ث وشحن 12 ث\nنقطة لكل 10 فتات",
            "g_midas_name", "ميداس", "g_midas_tag", "المسدس الذهبي", "g_midas_desc", "طلاء ذهبي منقوش\nسلاح للتميز", "g_midas_fx", "كل النقاط +25%\nالقص المثالي يمطر ذهبا +5");
    }

    static void More(string lang, params string[] kv)
    {
        var d = table[lang];
        for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
    }
}

/// <summary>Minimal Arabic shaper: picks the contextual presentation form of each letter,
/// builds lam-alef ligatures and reorders each line for right-to-left display while keeping
/// runs of Latin letters and digits in reading order.</summary>
public static class ArabicShaper
{
    // isolated, final, initial, medial (0 = form does not exist)
    static readonly Dictionary<char, int[]> forms = new Dictionary<char, int[]>
    {
        { 'ء', new[] { 0xFE80, 0, 0, 0 } },
        { 'آ', new[] { 0xFE81, 0xFE82, 0, 0 } }, { 'أ', new[] { 0xFE83, 0xFE84, 0, 0 } },
        { 'ؤ', new[] { 0xFE85, 0xFE86, 0, 0 } }, { 'إ', new[] { 0xFE87, 0xFE88, 0, 0 } },
        { 'ئ', new[] { 0xFE89, 0xFE8A, 0xFE8B, 0xFE8C } }, { 'ا', new[] { 0xFE8D, 0xFE8E, 0, 0 } },
        { 'ب', new[] { 0xFE8F, 0xFE90, 0xFE91, 0xFE92 } }, { 'ة', new[] { 0xFE93, 0xFE94, 0, 0 } },
        { 'ت', new[] { 0xFE95, 0xFE96, 0xFE97, 0xFE98 } }, { 'ث', new[] { 0xFE99, 0xFE9A, 0xFE9B, 0xFE9C } },
        { 'ج', new[] { 0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0 } }, { 'ح', new[] { 0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4 } },
        { 'خ', new[] { 0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8 } }, { 'د', new[] { 0xFEA9, 0xFEAA, 0, 0 } },
        { 'ذ', new[] { 0xFEAB, 0xFEAC, 0, 0 } }, { 'ر', new[] { 0xFEAD, 0xFEAE, 0, 0 } },
        { 'ز', new[] { 0xFEAF, 0xFEB0, 0, 0 } }, { 'س', new[] { 0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4 } },
        { 'ش', new[] { 0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8 } }, { 'ص', new[] { 0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC } },
        { 'ض', new[] { 0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0 } }, { 'ط', new[] { 0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4 } },
        { 'ظ', new[] { 0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8 } }, { 'ع', new[] { 0xFEC9, 0xFECA, 0xFECB, 0xFECC } },
        { 'غ', new[] { 0xFECD, 0xFECE, 0xFECF, 0xFED0 } }, { 'ف', new[] { 0xFED1, 0xFED2, 0xFED3, 0xFED4 } },
        { 'ق', new[] { 0xFED5, 0xFED6, 0xFED7, 0xFED8 } }, { 'ك', new[] { 0xFED9, 0xFEDA, 0xFEDB, 0xFEDC } },
        { 'ل', new[] { 0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0 } }, { 'م', new[] { 0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4 } },
        { 'ن', new[] { 0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8 } }, { 'ه', new[] { 0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC } },
        { 'و', new[] { 0xFEED, 0xFEEE, 0, 0 } }, { 'ى', new[] { 0xFEEF, 0xFEF0, 0, 0 } },
        { 'ي', new[] { 0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4 } },
    };

    static bool IsArabic(char c) => forms.ContainsKey(c);
    static bool JoinsForward(char c) => forms.TryGetValue(c, out var f) && f[2] != 0; // can connect to the next letter

    static int LamAlef(char alef, bool final)
    {
        switch (alef)
        {
            case 'آ': return final ? 0xFEF6 : 0xFEF5;
            case 'أ': return final ? 0xFEF8 : 0xFEF7;
            case 'إ': return final ? 0xFEFA : 0xFEF9;
            case 'ا': return final ? 0xFEFC : 0xFEFB;
        }
        return 0;
    }

    public static string Visual(string s)
    {
        var lines = s.Split('\n');
        for (int i = 0; i < lines.Length; i++) lines[i] = Reorder(ShapeLine(lines[i]));
        return string.Join("\n", lines);
    }

    static string ShapeLine(string s)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (!IsArabic(c)) { sb.Append(c); continue; }
            bool prevJoins = i > 0 && JoinsForward(s[i - 1]);
            char next = i + 1 < s.Length ? s[i + 1] : '\0';

            if (c == 'ل' && next != '\0')
            {
                int lig = LamAlef(next, prevJoins);
                if (lig != 0) { sb.Append((char)lig); i++; continue; }
            }

            var f = forms[c];
            bool nextIsLetter = next != '\0' && IsArabic(next);
            bool canJoinNext = f[2] != 0 && nextIsLetter;
            int code;
            if (prevJoins && canJoinNext) code = f[3];
            else if (prevJoins) code = f[1] != 0 ? f[1] : f[0];
            else if (canJoinNext) code = f[2];
            else code = f[0];
            sb.Append((char)code);
        }
        return sb.ToString();
    }

    static bool IsLtr(char c) =>
        (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '%' || c == '.' ||
        c == ':' || c == '/' || c == '+' || c == '-';

    /// <summary>Reverses the line for RTL display but keeps Latin/digit runs readable.</summary>
    static string Reorder(string s)
    {
        var runs = new List<string>();
        int i = 0;
        while (i < s.Length)
        {
            int j = i;
            bool ltr = IsLtr(s[i]);
            while (j < s.Length && IsLtr(s[j]) == ltr) j++;
            string run = s.Substring(i, j - i);
            if (!ltr)
            {
                var arr = run.ToCharArray();
                System.Array.Reverse(arr);
                for (int k = 0; k < arr.Length; k++)
                    arr[k] = arr[k] == '(' ? ')' : arr[k] == ')' ? '(' : arr[k];
                run = new string(arr);
            }
            runs.Add(run);
            i = j;
        }
        runs.Reverse();
        return string.Concat(runs);
    }
}
