using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Builds every screen in code: menu, HUD, pause, level complete, game over, level
/// select and settings. All texts go through Loc (Turkish by default).</summary>
public partial class UIManager : MonoBehaviour
{
    const float RefW = 1080f;
    const float BottomBar = 250f;

    Game game;
    Canvas canvas;
    RectTransform root, safe;

    GameObject menu, hud, pause, complete, over, levels, settings;

    // menu
    Text menuPlay, menuCraft, menuBest;
    RectTransform title;

    // hud
    Text levelText, scoreText, livesText, fitText, feedbackText, bannerText, comboText, infoText, timerText, powerText;
    RectTransform dotsRow;
    readonly List<Image> dots = new List<Image>();
    public HoldButton moveL, moveR, rot, drop;

    // power button (top-left corner)
    Text powerValue, powerCaption;

    // complete / over
    Text compTitle, compScore, compAcc, overScore, overBest;
    readonly List<Image> stars = new List<Image>();

    // settings
    readonly List<Image> langButtons = new List<Image>();
    Text soundText, vibText;

    static readonly Color Accent = new Color(1f, 0.42f, 0.36f);
    static readonly Color Green = new Color(0.25f, 0.8f, 0.5f);
    static readonly Color Blue = new Color(0.3f, 0.55f, 0.95f);
    static readonly Color Purple = new Color(0.6f, 0.36f, 0.95f);
    static readonly Color CardInk = new Color(0.2f, 0.2f, 0.3f);

    public void Build(Game g)
    {
        game = g;
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        var cgo = new GameObject("Canvas");
        canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        cgo.AddComponent<GraphicRaycaster>();
        root = (RectTransform)cgo.transform;

        Rect sa = Screen.safeArea;
        safe = UIKit.Rect(root, "Safe",
            new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height),
            new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height));

        BuildHud();
        BuildMenu();
        BuildPause();
        BuildComplete();
        BuildOver();
        BuildLevels();
        BuildSettings();
        BuildShop();
        BuildIntro();
        HookServices();
        Loc.Changed += RefreshFonts;
    }

    readonly HashSet<Text> fixedFont = new HashSet<Text>();

    void RefreshFonts()
    {
        foreach (var t in root.GetComponentsInChildren<Text>(true))
            if (!fixedFont.Contains(t)) t.font = UIKit.Font;
    }

    public float BottomBarFraction()
    {
        float scale = Screen.width / RefW;
        return (BottomBar * scale + Screen.safeArea.yMin) / Screen.height;
    }

    public float TopBarFraction()
    {
        float scale = Screen.width / RefW;
        return (340f * scale + (Screen.height - Screen.safeArea.yMax)) / Screen.height;
    }

    GameObject Panel(string name, bool dim)
    {
        var rt = UIKit.Rect(dim ? root : safe, name, Vector2.zero, Vector2.one);
        if (dim)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.05f, 0.04f, 0.12f, 0.6f);
            img.raycastTarget = true;
        }
        rt.gameObject.SetActive(false);
        return rt.gameObject;
    }

    RectTransform Card(Transform parent, float height)
    {
        var card = UIKit.Box(parent, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, height));
        var sh = UIKit.Img(card, UIKit.Rounded, new Color(0, 0, 0, 0.3f), true);
        sh.rectTransform.offsetMin = new Vector2(0, -18); sh.rectTransform.offsetMax = new Vector2(0, -18);
        UIKit.Img(card, UIKit.Rounded, new Color(1f, 1f, 1f, 0.97f), true);
        return card;
    }

    Text CardText(RectTransform card, string s, int size, Color c, float y, float h = 120)
    {
        var rt = UIKit.Box(card, "T", new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(800, h));
        var t = UIKit.Label(rt, s, size, c);
        t.GetComponent<Shadow>().enabled = false;
        return t;
    }

    /// <summary>A button whose label is bound to a translation key.</summary>
    UnityEngine.UI.Button LButton(Transform parent, string key, Color color, Vector2 anchor, Vector2 pos, Vector2 size,
        System.Action onClick, int fontSize = 58)
    {
        var b = UIKit.Button(parent, key, color, anchor, pos, size, onClick, fontSize);
        Loc.Bind(b.GetComponentInChildren<Text>(), key);
        return b;
    }

    // ---------------- MENU ----------------
    void BuildMenu()
    {
        menu = Panel("Menu", false);
        var m = menu.transform;
        // hypercasual logo: a spinning sunburst, a chunky gradient "BLAST" with a thick outline
        // and "THE PLATE" on a tilted ribbon, with twinkling sparkles
        var burstRt = UIKit.Box(m, "Burst", new Vector2(0.5f, 0.72f), new Vector2(0, 40), new Vector2(980, 980));
        logoBurst = burstRt;
        UIKit.Img(burstRt, GunArt.Burst, new Color(1f, 1f, 1f, 0.22f)).raycastTarget = false;
        title = UIKit.Box(m, "Title", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1000, 420));
        var t1 = UIKit.Label(title, "BLAST", 215, Color.white);
        t1.rectTransform.offsetMin = new Vector2(0, 110); t1.rectTransform.offsetMax = new Vector2(0, 110);
        t1.rectTransform.localRotation = Quaternion.Euler(0, 0, 4f);
        StyleLogoText(t1, new Color(1f, 0.96f, 0.45f), new Color(1f, 0.48f, 0.12f), new Color(0.28f, 0.06f, 0.32f), 9f, 18f);
        var ribbon = UIKit.Box(title, "Ribbon", new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(700, 140));
        ribbon.localRotation = Quaternion.Euler(0, 0, -3f);
        var rsh = UIKit.Img(ribbon, UIKit.Rounded, new Color(0.28f, 0.06f, 0.32f, 0.9f), true);
        rsh.rectTransform.offsetMin = new Vector2(0, -14); rsh.rectTransform.offsetMax = new Vector2(0, -14);
        UIKit.Img(ribbon, UIKit.Rounded, new Color(0.98f, 0.32f, 0.55f), true);
        var shine = UIKit.Img(ribbon, UIKit.Rounded, new Color(1f, 1f, 1f, 0.22f), true);
        shine.rectTransform.anchorMin = new Vector2(0, 0.55f);
        shine.rectTransform.offsetMin = new Vector2(16, 0); shine.rectTransform.offsetMax = new Vector2(-16, -10);
        var t2 = UIKit.Label(ribbon, "THE PLATE", 96, Color.white);
        StyleLogoText(t2, Color.white, new Color(1f, 0.9f, 0.95f), new Color(0.35f, 0.05f, 0.25f), 5f, 8f);
        logoSparkles.Clear();
        Vector2[] sp = { new Vector2(-430, 210), new Vector2(420, 250), new Vector2(380, -130), new Vector2(-390, -150) };
        for (int i = 0; i < sp.Length; i++)
        {
            var st = UIKit.Box(title, "Sparkle", new Vector2(0.5f, 0.5f), sp[i], new Vector2(70 - i * 8, 70 - i * 8));
            UIKit.Img(st, UIKit.Icon(UIIcon.Star), new Color(1f, 0.95f, 0.55f));
            logoSparkles.Add(st);
        }

        // header: gold on the left, player level with its XP bar on the right
        menuGold = GoldPill(m, new Vector2(0f, 1f), new Vector2(175, -90), new Vector2(300, 96), 50);
        Tappable((RectTransform)menuGold.transform.parent.parent, ShowGoldShop); // gold packs
        // player level: a big star badge with the level number, a caption, a thick XP bar and
        // the XP numbers under the bar (nothing is drawn on top of anything else)
        var lvRt = UIKit.Box(m, "PlayerLevel", new Vector2(1f, 1f), new Vector2(-265, -90), new Vector2(500, 150));
        UIKit.Img(lvRt, UIKit.Rounded, new Color(0, 0, 0, 0.32f), true);
        Tappable(lvRt, ShowProfile); // player + level details
        var lvIcon = UIKit.Box(lvRt, "Badge", new Vector2(0f, 0.5f), new Vector2(72, 0), new Vector2(124, 124));
        UIKit.Img(lvIcon, GunArt.Xp, Color.white);
        var lvNum = UIKit.Rect(lvIcon, "Num", Vector2.zero, Vector2.one, new Vector2(0, -6), new Vector2(0, -6));
        menuPLevel = UIKit.Label(lvNum, "1", 46, Color.white);
        menuPLevel.GetComponent<Shadow>().effectDistance = new Vector2(0, -3);
        menuPLevel.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.25f, 0.5f, 0.9f);
        var cap = UIKit.Rect(lvRt, "Caption", new Vector2(0, 0.66f), new Vector2(1, 0.96f), new Vector2(146, 0), new Vector2(-16, 0));
        Loc.Bind(UIKit.Label(cap, "", 30, Color.white, TextAnchor.MiddleLeft), "player_level");
        var bar = UIKit.Rect(lvRt, "XpBar", new Vector2(0, 0.36f), new Vector2(1, 0.62f), new Vector2(146, 0), new Vector2(-18, 0));
        menuXpFill = XpBar(bar, out var inBar);
        inBar.gameObject.SetActive(false);
        var xpRt = UIKit.Rect(lvRt, "XpText", new Vector2(0, 0.04f), new Vector2(1, 0.34f), new Vector2(146, 0), new Vector2(-16, 0));
        menuXpText = UIKit.Label(xpRt, "", 26, new Color(0.8f, 0.92f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);

        // two game modes side by side: Blast (free carving) and Craft (the beam traces the outline)
        blastCard = ModeCard(m, true, new Vector2(-255, 60), () => game.OnPlay(Game.PlayMode.Blast));
        craftCard = ModeCard(m, false, new Vector2(255, 60), () => game.OnPlay(Game.PlayMode.Craft));

        var market = LButton(m, "market", new Color(1f, 0.68f, 0.18f), new Vector2(0.5f, 0.4f), new Vector2(-255, -195), new Vector2(490, 140), () => game.OnMarket(), 50);
        AddButtonIcon(market, GunArt.Coin);
        var inv = LButton(m, "inventory", new Color(0.2f, 0.72f, 0.78f), new Vector2(0.5f, 0.4f), new Vector2(255, -195), new Vector2(490, 140), () => game.OnInventory(), 50);
        AddButtonIcon(inv, GunArt.Icon(0));
        LButton(m, "levels", Blue, new Vector2(0.5f, 0.4f), new Vector2(-255, -355), new Vector2(490, 120), () => game.OnLevels(Game.PlayMode.Blast), 46);
        LButton(m, "settings", Purple, new Vector2(0.5f, 0.4f), new Vector2(255, -355), new Vector2(490, 120), () => game.OnSettings(), 46);
        // global leaderboard (Firestore): the button also shows the player's best score
        var lb = LButton(m, "leaderboard", new Color(0.95f, 0.75f, 0.2f), new Vector2(0.5f, 0.4f), new Vector2(0, -505), new Vector2(1000, 120), ShowLeaderboard, 46);
        AddButtonIcon(lb, UIKit.Icon(UIIcon.Star));
        var lbt = lb.GetComponentInChildren<Text>();
        lbt.alignment = TextAnchor.MiddleLeft; lbt.rectTransform.offsetMin = new Vector2(130, 0);
        var bestRt = UIKit.Rect(lb.transform, "Best", Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(-36, 0));
        menuBest = UIKit.Label(bestRt, "", 36, new Color(1f, 1f, 1f, 0.95f), TextAnchor.MiddleRight);

        var help = UIKit.Box(m, "Help", new Vector2(0.5f, 0.07f), Vector2.zero, new Vector2(1000, 200));
        Loc.Bind(UIKit.Label(help, "", 32, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, FontStyle.Normal), "help");
        if (Game.AdminBuild)
        {
            var adm = UIKit.Box(m, "Admin", new Vector2(0f, 1f), new Vector2(175, -165), new Vector2(220, 50));
            UIKit.Label(adm, "ADMIN", 36, new Color(1f, 0.85f, 0.3f));
            // test helpers: free gold and player levels to try the market
            UIKit.Button(m, "+5000", new Color(0.85f, 0.6f, 0.1f, 0.9f), new Vector2(0f, 1f), new Vector2(110, -225), new Vector2(170, 62), () => game.OnAdminGold(), 30);
            UIKit.Button(m, "+1 LV", new Color(0.3f, 0.55f, 0.95f, 0.9f), new Vector2(0f, 1f), new Vector2(290, -225), new Vector2(170, 62), () => game.OnAdminXp(), 30);
        }
    }

    RectTransform logoBurst;
    readonly List<RectTransform> logoSparkles = new List<RectTransform>();

    /// <summary>Chunky logo lettering: vertical colour gradient, thick outline, deep drop shadow.</summary>
    static void StyleLogoText(Text t, Color top, Color bottom, Color outline, float thick, float drop)
    {
        var old = t.GetComponent<Shadow>();
        if (old != null) Object.DestroyImmediate(old);
        var g = t.gameObject.AddComponent<VertexGradient>();
        g.top = top; g.bottom = bottom;
        var o1 = t.gameObject.AddComponent<Outline>();
        o1.effectColor = outline; o1.effectDistance = new Vector2(thick, -thick);
        var o2 = t.gameObject.AddComponent<Outline>();
        o2.effectColor = outline; o2.effectDistance = new Vector2(thick * 0.6f, thick * 0.6f);
        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(outline.r * 0.6f, outline.g * 0.6f, outline.b * 0.6f, 0.9f);
        sh.effectDistance = new Vector2(0, -drop);
    }

    Text menuGold, menuPLevel, menuXpText;
    RectTransform menuXpFill;
    ModeCardRefs blastCard, craftCard;

    class ModeCardRefs { public Text level, gun; public RectTransform root; }

    /// <summary>A big tappable card for one game mode: name, level, equipped gun.</summary>
    ModeCardRefs ModeCard(Transform parent, bool blast, Vector2 pos, System.Action onClick)
    {
        Color col = blast ? Accent : Green;
        var rt = UIKit.Box(parent, blast ? "BlastCard" : "CraftCard", new Vector2(0.5f, 0.4f), pos, new Vector2(490, 320));
        var sh = UIKit.Img(rt, UIKit.Rounded, new Color(0, 0, 0, 0.28f), true);
        sh.rectTransform.offsetMin = new Vector2(0, -16); sh.rectTransform.offsetMax = new Vector2(0, -16);
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = UIKit.Rounded; bg.type = Image.Type.Sliced; bg.color = col;
        var hi = UIKit.Img(rt, UIKit.Rounded, new Color(1, 1, 1, 0.16f), true);
        hi.rectTransform.anchorMin = new Vector2(0, 0.55f);
        hi.rectTransform.offsetMin = new Vector2(10, 0); hi.rectTransform.offsetMax = new Vector2(-10, -10);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.onClick.AddListener(() => onClick());
        rt.gameObject.AddComponent<PressScale>();
        var ic = UIKit.Box(rt, "Icon", new Vector2(1f, 1f), new Vector2(-70, -70), new Vector2(110, 110));
        var icImg = UIKit.Img(ic, blast ? UIKit.Icon(UIIcon.Star) : UIKit.Icon(UIIcon.Morph), new Color(1, 1, 1, 0.35f));
        icImg.preserveAspect = true;
        var name = UIKit.Rect(rt, "Name", new Vector2(0, 0.5f), new Vector2(1, 0.95f), new Vector2(30, 0), new Vector2(-20, 0));
        Loc.Bind(UIKit.Label(name, "", 78, Color.white, TextAnchor.MiddleLeft), blast ? "blast_title" : "craft_title");
        var lv = UIKit.Rect(rt, "Level", new Vector2(0, 0.28f), new Vector2(1, 0.52f), new Vector2(32, 0), new Vector2(-20, 0));
        var refs = new ModeCardRefs { root = rt };
        refs.level = UIKit.Label(lv, "", 42, Color.white, TextAnchor.MiddleLeft);
        var gn = UIKit.Rect(rt, "Gun", new Vector2(0, 0.05f), new Vector2(1, 0.27f), new Vector2(32, 0), new Vector2(-20, 0));
        refs.gun = UIKit.Label(gn, "", 32, new Color(1, 1, 1, 0.9f), TextAnchor.MiddleLeft, FontStyle.Normal);
        return refs;
    }

    static void AddButtonIcon(Button b, Sprite s)
    {
        var rt = UIKit.Box(b.transform, "Icon", new Vector2(0f, 0.5f), new Vector2(62, 0), new Vector2(76, 76));
        UIKit.Img(rt, s, Color.white).preserveAspect = true;
        var t = b.GetComponentInChildren<Text>();
        t.rectTransform.offsetMin = new Vector2(70, 0);
    }

    /// <summary>A dark pill with a coin and an amount.</summary>
    Text GoldPill(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize)
    {
        var rt = UIKit.Box(parent, "Gold", anchor, pos, size);
        UIKit.Img(rt, UIKit.Rounded, new Color(0, 0, 0, 0.3f), true);
        var ic = UIKit.Box(rt, "Coin", new Vector2(0f, 0.5f), new Vector2(size.y * 0.5f + 4, 0), new Vector2(size.y * 0.72f, size.y * 0.72f));
        UIKit.Img(ic, GunArt.Coin, Color.white);
        var t = UIKit.Rect(rt, "Amount", Vector2.zero, Vector2.one, new Vector2(size.y + 6, 0), new Vector2(-16, 0));
        return UIKit.Label(t, "0", fontSize, new Color(1f, 0.9f, 0.45f), TextAnchor.MiddleLeft);
    }

    /// <summary>A thin rounded progress bar; returns the fill rect (set anchorMax.x).</summary>
    static RectTransform XpBar(RectTransform bar, out Text label)
    {
        UIKit.Img(bar, UIKit.Rounded, new Color(0, 0, 0, 0.35f), true);
        var fill = UIKit.Rect(bar, "Fill", Vector2.zero, new Vector2(0.3f, 1f), new Vector2(3, 3), new Vector2(-3, -3));
        var img = fill.gameObject.AddComponent<Image>();
        img.sprite = UIKit.Rounded; img.type = Image.Type.Sliced; img.color = new Color(0.45f, 0.85f, 1f); img.raycastTarget = false;
        var lt = UIKit.Rect(bar, "Label", Vector2.zero, Vector2.one);
        label = UIKit.Label(lt, "", 20, Color.white);
        label.GetComponent<Shadow>().enabled = false;
        return fill;
    }

    static void SetBar(RectTransform fill, float k) => fill.anchorMax = new Vector2(Mathf.Clamp(k, 0.04f, 1f), 1f);

    int menuLevel = 1, menuBestScore;

    public void ShowMenu(int level, int craftLevel, int best)
    {
        HideAll();
        menu.SetActive(true);
        menuLevel = level; menuBestScore = best; menuCraftLevel = craftLevel;
        blastCard.level.text = Loc.T("mode_lv", level);
        craftCard.level.text = Loc.T("mode_lv", craftLevel);
        blastCard.gun.text = GunName(Progress.Equipped(false));
        craftCard.gun.text = GunName(Progress.Equipped(true));
        menuBest.text = best > 0 ? Loc.T("best", best) : "";
        menuGold.text = Progress.Gold.ToString();
        int pl = Progress.Level;
        menuPLevel.text = pl.ToString();
        SetBar(menuXpFill, (float)Progress.Xp / Progress.XpNeed(pl));
        menuXpText.text = Loc.T("xp_line", Progress.Xp, Progress.XpNeed(pl));
        StartCoroutine(UIKit.PopIn(title, 0.5f));
        StartCoroutine(UIKit.PopIn(blastCard.root, 0.4f, 0.1f));
        StartCoroutine(UIKit.PopIn(craftCard.root, 0.4f, 0.18f));
        // while the menu is up, build the market and pilot art in the background
        GunArt.WarmUp(Cosmetics.CharEquipped, Cosmetics.OutfitEquipped);
    }

    public static string GunName(int i) => Loc.T("g_" + Guns.Get(i).key + "_name");

    // ---------------- HUD ----------------
    void BuildHud()
    {
        hud = Panel("HUD", false);
        var h = hud.transform;

        var lv = UIKit.Box(h, "Level", new Vector2(0f, 1f), new Vector2(160, -70), new Vector2(300, 80));
        levelText = UIKit.Label(lv, "", 44, Color.white);
        var sc = UIKit.Box(h, "Score", new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(500, 120));
        scoreText = UIKit.Label(sc, "0", 96, Color.white);
        var li = UIKit.Box(h, "Lives", new Vector2(1f, 1f), new Vector2(-250, -70), new Vector2(240, 80));
        livesText = UIKit.Label(li, "", 56, new Color(1f, 0.35f, 0.4f));

        var pauseRt = UIKit.Box(h, "Pause", new Vector2(1f, 1f), new Vector2(-75, -70), new Vector2(110, 110));
        var pimg = pauseRt.gameObject.AddComponent<Image>();
        pimg.sprite = UIKit.Rounded; pimg.type = Image.Type.Sliced; pimg.color = new Color(0, 0, 0, 0.25f);
        var pb = pauseRt.gameObject.AddComponent<Button>();
        pb.onClick.AddListener(() => game.OnPause());
        var pic = UIKit.Img(pauseRt, UIKit.Icon(UIIcon.Pause), Color.white);
        pic.rectTransform.offsetMin = new Vector2(22, 22); pic.rectTransform.offsetMax = new Vector2(-22, -22);

        // beam power: a small tap-to-cycle label in the top-left corner
        var pwr = UIKit.Box(h, "PowerButton", new Vector2(0f, 1f), new Vector2(110, -170), new Vector2(180, 96));
        var pwrBg = pwr.gameObject.AddComponent<Image>();
        pwrBg.sprite = UIKit.Rounded; pwrBg.type = Image.Type.Sliced; pwrBg.color = new Color(0, 0, 0, 0.22f);
        var pwrBtn = pwr.gameObject.AddComponent<Button>();
        pwrBtn.targetGraphic = pwrBg;
        pwrBtn.onClick.AddListener(() => game.OnCyclePower());
        pwr.gameObject.AddComponent<PressScale>();
        var capRt = UIKit.Rect(pwr, "Caption", new Vector2(0, 0.62f), new Vector2(1, 1));
        powerCaption = UIKit.Label(capRt, "", 24, new Color(0.85f, 0.85f, 0.9f), TextAnchor.MiddleCenter, FontStyle.Bold);
        powerCaption.GetComponent<Shadow>().enabled = false;
        var valRt = UIKit.Rect(pwr, "Value", new Vector2(0, 0), new Vector2(1, 0.68f));
        powerValue = UIKit.Label(valRt, "1.0x", 50, new Color(0.78f, 0.78f, 0.82f), TextAnchor.MiddleCenter, FontStyle.Bold);

        // gold earned in this level: a small pill under the lives, out of the play area
        hudGold = GoldPill(h, new Vector2(1f, 1f), new Vector2(-140, -170), new Vector2(230, 72), 38);
        hudGold.transform.parent.parent.GetComponentInChildren<Image>().color = new Color(0, 0, 0, 0.2f);

        dotsRow = UIKit.Box(h, "Dots", new Vector2(0.5f, 1f), new Vector2(0, -175), new Vector2(620, 40));

        var combo = UIKit.Box(h, "Combo", new Vector2(0.5f, 1f), new Vector2(0, -240), new Vector2(600, 70));
        comboText = UIKit.Label(combo, "", 46, new Color(1f, 0.92f, 0.45f));

        var info = UIKit.Box(h, "Info", new Vector2(0.5f, 1f), new Vector2(0, -300), new Vector2(800, 60));
        infoText = UIKit.Label(info, "", 36, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Normal);

        var fit = UIKit.Box(h, "Fit", new Vector2(0.5f, 0f), new Vector2(0, 600), new Vector2(400, 80));
        fitText = UIKit.Label(fit, "", 52, Color.white);

        var fb = UIKit.Box(h, "Feedback", new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1000, 200));
        feedbackText = UIKit.Label(fb, "", 110, Color.white);
        feedbackText.gameObject.SetActive(false);

        var bn = UIKit.Box(h, "Banner", new Vector2(0.5f, 0.6f), new Vector2(0, 0), new Vector2(1000, 200));
        bannerText = UIKit.Label(bn, "", 120, Color.white);
        bannerText.gameObject.SetActive(false);

        // bottom controls: the piece always falls straight onto its hole, so only DROP is shown
        var bar = UIKit.Rect(h, "Bar", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, BottomBar));
        float w = 160f, size = 150;
        Color c1 = new Color(0.22f, 0.24f, 0.38f, 0.9f);
        moveL = UIKit.IconButton(bar, UIIcon.Left, c1, new Vector2(0, 0.5f), new Vector2(w * 0.5f + 10, 0), new Vector2(size, size));
        moveR = UIKit.IconButton(bar, UIIcon.Right, c1, new Vector2(0, 0.5f), new Vector2(w * 1.5f + 10, 0), new Vector2(size, size));
        rot = UIKit.IconButton(bar, UIIcon.RotLeft, c1, new Vector2(1, 0.5f), new Vector2(-w * 1.5f - 10, 0), new Vector2(size, size));
        drop = UIKit.IconButton(bar, UIIcon.Drop, Accent, new Vector2(1, 0.5f), new Vector2(-w * 0.5f - 10, 0), new Vector2(size, size));
        moveL.gameObject.SetActive(false);
        moveR.gameObject.SetActive(false);
        rot.gameObject.SetActive(false);
        var pw = UIKit.Box(h, "Power", new Vector2(0.5f, 0f), new Vector2(0, BottomBar + 40), new Vector2(600, 70));
        powerText = UIKit.Label(pw, "", 44, new Color(1f, 0.9f, 0.4f));
    }

    static string Fx(float v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x";

    /// <param name="state">0 = normal, 1 = overdrive firing, 2 = overdrive recharging</param>
    float lastPowerValue = -1f; int lastPowerState = -1; string lastPowerLang;

    public void SetPowerLabel(float value, int state)
    {
        // called every frame: only touch the texts when something changed (avoids canvas rebuilds)
        if (Mathf.Abs(value - lastPowerValue) < 0.05f && state == lastPowerState && lastPowerLang == Loc.Lang) return;
        lastPowerValue = value; lastPowerState = state; lastPowerLang = Loc.Lang;
        powerValue.text = Fx(value);
        powerValue.color = state == 1 ? new Color(1f, 0.45f, 0.8f) : state == 2 ? new Color(0.6f, 0.6f, 0.66f, 0.7f)
            : value >= 2f ? new Color(1f, 0.75f, 0.9f) : new Color(0.78f, 0.78f, 0.82f);
        powerCaption.text = state == 2 ? Loc.T("recharge") : Loc.T("power");
    }

    public void SetTimer(string s, bool urgent = false)
    {
        if (timerText == null)
        {
            var rt = UIKit.Box(hud.transform, "Timer", new Vector2(0.5f, 1f), new Vector2(0, -178), new Vector2(700, 70));
            timerText = UIKit.Label(rt, "", 52, Color.white);
        }
        timerText.text = s;
        timerText.color = urgent ? new Color(1f, 0.4f, 0.4f) : Color.white;
        float pulse = urgent ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 1f;
        timerText.transform.localScale = Vector3.one * pulse;
    }

    Text hudGold;

    /// <summary>Live gold of the running level (an estimate until the level ends).</summary>
    public void SetLiveGold(int gold, int levelScore)
    {
        if (hudGold != null) hudGold.text = "+" + gold;
    }

    public void SetInfo(string s)
    {
        if (infoText != null) infoText.text = s;
    }

    string powerStr = "", hintStr = "";

    public void SetPower(int power)
    {
        powerStr = power >= 2 ? Loc.T("overdrive") : "";
        powerText.text = powerStr != "" ? powerStr : hintStr;
    }

    public void SetHint(string s)
    {
        hintStr = s;
        powerText.text = powerStr != "" ? powerStr : hintStr;
    }

    public void ShowHud()
    {
        HideAll();
        hud.SetActive(true);
    }

    public void SetupDots(int count)
    {
        foreach (var d in dots) Destroy(d.transform.parent.gameObject);
        dots.Clear();
        float spacing = Mathf.Min(52f, 600f / Mathf.Max(1, count));
        for (int i = 0; i < count; i++)
        {
            var rt = UIKit.Box(dotsRow, "Dot", new Vector2(0.5f, 0.5f),
                new Vector2((i - (count - 1) * 0.5f) * spacing, 0), new Vector2(spacing * 0.62f, spacing * 0.62f));
            var img = UIKit.Img(rt, UIKit.Circle, new Color(1, 1, 1, 0.3f));
            dots.Add(img);
        }
    }

    public void MarkDot(int index, float iou, bool pass)
    {
        if (index < 0 || index >= dots.Count) return;
        dots[index].color = pass ? Color.Lerp(new Color(1f, 0.85f, 0.3f), Green, iou) : new Color(1f, 0.3f, 0.35f);
        StartCoroutine(UIKit.PopIn(dots[index].transform.parent, 0.3f));
    }

    public void UpdateHud(int level, int score, int lives, int combo)
    {
        levelText.text = Loc.T("lv", level);
        scoreText.text = score.ToString();
        livesText.text = new string('♥', Mathf.Max(0, lives));
        comboText.text = combo >= 2 ? Loc.T("combo", combo) : "";
    }

    /// <param name="state">0 = fits, 1 = tight fit (-20%), 2 = overflow</param>
    int lastFitCut = -1;

    public void SetFit(bool visible, float fit, int state, float plateTopScreenY, int cutPct = 20)
    {
        if (fitText.gameObject.activeSelf != visible) fitText.gameObject.SetActive(visible);
        if (!visible) { lastFitPct = -1; return; }
        int pct = Mathf.RoundToInt(fit * 100);
        if (pct == lastFitPct && state == lastFitState && cutPct == lastFitCut && Mathf.Abs(plateTopScreenY - lastFitY) < 0.5f) return;
        lastFitPct = pct; lastFitState = state; lastFitY = plateTopScreenY; lastFitCut = cutPct;
        if (state == 2)
        {
            fitText.text = Loc.T("overflow");
            fitText.color = new Color(1f, 0.35f, 0.35f);
        }
        else if (state == 1)
        {
            fitText.text = Loc.T("tight_n", pct, cutPct);
            fitText.color = new Color(1f, 0.68f, 0.25f);
        }
        else
        {
            fitText.text = Loc.T("fits", pct);
            fitText.color = Color.Lerp(new Color(1f, 0.95f, 0.6f), new Color(0.5f, 1f, 0.6f), Mathf.InverseLerp(0.3f, 0.9f, fit));
        }
        var rt = (RectTransform)fitText.transform.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)hud.transform,
            new Vector2(Screen.width * 0.5f, plateTopScreenY), null, out var local);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = local + new Vector2(0, 55);
    }

    int lastFitPct = -1, lastFitState = -1;
    float lastFitY = -1f;

    public void Feedback(string text, Color color)
    {
        StartCoroutine(FeedbackRoutine(feedbackText, text, color, 0.9f));
    }

    public void Banner(string text)
    {
        StartCoroutine(FeedbackRoutine(bannerText, text, Color.white, 1.1f));
    }

    IEnumerator FeedbackRoutine(Text t, string text, Color color, float dur)
    {
        t.gameObject.SetActive(true);
        t.text = text;
        float e = 0;
        var rt = t.rectTransform;
        while (e < dur)
        {
            e += Time.unscaledDeltaTime;
            float k = e / dur;
            float s = k < 0.25f ? Ease.OutBack(k / 0.25f) : 1f + (k - 0.25f) * 0.1f;
            rt.localScale = Vector3.one * s;
            color.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            t.color = color;
            yield return null;
        }
        if (t.text == text) t.gameObject.SetActive(false);
    }

    // ---------------- energy bar, flash, tutorial ----------------
    RectTransform energyRoot, energyFill;
    Image energyFillImg;
    Image flashImg;
    RectTransform tutRoot;
    Image tutDot, tutRing;
    Text tutText;

    public void SetEnergy(float e, bool active, bool heat = false)
    {
        if (energyRoot == null)
        {
            energyRoot = UIKit.Box(hud.transform, "Energy", new Vector2(0.5f, 0f), new Vector2(0, BottomBar + 100), new Vector2(380, 26));
            UIKit.Img(energyRoot, UIKit.Rounded, new Color(0, 0, 0, 0.35f), true);
            energyFill = UIKit.Rect(energyRoot, "Fill", new Vector2(0, 0), new Vector2(1, 1), new Vector2(4, 4), new Vector2(-4, -4));
            energyFillImg = energyFill.gameObject.AddComponent<Image>();
            energyFillImg.sprite = UIKit.Rounded; energyFillImg.type = Image.Type.Sliced; energyFillImg.raycastTarget = false;
        }
        bool show = active || e < 0.999f;
        energyRoot.gameObject.SetActive(show);
        if (!show) return;
        energyFill.anchorMax = new Vector2(Mathf.Clamp01(e), 1f);
        energyFillImg.color = heat
            ? (active ? new Color(1f, 0.45f, 0.1f) : e < 0.02f ? new Color(0.6f, 0.3f, 0.25f) : new Color(1f, 0.7f, 0.3f))
            : active ? new Color(1f, 0.4f, 0.75f) : e < 0.02f ? new Color(0.6f, 0.6f, 0.7f) : new Color(0.35f, 0.95f, 1f);
    }

    public void Flash(Color c)
    {
        if (flashImg == null)
        {
            var rt = UIKit.Rect(root, "Flash", Vector2.zero, Vector2.one);
            flashImg = rt.gameObject.AddComponent<Image>();
            flashImg.raycastTarget = false;
        }
        flashImg.transform.SetAsLastSibling();
        StartCoroutine(FlashRoutine(c));
    }

    IEnumerator FlashRoutine(Color c)
    {
        float e = 0, dur = 0.35f;
        flashImg.gameObject.SetActive(true);
        while (e < dur)
        {
            e += Time.unscaledDeltaTime;
            flashImg.color = new Color(c.r, c.g, c.b, c.a * (1f - e / dur));
            yield return null;
        }
        flashImg.gameObject.SetActive(false);
    }

    public void SetTutorial(bool on, Vector2 screenPos, bool pressed, string text)
    {
        if (tutRoot == null)
        {
            if (!on) return;
            tutRoot = UIKit.Box(hud.transform, "Tutorial", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 140));
            tutRing = UIKit.Img(tutRoot, UIKit.Circle, new Color(1, 1, 1, 0.35f));
            var dotRt = UIKit.Box(tutRoot, "Dot", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            tutDot = UIKit.Img(dotRt, UIKit.Circle, new Color(1, 1, 1, 0.9f));
            var tr = UIKit.Box(tutRoot, "Label", new Vector2(0.5f, 0f), new Vector2(0, -60), new Vector2(900, 70));
            tutText = UIKit.Label(tr, "", 44, Color.white);
        }
        tutRoot.gameObject.SetActive(on);
        if (!on) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)hud.transform, screenPos, null, out var local);
        tutRoot.anchoredPosition = local;
        float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f);
        tutRing.transform.localScale = Vector3.one * (pressed ? 0.75f : pulse);
        tutDot.transform.localScale = Vector3.one * (pressed ? 0.8f : 1f);
        tutText.text = text;
    }

    public void Popup(string text, Vector3 world, Color color)
    {
        var cam = Camera.main;
        Vector2 sp = cam.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var local);
        var rt = UIKit.Box(root, "Popup", new Vector2(0.5f, 0.5f), local, new Vector2(700, 200));
        var t = UIKit.Label(rt, text, 66, color);
        StartCoroutine(PopupRoutine(rt, t, color));
    }

    IEnumerator PopupRoutine(RectTransform rt, Text t, Color color)
    {
        float e = 0, dur = 1.1f;
        Vector2 start = rt.anchoredPosition;
        while (e < dur)
        {
            e += Time.unscaledDeltaTime;
            float k = e / dur;
            rt.anchoredPosition = start + new Vector2(0, Ease.OutCubic(k) * 260);
            rt.localScale = Vector3.one * (k < 0.2f ? Ease.OutBack(k / 0.2f) : 1f);
            color.a = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
            t.color = color;
            yield return null;
        }
        Destroy(rt.gameObject);
    }

    // ---------------- PAUSE ----------------
    void BuildPause()
    {
        pause = Panel("Pause", true);
        var card = Card(pause.transform, 640);
        Loc.Bind(CardText(card, "", 90, CardInk, -110), "paused");
        LButton(card, "resume", Green, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(560, 150), () => game.OnResume());
        LButton(card, "menu", Blue, new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(560, 150), () => game.OnMenu());
    }

    public void ShowPause(bool on)
    {
        pause.SetActive(on);
        if (on) StartCoroutine(UIKit.PopIn(pause.transform.GetChild(0)));
    }

    // ---------------- LEVEL COMPLETE ----------------
    void BuildComplete()
    {
        complete = Panel("Complete", true);
        var card = Card(complete.transform, 1260);
        compTitle = CardText(card, "", 80, CardInk, -150, 220);
        for (int i = 0; i < 3; i++)
        {
            var rt = UIKit.Box(card, "Star", new Vector2(0.5f, 1f), new Vector2((i - 1) * 190, i == 1 ? -370 : -390),
                i == 1 ? new Vector2(190, 190) : new Vector2(160, 160));
            stars.Add(UIKit.Img(rt, UIKit.Icon(UIIcon.Star), Color.white));
        }
        compScore = CardText(card, "", 60, new Color(0.25f, 0.25f, 0.35f), -540);
        compAcc = CardText(card, "", 44, new Color(0.4f, 0.4f, 0.5f), -615);
        compReward = RewardBlock(card, -675);
        LButton(card, "next", Green, new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(560, 150), () => game.OnNext());
        LButton(card, "menu", Blue, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(560, 120), () => game.OnMenu(), 50);
    }

    /// <summary>What a finished level paid out.</summary>
    public class Rewards
    {
        public int gold, xp, levelsGained, levelBefore, level, xpNow, xpNeed, totalGold;
    }

    class RewardRefs { public Text gold, xp, level, up, xpText; public RectTransform fill, root; }
    RewardRefs compReward, overReward;

    /// <summary>End-of-level summary rows: +gold, +XP and the player level bar.</summary>
    RewardRefs RewardBlock(RectTransform card, float y)
    {
        var r = new RewardRefs();
        r.root = UIKit.Box(card, "Rewards", new Vector2(0.5f, 1f), new Vector2(0, y - 110), new Vector2(760, 220));
        UIKit.Img(r.root, UIKit.Rounded, new Color(0.2f, 0.22f, 0.4f, 0.08f), true);
        var gIcon = UIKit.Box(r.root, "Coin", new Vector2(0f, 1f), new Vector2(70, -50), new Vector2(64, 64));
        UIKit.Img(gIcon, GunArt.Coin, Color.white);
        var gt = UIKit.Rect(r.root, "Gold", new Vector2(0, 0.55f), new Vector2(0.5f, 1f), new Vector2(115, 0), Vector2.zero);
        r.gold = UIKit.Label(gt, "", 46, new Color(0.85f, 0.55f, 0.05f), TextAnchor.MiddleLeft);
        r.gold.GetComponent<Shadow>().enabled = false;
        var xIcon = UIKit.Box(r.root, "Xp", new Vector2(0.5f, 1f), new Vector2(50, -50), new Vector2(60, 60));
        UIKit.Img(xIcon, GunArt.Xp, Color.white);
        var xt = UIKit.Rect(r.root, "XpT", new Vector2(0.5f, 0.55f), new Vector2(1f, 1f), new Vector2(95, 0), Vector2.zero);
        r.xp = UIKit.Label(xt, "", 46, new Color(0.2f, 0.5f, 0.9f), TextAnchor.MiddleLeft);
        r.xp.GetComponent<Shadow>().enabled = false;
        var lt = UIKit.Rect(r.root, "Lv", new Vector2(0, 0.28f), new Vector2(1, 0.55f), new Vector2(30, 0), new Vector2(-30, 0));
        r.level = UIKit.Label(lt, "", 36, CardInk, TextAnchor.MiddleLeft);
        r.level.GetComponent<Shadow>().enabled = false;
        var ut = UIKit.Rect(r.root, "Up", new Vector2(0, 0.28f), new Vector2(1, 0.55f), new Vector2(30, 0), new Vector2(-30, 0));
        r.up = UIKit.Label(ut, "", 36, new Color(0.2f, 0.7f, 0.35f), TextAnchor.MiddleRight);
        r.up.GetComponent<Shadow>().enabled = false;
        var bar = UIKit.Rect(r.root, "Bar", new Vector2(0, 0.06f), new Vector2(1, 0.24f), new Vector2(30, 0), new Vector2(-30, 0));
        r.fill = XpBar(bar, out r.xpText);
        return r;
    }

    void FillRewards(RewardRefs r, Rewards w)
    {
        r.root.gameObject.SetActive(w != null);
        if (w == null) return;
        r.gold.text = Loc.T("earn_gold", w.gold);
        r.xp.text = Loc.T("earn_xp", w.xp);
        r.level.text = Loc.T("player_lv", w.level);
        r.up.text = w.levelsGained > 0 ? Loc.T("level_up") : "";
        r.xpText.text = w.xpNow + " / " + w.xpNeed + " XP";
        StartCoroutine(FillBar(r.fill, w.levelsGained > 0 ? 0f : Mathf.Max(0f, w.xpNow - w.xp) / (float)w.xpNeed, (float)w.xpNow / w.xpNeed));
        if (w.levelsGained > 0) StartCoroutine(UIKit.PopIn(r.up.transform, 0.4f, 0.9f));
    }

    IEnumerator FillBar(RectTransform fill, float from, float to)
    {
        SetBar(fill, from);
        yield return new WaitForSecondsRealtime(0.6f);
        float e = 0;
        while (e < 0.8f)
        {
            e += Time.unscaledDeltaTime;
            SetBar(fill, Mathf.Lerp(from, to, Ease.OutCubic(Mathf.Clamp01(e / 0.8f))));
            yield return null;
        }
    }

    public void ShowComplete(int level, int score, int starCount, string resultText, Rewards rw = null)
    {
        complete.SetActive(true);
        compTitle.text = Loc.T("complete", level);
        compScore.text = Loc.T("score", score);
        compAcc.text = resultText;
        FillRewards(compReward, rw);
        var card = complete.transform.GetChild(0);
        StartCoroutine(UIKit.PopIn(card, 0.45f));
        for (int i = 0; i < 3; i++)
        {
            bool on = i < starCount;
            stars[i].color = on ? new Color(1f, 0.8f, 0.2f) : new Color(0.85f, 0.85f, 0.9f);
            StartCoroutine(UIKit.PopIn(stars[i].transform.parent, 0.35f, 0.35f + i * 0.2f));
        }
    }

    // ---------------- GAME OVER ----------------
    void BuildOver()
    {
        over = Panel("Over", true);
        var card = Card(over.transform, 1080);
        Loc.Bind(CardText(card, "", 90, new Color(0.9f, 0.3f, 0.35f), -120), "gameover");
        overScore = CardText(card, "", 66, new Color(0.25f, 0.25f, 0.35f), -250);
        overBest = CardText(card, "", 46, new Color(0.4f, 0.4f, 0.5f), -335);
        overReward = RewardBlock(card, -420);
        LButton(card, "retry", Accent, new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(560, 150), () => game.OnRetry());
        LButton(card, "menu", Blue, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(560, 120), () => game.OnMenu(), 50);
    }

    public void ShowOver(int score, int best, string message = null, Rewards rw = null)
    {
        over.SetActive(true);
        overScore.text = Loc.T("score", score);
        overBest.text = message ?? Loc.T("best", best);
        FillRewards(overReward, rw);
        StartCoroutine(UIKit.PopIn(over.transform.GetChild(0), 0.45f));
    }

    // ---------------- LEVEL SELECT ----------------
    public const int LevelCount = 50;
    const int PerPage = 25;
    readonly List<UnityEngine.UI.Button> lvButtons = new List<UnityEngine.UI.Button>();
    readonly List<Text> lvLabels = new List<Text>();
    readonly List<Image> lvStars = new List<Image>();
    Text pageLabel;
    int page;
    Game.PlayMode lvMode;
    int lvUnlocked = 1;
    System.Func<int, int> lvStarsFor = n => 0;

    void BuildLevels()
    {
        levels = Panel("Levels", false);
        var l = levels.transform;
        var tt = UIKit.Box(l, "Title", new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(900, 140));
        Loc.Bind(UIKit.Label(tt, "", 90, Color.white), "levels");
        // mode tabs
        tabBlast = LButton(l, "tab_blast", Accent, new Vector2(0.5f, 1f), new Vector2(-170, -250), new Vector2(320, 100), () => game.OnLevels(Game.PlayMode.Blast), 44).GetComponent<Image>();
        tabCraft = LButton(l, "tab_craft", Green, new Vector2(0.5f, 1f), new Vector2(170, -250), new Vector2(320, 100), () => game.OnLevels(Game.PlayMode.Craft), 44).GetComponent<Image>();
        // one page = 5 x 5 buttons; the buttons are reused for every page
        const int cols = 5;
        const float sx = 190f, sy = 205f;
        for (int i = 0; i < PerPage; i++)
        {
            int slot = i;
            int col = i % cols, row = i / cols;
            var b = UIKit.Button(l, "", Blue, new Vector2(0.5f, 1f),
                new Vector2((col - (cols - 1) * 0.5f) * sx, -400 - row * sy), new Vector2(160, 160),
                () => game.OnLevelButton(page * PerPage + slot + 1), 64);
            var txt = b.GetComponentInChildren<Text>();
            txt.rectTransform.offsetMin = new Vector2(0, 18); txt.rectTransform.offsetMax = new Vector2(0, 18);
            lvLabels.Add(txt);
            for (int k = 0; k < 3; k++)
            {
                var srt = UIKit.Box(b.transform, "Star", new Vector2(0.5f, 0f), new Vector2((k - 1) * 42, 30), new Vector2(38, 38));
                lvStars.Add(UIKit.Img(srt, UIKit.Icon(UIIcon.Star), Color.white));
            }
            lvButtons.Add(b);
        }
        // page switcher
        float py = -400 - 5 * sy + 40;
        var prev = UIKit.IconButton(l, UIIcon.Left, new Color(0.22f, 0.24f, 0.38f, 0.9f), new Vector2(0.5f, 1f), new Vector2(-250, py), new Vector2(120, 110));
        prev.onDown = () => ChangePage(-1);
        var next = UIKit.IconButton(l, UIIcon.Right, new Color(0.22f, 0.24f, 0.38f, 0.9f), new Vector2(0.5f, 1f), new Vector2(250, py), new Vector2(120, 110));
        next.onDown = () => ChangePage(1);
        var pl = UIKit.Box(l, "Page", new Vector2(0.5f, 1f), new Vector2(0, py), new Vector2(320, 90));
        pageLabel = UIKit.Label(pl, "", 52, Color.white);
        LButton(l, "back", Accent, new Vector2(0.5f, 0f), new Vector2(0, 130), new Vector2(460, 120), () => game.OnMenu(), 56);
        if (Game.AdminBuild)
        {
            var hint = UIKit.Box(l, "AdminHint", new Vector2(0.5f, 0f), new Vector2(0, 245), new Vector2(1000, 60));
            Loc.Bind(UIKit.Label(hint, "", 34, new Color(1f, 0.85f, 0.3f)), "admin_level_tap");
        }
    }

    Image tabBlast, tabCraft;

    void ChangePage(int d)
    {
        int pages = (LevelCount + PerPage - 1) / PerPage;
        page = (page + d + pages) % pages;
        RenderLevels(true);
    }

    public void ShowLevels(Game.PlayMode mode, int unlocked, System.Func<int, int> starsFor, bool reset = true)
    {
        HideAll();
        levels.SetActive(true);
        lvMode = mode;
        lvUnlocked = unlocked;
        lvStarsFor = starsFor;
        if (reset) page = Mathf.Clamp((unlocked - 1) / PerPage, 0, (LevelCount - 1) / PerPage); // open on the current page
        RenderLevels(reset);
    }

    void RenderLevels(bool animate)
    {
        bool craftMode = lvMode == Game.PlayMode.Craft;
        tabBlast.color = craftMode ? new Color(0.45f, 0.45f, 0.55f, 0.9f) : Accent;
        tabCraft.color = craftMode ? Green : new Color(0.45f, 0.45f, 0.55f, 0.9f);
        int first = page * PerPage + 1;
        pageLabel.text = first + "–" + Mathf.Min(LevelCount, first + PerPage - 1);
        for (int i = 0; i < lvButtons.Count; i++)
        {
            int n = first + i;
            var b = lvButtons[i];
            bool exists = n <= LevelCount;
            b.gameObject.SetActive(exists);
            if (!exists) continue;
            bool open = n <= lvUnlocked;
            b.interactable = open || Game.AdminBuild; // admin: tap a locked level to unlock it
            lvLabels[i].text = n.ToString();
            var bg = b.GetComponent<Image>();
            bool timed = !craftMode && n >= 3 && n % 3 == 0; // time attack levels shown in purple
            bg.color = !open ? new Color(0.45f, 0.45f, 0.55f, 0.85f) : n == lvUnlocked ? (craftMode ? Green : Accent) : timed ? Purple : Blue;
            lvLabels[i].color = open ? Color.white : new Color(1, 1, 1, 0.45f);
            int st = open ? lvStarsFor(n) : 0;
            for (int k = 0; k < 3; k++)
            {
                var img = lvStars[i * 3 + k];
                img.gameObject.SetActive(open);
                img.color = k < st ? new Color(1f, 0.82f, 0.2f) : new Color(1f, 1f, 1f, 0.3f);
            }
            if (animate) StartCoroutine(UIKit.PopIn(b.transform, 0.3f, 0.015f * i));
        }
    }
    // ---------------- MARKET / INVENTORY ----------------
    // Two tabs: guns and abilities. Guns are bought once and equipped per mode; abilities are
    // bought in packs and attached to the gun used in Blast and/or Craft.
    GameObject shop;
    Text shopTitle, shopGold, shopLevel, shopEquipped, shopPage;
    Text cNum, cName, cTag, cDesc, cSpecialHead, cSpecial, cStatus, cRange;
    Image cIcon, cAccent, cSpecialBox;
    const int StatRows = 5;
    readonly Text[] cStatLabel = new Text[StatRows], cStatValue = new Text[StatRows];
    readonly RectTransform[] cStatFill = new RectTransform[StatRows];
    readonly Image[] cStatFillImg = new Image[StatRows];
    readonly List<GameObject> cGunOnly = new List<GameObject>();
    Button cBuy, cEquipBlast, cEquipCraft;
    readonly Button[] shopTabs = new Button[6];
    Text cBuyText, cEquipBlastText, cEquipCraftText;
    RectTransform shopCard;
    bool shopInventory;
    int shopTab; // 0 guns, 1 abilities, 2 characters, 3 gun skins, 4 upgrades
    bool shopAbilityTab => shopTab == 1;
    int shopPos;
    readonly List<int> shopList = new List<int>();
    static readonly Color CardDark = new Color(0.13f, 0.14f, 0.22f, 0.97f);
    static readonly Color Disabled = new Color(0.45f, 0.45f, 0.55f, 0.95f);
    Text shopAdminHint;

    Text CardLabel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, int size, Color c,
        TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Bold)
    {
        var rt = UIKit.Rect(parent, name, aMin, aMax, oMin, oMax);
        var t = UIKit.Label(rt, "", size, c, align, style);
        t.GetComponent<Shadow>().enabled = false;
        return t;
    }

    void BuildShop()
    {
        shop = Panel("Shop", false);
        var s = shop.transform;
        var tt = UIKit.Box(s, "Title", new Vector2(0.5f, 1f), new Vector2(0, -95), new Vector2(560, 120));
        shopTitle = UIKit.Label(tt, "", 78, Color.white);
        LButton(s, "back", Accent, new Vector2(0f, 1f), new Vector2(125, -95), new Vector2(210, 100), () => ShopBack(), 42);
        shopGold = GoldPill(s, new Vector2(1f, 1f), new Vector2(-165, -95), new Vector2(290, 96), 48);
        Tappable((RectTransform)shopGold.transform.parent.parent, ShowGoldShop);
        var lv = UIKit.Box(s, "PLevel", new Vector2(0.5f, 1f), new Vector2(0, -178), new Vector2(1000, 56));
        shopLevel = UIKit.Label(lv, "", 36, new Color(1, 1, 1, 0.92f));
        var eq = UIKit.Box(s, "Equipped", new Vector2(0.5f, 1f), new Vector2(0, -226), new Vector2(1000, 50));
        shopEquipped = UIKit.Label(eq, "", 30, new Color(1f, 0.92f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Normal);
        // tab 2 (pilot colours) is no longer offered: the pilot keeps its own colour
        string[] tabKeys = { "tab_guns", "tab_abilities", "tab_chars", "tab_outfits", "tab_skins", "tab_upgrades" };
        int[] shown = { 0, 1, 3, 4, 5 };
        for (int k = 0; k < shown.Length; k++)
        {
            int tab = shown[k];
            shopTabs[tab] = LButton(s, tabKeys[tab], Accent, new Vector2(0.5f, 1f), new Vector2((k - 2f) * 200, -295), new Vector2(192, 76), () => SetShopTab(tab), 25);
        }

        // the item card (dark, like the concept cards)
        shopCard = UIKit.Box(s, "GunCard", new Vector2(0.5f, 1f), new Vector2(0, -955), new Vector2(980, 1200));
        var sh = UIKit.Img(shopCard, UIKit.Rounded, new Color(0, 0, 0, 0.3f), true);
        sh.rectTransform.offsetMin = new Vector2(0, -18); sh.rectTransform.offsetMax = new Vector2(0, -18);
        UIKit.Img(shopCard, UIKit.Rounded, CardDark, true);
        var accRt = UIKit.Rect(shopCard, "Accent", new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 30), new Vector2(14, -30));
        cAccent = accRt.gameObject.AddComponent<Image>();
        cAccent.raycastTarget = false;

        var iconBg = UIKit.Box(shopCard, "IconBg", new Vector2(0f, 1f), new Vector2(190, -190), new Vector2(300, 300));
        UIKit.Img(iconBg, UIKit.Circle, new Color(1, 1, 1, 0.06f));
        cIcon = UIKit.Img(iconBg, GunArt.Icon(0), Color.white);
        cIcon.preserveAspect = true;
        cNum = CardLabel(shopCard, "Num", new Vector2(0, 1), new Vector2(1, 1), new Vector2(370, -85), new Vector2(-30, -35), 34, new Color(0.6f, 0.63f, 0.75f));
        cName = CardLabel(shopCard, "Name", new Vector2(0, 1), new Vector2(1, 1), new Vector2(370, -170), new Vector2(-30, -85), 64, Color.white);
        cName.horizontalOverflow = HorizontalWrapMode.Wrap;
        cName.resizeTextForBestFit = true; cName.resizeTextMinSize = 32; cName.resizeTextMaxSize = 64;
        cTag = CardLabel(shopCard, "Tag", new Vector2(0, 1), new Vector2(1, 1), new Vector2(370, -230), new Vector2(-30, -170), 40, Color.white);
        var stRt = UIKit.Box(shopCard, "Status", new Vector2(0f, 1f), new Vector2(370 + 180, -290), new Vector2(360, 70));
        UIKit.Img(stRt, UIKit.Rounded, new Color(1f, 0.8f, 0.25f), true);
        cStatus = CardLabel(stRt, "T", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 32, new Color(0.2f, 0.15f, 0.05f), TextAnchor.MiddleCenter);

        cDesc = CardLabel(shopCard, "Desc", new Vector2(0, 1), new Vector2(1, 1), new Vector2(45, -600), new Vector2(-30, -360), 34,
            new Color(0.85f, 0.87f, 0.95f), TextAnchor.UpperLeft, FontStyle.Normal);

        string[] keys = { "st_width", "st_damage", "st_speed", "st_od", "st_charge" };
        for (int i = 0; i < StatRows; i++)
        {
            float y = -510 - i * 58;
            cStatLabel[i] = CardLabel(shopCard, "SL", new Vector2(0, 1), new Vector2(0, 1), new Vector2(45, y - 28), new Vector2(360, y + 28), 33, new Color(0.85f, 0.87f, 0.95f));
            Loc.Bind(cStatLabel[i], keys[i]);
            var track = UIKit.Rect(shopCard, "Track", new Vector2(0, 1), new Vector2(0, 1), new Vector2(370, y - 11), new Vector2(720, y + 11));
            UIKit.Img(track, UIKit.Rounded, new Color(1, 1, 1, 0.12f), true);
            cStatFill[i] = UIKit.Rect(track, "Fill", Vector2.zero, new Vector2(0.5f, 1f));
            cStatFillImg[i] = cStatFill[i].gameObject.AddComponent<Image>();
            cStatFillImg[i].sprite = UIKit.Rounded; cStatFillImg[i].type = Image.Type.Sliced; cStatFillImg[i].raycastTarget = false;
            cStatValue[i] = CardLabel(shopCard, "SV", new Vector2(0, 1), new Vector2(1, 1), new Vector2(740, y - 28), new Vector2(-30, y + 28), 35, Color.white);
            cGunOnly.Add(cStatLabel[i].transform.parent.gameObject);
            cGunOnly.Add(track.gameObject);
            cGunOnly.Add(cStatValue[i].transform.parent.gameObject);
        }
        var rl = CardLabel(shopCard, "RL", new Vector2(0, 1), new Vector2(0, 1), new Vector2(45, -830), new Vector2(360, -776), 33, new Color(0.85f, 0.87f, 0.95f));
        Loc.Bind(rl, "st_range");
        cRange = CardLabel(shopCard, "RV", new Vector2(0, 1), new Vector2(1, 1), new Vector2(370, -830), new Vector2(-30, -776), 35, Color.white);
        cGunOnly.Add(rl.transform.parent.gameObject);
        cGunOnly.Add(cRange.transform.parent.gameObject);

        var box = UIKit.Rect(shopCard, "Special", new Vector2(0, 1), new Vector2(1, 1), new Vector2(35, -1030), new Vector2(-30, -850));
        cSpecialBox = UIKit.Img(box, UIKit.Rounded, Color.white, true);
        var inner = UIKit.Rect(box, "Inner", Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5));
        UIKit.Img(inner, UIKit.Rounded, new Color(0.17f, 0.19f, 0.29f), true);
        cSpecialHead = CardLabel(inner, "Head", new Vector2(0, 1), new Vector2(1, 1), new Vector2(25, -58), new Vector2(-20, -8), 31, Color.white);
        cSpecial = CardLabel(inner, "Text", new Vector2(0, 0), new Vector2(1, 1), new Vector2(25, 8), new Vector2(-20, -58), 32, Color.white, TextAnchor.UpperLeft);

        // upgrade rows (upgrades tab): name + effect, level pips, buy / on-off button
        upPanel = UIKit.Rect(shopCard, "Upgrades", new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -1040), new Vector2(-30, -350));
        for (int r = 0; r < 5; r++)
        {
            int row = r;
            float y = -r * 138f;
            var rowRt = UIKit.Rect(upPanel, "Row", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 126), new Vector2(0, y));
            UIKit.Img(rowRt, UIKit.Rounded, new Color(1, 1, 1, 0.06f), true);
            upName[r] = CardLabel(rowRt, "N", new Vector2(0, 0.5f), new Vector2(0.62f, 1f), new Vector2(22, 0), new Vector2(0, -6), 33, Color.white);
            upDesc[r] = CardLabel(rowRt, "D", new Vector2(0, 0f), new Vector2(0.62f, 0.5f), new Vector2(22, 6), Vector2.zero, 26, new Color(0.75f, 0.8f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            upPips[r] = CardLabel(rowRt, "P", new Vector2(0.45f, 0f), new Vector2(0.64f, 1f), Vector2.zero, Vector2.zero, 30, new Color(1f, 0.8f, 0.3f), TextAnchor.MiddleCenter);
            upBtn[r] = UIKit.Button(rowRt, "", Green, new Vector2(1f, 0.5f), new Vector2(-150, 0), new Vector2(280, 96), () => OnUpgradeRow(row), 30);
            upBtnText[r] = upBtn[r].GetComponentInChildren<Text>();
        }

        // actions: buy in the market, equip per mode in the inventory
        cBuy = UIKit.Button(shopCard, "", Green, new Vector2(0.5f, 0f), new Vector2(0, 80), new Vector2(680, 110), () => OnShopAction(0), 40);
        cBuyText = cBuy.GetComponentInChildren<Text>();
        cEquipBlast = UIKit.Button(shopCard, "", Accent, new Vector2(0.5f, 0f), new Vector2(-225, 80), new Vector2(420, 110), () => OnShopAction(1), 34);
        cEquipBlastText = cEquipBlast.GetComponentInChildren<Text>();
        cEquipCraft = UIKit.Button(shopCard, "", Green, new Vector2(0.5f, 0f), new Vector2(225, 80), new Vector2(420, 110), () => OnShopAction(2), 34);
        cEquipCraftText = cEquipCraft.GetComponentInChildren<Text>();

        // pager
        var prev = UIKit.IconButton(s, UIIcon.Left, new Color(0.22f, 0.24f, 0.38f, 0.9f), new Vector2(0.5f, 0f), new Vector2(-260, 105), new Vector2(130, 115));
        prev.onDown = () => ShopPage(-1);
        var next = UIKit.IconButton(s, UIIcon.Right, new Color(0.22f, 0.24f, 0.38f, 0.9f), new Vector2(0.5f, 0f), new Vector2(260, 105), new Vector2(130, 115));
        next.onDown = () => ShopPage(1);
        var pg = UIKit.Box(s, "Page", new Vector2(0.5f, 0f), new Vector2(0, 105), new Vector2(300, 90));
        shopPage = UIKit.Label(pg, "", 50, Color.white);
        shopPager = new[] { prev.gameObject, next.gameObject, pg.gameObject };
        BuildShopGrid(s);
        if (Game.AdminBuild)
        {
            var hint = UIKit.Box(s, "AdminHint", new Vector2(0.5f, 0f), new Vector2(0, 195), new Vector2(1000, 56));
            shopAdminHint = UIKit.Label(hint, "", 32, new Color(1f, 0.85f, 0.3f));
        }
    }

    void OnShopAction(int which)
    {
        if (shopList.Count == 0) return;
        int i = shopList[shopPos];
        if (shopTab == 1)
        {
            if (which == 0) game.OnBuyAbility(i);
            else game.OnToggleAbility(i, which == 2);
        }
        else if (shopTab == 2) game.OnCharAction(i);
        else if (shopTab == 3) game.OnOutfitAction(i);
        else if (shopTab == 4)
        {
            if (which == 0) game.OnBuySkin(i);
            else game.OnToggleSkin(i, which == 2);
        }
        else if (shopTab == 5) { }
        else
        {
            if (which == 0) game.OnBuy(i);
            else game.OnEquip(i, which == 2);
        }
    }

    public void ShowShop(bool inventory, bool abilities = false)
    {
        HideAll();
        shop.SetActive(true);
        shopInventory = inventory;
        SetShopTab(abilities ? 1 : 0);
    }

    public void ShowShopTab(bool inventory, int tab)
    {
        HideAll();
        shop.SetActive(true);
        shopInventory = inventory;
        SetShopTab(tab);
    }

    void SetShopTab(int tab)
    {
        shopTab = tab;
        shopDetail = false;
        shopPos = 0;
        BuildShopList();
        if (tab == 5) shopPos = Mathf.Max(0, shopList.IndexOf(Progress.Equipped(false)));
        if (tab == 0)
        {
            if (shopInventory) shopPos = Mathf.Max(0, shopList.IndexOf(Progress.Equipped(false))); // the Blast gun
            else for (int i = 0; i < shopList.Count; i++) if (!Progress.Owned(shopList[i])) { shopPos = i; break; } // first gun still to buy
        }
        RefreshShop();
        StartCoroutine(UIKit.PopIn(shopCard, 0.3f));
    }

    void BuildShopList()
    {
        shopList.Clear();
        if (shopTab == 2)
        {
            for (int i = 0; i < Cosmetics.Chars.Length; i++) if (!shopInventory || Cosmetics.CharOwned(i)) shopList.Add(i);
            return;
        }
        if (shopTab == 3)
        {
            for (int i = 0; i < Cosmetics.Outfits.Length; i++) if (!shopInventory || Cosmetics.OutfitOwned(i)) shopList.Add(i);
            return;
        }
        if (shopTab == 4)
        {
            for (int i = 0; i < Cosmetics.Skins.Length; i++) if (!shopInventory || Cosmetics.SkinOwned(i)) shopList.Add(i);
            shopList.Sort((x, y) => Cosmetics.Skins[x].price != Cosmetics.Skins[y].price ? Cosmetics.Skins[x].price.CompareTo(Cosmetics.Skins[y].price) : x.CompareTo(y));
            return;
        }
        if (shopTab == 5)
        {
            for (int i = 0; i < Guns.All.Length; i++) if (Progress.Owned(i)) shopList.Add(i); // upgrades for guns you own
            return;
        }
        if (shopAbilityTab)
        {
            for (int i = 0; i < Abilities.All.Length; i++)
                if (!shopInventory || Abilities.Count(i) > 0) shopList.Add(i);
            return;
        }
        for (int i = shopInventory ? 0 : 1; i < Guns.All.Length; i++)
            if (!shopInventory || Progress.Owned(i)) shopList.Add(i);
    }

    void ShopPage(int d)
    {
        if (shopList.Count == 0) return;
        shopPos = (shopPos + d + shopList.Count) % shopList.Count;
        RefreshShop();
        StartCoroutine(UIKit.PopIn(shopCard, 0.25f));
    }

    static string F1(float v) => v.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);

    public void RefreshShop()
    {
        if (shop == null || !shop.activeSelf) return;
        RefreshShopCard();
        ApplyShopMode();
    }

    void RefreshShopCard()
    {
        BuildShopList();
        shopPos = Mathf.Clamp(shopPos, 0, Mathf.Max(0, shopList.Count - 1));
        shopTitle.text = Loc.T(shopInventory ? "inventory" : "market");
        shopGold.text = Progress.Gold.ToString();
        int pl = Progress.Level;
        shopLevel.text = Loc.T("player_lv", pl) + "   •   " + Progress.Xp + " / " + Progress.XpNeed(pl) + " XP";
        shopEquipped.text = Loc.T("eq_line", GunName(Progress.Equipped(false)), GunName(Progress.Equipped(true)));
        shopPage.text = shopList.Count == 0 ? "0 / 0" : (shopPos + 1) + " / " + shopList.Count;
        Color[] tabCols = { Accent, new Color(0.25f, 0.6f, 0.95f), new Color(0.35f, 0.8f, 0.4f), new Color(0.2f, 0.75f, 0.75f), new Color(0.95f, 0.5f, 0.85f), new Color(1f, 0.7f, 0.2f) };
        for (int t = 0; t < 6; t++) if (shopTabs[t] != null) shopTabs[t].GetComponent<Image>().color = t == shopTab ? tabCols[t] : Disabled;
        foreach (var go in cGunOnly) go.SetActive(shopTab == 0);
        upPanel.gameObject.SetActive(shopTab == 5);
        cDesc.gameObject.SetActive(shopTab != 5);
        cSpecialBox.transform.parent.gameObject.SetActive(shopTab != 5);
        if (shopAdminHint != null) shopAdminHint.gameObject.SetActive(false);
        cBuy.gameObject.SetActive(!shopInventory);
        cEquipBlast.gameObject.SetActive(shopInventory);
        cEquipCraft.gameObject.SetActive(shopInventory);
        var statusBg = cStatus.transform.parent.parent.GetComponentInChildren<Image>();

        if (shopList.Count == 0)
        {
            // inventory without any ability yet
            cAccent.color = Disabled;
            SetArt(cIcon, 1, 0, 0);
            cNum.text = ""; cName.text = Loc.T(shopTab == 4 ? "tab_skins" : "tab_abilities"); cTag.text = ""; cStatus.text = "";
            cDesc.text = Loc.T(shopTab == 4 ? "skin_empty" : "ab_empty");
            cSpecialHead.text = ""; cSpecial.text = ""; cSpecialBox.color = Disabled;
            cEquipBlast.gameObject.SetActive(false); cEquipCraft.gameObject.SetActive(false);
            cBuy.gameObject.SetActive(false);
            return;
        }
        if (shopAbilityTab) { RefreshAbilityCard(shopList[shopPos], pl, statusBg); return; }
        if (shopTab == 2) { RefreshCharCard(shopList[shopPos], pl, statusBg); return; }
        if (shopTab == 3) { RefreshOutfitCard(shopList[shopPos], pl, statusBg); return; }
        if (shopTab == 4) { RefreshSkinCard(shopList[shopPos], pl, statusBg); return; }
        if (shopTab == 5) { RefreshUpgradeCard(shopList[shopPos], statusBg); return; }

        int gi = shopList[shopPos];
        var g = Guns.Get(gi);
        string k = "g_" + g.key + "_";
        Color col = g.fx == GunFx.Prism ? new Color(0.85f, 0.9f, 1f) : g.color;
        cAccent.color = col;
        SetArt(cIcon, 0, gi, shopInventory ? Cosmetics.SkinOn(gi) : -1);
        cNum.text = gi == 0 ? "" : "#" + gi;
        cName.text = Loc.T(k + "name");
        cTag.text = Loc.T(k + "tag");
        cTag.color = col;
        cDesc.text = Loc.T(k + "desc");
        cSpecialHead.text = Loc.T("special");
        cSpecial.text = Loc.T(k + "fx");
        cSpecialBox.color = col;
        cSpecialHead.color = col;

        float[] vals = { g.width, g.damage, g.speed, g.odSeconds, g.recharge };
        float[] max = { 2f, 2.5f, 2f, 8f, 12f };
        for (int i = 0; i < StatRows; i++)
        {
            cStatFill[i].anchorMax = new Vector2(Mathf.Clamp(vals[i] / max[i], 0.03f, 1f), 1f);
            cStatFillImg[i].color = col;
            bool none = (i >= 3 && vals[i] <= 0f);
            cStatFill[i].gameObject.SetActive(!none);
            cStatValue[i].text = none ? Loc.T("none") : i < 3 ? F1(vals[i]) + "x" : Loc.T("sec", F1(vals[i]));
        }
        cRange.text = g.fx == GunFx.Prism ? "0.5x → 2.0x (" + Loc.T("auto") + ")" : F1(g.pMin) + "x – " + F1(g.pMax) + "x";

        bool owned = Progress.Owned(gi);
        if (owned) { cStatus.text = Loc.T("owned"); statusBg.color = new Color(0.45f, 0.9f, 0.6f); }
        else if (pl < g.reqLevel) { cStatus.text = Loc.T("req_lv", g.reqLevel); statusBg.color = new Color(0.75f, 0.76f, 0.85f); }
        else { cStatus.text = Loc.T("price", g.price); statusBg.color = new Color(1f, 0.8f, 0.25f); }

        if (!shopInventory)
        {
            bool canBuy = Progress.CanBuy(gi);
            cBuy.interactable = canBuy || (Game.AdminBuild && !owned);
            if (shopAdminHint != null) { shopAdminHint.gameObject.SetActive(!owned && !canBuy); shopAdminHint.text = Loc.T("admin_gun_tap"); }
            cBuy.GetComponent<Image>().color = canBuy ? Green : owned ? new Color(0.3f, 0.6f, 0.45f, 0.95f) : Disabled;
            cBuyText.text = owned ? Loc.T("owned") : pl < g.reqLevel ? Loc.T("locked_lv", g.reqLevel)
                : Progress.Gold < g.price ? Loc.T("no_gold", g.price) : Loc.T("buy", g.price);
        }
        else
        {
            bool eb = Progress.Equipped(false) == gi, ec = Progress.Equipped(true) == gi;
            cEquipBlast.interactable = cEquipCraft.interactable = true;
            cEquipBlast.GetComponent<Image>().color = eb ? Accent : Disabled;
            cEquipCraft.GetComponent<Image>().color = ec ? Green : Disabled;
            cEquipBlastText.text = Loc.T(eb ? "equipped_blast" : "equip_blast");
            cEquipCraftText.text = Loc.T(ec ? "equipped_craft" : "equip_craft");
        }
    }

    RectTransform upPanel;
    readonly Text[] upName = new Text[5], upDesc = new Text[5], upPips = new Text[5], upBtnText = new Text[5];
    readonly Button[] upBtn = new Button[5];

    void OnUpgradeRow(int row)
    {
        if (shopList.Count == 0) return;
        int gi = shopList[shopPos];
        var u = Cosmetics.Upgrades[row];
        if (shopInventory) game.OnToggleUpgrade(gi, u);
        else game.OnBuyUpgrade(gi, u);
    }

    void RefreshUpgradeCard(int gi, Image statusBg)
    {
        var g = Guns.Get(gi);
        Color col = g.fx == GunFx.Prism ? new Color(0.85f, 0.9f, 1f) : g.color;
        cAccent.color = col;
        SetArt(cIcon, 0, gi, -1);
        cNum.text = "";
        cName.text = Loc.T("g_" + g.key + "_name");
        cTag.text = Loc.T("up_title");
        cTag.color = col;
        cStatus.text = Loc.T("owned");
        statusBg.color = new Color(0.45f, 0.9f, 0.6f);
        cBuy.gameObject.SetActive(false); cEquipBlast.gameObject.SetActive(false); cEquipCraft.gameObject.SetActive(false);
        bool any = false;
        for (int r = 0; r < 5; r++)
        {
            var u = Cosmetics.Upgrades[r];
            int lv = Cosmetics.UpLevel(gi, u), max = Cosmetics.MaxLevel(u);
            upName[r].text = Loc.T("up_" + u.ToString().ToLowerInvariant());
            upDesc[r].text = Loc.T("up_" + u.ToString().ToLowerInvariant() + "_d");
            upPips[r].text = new string('●', lv) + new string('○', max - lv);
            var img = upBtn[r].GetComponent<Image>();
            if (shopInventory)
            {
                bool on = Cosmetics.UpEnabled(gi, u);
                upBtn[r].interactable = lv > 0;
                img.color = lv == 0 ? Disabled : on ? Green : new Color(0.6f, 0.35f, 0.35f);
                upBtnText[r].text = lv == 0 ? Loc.T("up_none") : Loc.T(on ? "on" : "off");
            }
            else
            {
                bool maxed = lv >= max;
                int price = Cosmetics.UpPrice(gi, u);
                bool can = !maxed && Progress.Gold >= price;
                upBtn[r].interactable = !maxed && (can || Game.AdminBuild);
                if (!maxed && !can) any = true;
                img.color = maxed ? new Color(0.3f, 0.6f, 0.45f) : can ? Green : Disabled;
                upBtnText[r].text = maxed ? "MAX" : "+ " + price;
            }
        }
        if (shopAdminHint != null) { shopAdminHint.gameObject.SetActive(!shopInventory && any); shopAdminHint.text = Loc.T("admin_ab_tap"); }
    }

    void RefreshCharCard(int ci, int pl, Image statusBg)
    {
        var c = Cosmetics.Chars[ci];
        cAccent.color = c.body;
        SetArt(cIcon, 2, ci, Cosmetics.OutfitEquipped);
        cNum.text = "";
        cName.text = Loc.T("ch_" + c.key + "_name");
        cTag.text = c.price > 0 ? Loc.T("price", c.price) : Loc.T("free");
        cTag.color = c.body;
        cDesc.text = Loc.T("ch_" + c.key + "_desc");
        cSpecialHead.text = Loc.T("ch_how"); cSpecialHead.color = c.body; cSpecialBox.color = c.body;
        cSpecial.text = Loc.T("ch_usage");
        bool owned = Cosmetics.CharOwned(ci), eq = Cosmetics.CharEquipped == ci;
        cStatus.text = owned ? Loc.T(eq ? "equipped" : "owned") : pl < c.reqLevel ? Loc.T("req_lv", c.reqLevel) : Loc.T("price", c.price);
        statusBg.color = owned ? new Color(0.45f, 0.9f, 0.6f) : new Color(1f, 0.8f, 0.25f);
        cEquipBlast.gameObject.SetActive(false); cEquipCraft.gameObject.SetActive(false);
        cBuy.gameObject.SetActive(true);
        if (shopInventory || owned)
        {
            cBuy.interactable = !eq;
            cBuy.GetComponent<Image>().color = eq ? new Color(0.3f, 0.6f, 0.45f) : Accent;
            cBuyText.text = Loc.T(eq ? "equipped" : "equip");
        }
        else
        {
            bool can = Cosmetics.CanBuyChar(ci);
            cBuy.interactable = can || Game.AdminBuild;
            cBuy.GetComponent<Image>().color = can ? Green : Disabled;
            cBuyText.text = pl < c.reqLevel ? Loc.T("locked_lv", c.reqLevel) : Progress.Gold < c.price ? Loc.T("no_gold", c.price) : Loc.T("buy", c.price);
            if (shopAdminHint != null) { shopAdminHint.gameObject.SetActive(!can); shopAdminHint.text = Loc.T("admin_gun_tap"); }
        }
    }

    void RefreshOutfitCard(int oi, int pl, Image statusBg)
    {
        var o = Cosmetics.Outfits[oi];
        Color col = oi == 0 ? new Color(0.6f, 0.9f, 0.6f) : Color.Lerp(o.trim, o.main, 0.3f);
        cAccent.color = col;
        SetArt(cIcon, 2, Cosmetics.CharEquipped, oi); // your current pilot wearing it
        cNum.text = "";
        cName.text = Loc.T("of_" + o.key + "_name");
        cTag.text = o.price > 0 ? Loc.T("price", o.price) : Loc.T("free");
        cTag.color = col;
        cDesc.text = Loc.T("of_" + o.key + "_desc");
        cSpecialHead.text = Loc.T("ch_how"); cSpecialHead.color = col; cSpecialBox.color = col;
        cSpecial.text = Loc.T("of_usage");
        bool owned = Cosmetics.OutfitOwned(oi), eq = Cosmetics.OutfitEquipped == oi;
        cStatus.text = owned ? Loc.T(eq ? "equipped" : "owned") : pl < o.reqLevel ? Loc.T("req_lv", o.reqLevel) : Loc.T("price", o.price);
        statusBg.color = owned ? new Color(0.45f, 0.9f, 0.6f) : new Color(1f, 0.8f, 0.25f);
        cEquipBlast.gameObject.SetActive(false); cEquipCraft.gameObject.SetActive(false);
        cBuy.gameObject.SetActive(true);
        if (shopInventory || owned)
        {
            cBuy.interactable = !eq;
            cBuy.GetComponent<Image>().color = eq ? new Color(0.3f, 0.6f, 0.45f) : Accent;
            cBuyText.text = Loc.T(eq ? "equipped" : "wear");
        }
        else
        {
            bool can = Cosmetics.CanBuyOutfit(oi);
            cBuy.interactable = can || Game.AdminBuild;
            cBuy.GetComponent<Image>().color = can ? Green : Disabled;
            cBuyText.text = pl < o.reqLevel ? Loc.T("locked_lv", o.reqLevel) : Progress.Gold < o.price ? Loc.T("no_gold", o.price) : Loc.T("buy", o.price);
            if (shopAdminHint != null) { shopAdminHint.gameObject.SetActive(!can); shopAdminHint.text = Loc.T("admin_gun_tap"); }
        }
    }

    void RefreshSkinCard(int si, int pl, Image statusBg)
    {
        var k = Cosmetics.Skins[si];
        cAccent.color = k.b;
        SetArt(cIcon, 0, 0, si);
        cNum.text = "";
        cName.text = Loc.T("sk_" + k.key + "_name");
        cTag.text = Loc.T("price", k.price);
        cTag.color = k.b;
        cDesc.text = Loc.T("sk_desc");
        cSpecialHead.text = Loc.T("ab_how"); cSpecialHead.color = k.b; cSpecialBox.color = k.b;
        cSpecial.text = Loc.T("sk_usage");
        bool owned = Cosmetics.SkinOwned(si);
        cStatus.text = owned ? Loc.T("owned") : pl < k.reqLevel ? Loc.T("req_lv", k.reqLevel) : Loc.T("price", k.price);
        statusBg.color = owned ? new Color(0.45f, 0.9f, 0.6f) : new Color(1f, 0.8f, 0.25f);
        if (!shopInventory)
        {
            bool can = Cosmetics.CanBuySkin(si);
            cBuy.interactable = !owned && (can || Game.AdminBuild);
            cBuy.GetComponent<Image>().color = owned ? new Color(0.3f, 0.6f, 0.45f) : can ? Green : Disabled;
            cBuyText.text = owned ? Loc.T("owned") : pl < k.reqLevel ? Loc.T("locked_lv", k.reqLevel) : Progress.Gold < k.price ? Loc.T("no_gold", k.price) : Loc.T("buy", k.price);
            if (shopAdminHint != null) { shopAdminHint.gameObject.SetActive(!owned && !can); shopAdminHint.text = Loc.T("admin_gun_tap"); }
        }
        else
        {
            int gb = Progress.Equipped(false), gc = Progress.Equipped(true);
            bool ob = Cosmetics.SkinOn(gb) == si, oc = Cosmetics.SkinOn(gc) == si;
            cEquipBlast.GetComponent<Image>().color = ob ? Accent : Disabled;
            cEquipCraft.GetComponent<Image>().color = oc ? Green : Disabled;
            cEquipBlastText.text = (ob ? "✓ " : "+ ") + Loc.T("tab_blast") + ": " + GunName(gb);
            cEquipCraftText.text = (oc ? "✓ " : "+ ") + Loc.T("tab_craft") + ": " + GunName(gc);
        }
    }

    // ---------------- alien pilot HP (HUD) ----------------
    RectTransform charHpRoot;
    Image charHpIcon;
    Text charHpText;

    RectTransform charHpFill;
    Image charHpFillImg;

    /// <summary>Pilot health in the HUD: the pilot's face, a health bar and the number.</summary>
    public void SetCharHp(float hp, float max, bool visible, int charIndex)
    {
        if (charHpRoot == null)
        {
            charHpRoot = UIKit.Box(hud.transform, "PilotHp", new Vector2(1f, 1f), new Vector2(-165, -252), new Vector2(290, 74));
            UIKit.Img(charHpRoot, UIKit.Rounded, new Color(0, 0, 0, 0.25f), true);
            var ic = UIKit.Box(charHpRoot, "Icon", new Vector2(0f, 0.5f), new Vector2(40, 0), new Vector2(64, 64));
            charHpIcon = UIKit.Img(ic, GunArt.AlienIcon(0), Color.white);
            var bar = UIKit.Rect(charHpRoot, "Bar", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(80, -14), new Vector2(-14, 14));
            UIKit.Img(bar, UIKit.Rounded, new Color(0, 0, 0, 0.45f), true);
            charHpFill = UIKit.Rect(bar, "Fill", Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
            charHpFillImg = charHpFill.gameObject.AddComponent<Image>();
            charHpFillImg.sprite = UIKit.Rounded; charHpFillImg.type = Image.Type.Sliced; charHpFillImg.raycastTarget = false;
            var t = UIKit.Rect(bar, "Hp", Vector2.zero, Vector2.one);
            charHpText = UIKit.Label(t, "", 22, Color.white);
        }
        charHpRoot.gameObject.SetActive(visible);
        if (!visible) return;
        float frac = Mathf.Clamp01(hp / Mathf.Max(1f, max));
        charHpIcon.sprite = GunArt.AlienIcon(charIndex, Cosmetics.OutfitEquipped);
        charHpFill.anchorMax = new Vector2(Mathf.Max(0.02f, frac), 1f);
        charHpFillImg.color = frac > 0.5f ? Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.35f, 0.95f, 0.45f), (frac - 0.5f) * 2f)
            : Color.Lerp(new Color(1f, 0.25f, 0.25f), new Color(1f, 0.85f, 0.2f), frac * 2f);
        charHpText.text = Mathf.CeilToInt(hp) + " / " + Mathf.RoundToInt(max);
        StartCoroutine(UIKit.PopIn(charHpRoot, 0.25f));
    }

    void RefreshAbilityCard(int ai, int pl, Image statusBg)
    {
        var a = Abilities.Get(ai);
        string k = "ab_" + a.key + "_";
        Color col = a.color;
        cAccent.color = col;
        SetArt(cIcon, 1, ai, 0);
        cNum.text = "";
        cName.text = Loc.T(k + "name");
        cTag.text = Loc.T("pack_price", a.pack, a.price);
        cTag.color = col;
        cDesc.text = Loc.T(k + "desc");
        cSpecialHead.text = Loc.T("ab_how");
        cSpecialHead.color = col;
        cSpecialBox.color = col;
        cSpecial.text = Loc.T("ab_usage");
        int have = Abilities.Count(ai);
        cStatus.text = Loc.T("have", have);
        statusBg.color = have > 0 ? new Color(0.45f, 0.9f, 0.6f) : new Color(0.75f, 0.76f, 0.85f);
        if (!shopInventory)
        {
            bool canBuy = Abilities.CanBuy(ai);
            bool locked = pl < a.reqLevel;
            cBuy.interactable = canBuy || Game.AdminBuild;
            if (shopAdminHint != null) { shopAdminHint.gameObject.SetActive(!canBuy); shopAdminHint.text = Loc.T("admin_ab_tap"); }
            cBuy.GetComponent<Image>().color = canBuy ? Green : Disabled;
            cBuyText.text = locked ? Loc.T("locked_lv", a.reqLevel) : Progress.Gold < a.price ? Loc.T("no_gold", a.price) : Loc.T("buy_pack", a.pack, a.price);
        }
        else
        {
            // attach to the gun used in each mode
            int gb = Progress.Equipped(false), gc = Progress.Equipped(true);
            bool ob = Abilities.OnGun(gb, ai), oc = Abilities.OnGun(gc, ai);
            cEquipBlast.GetComponent<Image>().color = ob ? Accent : Disabled;
            cEquipCraft.GetComponent<Image>().color = oc ? Green : Disabled;
            cEquipBlastText.text = (ob ? "✓ " : "+ ") + Loc.T("tab_blast") + ": " + GunName(gb);
            cEquipCraftText.text = (oc ? "✓ " : "+ ") + Loc.T("tab_craft") + ": " + GunName(gc);
        }
    }

    // ---------------- ABILITY BUTTONS (in game, right side) ----------------
    class AbRefs { public int index; public RectTransform root; public Text count; public Image ring, bg; }
    readonly List<AbRefs> abButtons = new List<AbRefs>();
    RectTransform tipRoot;
    Text tipTitle, tipText;

    /// <summary>Creates one round button per ability attached to the gun in use. Tap = use,
    /// hold = show what it does.</summary>
    public void SetupAbilities(List<int> list)
    {
        foreach (var b in abButtons) Destroy(b.root.gameObject);
        abButtons.Clear();
        if (tipRoot == null)
        {
            tipRoot = UIKit.Box(hud.transform, "AbilityTip", new Vector2(1f, 0.5f), new Vector2(-440, 0), new Vector2(560, 230));
            UIKit.Img(tipRoot, UIKit.Rounded, new Color(0.1f, 0.1f, 0.18f, 0.92f), true);
            tipTitle = CardLabel(tipRoot, "T", new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -66), new Vector2(-20, -10), 38, Color.white);
            tipText = CardLabel(tipRoot, "D", new Vector2(0, 0), new Vector2(1, 1), new Vector2(26, 12), new Vector2(-20, -70), 30,
                new Color(0.88f, 0.9f, 0.98f), TextAnchor.UpperLeft, FontStyle.Normal);
            tipRoot.gameObject.SetActive(false);
        }
        for (int k = 0; k < list.Count; k++)
        {
            int ai = list[k];
            var a = Abilities.Get(ai);
            var r = new AbRefs { index = ai };
            // up to five in a column on the right edge, more go into a second column
            float y = 300 - (k % 5) * 150, x = -80 - (k / 5) * 140;
            r.root = UIKit.Box(hud.transform, "Ability", new Vector2(1f, 0.5f), new Vector2(x, y), new Vector2(122, 122));
            r.bg = UIKit.Img(r.root, UIKit.Circle, new Color(0, 0, 0, 0.35f));
            r.bg.raycastTarget = true;
            var ic = UIKit.Box(r.root, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104));
            UIKit.Img(ic, GunArt.Ability(ai), Color.white);
            r.ring = UIKit.Img(r.root, UIKit.Circle, new Color(1f, 1f, 1f, 0.45f));
            r.ring.type = Image.Type.Filled; r.ring.fillMethod = Image.FillMethod.Radial360; r.ring.fillAmount = 0f;
            var badge = UIKit.Box(r.root, "Badge", new Vector2(1f, 0f), new Vector2(-12, 14), new Vector2(50, 50));
            UIKit.Img(badge, UIKit.Circle, a.color);
            r.count = UIKit.Label(badge, "", 28, new Color(0.1f, 0.1f, 0.15f));
            r.count.GetComponent<Shadow>().enabled = false;
            var press = r.root.gameObject.AddComponent<AbilityPress>();
            press.onTap = () => game.OnUseAbility(ai);
            press.onHold = show => ShowAbilityTip(ai, x, y, show);
            abButtons.Add(r);
        }
    }

    void ShowAbilityTip(int ai, float x, float y, bool show)
    {
        tipRoot.gameObject.SetActive(show);
        if (!show) return;
        tipRoot.anchoredPosition = new Vector2(x - 360, y);
        tipTitle.text = Loc.T("ab_" + Abilities.Get(ai).key + "_name");
        tipTitle.color = Abilities.Get(ai).color;
        tipText.text = Loc.T("ab_" + Abilities.Get(ai).key + "_desc");
        tipRoot.SetAsLastSibling();
    }

    /// <summary>active: 0..1 time left of a running ability (ring), or 1 for "on for the level".</summary>
    public void UpdateAbility(int ai, int count, float active)
    {
        foreach (var r in abButtons)
        {
            if (r.index != ai) continue;
            string c = count.ToString();
            if (r.count.text != c) r.count.text = c;
            r.ring.fillAmount = active;
            r.bg.color = active > 0f ? new Color(1f, 1f, 1f, 0.35f) : count > 0 ? new Color(0, 0, 0, 0.35f) : new Color(0, 0, 0, 0.15f);
        }
    }

    // ---------------- SETTINGS ----------------
    void BuildSettings()
    {
        settings = Panel("Settings", true);
        var card = Card(settings.transform, 1560);
        musicSlider = VolumeSlider(card, "music", -790, v => game.OnMusicVolume(v));
        fxSlider = VolumeSlider(card, "effects", -935, v => game.OnFxVolume(v));
        Loc.Bind(CardText(card, "", 84, CardInk, -100), "settings");
        Loc.Bind(CardText(card, "", 44, new Color(0.4f, 0.4f, 0.5f), -200, 70), "language");
        for (int i = 0; i < Loc.Codes.Length; i++)
        {
            string code = Loc.Codes[i];
            int col = i % 2, row = i / 2;
            var b = UIKit.Button(card, Loc.Shape(Loc.NativeNames[i], code), Blue, new Vector2(0.5f, 1f),
                new Vector2(col == 0 ? -195 : 195, -305 - row * 150), new Vector2(360, 125), () => game.OnSetLanguage(code), 50);
            langButtons.Add(b.GetComponent<Image>());
            // each language name keeps its own script, whatever the current UI language is
            var label = b.GetComponentInChildren<Text>();
            label.font = Loc.FontForLanguage(code);
            fixedFont.Add(label);
        }
        var snd = UIKit.Button(card, "", Green, new Vector2(0.5f, 0f), new Vector2(-195, 300), new Vector2(360, 120), () => game.OnToggleSound(), 42);
        soundText = snd.GetComponentInChildren<Text>();
        var vib = UIKit.Button(card, "", Green, new Vector2(0.5f, 0f), new Vector2(195, 300), new Vector2(360, 120), () => game.OnToggleVibration(), 42);
        vibText = vib.GetComponentInChildren<Text>();
        LButton(card, "back", Accent, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(560, 130), () => game.OnMenu(), 56);
    }

    class SliderRefs { public RectTransform fill, knob, bar; public Text value; public System.Action<float> onChange; }
    SliderRefs musicSlider, fxSlider;

    /// <summary>A volume row: label, a draggable bar and the value in percent.</summary>
    SliderRefs VolumeSlider(RectTransform card, string key, float y, System.Action<float> onChange)
    {
        var s = new SliderRefs { onChange = onChange };
        var lab = UIKit.Box(card, "Label", new Vector2(0.5f, 1f), new Vector2(-270, y), new Vector2(240, 80));
        var lt = UIKit.Label(lab, "", 40, CardInk, TextAnchor.MiddleLeft);
        lt.GetComponent<Shadow>().enabled = false;
        Loc.Bind(lt, key);
        s.bar = UIKit.Box(card, "Bar", new Vector2(0.5f, 1f), new Vector2(45, y), new Vector2(400, 90));
        var hit = s.bar.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0); // touch area
        var track = UIKit.Box(s.bar, "Track", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 26));
        UIKit.Img(track, UIKit.Rounded, new Color(0.2f, 0.22f, 0.4f, 0.18f), true);
        s.fill = UIKit.Rect(track, "Fill", Vector2.zero, new Vector2(0.5f, 1f));
        var fi = s.fill.gameObject.AddComponent<Image>();
        fi.sprite = UIKit.Rounded; fi.type = Image.Type.Sliced; fi.color = Green; fi.raycastTarget = false;
        s.knob = UIKit.Box(track, "Knob", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
        UIKit.Img(s.knob, UIKit.Circle, new Color(0, 0, 0, 0.2f)).rectTransform.offsetMin = new Vector2(0, -6);
        UIKit.Img(s.knob, UIKit.Circle, Color.white);
        var val = UIKit.Box(card, "Value", new Vector2(0.5f, 1f), new Vector2(350, y), new Vector2(150, 80));
        s.value = UIKit.Label(val, "", 40, CardInk);
        s.value.GetComponent<Shadow>().enabled = false;
        var drag = s.bar.gameObject.AddComponent<PointerDrag>();
        drag.onPointer = pos =>
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(track, pos, null, out var local);
            float v = Mathf.Clamp01(local.x / track.rect.width + 0.5f);
            v = Mathf.Round(v * 20f) / 20f;
            SetSlider(s, v);
            s.onChange(v);
        };
        return s;
    }

    static void SetSlider(SliderRefs s, float v)
    {
        s.fill.anchorMax = new Vector2(Mathf.Max(0.02f, v), 1f);
        s.knob.anchorMin = s.knob.anchorMax = new Vector2(v, 0.5f);
        s.knob.anchoredPosition = Vector2.zero;
        s.value.text = Mathf.RoundToInt(v * 100) + "%";
    }

    public void ShowSettings(bool soundOn, bool vibOn)
    {
        settings.SetActive(true);
        SetSlider(musicSlider, Sfx.MusicVolume);
        SetSlider(fxSlider, Sfx.FxVolume);
        for (int i = 0; i < langButtons.Count; i++)
            langButtons[i].color = Loc.Codes[i] == Loc.Lang ? Accent : Blue;
        soundText.text = Loc.T("sound") + ": " + Loc.T(soundOn ? "on" : "off");
        vibText.text = Loc.T("vibration") + ": " + Loc.T(vibOn ? "on" : "off");
        soundText.transform.parent.GetComponent<Image>().color = soundOn ? Green : new Color(0.55f, 0.55f, 0.62f);
        vibText.transform.parent.GetComponent<Image>().color = vibOn ? Green : new Color(0.55f, 0.55f, 0.62f);
    }

    public bool SettingsOpen => settings != null && settings.activeSelf;

    public void HideAll()
    {
        menu.SetActive(false);
        hud.SetActive(false);
        pause.SetActive(false);
        complete.SetActive(false);
        over.SetActive(false);
        if (levels != null) levels.SetActive(false);
        if (settings != null) settings.SetActive(false);
        if (shop != null) shop.SetActive(false);
        CloseOverlays();
    }

    void Update()
    {
        GunArt.Pump(); // hands over icons built in the background
        if (menu != null && menu.activeSelf) PrebuildShopTiles();
        if (menu != null && menu.activeSelf && title != null)
        {
            float t = Time.unscaledTime;
            title.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.4f) * 2.5f);
            title.anchoredPosition = new Vector2(0, Mathf.Sin(t * 2f) * 14f);
            float pulse = 1f + 0.035f * Mathf.Sin(t * 3.2f);
            title.localScale = new Vector3(pulse, pulse, 1f);
            if (logoBurst != null) logoBurst.localRotation = Quaternion.Euler(0, 0, -t * 12f);
            for (int i = 0; i < logoSparkles.Count; i++)
            {
                float k = Mathf.Max(0f, Mathf.Sin(t * 2.4f + i * 1.7f));
                logoSparkles[i].localScale = Vector3.one * (0.3f + 0.8f * k);
                logoSparkles[i].localRotation = Quaternion.Euler(0, 0, t * 90f + i * 40f);
            }
        }
    }
}

/// <summary>Vertical two-colour gradient for UI text (used by the logo).</summary>
public class VertexGradient : BaseMeshEffect
{
    public Color top = Color.white, bottom = Color.white;

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0) return;
        var v = new UIVertex();
        float min = float.MaxValue, max = float.MinValue;
        for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); min = Mathf.Min(min, v.position.y); max = Mathf.Max(max, v.position.y); }
        float h = Mathf.Max(0.001f, max - min);
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            Color c = Color.Lerp(bottom, top, (v.position.y - min) / h);
            v.color = c * (Color)v.color;
            vh.SetUIVertex(v, i);
        }
    }
}
