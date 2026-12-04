using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>More screens of the UI: the market grid, the player / level details popup, the
/// gold shop popup (buying gold comes later: the buy button only says so for now) and the
/// opening intro with the game's name and "created by karApplication".</summary>
public partial class UIManager
{
    // =====================================================================================
    // market / inventory grid: every item of the tab as a tile; tapping one opens its card
    // =====================================================================================
    RectTransform shopGridRoot, shopGridContent;
    ScrollRect shopGridScroll;
    Text shopGridEmpty;
    GameObject[] shopPager;
    bool shopDetail;

    class TileRefs { public RectTransform root; public Image bg, accent, icon, statusBg; public Text name, status; }
    readonly List<TileRefs> shopTiles = new List<TileRefs>();

    void BuildShopGrid(Transform s)
    {
        shopGridRoot = UIKit.Rect(s, "Grid", Vector2.zero, Vector2.one, new Vector2(40, 40), new Vector2(-40, -345));
        var vp = shopGridRoot.gameObject.AddComponent<Image>();
        vp.color = new Color(0, 0, 0, 0.001f); // catches drags for scrolling
        shopGridRoot.gameObject.AddComponent<RectMask2D>();
        shopGridContent = UIKit.Rect(shopGridRoot, "Content", new Vector2(0, 1), new Vector2(1, 1));
        shopGridContent.pivot = new Vector2(0.5f, 1f);
        var grid = shopGridContent.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(316, 400);
        grid.spacing = new Vector2(20, 24);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.padding = new RectOffset(0, 0, 10, 40);
        var fit = shopGridContent.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        shopGridScroll = shopGridRoot.gameObject.AddComponent<ScrollRect>();
        shopGridScroll.content = shopGridContent;
        shopGridScroll.viewport = shopGridRoot;
        shopGridScroll.horizontal = false;
        shopGridScroll.movementType = ScrollRect.MovementType.Elastic;
        shopGridScroll.scrollSensitivity = 40f;
        var em = UIKit.Box(shopGridRoot, "Empty", new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(900, 200));
        shopGridEmpty = UIKit.Label(em, "", 40, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, FontStyle.Normal);
        shopGridEmpty.horizontalOverflow = HorizontalWrapMode.Wrap;
    }

    TileRefs NewTile(int slot)
    {
        var rt = UIKit.Rect(shopGridContent, "Tile", Vector2.zero, Vector2.one);
        var t = new TileRefs { root = rt };
        var sh = UIKit.Img(rt, UIKit.Rounded, new Color(0, 0, 0, 0.28f), true);
        sh.rectTransform.offsetMin = new Vector2(0, -12); sh.rectTransform.offsetMax = new Vector2(0, -12);
        t.bg = rt.gameObject.AddComponent<Image>();
        t.bg.sprite = UIKit.Rounded; t.bg.type = Image.Type.Sliced; t.bg.color = CardDark;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = t.bg;
        b.onClick.AddListener(() => OpenShopItem(slot));
        rt.gameObject.AddComponent<PressScale>();
        var acc = UIKit.Rect(rt, "Accent", new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -14), new Vector2(-18, -6));
        t.accent = acc.gameObject.AddComponent<Image>();
        t.accent.sprite = UIKit.Rounded; t.accent.type = Image.Type.Sliced; t.accent.raycastTarget = false;
        var halo = UIKit.Box(rt, "Halo", new Vector2(0.5f, 1f), new Vector2(0, -130), new Vector2(210, 210));
        UIKit.Img(halo, UIKit.Circle, new Color(1, 1, 1, 0.06f));
        t.icon = UIKit.Img(halo, null, Color.white);
        t.icon.preserveAspect = true;
        var nm = UIKit.Rect(rt, "Name", new Vector2(0, 0), new Vector2(1, 0), new Vector2(12, 92), new Vector2(-12, 168));
        t.name = UIKit.Label(nm, "", 32, Color.white);
        t.name.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.name.resizeTextForBestFit = true; t.name.resizeTextMinSize = 20; t.name.resizeTextMaxSize = 32;
        var st = UIKit.Box(rt, "Status", new Vector2(0.5f, 0f), new Vector2(0, 52), new Vector2(276, 62));
        t.statusBg = UIKit.Img(st, UIKit.Rounded, Color.white, true);
        t.status = UIKit.Label(st, "", 26, new Color(0.2f, 0.15f, 0.05f));
        t.status.GetComponent<Shadow>().enabled = false;
        t.status.resizeTextForBestFit = true; t.status.resizeTextMinSize = 16; t.status.resizeTextMaxSize = 26;
        t.status.horizontalOverflow = HorizontalWrapMode.Wrap;
        return t;
    }

    static readonly Color TileOwned = new Color(0.45f, 0.9f, 0.6f), TileLocked = new Color(0.75f, 0.76f, 0.85f), TilePrice = new Color(1f, 0.8f, 0.25f);

    /// <summary>Icon, name and status (owned / price / locked) of one item of the shop tab.</summary>
    void TileInfo(int i, int pl, TileRefs t)
    {
        Sprite icon; string name, status; Color stCol, accent; bool on = false;
        switch (shopTab)
        {
            case 1:
            {
                var a = Abilities.Get(i);
                icon = GunArt.Ability(i); name = Loc.T("ab_" + a.key + "_name"); accent = a.color;
                if (shopInventory) { int have = Abilities.Count(i); status = Loc.T("have", have); stCol = have > 0 ? TileOwned : TileLocked; }
                else if (pl < a.reqLevel) { status = Loc.T("req_lv", a.reqLevel); stCol = TileLocked; }
                else { status = Loc.T("price", a.price); stCol = TilePrice; }
                break;
            }
            case 3:
            {
                var o = Cosmetics.Outfits[i];
                icon = GunArt.AlienIcon(Cosmetics.CharEquipped, i); name = Loc.T("of_" + o.key + "_name");
                accent = i == 0 ? new Color(0.6f, 0.9f, 0.6f) : Color.Lerp(o.trim, o.main, 0.3f);
                on = Cosmetics.OutfitEquipped == i;
                if (Cosmetics.OutfitOwned(i)) { status = Loc.T(on ? "equipped" : "owned"); stCol = TileOwned; }
                else if (pl < o.reqLevel) { status = Loc.T("req_lv", o.reqLevel); stCol = TileLocked; }
                else { status = o.price > 0 ? Loc.T("price", o.price) : Loc.T("free"); stCol = TilePrice; }
                break;
            }
            case 4:
            {
                var k = Cosmetics.Skins[i];
                icon = GunArt.SkinIcon(i); name = Loc.T("sk_" + k.key + "_name"); accent = k.b;
                on = shopInventory && (Cosmetics.SkinOn(Progress.Equipped(false)) == i || Cosmetics.SkinOn(Progress.Equipped(true)) == i);
                if (Cosmetics.SkinOwned(i)) { status = Loc.T(on ? "equipped" : "owned"); stCol = TileOwned; }
                else if (pl < k.reqLevel) { status = Loc.T("req_lv", k.reqLevel); stCol = TileLocked; }
                else { status = Loc.T("price", k.price); stCol = TilePrice; }
                break;
            }
            case 5:
            {
                var g = Guns.Get(i);
                icon = GunArt.Icon(i); name = GunName(i); accent = g.fx == GunFx.Prism ? new Color(0.85f, 0.9f, 1f) : g.color;
                status = Loc.T("up_title"); stCol = TilePrice;
                break;
            }
            default:
            {
                var g = Guns.Get(i);
                icon = GunArt.Icon(i, shopInventory ? Cosmetics.SkinOn(i) : -1); name = GunName(i);
                accent = g.fx == GunFx.Prism ? new Color(0.85f, 0.9f, 1f) : g.color;
                on = shopInventory && (Progress.Equipped(false) == i || Progress.Equipped(true) == i);
                if (Progress.Owned(i)) { status = Loc.T(on ? "equipped" : "owned"); stCol = TileOwned; }
                else if (pl < g.reqLevel) { status = Loc.T("req_lv", g.reqLevel); stCol = TileLocked; }
                else { status = Loc.T("price", g.price); stCol = TilePrice; }
                break;
            }
        }
        t.icon.sprite = icon;
        t.name.text = name;
        t.status.text = status;
        t.statusBg.color = stCol;
        t.accent.color = accent;
        t.bg.color = on ? Color.Lerp(CardDark, accent, 0.28f) : CardDark;
    }

    void RefreshShopGrid()
    {
        int pl = Progress.Level;
        for (int k = 0; k < shopList.Count; k++)
        {
            if (k >= shopTiles.Count) shopTiles.Add(NewTile(k));
            var t = shopTiles[k];
            if (!t.root.gameObject.activeSelf) t.root.gameObject.SetActive(true);
            TileInfo(shopList[k], pl, t);
        }
        for (int k = shopList.Count; k < shopTiles.Count; k++) shopTiles[k].root.gameObject.SetActive(false);
        shopGridEmpty.gameObject.SetActive(shopList.Count == 0);
        if (shopList.Count == 0) shopGridEmpty.text = Loc.T(shopTab == 4 ? "skin_empty" : "ab_empty");
    }

    void OpenShopItem(int slot)
    {
        if (slot >= shopList.Count) return;
        shopPos = slot;
        shopDetail = true;
        RefreshShop();
        StartCoroutine(UIKit.PopIn(shopCard, 0.25f));
    }

    /// <summary>Back in the shop: from an item's card to the grid, from the grid to the menu.</summary>
    void ShopBack()
    {
        if (shopDetail) { shopDetail = false; RefreshShop(); return; }
        game.OnMenu();
    }

    void ApplyShopMode()
    {
        shopCard.gameObject.SetActive(shopDetail);
        if (shopPager != null) foreach (var go in shopPager) go.SetActive(shopDetail);
        shopGridRoot.gameObject.SetActive(!shopDetail);
        if (!shopDetail)
        {
            if (shopAdminHint != null) shopAdminHint.gameObject.SetActive(false);
            RefreshShopGrid();
        }
    }

    // =====================================================================================
    // tappable header pieces
    // =====================================================================================
    static void Tappable(RectTransform rt, System.Action onClick)
    {
        var img = rt.GetComponentInChildren<Image>();
        if (img == null) return;
        img.raycastTarget = true;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => onClick());
        rt.gameObject.AddComponent<PressScale>();
    }

    // =====================================================================================
    // player + level details popup (tap the player level in the menu)
    // =====================================================================================
    GameObject profilePanel;
    int menuCraftLevel = 1;

    Text PopLabel(RectTransform card, string s, int size, Color c, Vector2 aMin, Vector2 aMax, TextAnchor al = TextAnchor.MiddleLeft, FontStyle st = FontStyle.Bold)
    {
        var rt = UIKit.Rect(card, "L", aMin, aMax);
        var t = UIKit.Label(rt, s, size, c, al, st);
        t.GetComponent<Shadow>().enabled = false;
        return t;
    }

    public void ShowProfile()
    {
        if (profilePanel != null) Destroy(profilePanel);
        profilePanel = Panel("Profile", true);
        profilePanel.SetActive(true);
        var card = Card(profilePanel.transform, 1380);
        int pl = Progress.Level, xp = Progress.Xp, need = Progress.XpNeed(pl);
        var title = UIKit.Box(card, "Title", new Vector2(0.5f, 1f), new Vector2(0, -85), new Vector2(800, 100));
        var tt = UIKit.Label(title, Loc.T("player_detail"), 60, CardInk); tt.GetComponent<Shadow>().enabled = false;

        // the pilot, its level and XP
        var av = UIKit.Box(card, "Avatar", new Vector2(0f, 1f), new Vector2(190, -300), new Vector2(240, 240));
        UIKit.Img(av, UIKit.Circle, new Color(0.3f, 0.55f, 0.95f, 0.15f));
        UIKit.Img(av, GunArt.AlienIcon(Cosmetics.CharEquipped, Cosmetics.OutfitEquipped), Color.white).preserveAspect = true;
        var info = UIKit.Rect(card, "Info", new Vector2(0, 1), new Vector2(1, 1), new Vector2(340, -420), new Vector2(-40, -180));
        PopLabel(info, Loc.T("pd_level"), 32, new Color(0.45f, 0.47f, 0.6f), new Vector2(0, 0.78f), new Vector2(1, 1f), TextAnchor.MiddleLeft, FontStyle.Normal);
        PopLabel(info, Loc.T("player_lv", pl), 54, CardInk, new Vector2(0, 0.52f), new Vector2(1, 0.8f));
        var bar = UIKit.Rect(info, "Bar", new Vector2(0, 0.3f), new Vector2(1, 0.46f));
        var fill = XpBar(bar, out var bl); bl.gameObject.SetActive(false);
        SetBar(fill, (float)xp / Mathf.Max(1, need));
        PopLabel(info, Loc.T("pd_xp") + ":  " + xp + " / " + need, 30, new Color(0.3f, 0.32f, 0.45f), new Vector2(0, 0.14f), new Vector2(1, 0.3f), TextAnchor.MiddleLeft, FontStyle.Normal);
        PopLabel(info, Loc.T("pd_next", Mathf.Max(0, need - xp)), 30, new Color(0.25f, 0.55f, 0.95f), new Vector2(0, 0f), new Vector2(1, 0.15f));

        // levels and collection
        var sec = UIKit.Box(card, "Sec", new Vector2(0.5f, 1f), new Vector2(0, -490), new Vector2(780, 80));
        UIKit.Img(sec, UIKit.Rounded, new Color(0.3f, 0.55f, 0.95f, 0.14f), true);
        var stt = UIKit.Label(sec, Loc.T("pd_levels"), 40, new Color(0.25f, 0.45f, 0.85f)); stt.GetComponent<Shadow>().enabled = false;
        int guns = 0; for (int i = 0; i < Guns.All.Length; i++) if (Progress.Owned(i)) guns++;
        int outfits = 0; for (int i = 0; i < Cosmetics.Outfits.Length; i++) if (Cosmetics.OutfitOwned(i)) outfits++;
        int skins = 0; for (int i = 0; i < Cosmetics.Skins.Length; i++) if (Cosmetics.SkinOwned(i)) skins++;
        string[,] rows =
        {
            { Loc.T("pd_blast"), Loc.T("mode_lv", menuLevel) },
            { Loc.T("pd_craft"), Loc.T("mode_lv", menuCraftLevel) },
            { Loc.T("pd_best"), menuBestScore.ToString() },
            { Loc.T("pd_gold"), Progress.Gold.ToString() },
            { Loc.T("pd_guns"), guns + " / " + Guns.All.Length },
            { Loc.T("pd_outfits"), outfits + " / " + Cosmetics.Outfits.Length },
            { Loc.T("pd_skins"), skins + " / " + Cosmetics.Skins.Length },
        };
        for (int r = 0; r < rows.GetLength(0); r++)
        {
            float y = -580 - r * 86;
            var row = UIKit.Box(card, "Row", new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(780, 74));
            UIKit.Img(row, UIKit.Rounded, new Color(0.2f, 0.2f, 0.3f, r % 2 == 0 ? 0.06f : 0.02f), true);
            PopLabel(row, rows[r, 0], 34, new Color(0.3f, 0.32f, 0.45f), new Vector2(0.04f, 0), new Vector2(0.6f, 1), TextAnchor.MiddleLeft, FontStyle.Normal);
            PopLabel(row, rows[r, 1], 36, CardInk, new Vector2(0.5f, 0), new Vector2(0.96f, 1), TextAnchor.MiddleRight);
        }
        LButton(card, "close", Accent, new Vector2(0.5f, 0f), new Vector2(0, 95), new Vector2(520, 120), () => { Destroy(profilePanel); profilePanel = null; }, 50);
        StartCoroutine(UIKit.PopIn(card, 0.3f));
    }

    // =====================================================================================
    // gold shop popup (tap the gold in the menu or the market). Real purchases come later:
    // for now BUY only tells the player it is coming soon
    // =====================================================================================
    GameObject goldPanel;
    static readonly int[] GoldPackAmount = { 1000, 3300, 6000, 13000, 28000 };
    static readonly int[] GoldPackBonus = { 0, 10, 20, 30, 40 };
    static readonly string[] GoldPackPrice = { "$0.99", "$2.99", "$4.99", "$9.99", "$19.99" };

    public void ShowGoldShop()
    {
        if (goldPanel != null) Destroy(goldPanel);
        goldPanel = Panel("GoldShop", true);
        goldPanel.SetActive(true);
        var card = Card(goldPanel.transform, 1420);
        var title = UIKit.Box(card, "Title", new Vector2(0.5f, 1f), new Vector2(0, -85), new Vector2(800, 100));
        var tt = UIKit.Label(title, Loc.T("gold_shop"), 60, CardInk); tt.GetComponent<Shadow>().enabled = false;
        var sub = UIKit.Box(card, "Sub", new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(800, 60));
        var stt = UIKit.Label(sub, Loc.T("gold_pick"), 34, new Color(0.4f, 0.42f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Normal); stt.GetComponent<Shadow>().enabled = false;

        int selected = 1;
        var rowBg = new Image[GoldPackAmount.Length];
        System.Action paint = () =>
        {
            for (int i = 0; i < rowBg.Length; i++) rowBg[i].color = i == selected ? new Color(1f, 0.8f, 0.25f) : new Color(0.93f, 0.94f, 0.97f);
        };
        for (int i = 0; i < GoldPackAmount.Length; i++)
        {
            int idx = i;
            var row = UIKit.Box(card, "Pack", new Vector2(0.5f, 1f), new Vector2(0, -290 - i * 168), new Vector2(780, 148));
            rowBg[i] = row.gameObject.AddComponent<Image>();
            rowBg[i].sprite = UIKit.Rounded; rowBg[i].type = Image.Type.Sliced;
            var b = row.gameObject.AddComponent<Button>();
            b.targetGraphic = rowBg[i];
            b.onClick.AddListener(() => { selected = idx; paint(); });
            row.gameObject.AddComponent<PressScale>();
            var coin = UIKit.Box(row, "Coin", new Vector2(0f, 0.5f), new Vector2(85, 0), new Vector2(96 + i * 6, 96 + i * 6));
            UIKit.Img(coin, GunArt.Coin, Color.white).preserveAspect = true;
            PopLabel(row, Loc.T("gold_pack", GoldPackAmount[i]), 44, CardInk, new Vector2(0.2f, 0.42f), new Vector2(0.72f, 0.95f));
            if (GoldPackBonus[i] > 0)
                PopLabel(row, Loc.T("gold_bonus", GoldPackBonus[i]), 30, new Color(0.2f, 0.65f, 0.35f), new Vector2(0.2f, 0.08f), new Vector2(0.72f, 0.45f));
            var pr = UIKit.Box(row, "Price", new Vector2(1f, 0.5f), new Vector2(-120, 0), new Vector2(200, 84));
            UIKit.Img(pr, UIKit.Rounded, new Color(0.25f, 0.8f, 0.5f), true);
            UIKit.Label(pr, GoldPackPrice[i], 38, Color.white);
        }
        paint();
        var noteRt = UIKit.Box(card, "Note", new Vector2(0.5f, 0f), new Vector2(0, 225), new Vector2(800, 70));
        var note = UIKit.Label(noteRt, "", 34, Accent);
        note.GetComponent<Shadow>().enabled = false;
        LButton(card, "buy_now", Green, new Vector2(0.5f, 0f), new Vector2(-200, 100), new Vector2(370, 120), () =>
        {
            note.text = Loc.T("gold_soon");
            StartCoroutine(UIKit.PopIn(noteRt, 0.25f));
        }, 48);
        LButton(card, "cancel", new Color(0.55f, 0.57f, 0.68f), new Vector2(0.5f, 0f), new Vector2(200, 100), new Vector2(370, 120), () => { Destroy(goldPanel); goldPanel = null; }, 48);
        StartCoroutine(UIKit.PopIn(card, 0.3f));
    }

    public void TourCloseOverlays() => CloseOverlays();
    public void TourOpenItem(int slot) => OpenShopItem(slot);

    void CloseOverlays()
    {
        if (profilePanel != null) { Destroy(profilePanel); profilePanel = null; }
        if (goldPanel != null) { Destroy(goldPanel); goldPanel = null; }
    }

    // =====================================================================================
    // opening intro: the game's name in the menu's colours, "created by karApplication" below
    // =====================================================================================
    void BuildIntro()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-autotour" || a == "-autoshot") return; // automated screenshot runs skip it
        var rt = UIKit.Rect(root, "Intro", Vector2.zero, Vector2.one);
        var pal = GradientBackground.ForLevel(Mathf.Max(1, PlayerPrefs.GetInt("level", 1)));
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = Color.white; bg.raycastTarget = true;
        var vg = rt.gameObject.AddComponent<VertexGradient>();
        vg.top = pal.top; vg.bottom = pal.bottom;
        var cg = rt.gameObject.AddComponent<CanvasGroup>();
        bool skip = false;
        var tap = rt.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(() => skip = true);

        var burst = UIKit.Box(rt, "Burst", new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1100, 1100));
        UIKit.Img(burst, GunArt.Burst, new Color(1f, 1f, 1f, 0.22f));
        var logo = UIKit.Box(rt, "Logo", new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1000, 420));
        var t1 = UIKit.Label(logo, "BLAST", 215, Color.white);
        t1.rectTransform.offsetMin = new Vector2(0, 110); t1.rectTransform.offsetMax = new Vector2(0, 110);
        t1.rectTransform.localRotation = Quaternion.Euler(0, 0, 4f);
        StyleLogoText(t1, new Color(1f, 0.96f, 0.45f), new Color(1f, 0.48f, 0.12f), new Color(0.28f, 0.06f, 0.32f), 9f, 18f);
        var ribbon = UIKit.Box(logo, "Ribbon", new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(700, 140));
        ribbon.localRotation = Quaternion.Euler(0, 0, -3f);
        var rsh = UIKit.Img(ribbon, UIKit.Rounded, new Color(0.28f, 0.06f, 0.32f, 0.9f), true);
        rsh.rectTransform.offsetMin = new Vector2(0, -14); rsh.rectTransform.offsetMax = new Vector2(0, -14);
        UIKit.Img(ribbon, UIKit.Rounded, new Color(0.98f, 0.32f, 0.55f), true);
        var shine = UIKit.Img(ribbon, UIKit.Rounded, new Color(1f, 1f, 1f, 0.22f), true);
        shine.rectTransform.anchorMin = new Vector2(0, 0.55f);
        shine.rectTransform.offsetMin = new Vector2(16, 0); shine.rectTransform.offsetMax = new Vector2(-16, -10);
        var t2 = UIKit.Label(ribbon, "THE PLATE", 96, Color.white);
        StyleLogoText(t2, Color.white, new Color(1f, 0.9f, 0.95f), new Color(0.35f, 0.05f, 0.25f), 5f, 8f);

        var credit = UIKit.Box(rt, "Credit", new Vector2(0.5f, 0.55f), new Vector2(0, -330), new Vector2(1000, 90));
        var ccg = credit.gameObject.AddComponent<CanvasGroup>();
        ccg.alpha = 0f;
        var c1 = UIKit.Label(credit, "created by karApplication", 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        c1.gameObject.AddComponent<Outline>().effectColor = new Color(0.28f, 0.06f, 0.32f, 0.85f);
        StartCoroutine(IntroRun(rt, cg, logo, burst, credit, ccg, () => skip));
    }

    IEnumerator IntroRun(RectTransform rt, CanvasGroup cg, RectTransform logo, RectTransform burst, RectTransform credit, CanvasGroup ccg, System.Func<bool> skipped)
    {
        float e = 0f;
        const float hold = 2.9f;
        logo.localScale = Vector3.zero;
        while (e < hold && !skipped())
        {
            e += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(e / 0.65f);
            float s = Ease.OutBack(k) * (1f + 0.03f * Mathf.Sin(e * 3.2f));
            logo.localScale = new Vector3(s, s, 1f);
            logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(e * 1.4f) * 2.5f);
            burst.localRotation = Quaternion.Euler(0, 0, -e * 14f);
            float c = Mathf.Clamp01((e - 0.8f) / 0.5f);
            ccg.alpha = c;
            credit.anchoredPosition = new Vector2(0, -330 - 30f * (1f - Ease.OutCubic(c)));
            yield return null;
        }
        float f = 0f;
        while (f < 0.45f)
        {
            f += Time.unscaledDeltaTime;
            cg.alpha = 1f - f / 0.45f;
            yield return null;
        }
        Destroy(rt.gameObject);
    }
}
