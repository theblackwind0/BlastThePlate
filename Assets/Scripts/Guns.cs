using UnityEngine;

public enum GunFx { None, Sniper, Plasma, Twin, Cryo, Pulsar, Tesla, Ember, Prism, BlackHole, Midas }

/// <summary>One beam gun. Stats are multipliers on the standard gun; fx is its special trait.</summary>
public class GunDef
{
    public string key;
    public GunFx fx;
    public Color color;
    public float width = 1f, damage = 1f, odSeconds = 3f, recharge = 5f, pMin = 0.5f, pMax = 2f;
    public int price, reqLevel;
    public bool HasOverdrive => fx != GunFx.Prism;
}

public static class Guns
{
    static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

    /// <summary>Index 0 is the free standard gun; 1–10 are sold in the market.</summary>
    public static readonly GunDef[] All =
    {
        new GunDef { key = "standard", fx = GunFx.None, color = C(90, 240, 255), price = 0, reqLevel = 1 },
        new GunDef { key = "nisanci", fx = GunFx.Sniper, color = C(255, 60, 70), width = 0.6f, damage = 1.4f, odSeconds = 2.5f, recharge = 5f, price = 250, reqLevel = 2 },
        new GunDef { key = "plazma", fx = GunFx.Plasma, color = C(255, 150, 40), width = 1.7f, damage = 0.75f, odSeconds = 3f, recharge = 6f, price = 300, reqLevel = 3 },
        new GunDef { key = "ikiz", fx = GunFx.Twin, color = C(90, 255, 120), width = 1.3f, damage = 1.2f, odSeconds = 3f, recharge = 5f, price = 600, reqLevel = 5 },
        new GunDef { key = "kriyo", fx = GunFx.Cryo, color = C(150, 235, 255), width = 1f, damage = 0.85f, odSeconds = 3f, recharge = 5f, pMax = 1.5f, price = 800, reqLevel = 6 },
        new GunDef { key = "pulsar", fx = GunFx.Pulsar, color = C(80, 255, 220), width = 1.1f, damage = 1.1f, odSeconds = 3f, recharge = 4f, pMin = 1f, price = 1100, reqLevel = 8 },
        new GunDef { key = "tesla", fx = GunFx.Tesla, color = C(190, 120, 255), width = 0.9f, damage = 1f, odSeconds = 3.5f, recharge = 5f, price = 1500, reqLevel = 10 },
        new GunDef { key = "kor", fx = GunFx.Ember, color = C(255, 110, 30), width = 1.2f, damage = 1.3f, odSeconds = 4f, recharge = 6f, pMin = 1f, price = 2000, reqLevel = 12 },
        new GunDef { key = "prizma", fx = GunFx.Prism, color = C(255, 255, 255), width = 1f, damage = 1.2f, odSeconds = 0f, recharge = 0f, price = 2600, reqLevel = 14 },
        new GunDef { key = "karadelik", fx = GunFx.BlackHole, color = C(170, 70, 255), width = 1.1f, damage = 1.2f, odSeconds = 6f, recharge = 12f, pMax = 2.5f, price = 3300, reqLevel = 17 },
        new GunDef { key = "midas", fx = GunFx.Midas, color = C(255, 205, 60), width = 1.1f, damage = 1.1f, odSeconds = 3.5f, recharge = 4.5f, price = 4500, reqLevel = 20 },
    };

    public static GunDef Get(int i) => All[Mathf.Clamp(i, 0, All.Length - 1)];
}

/// <summary>Player economy and profile: gold, XP, player level, owned and equipped guns.
/// Everything is stored in PlayerPrefs.</summary>
public static class Progress
{
    public static int Gold
    {
        get => PlayerPrefs.GetInt("gold", 0);
        set { PlayerPrefs.SetInt("gold", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    /// <summary>XP collected inside the current player level.</summary>
    public static int Xp
    {
        get => PlayerPrefs.GetInt("xp", 0);
        private set => PlayerPrefs.SetInt("xp", Mathf.Max(0, value));
    }

    public static int Level
    {
        get => Mathf.Max(1, PlayerPrefs.GetInt("plevel", 1));
        private set => PlayerPrefs.SetInt("plevel", Mathf.Max(1, value));
    }

    /// <summary>XP needed to go from level n to n+1; it grows with every level.</summary>
    public static int XpNeed(int n) => Mathf.RoundToInt(200f * Mathf.Pow(Mathf.Max(1, n), 1.5f));

    /// <summary>Adds XP and returns how many player levels were gained.</summary>
    public static int AddXp(int amount)
    {
        int lv = Level, xp = Xp + Mathf.Max(0, amount), gained = 0;
        while (xp >= XpNeed(lv) && lv < 99) { xp -= XpNeed(lv); lv++; gained++; }
        Level = lv; Xp = xp;
        PlayerPrefs.Save();
        return gained;
    }

    public static bool Owned(int i) => i == 0 || PlayerPrefs.GetInt("gun_own_" + Guns.Get(i).key, 0) == 1;

    public static bool CanBuy(int i) => !Owned(i) && Level >= Guns.Get(i).reqLevel && Gold >= Guns.Get(i).price;

    public static bool Buy(int i)
    {
        if (!CanBuy(i)) return false;
        Gold -= Guns.Get(i).price;
        PlayerPrefs.SetInt("gun_own_" + Guns.Get(i).key, 1);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>Gives a gun without paying (admin build only).</summary>
    public static bool Grant(int i)
    {
        if (Owned(i)) return false;
        PlayerPrefs.SetInt("gun_own_" + Guns.Get(i).key, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static int Equipped(bool craft)
    {
        int i = PlayerPrefs.GetInt(craft ? "gun_craft" : "gun_blast", 0);
        return Owned(i) && i >= 0 && i < Guns.All.Length ? i : 0;
    }

    public static void Equip(bool craft, int i)
    {
        if (!Owned(i)) return;
        PlayerPrefs.SetInt(craft ? "gun_craft" : "gun_blast", i);
        PlayerPrefs.Save();
    }

    /// <summary>Gold for a level: grows with the level number (difficulty), the result
    /// (accuracy / success 0..1) and the points scored in it.</summary>
    public static int GoldFor(int level, float result, int levelScore, bool craft, bool passed)
    {
        float baseGold = (15f + 3f * level) * (craft ? 1.1f : 1f);
        float g = baseGold * (0.5f + 0.5f * Mathf.Clamp01(result)) + levelScore * 0.04f;
        if (!passed) g *= 0.35f;
        return Mathf.Max(passed ? 5 : 0, Mathf.RoundToInt(g));
    }
}
