using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>More screens of the UI: the market grid, the player / level details popup, the
/// gold shop popup (gold packs bought through Google Play Billing, see PlayServices) and the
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
        int ik = 0, ia = 0, ib = -1; string name, status; Color stCol, accent; bool on = false;
        switch (shopTab)
        {
            case 1:
            {
                var a = Abilities.Get(i);
                ik = 1; ia = i; name = Loc.T("ab_" + a.key + "_name"); accent = a.color;
                if (shopInventory) { int have = Abilities.Count(i); status = Loc.T("have", have); stCol = have > 0 ? TileOwned : TileLocked; }
                else if (pl < a.reqLevel) { status = Loc.T("req_lv", a.reqLevel); stCol = TileLocked; }
                else { status = Loc.T("price", a.price); stCol = TilePrice; }
                break;
            }
            case 3:
            {
                var o = Cosmetics.Outfits[i];
                ik = 2; ia = Cosmetics.CharEquipped; ib = i; name = Loc.T("of_" + o.key + "_name");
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
                ik = 0; ia = 0; ib = i; name = Loc.T("sk_" + k.key + "_name"); accent = k.b;
                on = shopInventory && (Cosmetics.SkinOn(Progress.Equipped(false)) == i || Cosmetics.SkinOn(Progress.Equipped(true)) == i);
                if (Cosmetics.SkinOwned(i)) { status = Loc.T(on ? "equipped" : "owned"); stCol = TileOwned; }
                else if (pl < k.reqLevel) { status = Loc.T("req_lv", k.reqLevel); stCol = TileLocked; }
                else { status = Loc.T("price", k.price); stCol = TilePrice; }
                break;
            }
            case 5:
            {
                var g = Guns.Get(i);
                ia = i; name = GunName(i); accent = g.fx == GunFx.Prism ? new Color(0.85f, 0.9f, 1f) : g.color;
                status = Loc.T("up_title"); stCol = TilePrice;
                break;
            }
            default:
            {
                var g = Guns.Get(i);
                ia = i; ib = shopInventory ? Cosmetics.SkinOn(i) : -1; name = GunName(i);
                accent = g.fx == GunFx.Prism ? new Color(0.85f, 0.9f, 1f) : g.color;
                on = shopInventory && (Progress.Equipped(false) == i || Progress.Equipped(true) == i);
                if (Progress.Owned(i)) { status = Loc.T(on ? "equipped" : "owned"); stCol = TileOwned; }
                else if (pl < g.reqLevel) { status = Loc.T("req_lv", g.reqLevel); stCol = TileLocked; }
                else { status = Loc.T("price", g.price); stCol = TilePrice; }
                break;
            }
        }
        SetArt(t.icon, ik, ia, ib);
        t.name.text = name;
        t.status.text = status;
        t.statusBg.color = stCol;
        t.accent.color = accent;
        t.bg.color = on ? Color.Lerp(CardDark, accent, 0.28f) : CardDark;
    }

    // which art an Image waits for: a newer request wins over an older one
    readonly Dictionary<Image, int> artStamp = new Dictionary<Image, int>();
    int artStampNext;

    /// <summary>Shows a market icon (kind 0 = gun with skin b, 1 = ability, 2 = pilot a in
    /// outfit b): at once when it is built already, else the slot stays empty while it is built
    /// in the background and pops in when ready, so the market never waits for art.</summary>
    void SetArt(Image img, int kind, int a, int b)
    {
        int stamp = ++artStampNext;
        artStamp[img] = stamp;
        bool now = true;
        System.Action<Sprite> put = s =>
        {
            if (img == null || s == null || !artStamp.TryGetValue(img, out int cur) || cur != stamp) return;
            img.sprite = s;
            img.enabled = true;
            if (!now && img.gameObject.activeInHierarchy) StartCoroutine(UIKit.PopIn(img.transform, 0.2f));
        };
        bool ready = kind == 0 ? GunArt.IconAsync(a, b, put) : kind == 1 ? GunArt.AbilityAsync(a, put) : GunArt.AlienIconAsync(a, b, put);
        now = false;
        if (!ready) img.enabled = false;
    }

    /// <summary>Menu idle time: builds the market's tiles ahead (one a frame), so the first
    /// visit to the market does not create them all at once.</summary>
    void PrebuildShopTiles()
    {
        if (shopGridContent == null || shopTiles.Count >= Guns.All.Length) return;
        var t = NewTile(shopTiles.Count);
        t.root.gameObject.SetActive(false);
        shopTiles.Add(t);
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
    // gold shop popup (tap the gold in the menu or the market). BUY opens the Google Play
    // purchase sheet; prices come from the store (the fixed ones are only shown until then)
    // =====================================================================================
    GameObject goldPanel;
    static readonly int[] GoldPackAmount = { 1000, 3300, 6000, 13000, 28000 };
    static readonly int[] GoldPackBonus = { 0, 0, 0, 0, 0 }; // no "+% bonus" labels: the value per dollar is not steadily better on bigger packs
    static readonly string[] GoldPackPrice = { "$0.40", "$1.00", "$2.00", "$4.00", "$10.00" };

    /// <summary>Gold a Play product id gives (ReleaseConfig.GoldProductIds[i] -> GoldPackAmount[i]).</summary>
    public static int GoldForProduct(string productId)
    {
        int i = System.Array.IndexOf(ReleaseConfig.GoldProductIds, productId);
        return i >= 0 && i < GoldPackAmount.Length ? GoldPackAmount[i] : 0;
    }

    Text goldNote;
    RectTransform goldNoteRt;
    Text[] goldPriceTexts;

    void OnPurchaseResult(bool ok, string key)
    {
        menuGold.text = Progress.Gold.ToString();
        RefreshGoldTexts();
        if (goldPanel == null || goldNote == null) return;
        goldNote.text = Loc.T(key);
        goldNote.color = ok ? new Color(0.2f, 0.65f, 0.35f) : Accent;
        StartCoroutine(UIKit.PopIn(goldNoteRt, 0.25f));
        if (ok) Haptics.Pulse(40);
    }

    void RefreshGoldPrices()
    {
        if (goldPanel == null || goldPriceTexts == null || PlayServices.I == null) return;
        for (int i = 0; i < goldPriceTexts.Length; i++)
        {
            string p = PlayServices.I.Price(i);
            if (p != null) goldPriceTexts[i].text = p;
        }
    }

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
        goldPriceTexts = new Text[GoldPackAmount.Length];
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
            goldPriceTexts[i] = UIKit.Label(pr, GoldPackPrice[i], 38, Color.white);
            goldPriceTexts[i].resizeTextForBestFit = true; goldPriceTexts[i].resizeTextMinSize = 22; goldPriceTexts[i].resizeTextMaxSize = 38;
            goldPriceTexts[i].horizontalOverflow = HorizontalWrapMode.Wrap;
        }
        paint();
        RefreshGoldPrices();
        var noteRt = UIKit.Box(card, "Note", new Vector2(0.5f, 0f), new Vector2(0, 225), new Vector2(800, 70));
        var note = UIKit.Label(noteRt, "", 34, Accent);
        note.GetComponent<Shadow>().enabled = false;
        goldNote = note; goldNoteRt = noteRt;
        LButton(card, "buy_now", Green, new Vector2(0.5f, 0f), new Vector2(-200, 100), new Vector2(370, 120), () =>
        {
            var ps = PlayServices.I;
            if (ps != null && ps.CanBuy(selected))
            {
                note.text = Loc.T("buy_wait");
                note.color = new Color(0.4f, 0.42f, 0.55f);
                ps.Buy(selected);
            }
            else
            {
                note.text = Loc.T("store_off");
                note.color = Accent;
            }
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
        if (lbPanel != null) { Destroy(lbPanel); lbPanel = null; }
    }

    // =====================================================================================
    // opening intro (about 5.3 s, tap to skip): the lights come up on the level's colours, a
    // laser sweeps across, the letters of BLAST slam in one by one with sparks, the THE PLATE
    // ribbon unrolls and a shine runs over it, then "created by" fades in and karApplication
    // is typed out with a cursor and an underline before everything zooms and fades away.
    // It sits on its own canvas above everything, and its clock ignores the long first frames
    // while the game is still loading (those used to eat the whole intro).
    // =====================================================================================
    /// <summary>Seconds into the intro while it plays, -1 when there is none.</summary>
    public float IntroClock { get; private set; } = -1f;

    class IntroSpark { public RectTransform rt; public Image img; public Vector2 vel; public float life, max, grav; }

    static Sprite introVignette;

    static Sprite IntroVignette
    {
        get
        {
            if (introVignette != null) return introVignette;
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.7f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.15f, r));
                px[y * S + x] = new Color32(0, 0, 0, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            introVignette = Sprite.Create(tex, new UnityEngine.Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100);
            return introVignette;
        }
    }

    void BuildIntro()
    {
        bool shots = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
        {
            if (a == "-autotour" || a == "-autoshot") return; // automated screenshot runs skip it
            if (a == "-introtour") shots = true;
        }
        var go = new GameObject("IntroCanvas");
        var cv = go.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 500;
        var sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(RefW, 1920);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        sc.matchWidthOrHeight = 0f;
        go.AddComponent<GraphicRaycaster>();
        IntroClock = 0f;
        StartCoroutine(IntroPlay(go, shots));
    }

    IEnumerator IntroPlay(GameObject go, bool fixedStep)
    {
        var rt = UIKit.Rect(go.transform, "Intro", Vector2.zero, Vector2.one);
        var pal = GradientBackground.ForLevel(Mathf.Max(1, PlayerPrefs.GetInt("level", 1)));
        var catcher = rt.gameObject.AddComponent<Image>();
        catcher.color = new Color(0f, 0f, 0f, 0f); catcher.raycastTarget = true; // taps skip it
        // everything but the logo lives on the stage, which fades out at the end while the logo
        // flies onto the menu's own logo
        var stage = UIKit.Rect(rt, "Stage", Vector2.zero, Vector2.one);
        var cg = stage.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        var bg = UIKit.Img(stage, null, Color.white);
        var vg = bg.gameObject.AddComponent<VertexGradient>();
        vg.top = pal.top; vg.bottom = pal.bottom;
        bool skip = false;
        var tap = rt.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(() => skip = true);

        Color ink = new Color(0.28f, 0.06f, 0.32f);
        Color gold = new Color(1f, 0.86f, 0.35f);
        var center = UIKit.Rect(stage, "Center", new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f));

        // light rays behind the logo, a soft halo and drifting motes
        var halo = UIKit.Box(center, "Halo", Vector2.one * 0.5f, new Vector2(0, 20), new Vector2(1300, 1000));
        var haloImg = UIKit.Img(halo, UIKit.Circle, new Color(1f, 0.95f, 0.8f, 0f));
        var burst = UIKit.Box(center, "Burst", Vector2.one * 0.5f, new Vector2(0, 20), new Vector2(1500, 1500));
        var burstImg = UIKit.Img(burst, GunArt.Burst, new Color(1f, 1f, 1f, 0f));
        var motes = new List<IntroSpark>();
        for (int i = 0; i < 30; i++)
        {
            float s = Random.Range(6f, 17f);
            var m = UIKit.Box(stage, "Mote", new Vector2(0.5f, 0.5f), new Vector2(Random.Range(-560f, 560f), Random.Range(-1250f, 1250f)), new Vector2(s, s));
            var mi = UIKit.Img(m, UIKit.Circle, new Color(1f, 1f, 1f, 0f));
            motes.Add(new IntroSpark { rt = m, img = mi, vel = new Vector2(Random.Range(-12f, 12f), Random.Range(45f, 130f)), max = Random.Range(0.18f, 0.55f), life = Random.value * 6f });
        }

        // the laser that sweeps across before the letters land
        var laser = UIKit.Box(center, "Laser", Vector2.one * 0.5f, new Vector2(0, 110), new Vector2(0, 90));
        laser.localRotation = Quaternion.Euler(0, 0, 4f);
        var laserGlow = UIKit.Img(laser, UIKit.Circle, new Color(1f, 0.55f, 0.75f, 0.55f));
        var laserCore = UIKit.Box(laser, "Core", Vector2.one * 0.5f, Vector2.zero, new Vector2(0, 14));
        laserCore.anchorMin = new Vector2(0f, 0.5f); laserCore.anchorMax = new Vector2(1f, 0.5f); laserCore.sizeDelta = new Vector2(0, 14);
        var laserCoreImg = UIKit.Img(laserCore, UIKit.Rounded, Color.white, true);

        // BLAST, one letter at a time
        var logoLayer = UIKit.Rect(rt, "LogoLayer", new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f));
        var logo = UIKit.Box(logoLayer, "Logo", Vector2.one * 0.5f, Vector2.zero, new Vector2(1000, 420));
        var blast = UIKit.Box(logo, "Blast", Vector2.one * 0.5f, new Vector2(0, 110), new Vector2(1000, 240));
        blast.localRotation = Quaternion.Euler(0, 0, 4f);
        const string word = "BLAST";
        var letters = new RectTransform[word.Length];
        var letterCg = new CanvasGroup[word.Length];
        var widths = new float[word.Length];
        float total = 0f;
        for (int i = 0; i < word.Length; i++)
        {
            var b = UIKit.Box(blast, "L" + i, Vector2.one * 0.5f, Vector2.zero, new Vector2(240, 260));
            var t = UIKit.Label(b, word[i].ToString(), 215, Color.white);
            StyleLogoText(t, new Color(1f, 0.96f, 0.45f), new Color(1f, 0.48f, 0.12f), ink, 9f, 18f);
            widths[i] = t.preferredWidth;
            total += widths[i];
            letters[i] = b;
            letterCg[i] = b.gameObject.AddComponent<CanvasGroup>();
            letterCg[i].alpha = 0f;
        }
        float lx = -total * 0.5f;
        for (int i = 0; i < word.Length; i++) { letters[i].anchoredPosition = new Vector2(lx + widths[i] * 0.5f, 0f); lx += widths[i]; }

        // THE PLATE ribbon with a shine running over it
        var ribbon = UIKit.Box(logo, "Ribbon", Vector2.one * 0.5f, new Vector2(0, -95), new Vector2(700, 140));
        ribbon.localRotation = Quaternion.Euler(0, 0, -3f);
        var rsh = UIKit.Img(ribbon, UIKit.Rounded, new Color(ink.r, ink.g, ink.b, 0.9f), true);
        rsh.rectTransform.offsetMin = new Vector2(0, -14); rsh.rectTransform.offsetMax = new Vector2(0, -14);
        var rmain = UIKit.Img(ribbon, UIKit.Rounded, new Color(0.98f, 0.32f, 0.55f), true);
        rmain.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var shineBar = UIKit.Box(rmain.transform, "Shine", new Vector2(0.5f, 0.5f), new Vector2(-600, 0), new Vector2(90, 320));
        shineBar.localRotation = Quaternion.Euler(0, 0, -22f);
        UIKit.Img(shineBar, UIKit.Rounded, new Color(1f, 1f, 1f, 0.55f), true);
        var top = UIKit.Img(ribbon, UIKit.Rounded, new Color(1f, 1f, 1f, 0.22f), true);
        top.rectTransform.anchorMin = new Vector2(0, 0.55f);
        top.rectTransform.offsetMin = new Vector2(16, 0); top.rectTransform.offsetMax = new Vector2(-16, -10);
        var t2 = UIKit.Label(ribbon, "THE PLATE", 96, Color.white);
        StyleLogoText(t2, Color.white, new Color(1f, 0.9f, 0.95f), new Color(0.35f, 0.05f, 0.25f), 5f, 8f);
        var t2cg = t2.gameObject.AddComponent<CanvasGroup>();
        t2cg.alpha = 0f;
        ribbon.localScale = new Vector3(0f, 1f, 1f);

        // credit: "created by" and the studio name typed out, with a cursor and an underline
        var by = UIKit.Box(center, "By", Vector2.one * 0.5f, new Vector2(0, -300), new Vector2(800, 60));
        var byCg = by.gameObject.AddComponent<CanvasGroup>();
        byCg.alpha = 0f;
        var byT = UIKit.Label(by, "created by", 38, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter, FontStyle.Normal);
        byT.gameObject.AddComponent<Outline>().effectColor = new Color(ink.r, ink.g, ink.b, 0.6f);
        const string studio = "karApplication";
        var nameBox = UIKit.Box(center, "Studio", Vector2.one * 0.5f, new Vector2(0, -368), new Vector2(900, 90));
        var nameT = UIKit.Label(nameBox, studio, 66, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        var ng = nameT.gameObject.AddComponent<VertexGradient>();
        ng.top = new Color(1f, 0.97f, 0.7f); ng.bottom = new Color(1f, 0.72f, 0.25f);
        var no = nameT.gameObject.AddComponent<Outline>();
        no.effectColor = ink; no.effectDistance = new Vector2(3f, -3f);
        float nameW = nameT.preferredWidth;
        nameBox.sizeDelta = new Vector2(nameW, 90);
        nameT.text = "";
        var cursor = UIKit.Box(nameBox, "Cursor", new Vector2(0f, 0.5f), new Vector2(6, 0), new Vector2(7, 62));
        var cursorImg = UIKit.Img(cursor, UIKit.Rounded, new Color(1f, 0.92f, 0.6f, 0f), true);
        var line = UIKit.Box(center, "Underline", Vector2.one * 0.5f, new Vector2(0, -420), new Vector2(0, 7));
        var lineGlow = UIKit.Img(line, UIKit.Circle, new Color(gold.r, gold.g, gold.b, 0.35f));
        lineGlow.rectTransform.offsetMin = new Vector2(-30, -16); lineGlow.rectTransform.offsetMax = new Vector2(30, 16);
        UIKit.Img(line, UIKit.Rounded, gold, true);

        // the lights come up from dark; the vignette frames it all
        var vig = UIKit.Img(stage, IntroVignette, new Color(1f, 1f, 1f, 0.75f));
        var dark = UIKit.Img(stage, null, Color.black);
        logoLayer.SetAsLastSibling();
        var logoCg = logo.gameObject.AddComponent<CanvasGroup>();
        var fx = UIKit.Rect(rt, "Fx", new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f)); // sparks over the logo

        var sparks = new List<IntroSpark>();
        void Sparks(Vector2 at, int n, float speed)
        {
            for (int k = 0; k < n; k++)
            {
                float s = Random.Range(10f, 22f);
                var sp = UIKit.Box(fx, "Spark", Vector2.one * 0.5f, at, new Vector2(s, s));
                var si = UIKit.Img(sp, UIKit.Circle, Random.value < 0.5f ? Color.white : gold);
                float ang = Random.Range(0f, Mathf.PI * 2f);
                sparks.Add(new IntroSpark { rt = sp, img = si, vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(0.4f, 1f) * speed + Vector2.up * 160f, max = Random.Range(0.35f, 0.65f), grav = 1300f });
            }
        }

        const float tLaser = 0.2f, tLetters = 0.6f, letterGap = 0.1f, letterDur = 0.42f;
        const float tRibbon = 1.25f, tShine = 2.0f, tBy = 2.35f, tType = 2.7f, perChar = 0.055f;
        const float tLine = 3.55f, tOut = 4.75f, outDur = 0.75f;
        float e = 0f, shakeAmp = 0f;
        Vector3 outFrom = Vector3.zero;
        Quaternion outRot = Quaternion.identity;
        int landed = 0, typed = 0;
        // the menu's own logo stays hidden until the intro logo lands on it, so there is never
        // a second logo on screen
        CanvasGroup titleCg = null;
        if (title != null)
        {
            titleCg = title.GetComponent<CanvasGroup>();
            if (titleCg == null) titleCg = title.gameObject.AddComponent<CanvasGroup>();
            titleCg.alpha = 0f;
        }
        // let the heavy first frames (building the game) pass before the clock starts
        yield return null;
        yield return null;
        while (e < tOut + outDur)
        {
            float dt = fixedStep ? 1f / 30f : Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            e += dt;
            if (skip && e > 0.6f && e < tOut) e = tOut;
            skip = false;
            IntroClock = e;

            // lights up, halo and rays
            dark.color = new Color(0f, 0f, 0f, Mathf.Lerp(1f, 0f, Ease.OutCubic(Mathf.Clamp01(e / 0.9f))));
            float rays = Mathf.Clamp01((e - 0.5f) / 0.8f);
            burstImg.color = new Color(1f, 1f, 1f, 0.2f * rays);
            burst.localRotation = Quaternion.Euler(0, 0, -e * 12f);
            float bs = Mathf.Lerp(0.6f, 1f, Ease.OutCubic(rays)) * (1f + 0.03f * Mathf.Sin(e * 2.4f));
            burst.localScale = new Vector3(bs, bs, 1f);
            haloImg.color = new Color(1f, 0.95f, 0.8f, 0.16f * rays * (0.85f + 0.15f * Mathf.Sin(e * 3f)));
            foreach (var m in motes)
            {
                m.life += dt;
                Vector2 p = m.rt.anchoredPosition + m.vel * dt;
                if (p.y > 1260f) p = new Vector2(Random.Range(-560f, 560f), -1260f);
                m.rt.anchoredPosition = p;
                m.img.color = new Color(1f, 0.97f, 0.85f, m.max * Mathf.Clamp01(e / 1.2f) * (0.6f + 0.4f * Mathf.Sin(m.life * 3f)));
            }

            // laser sweep
            float lk = Mathf.Clamp01((e - tLaser) / 0.45f);
            float lfade = 1f - Mathf.Clamp01((e - tLetters - 0.25f) / 0.35f);
            laser.sizeDelta = new Vector2(1500f * Ease.OutCubic(lk), 90f * (0.6f + 0.4f * lfade));
            laserGlow.color = new Color(1f, 0.55f, 0.75f, 0.55f * lfade * (lk > 0f ? 1f : 0f));
            laserCoreImg.color = new Color(1f, 1f, 1f, lfade * (lk > 0f ? 1f : 0f));

            // letters slam in, each with a burst of sparks and a jolt of the logo
            for (int i = 0; i < letters.Length; i++)
            {
                float k = Mathf.Clamp01((e - tLetters - i * letterGap) / letterDur);
                if (k <= 0f) continue;
                float s = Mathf.LerpUnclamped(2.6f, 1f, Ease.OutBack(k));
                letters[i].localScale = new Vector3(s, s, 1f);
                letters[i].localRotation = Quaternion.Euler(0, 0, (1f - Ease.OutCubic(k)) * (i % 2 == 0 ? 18f : -18f));
                letterCg[i].alpha = Mathf.Clamp01(k * 3f);
                if (k >= 0.45f && landed <= i)
                {
                    landed = i + 1;
                    shakeAmp = 16f;
                    Vector2 at = blast.anchoredPosition + logo.anchoredPosition + (Vector2)(blast.localRotation * letters[i].anchoredPosition);
                    Sparks(at, 9, 650f);
                }
            }
            shakeAmp = Mathf.MoveTowards(shakeAmp * Mathf.Exp(-dt * 9f), 0f, dt * 4f);
            float settle = Mathf.Clamp01((e - 1.8f) / 0.8f);
            if (e <= tOut)
            {
                logo.anchoredPosition = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * shakeAmp + new Vector2(0f, Mathf.Sin(e * 2.1f) * 9f * settle);
                logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(e * 1.4f) * 1.6f * settle);
                outFrom = logo.position; outRot = logo.rotation;
            }

            // ribbon unrolls, its text fades in, a shine runs across
            float rk = Mathf.Clamp01((e - tRibbon) / 0.5f);
            ribbon.localScale = new Vector3(Mathf.Max(0f, Ease.OutBack(rk)), 1f, 1f);
            t2cg.alpha = Mathf.Clamp01((e - tRibbon - 0.25f) / 0.3f);
            float sk = Mathf.Clamp01((e - tShine) / 0.6f);
            shineBar.anchoredPosition = new Vector2(Mathf.Lerp(-520f, 520f, Ease.OutCubic(sk)), 0f);

            // credit
            float bk = Mathf.Clamp01((e - tBy) / 0.4f);
            byCg.alpha = bk;
            by.anchoredPosition = new Vector2(0f, -300f - 24f * (1f - Ease.OutCubic(bk)));
            int want = Mathf.Clamp(Mathf.FloorToInt((e - tType) / perChar) + 1, 0, studio.Length);
            if (e < tType) want = 0;
            if (want != typed)
            {
                typed = want;
                nameT.text = studio.Substring(0, typed);
                cursor.anchoredPosition = new Vector2(nameT.preferredWidth + 8f, 0f);
                if (typed == studio.Length) Sparks(nameBox.anchoredPosition + new Vector2(nameW * 0.5f, 0f), 6, 380f);
            }
            bool cursorOn = e > tType - 0.25f && e < tLine + 0.6f && (typed < studio.Length || Mathf.Repeat(e * 2.5f, 1f) < 0.55f);
            cursorImg.color = new Color(1f, 0.92f, 0.6f, cursorOn ? 1f : 0f);
            float uk = Mathf.Clamp01((e - tLine) / 0.45f);
            line.sizeDelta = new Vector2((nameW + 40f) * Ease.OutCubic(uk), 7f);
            lineGlow.color = new Color(gold.r, gold.g, gold.b, 0.35f * uk);

            // sparks
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var sp = sparks[i];
                sp.life += dt;
                if (sp.life >= sp.max) { Destroy(sp.rt.gameObject); sparks.RemoveAt(i); continue; }
                sp.vel += Vector2.down * sp.grav * dt;
                sp.rt.anchoredPosition += sp.vel * dt;
                float f = 1f - sp.life / sp.max;
                sp.rt.localScale = Vector3.one * (0.4f + 0.6f * f);
                var c = sp.img.color; c.a = f; sp.img.color = c;
            }

            // out: the stage fades away while the logo glides onto the menu's logo (same size
            // and look), then hands over to it
            if (e > tOut)
            {
                float ok = Mathf.Clamp01((e - tOut) / outDur);
                cg.alpha = 1f - Ease.OutCubic(Mathf.Clamp01(ok * 2f));
                float zs = 1f + 0.12f * Ease.OutCubic(ok);
                center.localScale = new Vector3(zs, zs, 1f);
                float mk = Ease.OutCubic(ok);
                if (title != null && title.gameObject.activeInHierarchy)
                {
                    logo.position = Vector3.Lerp(outFrom, title.position, mk);
                    logo.rotation = Quaternion.Slerp(outRot, title.rotation, mk);
                    logo.localScale = Vector3.Lerp(Vector3.one, title.localScale, mk);
                    float hand = Mathf.Clamp01((ok - 0.8f) / 0.2f);
                    logoCg.alpha = 1f - hand;
                    if (titleCg != null) titleCg.alpha = hand;
                }
                else logoCg.alpha = 1f - mk;
            }
            else if (titleCg != null) titleCg.alpha = 0f;
            yield return null;
        }
        if (titleCg != null) titleCg.alpha = 1f;
        IntroClock = -1f;
        Destroy(go);
    }
}
