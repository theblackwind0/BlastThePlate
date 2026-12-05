using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Google Play side of the game: Play Games sign-in and achievements, gold packs through
/// Google Play Billing, and the global leaderboard in Firestore (REST API with a Firebase ID
/// token). On Android it drives the Java bridge in Plugins/Android/BlastServices.androidlib;
/// in the editor and the Windows preview it signs in to Firebase anonymously over REST, so
/// the leaderboard can be tested there too. Every feature is off while its ReleaseConfig
/// values are empty.
/// </summary>
public class PlayServices : MonoBehaviour
{
    public static PlayServices I { get; private set; }

    /// <summary>Fired on the main thread when something the UI shows changed (sign-in, prices).</summary>
    public static event System.Action Changed;
    /// <summary>A purchase finished: (ok, message key for the gold shop note).</summary>
    public static event System.Action<bool, string> PurchaseResult;
    /// <summary>The remote best score is higher than the local one (e.g. after a reinstall).</summary>
    public static event System.Action<int> RemoteBest;

    public bool SignedIn { get; private set; }
    public string PlayerName { get; private set; } = "";
    public bool PlayGamesAvailable => IsAndroid && ReleaseConfig.PlayGamesConfigured;
    public bool StoreReady { get; private set; }
    public string Uid { get; private set; } = "";

    static bool IsAndroid => Application.platform == RuntimePlatform.Android;

    readonly Dictionary<string, string> prices = new Dictionary<string, string>();

#if UNITY_ANDROID
    AndroidJavaClass bridge;
#endif

    public static void Create(GameObject host)
    {
        if (I != null) return;
        I = host.AddComponent<PlayServices>();
    }

    void Start()
    {
        if (Application.isBatchMode) return; // automated test runs stay offline
#if UNITY_ANDROID
        if (IsAndroid)
        {
            try
            {
                bridge = new AndroidJavaClass("com.karapplication.blastservices.BlastServices");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var act = player.GetStatic<AndroidJavaObject>("currentActivity");
                    bridge.CallStatic("init", act, ReleaseConfig.PlayGamesConfigured, ReleaseConfig.WebClientId,
                        ReleaseConfig.FirebaseApiKey, ReleaseConfig.FirebaseAppId, ReleaseConfig.FirebaseProjectId);
                }
                if (ReleaseConfig.GoldProductIds.Length > 0)
                    bridge.CallStatic("billingStart", string.Join(",", ReleaseConfig.GoldProductIds));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("PlayServices: bridge unavailable: " + e.Message);
                bridge = null;
            }
            return;
        }
#endif
        // editor / Windows preview: anonymous Firebase account over REST
        if (ReleaseConfig.FirebaseConfigured) StartCoroutine(RestAuth(_ => { SubmitBestNow(); }));
    }

    void Update()
    {
#if UNITY_ANDROID
        if (bridge == null) return;
        for (int guard = 0; guard < 32; guard++)
        {
            string ev = bridge.CallStatic<string>("poll");
            if (ev == null) break;
            var p = ev.Split('\u001F');
            Handle(p[0], p.Length > 1 ? p[1] : "", p.Length > 2 ? p[2] : "");
        }
#endif
    }

    void Handle(string type, string a, string b)
    {
        switch (type)
        {
            case "signin":
                SignedIn = a == "1";
                if (SignedIn) Achievements.CheckAll();
                Changed?.Invoke();
                break;
            case "player":
                PlayerName = a;
                Changed?.Invoke();
                SubmitBestNow();
                break;
            case "fbuser":
                Uid = a;
                token = ""; tokenUntil = 0;
                if (a.Length > 0) { syncedRemote = false; SubmitBestNow(); }
                break;
            case "token":
                token = a; tokenUntil = Time.realtimeSinceStartup + 50 * 60;
                if (b.Length > 0) Uid = b;
                var w = tokenWaiters.ToArray(); tokenWaiters.Clear();
                foreach (var cb in w) cb(token);
                break;
            case "billing":
                StoreReady = a == "1";
                if (!StoreReady) Debug.LogWarning("Billing: " + b);
                Changed?.Invoke();
                break;
            case "price":
                prices[a] = b;
                Changed?.Invoke();
                break;
            case "purchased":
                OnPurchased(a, b);
                break;
            case "pending":
                PurchaseResult?.Invoke(false, "buy_pending");
                break;
            case "buy_cancel":
                PurchaseResult?.Invoke(false, "buy_cancel");
                break;
            case "buy_fail":
                Debug.LogWarning("Purchase failed: " + a + " " + b);
                PurchaseResult?.Invoke(false, "buy_fail");
                break;
            case "error":
                Debug.LogWarning("BlastServices: " + a);
                break;
        }
    }

    // ------------------------------------------------------------------ Play Games

    public void SignIn()
    {
#if UNITY_ANDROID
        bridge?.CallStatic("signIn");
#endif
    }

    public void ShowAchievements()
    {
#if UNITY_ANDROID
        bridge?.CallStatic("showAchievements");
#endif
    }

    readonly HashSet<string> unlockedThisRun = new HashSet<string>();

    public void Unlock(string key)
    {
        if (!SignedIn || unlockedThisRun.Contains(key)) return;
        string id = ReleaseConfig.AchievementId(key);
        if (string.IsNullOrEmpty(id)) return;
        unlockedThisRun.Add(key);
#if UNITY_ANDROID
        bridge?.CallStatic("unlockAchievement", id);
#endif
    }

    // ------------------------------------------------------------------ gold packs (Billing)

    /// <summary>The store's localised price for pack i, or null while it is not known.</summary>
    public string Price(int i) =>
        i >= 0 && i < ReleaseConfig.GoldProductIds.Length && prices.TryGetValue(ReleaseConfig.GoldProductIds[i], out var p) ? p : null;

    public bool CanBuy(int i) => StoreReady && Price(i) != null;

    public void Buy(int i)
    {
#if UNITY_ANDROID
        if (bridge != null && i >= 0 && i < ReleaseConfig.GoldProductIds.Length)
        {
            bridge.CallStatic("buy", ReleaseConfig.GoldProductIds[i]);
            return;
        }
#endif
        PurchaseResult?.Invoke(false, "store_off");
    }

    /// <summary>Gold a product gives, by its id (the pack table lives in the UI).</summary>
    public static System.Func<string, int> GoldForProduct;

    void OnPurchased(string idAndQty, string purchaseToken)
    {
        var parts = idAndQty.Split('|');
        string id = parts[0];
        int qty = parts.Length > 1 && int.TryParse(parts[1], out var q) ? Mathf.Max(1, q) : 1;
        // grant once per purchase token, then consume (a crash in between grants nothing twice)
        string done = PlayerPrefs.GetString("iap_done", "");
        string key = TokenKey(purchaseToken);
        if (!done.Contains(key))
        {
            int gold = (GoldForProduct?.Invoke(id) ?? 0) * qty;
            if (gold > 0)
            {
                Progress.Gold += gold;
                done = key + ";" + done;
                if (done.Length > 4000) done = done.Substring(0, 4000);
                PlayerPrefs.SetString("iap_done", done);
                PlayerPrefs.Save();
                Achievements.CheckAll();
                PurchaseResult?.Invoke(true, "buy_ok");
            }
        }
#if UNITY_ANDROID
        bridge?.CallStatic("consume", purchaseToken);
#endif
    }

    static string TokenKey(string token)
    {
        unchecked
        {
            ulong h = 1469598103934665603UL;
            foreach (char c in token) { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16");
        }
    }

    // ------------------------------------------------------------------ Firebase ID token

    string token = "";
    float tokenUntil;
    readonly List<System.Action<string>> tokenWaiters = new List<System.Action<string>>();

    /// <summary>Calls back with a valid Firebase ID token, or "" when there is none.</summary>
    void GetToken(System.Action<string> cb)
    {
        if (!ReleaseConfig.FirebaseConfigured) { cb(""); return; }
        if (token.Length > 0 && Time.realtimeSinceStartup < tokenUntil) { cb(token); return; }
#if UNITY_ANDROID
        if (bridge != null)
        {
            tokenWaiters.Add(cb);
            if (tokenWaiters.Count == 1) bridge.CallStatic("requestToken");
            return;
        }
#endif
        StartCoroutine(RestAuth(cb));
    }

    [System.Serializable] class SignUpResp { public string idToken; public string refreshToken; public string localId; public string expiresIn; }
    [System.Serializable] class RefreshResp { public string id_token; public string refresh_token; public string user_id; public string expires_in; }

    bool restBusy;

    IEnumerator RestAuth(System.Action<string> cb)
    {
        while (restBusy) yield return null;
        if (token.Length > 0 && Time.realtimeSinceStartup < tokenUntil) { cb(token); yield break; }
        restBusy = true;
        string key = ReleaseConfig.FirebaseApiKey;
        string refresh = PlayerPrefs.GetString("fb_refresh", "");
        token = "";
        bool needNew = refresh.Length == 0;
        if (refresh.Length > 0)
        {
            using (var rq = PostJson("https://securetoken.googleapis.com/v1/token?key=" + key,
                       "{\"grant_type\":\"refresh_token\",\"refresh_token\":\"" + Esc(refresh) + "\"}"))
            {
                yield return rq.SendWebRequest();
                if (rq.result == UnityWebRequest.Result.Success)
                {
                    var r = JsonUtility.FromJson<RefreshResp>(rq.downloadHandler.text);
                    token = r.id_token ?? ""; Uid = r.user_id ?? "";
                    PlayerPrefs.SetString("fb_refresh", r.refresh_token);
                }
                // only a rejected refresh token (not a network error) makes a new account
                else if (rq.responseCode == 400) needNew = true;
            }
        }
        if (needNew)
        {
            using (var rq = PostJson("https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + key, "{\"returnSecureToken\":true}"))
            {
                yield return rq.SendWebRequest();
                if (rq.result == UnityWebRequest.Result.Success)
                {
                    var r = JsonUtility.FromJson<SignUpResp>(rq.downloadHandler.text);
                    token = r.idToken ?? ""; Uid = r.localId ?? "";
                    PlayerPrefs.SetString("fb_refresh", r.refreshToken);
                }
                else Debug.LogWarning("Firebase sign-up failed: " + rq.error + " " + rq.downloadHandler.text);
            }
        }
        PlayerPrefs.Save();
        tokenUntil = token.Length > 0 ? Time.realtimeSinceStartup + 50 * 60 : 0;
        restBusy = false;
        cb(token ?? "");
    }

    // ------------------------------------------------------------------ Firestore leaderboard

    public struct Entry { public string uid, name; public int score, level; public bool me; }

    string Docs => "https://firestore.googleapis.com/v1/projects/" + ReleaseConfig.FirebaseProjectId + "/databases/(default)/documents";

    /// <summary>Name shown on the leaderboard: the Play Games name, or "Oyuncu 1A2B".</summary>
    public string DisplayName
    {
        get
        {
            string n = PlayerName;
            if (string.IsNullOrEmpty(n))
                n = Loc.T("guest") + " " + (Uid.Length >= 4 ? Uid.Substring(0, 4).ToUpperInvariant() : "");
            n = n.Trim();
            return n.Length > 24 ? n.Substring(0, 24) : n;
        }
    }

    bool syncedRemote, submitting;

    /// <summary>Sends the local best score if it is higher than what the server has
    /// (first reads the server copy once, which also restores the best after a reinstall).</summary>
    public void SubmitBestNow()
    {
        // the admin build (free unlocks) never posts scores
        if (Game.AdminBuild || !ReleaseConfig.FirebaseConfigured || submitting || !isActiveAndEnabled) return;
        StartCoroutine(SubmitRoutine());
    }

    IEnumerator SubmitRoutine()
    {
        submitting = true;
        string tk = null;
        GetToken(t => tk = t);
        while (tk == null) yield return null;
        if (tk.Length == 0 || Uid.Length == 0) { submitting = false; yield break; }
        string url = Docs + "/scores/" + Uid;

        if (!syncedRemote)
        {
            using (var rq = UnityWebRequest.Get(url))
            {
                rq.SetRequestHeader("Authorization", "Bearer " + tk);
                yield return rq.SendWebRequest();
                if (rq.result == UnityWebRequest.Result.Success)
                {
                    var d = JsonUtility.FromJson<Doc>(rq.downloadHandler.text);
                    int remote = d.fields != null && d.fields.score != null ? ParseInt(d.fields.score.integerValue) : 0;
                    PlayerPrefs.SetInt("lb_sent", remote);
                    PlayerPrefs.SetString("lb_name", d.fields != null && d.fields.name != null ? d.fields.name.stringValue : "");
                    if (remote > PlayerPrefs.GetInt("best", 0))
                    {
                        PlayerPrefs.SetInt("best", remote);
                        RemoteBest?.Invoke(remote);
                    }
                    PlayerPrefs.Save();
                    syncedRemote = true;
                }
                else if (rq.responseCode == 404)
                {
                    PlayerPrefs.SetInt("lb_sent", -1);
                    syncedRemote = true;
                }
                else { submitting = false; yield break; } // offline: try again later
            }
        }

        int best = PlayerPrefs.GetInt("best", 0);
        string name = DisplayName;
        if (best > PlayerPrefs.GetInt("lb_sent", -1) || name != PlayerPrefs.GetString("lb_name", ""))
        {
            string body = "{\"fields\":{" +
                          "\"name\":{\"stringValue\":\"" + Esc(name) + "\"}," +
                          "\"score\":{\"integerValue\":\"" + best + "\"}," +
                          "\"level\":{\"integerValue\":\"" + Progress.Level + "\"}," +
                          "\"updated\":{\"integerValue\":\"" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "\"}}}";
            using (var rq = new UnityWebRequest(url, "PATCH"))
            {
                rq.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                rq.downloadHandler = new DownloadHandlerBuffer();
                rq.SetRequestHeader("Content-Type", "application/json");
                rq.SetRequestHeader("Authorization", "Bearer " + tk);
                yield return rq.SendWebRequest();
                if (rq.result == UnityWebRequest.Result.Success)
                {
                    PlayerPrefs.SetInt("lb_sent", best);
                    PlayerPrefs.SetString("lb_name", name);
                    PlayerPrefs.Save();
                }
                else Debug.LogWarning("Leaderboard submit failed: " + rq.responseCode + " " + rq.downloadHandler.text);
            }
        }
        submitting = false;
    }

    /// <summary>Loads the top scores, high to low, and the player's own rank (0 = unknown).
    /// ok = false when the leaderboard could not be reached.</summary>
    public void FetchTop(int limit, System.Action<bool, List<Entry>, int> done)
    {
        if (!ReleaseConfig.FirebaseConfigured) { done(false, new List<Entry>(), 0); return; }
        StartCoroutine(FetchRoutine(limit, done));
    }

    IEnumerator FetchRoutine(int limit, System.Action<bool, List<Entry>, int> done)
    {
        string tk = null;
        GetToken(t => tk = t);
        while (tk == null) yield return null;
        var list = new List<Entry>();
        string q = "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"scores\"}]," +
                   "\"orderBy\":[{\"field\":{\"fieldPath\":\"score\"},\"direction\":\"DESCENDING\"}],\"limit\":" + limit + "}}";
        bool ok = false;
        using (var rq = PostJson(Docs + ":runQuery", q, tk))
        {
            yield return rq.SendWebRequest();
            if (rq.result == UnityWebRequest.Result.Success)
            {
                ok = true;
                var res = JsonUtility.FromJson<QueryResp>("{\"items\":" + rq.downloadHandler.text + "}");
                if (res.items != null)
                    foreach (var it in res.items)
                    {
                        if (it.document == null || it.document.fields == null) continue;
                        var f = it.document.fields;
                        string id = it.document.name ?? "";
                        id = id.Substring(id.LastIndexOf('/') + 1);
                        list.Add(new Entry
                        {
                            uid = id, name = f.name != null ? f.name.stringValue : "?",
                            score = f.score != null ? ParseInt(f.score.integerValue) : 0,
                            level = f.level != null ? ParseInt(f.level.integerValue) : 0,
                            me = id == Uid,
                        });
                    }
            }
            else Debug.LogWarning("Leaderboard load failed: " + rq.responseCode + " " + rq.downloadHandler.text);
        }

        // own rank = players with a higher score + 1
        int rank = 0, best = PlayerPrefs.GetInt("best", 0);
        for (int i = 0; i < list.Count; i++) if (list[i].me) rank = i + 1;
        if (ok && rank == 0 && best > 0 && Uid.Length > 0)
        {
            string aq = "{\"structuredAggregationQuery\":{\"aggregations\":[{\"alias\":\"c\",\"count\":{}}]," +
                        "\"structuredQuery\":{\"from\":[{\"collectionId\":\"scores\"}],\"where\":{\"fieldFilter\":{\"field\":{\"fieldPath\":\"score\"}," +
                        "\"op\":\"GREATER_THAN\",\"value\":{\"integerValue\":\"" + best + "\"}}}}}}";
            using (var rq = PostJson(Docs + ":runAggregationQuery", aq, tk))
            {
                yield return rq.SendWebRequest();
                if (rq.result == UnityWebRequest.Result.Success)
                {
                    var res = JsonUtility.FromJson<AggResp>("{\"items\":" + rq.downloadHandler.text + "}");
                    if (res.items != null && res.items.Length > 0 && res.items[0].result != null && res.items[0].result.aggregateFields != null
                        && res.items[0].result.aggregateFields.c != null)
                        rank = ParseInt(res.items[0].result.aggregateFields.c.integerValue) + 1;
                }
            }
        }
        done(ok, list, rank);
    }

    // ---- JSON shapes of the Firestore REST answers (JsonUtility)
    [System.Serializable] class StrV { public string stringValue; }
    [System.Serializable] class IntV { public string integerValue; }
    [System.Serializable] class Fields { public StrV name; public IntV score; public IntV level; }
    [System.Serializable] class Doc { public string name; public Fields fields; }
    [System.Serializable] class QueryItem { public Doc document; }
    [System.Serializable] class QueryResp { public QueryItem[] items; }
    [System.Serializable] class AggFields { public IntV c; }
    [System.Serializable] class AggResult { public AggFields aggregateFields; }
    [System.Serializable] class AggItem { public AggResult result; }
    [System.Serializable] class AggResp { public AggItem[] items; }

    static int ParseInt(string s) => long.TryParse(s, out var v) ? (int)Mathf.Clamp(v, 0, int.MaxValue) : 0;

    static UnityWebRequest PostJson(string url, string json, string bearer = null)
    {
        var rq = new UnityWebRequest(url, "POST");
        rq.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        rq.downloadHandler = new DownloadHandlerBuffer();
        rq.SetRequestHeader("Content-Type", "application/json");
        if (!string.IsNullOrEmpty(bearer)) rq.SetRequestHeader("Authorization", "Bearer " + bearer);
        rq.timeout = 15;
        return rq;
    }

    static string Esc(string s)
    {
        var sb = new StringBuilder(s.Length + 8);
        foreach (char c in s)
        {
            if (c == '"' || c == '\\') sb.Append('\\').Append(c);
            else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
            else sb.Append(c);
        }
        return sb.ToString();
    }
}

/// <summary>Play Games achievements: every condition is read from the saved progress, so
/// CheckAll() can run any time (after sign-in, a level, a purchase) and unlocks whatever has
/// been earned so far, also progress made before the player signed in.</summary>
public static class Achievements
{
    public static void CheckAll()
    {
        var s = PlayServices.I;
        if (s == null || !s.SignedIn) return;
        int blast = PlayerPrefs.GetInt("level", 1) - 1;      // highest Blast level finished
        int craft = PlayerPrefs.GetInt("craft_level", 1) - 1;
        if (blast >= 1 || craft >= 1) s.Unlock("first_win");
        if (blast >= 10) s.Unlock("blast_10");
        if (blast >= 25) s.Unlock("blast_25");
        if (blast >= 49 && PlayerPrefs.GetInt("stars_50", 0) > 0) s.Unlock("blast_50");
        if (craft >= 10) s.Unlock("craft_10");
        if (PlayerPrefs.GetInt("ach_3star", 0) == 1) s.Unlock("three_stars");
        int pl = Progress.Level;
        if (pl >= 10) s.Unlock("player_lv10");
        if (pl >= 25) s.Unlock("player_lv25");
        int guns = 0;
        for (int i = 1; i < Guns.All.Length; i++) if (Progress.Owned(i)) guns++;
        if (guns >= 1) s.Unlock("first_gun");
        if (guns + 1 >= 10) s.Unlock("guns_10");
        if (Progress.Gold >= 10000) s.Unlock("rich_10000");
        if (PlayerPrefs.GetInt("best", 0) >= 50000) s.Unlock("score_50000");
    }
}
