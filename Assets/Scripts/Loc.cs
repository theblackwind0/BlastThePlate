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
            "help", "Tabancayı sürükle, bıraktığın yerde kalır\nAteş etmek için şekle dokun\nKalıba sığdır: ne kadar doldurursan o kadar puan",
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
            "help", "Drag the gun, it stays where you drop it\nTouch the shape to fire\nFit it in the hole: the more you fill, the more you score",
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
            "help", "Перетащи пушку — она останется там, где отпустишь\nКоснись фигуры, чтобы стрелять\nВставь в форму: чем больше заполнишь, тем больше очков",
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
            "help", "拖动激光枪，松手后它会停在原处\n点击图形即可射击\n把图形放进模具：填得越满，得分越高",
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
            "help", "बंदूक को खींचें, छोड़ने पर वह वहीं रहती है\nफायर करने के लिए आकृति को छुएं\nसाँचे में फिट करें: जितना भरेंगे, उतने अंक",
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
            "help", "اسحب المسدس وسيبقى حيث تتركه\nالمس الشكل لإطلاق الشعاع\nأدخله في القالب: كلما ملأت أكثر زادت النقاط",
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
