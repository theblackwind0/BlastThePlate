using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Builds every screen in code: menu, HUD, pause, level complete, game over, level
/// select and settings. All texts go through Loc (Turkish by default).</summary>
public class UIManager : MonoBehaviour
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
        title = UIKit.Box(m, "Title", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1000, 420));
        var t1 = UIKit.Label(title, "BLAST", 190, Color.white);
        t1.rectTransform.offsetMin = new Vector2(0, 130); t1.rectTransform.offsetMax = new Vector2(0, 130);
        var t2 = UIKit.Label(title, "THE PLATE", 120, new Color(1f, 0.92f, 0.45f));
        t2.rectTransform.offsetMin = new Vector2(0, -60); t2.rectTransform.offsetMax = new Vector2(0, -60);
        var sub = UIKit.Box(m, "Sub", new Vector2(0.5f, 0.72f), new Vector2(0, -230), new Vector2(1000, 80));
        Loc.Bind(UIKit.Label(sub, "", 46, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, FontStyle.Normal), "subtitle");

        // two game modes: Blast (free carving with the ray gun) and Craft (the beam traces the outline)
        var play = UIKit.Button(m, "", Accent, new Vector2(0.5f, 0.4f), new Vector2(0, 40), new Vector2(760, 160), () => game.OnPlay(Game.PlayMode.Blast), 52);
        menuPlay = play.GetComponentInChildren<Text>();
        var craft = UIKit.Button(m, "", Green, new Vector2(0.5f, 0.4f), new Vector2(0, -150), new Vector2(760, 160), () => game.OnPlay(Game.PlayMode.Craft), 52);
        menuCraft = craft.GetComponentInChildren<Text>();
        LButton(m, "levels", Blue, new Vector2(0.5f, 0.4f), new Vector2(-195, -320), new Vector2(370, 120), () => game.OnLevels(Game.PlayMode.Blast), 46);
        LButton(m, "settings", Purple, new Vector2(0.5f, 0.4f), new Vector2(195, -320), new Vector2(370, 120), () => game.OnSettings(), 46);
        var bestRt = UIKit.Box(m, "Best", new Vector2(0.5f, 0.4f), new Vector2(0, -440), new Vector2(900, 70));
        menuBest = UIKit.Label(bestRt, "", 44, Color.white);

        var help = UIKit.Box(m, "Help", new Vector2(0.5f, 0.08f), Vector2.zero, new Vector2(1000, 200));
        Loc.Bind(UIKit.Label(help, "", 32, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, FontStyle.Normal), "help");
        if (Game.AdminBuild)
        {
            var adm = UIKit.Box(m, "Admin", new Vector2(0f, 1f), new Vector2(130, -50), new Vector2(220, 60));
            UIKit.Label(adm, "ADMIN", 40, new Color(1f, 0.85f, 0.3f));
        }
    }

    int menuLevel = 1, menuBestScore;

    public void ShowMenu(int level, int craftLevel, int best)
    {
        HideAll();
        menu.SetActive(true);
        menuLevel = level; menuBestScore = best;
        menuPlay.text = Loc.T("blast_play", level);
        menuCraft.text = Loc.T("craft_play", craftLevel);
        menuBest.text = best > 0 ? Loc.T("best", best) : "";
        StartCoroutine(UIKit.PopIn(title, 0.5f));
    }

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
    public void SetPowerLabel(float value, int state)
    {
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
    public void SetFit(bool visible, float fit, int state, float plateTopScreenY)
    {
        fitText.gameObject.SetActive(visible);
        if (!visible) return;
        int pct = Mathf.RoundToInt(fit * 100);
        if (state == 2)
        {
            fitText.text = Loc.T("overflow");
            fitText.color = new Color(1f, 0.35f, 0.35f);
        }
        else if (state == 1)
        {
            fitText.text = Loc.T("tight", pct);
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

    public void SetEnergy(float e, bool active)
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
        energyFillImg.color = active ? new Color(1f, 0.4f, 0.75f) : e < 0.02f ? new Color(0.6f, 0.6f, 0.7f) : new Color(0.35f, 0.95f, 1f);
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
        var card = Card(complete.transform, 1000);
        compTitle = CardText(card, "", 80, CardInk, -150, 220);
        for (int i = 0; i < 3; i++)
        {
            var rt = UIKit.Box(card, "Star", new Vector2(0.5f, 1f), new Vector2((i - 1) * 190, i == 1 ? -370 : -390),
                i == 1 ? new Vector2(190, 190) : new Vector2(160, 160));
            stars.Add(UIKit.Img(rt, UIKit.Icon(UIIcon.Star), Color.white));
        }
        compScore = CardText(card, "", 60, new Color(0.25f, 0.25f, 0.35f), -540);
        compAcc = CardText(card, "", 44, new Color(0.4f, 0.4f, 0.5f), -620);
        LButton(card, "next", Green, new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(560, 150), () => game.OnNext());
        LButton(card, "menu", Blue, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(560, 120), () => game.OnMenu(), 50);
    }

    public void ShowComplete(int level, int score, int starCount, string resultText)
    {
        complete.SetActive(true);
        compTitle.text = Loc.T("complete", level);
        compScore.text = Loc.T("score", score);
        compAcc.text = resultText;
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
        var card = Card(over.transform, 860);
        Loc.Bind(CardText(card, "", 90, new Color(0.9f, 0.3f, 0.35f), -120), "gameover");
        overScore = CardText(card, "", 66, new Color(0.25f, 0.25f, 0.35f), -260);
        overBest = CardText(card, "", 46, new Color(0.4f, 0.4f, 0.5f), -350);
        LButton(card, "retry", Accent, new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(560, 150), () => game.OnRetry());
        LButton(card, "menu", Blue, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(560, 120), () => game.OnMenu(), 50);
    }

    public void ShowOver(int score, int best, string message = null)
    {
        over.SetActive(true);
        overScore.text = Loc.T("score", score);
        overBest.text = message ?? Loc.T("best", best);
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
                () => game.OnSelectLevel(page * PerPage + slot + 1), 64);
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
    }

    Image tabBlast, tabCraft;

    void ChangePage(int d)
    {
        int pages = (LevelCount + PerPage - 1) / PerPage;
        page = (page + d + pages) % pages;
        RenderLevels(true);
    }

    public void ShowLevels(Game.PlayMode mode, int unlocked, System.Func<int, int> starsFor)
    {
        HideAll();
        levels.SetActive(true);
        lvMode = mode;
        lvUnlocked = unlocked;
        lvStarsFor = starsFor;
        page = Mathf.Clamp((unlocked - 1) / PerPage, 0, (LevelCount - 1) / PerPage); // open on the current page
        RenderLevels(true);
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
            b.interactable = open;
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
    // ---------------- SETTINGS ----------------
    void BuildSettings()
    {
        settings = Panel("Settings", true);
        var card = Card(settings.transform, 1260);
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

    public void ShowSettings(bool soundOn, bool vibOn)
    {
        settings.SetActive(true);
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
    }

    void Update()
    {
        if (menu != null && menu.activeSelf && title != null)
        {
            float t = Time.unscaledTime;
            title.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.4f) * 3f);
            title.anchoredPosition = new Vector2(0, Mathf.Sin(t * 2f) * 14f);
        }
    }
}
