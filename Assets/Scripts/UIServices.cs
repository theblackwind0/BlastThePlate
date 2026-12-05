using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Google Play screens: the global leaderboard window (SIRALAMALAR button in the
/// menu, scores from Firestore sorted high to low), Play Games sign-in and the achievements
/// button, plus the hooks that keep the gold shop in step with Play Billing.</summary>
public partial class UIManager
{
    bool servicesHooked;

    /// <summary>Subscribes to PlayServices events once (called from ShowMenu).</summary>
    void HookServices()
    {
        if (servicesHooked) return;
        servicesHooked = true;
        PlayServices.GoldForProduct = GoldForProduct;
        PlayServices.PurchaseResult += OnPurchaseResult;
        PlayServices.Changed += () => { RefreshGoldPrices(); RefreshLeaderboardHeader(); };
    }

    void OnDestroy()
    {
        PlayServices.PurchaseResult -= OnPurchaseResult;
    }

    void RefreshGoldTexts()
    {
        if (menuGold != null) menuGold.text = Progress.Gold.ToString();
        if (shopGold != null) shopGold.text = Progress.Gold.ToString();
    }

    // =====================================================================================
    // leaderboard window
    // =====================================================================================
    GameObject lbPanel;
    RectTransform lbContent;
    Text lbStatus, lbMine, lbAccount;
    Button lbSignIn, lbAchievements, lbRefresh;
    int lbRequest;

    public void ShowLeaderboard()
    {
        HookServices();
        if (lbPanel != null) Destroy(lbPanel);
        lbPanel = Panel("Leaderboard", true);
        lbPanel.SetActive(true);
        var card = Card(lbPanel.transform, 1640);
        var title = UIKit.Box(card, "Title", new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(800, 100));
        var tt = UIKit.Label(title, Loc.T("lb_title"), 60, CardInk); tt.GetComponent<Shadow>().enabled = false;

        // account line: who the scores are posted as, and the Play Games sign-in
        var acc = UIKit.Box(card, "Account", new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(780, 56));
        lbAccount = UIKit.Label(acc, "", 30, new Color(0.4f, 0.42f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Normal);
        lbAccount.GetComponent<Shadow>().enabled = false;

        // column header
        var head = UIKit.Box(card, "Head", new Vector2(0.5f, 1f), new Vector2(0, -225), new Vector2(780, 56));
        UIKit.Img(head, UIKit.Rounded, new Color(0.3f, 0.55f, 0.95f, 0.14f), true);
        PopLabel(head, "#", 30, new Color(0.25f, 0.45f, 0.85f), new Vector2(0.03f, 0), new Vector2(0.14f, 1), TextAnchor.MiddleCenter);
        PopLabel(head, Loc.T("lb_player"), 30, new Color(0.25f, 0.45f, 0.85f), new Vector2(0.16f, 0), new Vector2(0.66f, 1));
        PopLabel(head, Loc.T("lb_score"), 30, new Color(0.25f, 0.45f, 0.85f), new Vector2(0.6f, 0), new Vector2(0.96f, 1), TextAnchor.MiddleRight);

        // scrolling list
        var view = UIKit.Rect(card, "List", new Vector2(0, 0), new Vector2(1, 1), new Vector2(40, 400), new Vector2(-40, -262));
        var vimg = view.gameObject.AddComponent<Image>();
        vimg.color = new Color(0, 0, 0, 0.001f);
        view.gameObject.AddComponent<RectMask2D>();
        lbContent = UIKit.Rect(view, "Content", new Vector2(0, 1), new Vector2(1, 1));
        lbContent.pivot = new Vector2(0.5f, 1f);
        var vl = lbContent.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.spacing = 8; vl.childControlHeight = false; vl.childControlWidth = true;
        vl.childForceExpandHeight = false; vl.padding = new RectOffset(0, 0, 8, 8);
        lbContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = lbContent; sr.viewport = view; sr.horizontal = false;
        sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40f;
        var st = UIKit.Box(view, "Status", new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(760, 300));
        lbStatus = UIKit.Label(st, Loc.T("lb_loading"), 38, new Color(0.4f, 0.42f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Normal);
        lbStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
        lbStatus.GetComponent<Shadow>().enabled = false;

        // own rank and score
        var mine = UIKit.Box(card, "Mine", new Vector2(0.5f, 0f), new Vector2(0, 345), new Vector2(780, 90));
        UIKit.Img(mine, UIKit.Rounded, new Color(1f, 0.8f, 0.25f, 0.9f), true);
        lbMine = PopLabel(mine, "", 36, CardInk, new Vector2(0.04f, 0), new Vector2(0.96f, 1), TextAnchor.MiddleCenter);

        // buttons: Play Games sign-in or achievements, and close
        lbSignIn = LButton(card, "pgs_signin", new Color(0.2f, 0.62f, 0.4f), new Vector2(0.5f, 0f), new Vector2(-200, 215), new Vector2(370, 110),
            () => { if (PlayServices.I != null) PlayServices.I.SignIn(); }, 36);
        lbAchievements = LButton(card, "achievements", Purple, new Vector2(0.5f, 0f), new Vector2(-200, 215), new Vector2(370, 110),
            () => { if (PlayServices.I != null) PlayServices.I.ShowAchievements(); }, 38);
        lbRefresh = LButton(card, "lb_refresh", Blue, new Vector2(0.5f, 0f), new Vector2(200, 215), new Vector2(370, 110), LoadLeaderboard, 38);
        LButton(card, "close", Accent, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(520, 110),
            () => { Destroy(lbPanel); lbPanel = null; }, 46);
        RefreshLeaderboardHeader();
        StartCoroutine(UIKit.PopIn(card, 0.3f));
        LoadLeaderboard();
    }

    void RefreshLeaderboardHeader()
    {
        if (lbPanel == null) return;
        var ps = PlayServices.I;
        bool pgs = ps != null && ps.PlayGamesAvailable;
        bool signed = ps != null && ps.SignedIn;
        lbSignIn.gameObject.SetActive(pgs && !signed);
        lbAchievements.gameObject.SetActive(pgs && signed);
        ((RectTransform)lbRefresh.transform).anchoredPosition = new Vector2(pgs ? 200 : 0, 215);
        if (!ReleaseConfig.FirebaseConfigured) lbAccount.text = "";
        else lbAccount.text = Loc.T(signed ? "lb_as_pgs" : "lb_as_guest", ps != null ? ps.DisplayName : "");
        int best = PlayerPrefs.GetInt("best", 0);
        if (lbMine.text.Length == 0 || lbMineRank <= 0)
            lbMine.text = Loc.T("lb_mine_norank", best);
    }

    int lbMineRank;

    void LoadLeaderboard()
    {
        if (lbPanel == null) return;
        int req = ++lbRequest;
        for (int i = lbContent.childCount - 1; i >= 0; i--) Destroy(lbContent.GetChild(i).gameObject);
        lbStatus.gameObject.SetActive(true);
        var ps = PlayServices.I;
        if (!ReleaseConfig.FirebaseConfigured || ps == null)
        {
            lbStatus.text = Loc.T("lb_soon");
            return;
        }
        lbStatus.text = Loc.T("lb_loading");
        ps.SubmitBestNow();
        ps.FetchTop(100, (ok, list, rank) =>
        {
            if (lbPanel == null || req != lbRequest) return;
            if (!ok) { lbStatus.text = Loc.T("lb_error"); return; }
            lbStatus.gameObject.SetActive(list.Count == 0);
            lbStatus.text = Loc.T("lb_empty");
            for (int i = 0; i < list.Count; i++) LeaderRow(i + 1, list[i]);
            lbMineRank = rank;
            int best = PlayerPrefs.GetInt("best", 0);
            lbMine.text = rank > 0 ? Loc.T("lb_mine", rank, best) : Loc.T("lb_mine_norank", best);
            RefreshLeaderboardHeader();
        });
    }

    /// <summary>Screenshot tour only: the window filled with sample rows (no network).</summary>
    public void TourLeaderboard()
    {
        ShowLeaderboard();
        lbRequest++; // drop the real request's answer
        lbStatus.gameObject.SetActive(false);
        string[] names = { "Zeynep K.", "BlastMaster", "Mert 07", "Aylin", "Oyuncu 4F2A", "KaanTR", "Elif_S", "Pro Carver", "Deniz", "Can B.", "Selin", "Emre" };
        int s = 98400;
        for (int i = 0; i < names.Length; i++)
        {
            LeaderRow(i + 1, new PlayServices.Entry { name = names[i], score = s, me = i == 4 });
            s -= 3100 + i * 900;
        }
        lbMine.text = Loc.T("lb_mine", 5, 80600);
        lbAccount.text = Loc.T("lb_as_guest", "Oyuncu 4F2A");
    }

    void LeaderRow(int rank, PlayServices.Entry e)
    {
        var row = UIKit.Rect(lbContent, "Row", Vector2.zero, Vector2.one);
        row.sizeDelta = new Vector2(0, 78);
        var le = row.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 78; le.minHeight = 78;
        Color bg = e.me ? new Color(1f, 0.8f, 0.25f, 0.55f)
            : rank <= 3 ? new Color(0.3f, 0.55f, 0.95f, 0.12f)
            : new Color(0.2f, 0.2f, 0.3f, rank % 2 == 0 ? 0.06f : 0.025f);
        UIKit.Img(row, UIKit.Rounded, bg, true);
        Color medal = rank == 1 ? new Color(0.95f, 0.7f, 0.1f) : rank == 2 ? new Color(0.55f, 0.6f, 0.68f)
            : rank == 3 ? new Color(0.8f, 0.5f, 0.25f) : CardInk;
        if (rank <= 3)
        {
            var m = UIKit.Box(row, "Medal", new Vector2(0.085f, 0.5f), Vector2.zero, new Vector2(62, 62));
            UIKit.Img(m, UIKit.Circle, medal);
            var mt = UIKit.Label(m, rank.ToString(), 32, Color.white); mt.GetComponent<Shadow>().enabled = false;
        }
        else PopLabel(row, rank.ToString(), 32, medal, new Vector2(0.02f, 0), new Vector2(0.15f, 1), TextAnchor.MiddleCenter);
        var n = PopLabel(row, e.name + (e.me ? "  " + Loc.T("lb_you") : ""), 32, CardInk, new Vector2(0.17f, 0), new Vector2(0.68f, 1), TextAnchor.MiddleLeft, FontStyle.Normal);
        n.horizontalOverflow = HorizontalWrapMode.Wrap; n.verticalOverflow = VerticalWrapMode.Truncate;
        n.resizeTextForBestFit = true; n.resizeTextMinSize = 20; n.resizeTextMaxSize = 32;
        PopLabel(row, e.score.ToString("N0"), 34, CardInk, new Vector2(0.62f, 0), new Vector2(0.96f, 1), TextAnchor.MiddleRight);
    }
}
