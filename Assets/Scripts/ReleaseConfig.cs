/// <summary>
/// Everything that comes from Ahmet's own consoles (Play Console, Google Cloud, Firebase).
/// Fill these in once; an empty value simply switches that feature off, so the game keeps
/// working (and builds) before the consoles are set up. See PLAY_RELEASE.md.
/// </summary>
public static class ReleaseConfig
{
    // ---------------- Play Games Services (Play Console > Play Games Services > Configuration)
    /// <summary>The numeric "Project ID" / application ID of the Play Games Services project,
    /// e.g. "123456789012". Written into the Android resources by BuildScript.</summary>
    public const string PlayGamesAppId = "";

    /// <summary>OAuth 2.0 client ID of type "Web application" from the same Google Cloud
    /// project (…apps.googleusercontent.com). Needed to sign in to Firebase with Play Games.</summary>
    public const string WebClientId = "";

    // ---------------- Firebase (Firebase console > Project settings > General > Your apps)
    /// <summary>"Web API Key" of the Firebase project.</summary>
    public const string FirebaseApiKey = "";
    /// <summary>"Project ID" of the Firebase project, e.g. "blasttheplate-12345".</summary>
    public const string FirebaseProjectId = "";
    /// <summary>"App ID" of the Android app in Firebase, e.g. "1:1234567890:android:abc123…".</summary>
    public const string FirebaseAppId = "";

    // ---------------- Google Play Billing: one-time consumable products (Play Console >
    // Monetize > Products > In-app products). The IDs must match exactly.
    public static readonly string[] GoldProductIds =
    {
        "gold_1000", "gold_3300", "gold_6000", "gold_13000", "gold_28000",
    };

    // ---------------- Play Games achievements: paste each achievement's ID (CgkI…) next to
    // its key after creating it in Play Console. An empty ID is skipped.
    public static readonly string[,] AchievementIds =
    {
        { "first_win",    "" }, // İlk Zafer: finish level 1
        { "blast_10",     "" }, // Blast level 10 finished
        { "blast_25",     "" }, // Blast level 25 finished
        { "blast_50",     "" }, // Blast level 50 (the last one) finished
        { "craft_10",     "" }, // Craft level 10 finished
        { "three_stars",  "" }, // 3 stars on any level
        { "player_lv10",  "" }, // player level 10
        { "player_lv25",  "" }, // player level 25
        { "first_gun",    "" }, // buy a gun in the market
        { "guns_10",      "" }, // own 10 guns
        { "rich_10000",   "" }, // have 10,000 gold at once
        { "score_50000",  "" }, // best score 50,000
    };

    public static bool PlayGamesConfigured => PlayGamesAppId.Length > 0;
    public static bool FirebaseConfigured => FirebaseApiKey.Length > 0 && FirebaseProjectId.Length > 0;

    public static string AchievementId(string key)
    {
        for (int i = 0; i < AchievementIds.GetLength(0); i++)
            if (AchievementIds[i, 0] == key) return AchievementIds[i, 1];
        return "";
    }
}
