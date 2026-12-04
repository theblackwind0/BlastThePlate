using UnityEngine;

public enum GunFx { None, Sniper, Plasma, Twin, Cryo, Pulsar, Tesla, Ember, Prism, BlackHole, Midas,
    Vortex, Meteor, Scalpel, Sonic, Whip, Quasar, Toxic, Photon, Storm, Galaxy }

/// <summary>One beam gun. Stats are multipliers on the standard gun; fx is its special trait.</summary>
public class GunDef
{
    public string key;
    public GunFx fx;
    public Color color;
    public float width = 1f, damage = 1f, odSeconds = 3f, recharge = 5f, pMin = 0.5f, pMax = 2f;
    /// <summary>Cutting speed: how fast the beam reaches, follows and (in Craft) travels.</summary>
    public float speed = 1f;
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
        new GunDef { key = "plazma", fx = GunFx.Plasma, color = C(255, 150, 40), width = 1.7f, damage = 0.75f, odSeconds = 3f, recharge = 6f, price = 300, reqLevel = 2 },
        new GunDef { key = "ikiz", fx = GunFx.Twin, color = C(90, 255, 120), width = 1.3f, damage = 1.2f, odSeconds = 3f, recharge = 5f, price = 600, reqLevel = 3 },
        new GunDef { key = "kriyo", fx = GunFx.Cryo, color = C(150, 235, 255), width = 1f, damage = 0.85f, odSeconds = 3f, recharge = 5f, pMax = 1.5f, price = 800, reqLevel = 4 },
        new GunDef { key = "pulsar", fx = GunFx.Pulsar, color = C(80, 255, 220), width = 1.1f, damage = 1.1f, odSeconds = 3f, recharge = 4f, pMin = 1f, price = 1100, reqLevel = 5 },
        new GunDef { key = "tesla", fx = GunFx.Tesla, color = C(190, 120, 255), width = 0.9f, damage = 1f, odSeconds = 3.5f, recharge = 5f, price = 1500, reqLevel = 6 },
        new GunDef { key = "kor", fx = GunFx.Ember, color = C(255, 110, 30), width = 1.2f, damage = 1.3f, odSeconds = 4f, recharge = 6f, pMin = 1f, price = 2000, reqLevel = 7 },
        new GunDef { key = "prizma", fx = GunFx.Prism, color = C(255, 255, 255), width = 1f, damage = 1.2f, odSeconds = 0f, recharge = 0f, price = 2600, reqLevel = 8 },
        new GunDef { key = "karadelik", fx = GunFx.BlackHole, color = C(170, 70, 255), width = 1.1f, damage = 1.2f, odSeconds = 6f, recharge = 12f, pMax = 2.5f, price = 3300, reqLevel = 9 },
        new GunDef { key = "midas", fx = GunFx.Midas, color = C(255, 205, 60), width = 1.1f, damage = 1.1f, odSeconds = 3.5f, recharge = 4.5f, price = 4500, reqLevel = 10 },
        new GunDef { key = "girdap", fx = GunFx.Vortex, color = C(120, 200, 255), width = 1.1f, damage = 1.0f, odSeconds = 3.5f, recharge = 5f, price = 5000, reqLevel = 11 },
        new GunDef { key = "meteor", fx = GunFx.Meteor, color = C(255, 120, 60), width = 1.2f, damage = 0.8f, odSeconds = 3.5f, recharge = 5.5f, price = 5600, reqLevel = 12 },
        new GunDef { key = "nester", fx = GunFx.Scalpel, color = C(225, 245, 255), width = 0.5f, damage = 1.2f, odSeconds = 2.5f, recharge = 4.5f, price = 6200, reqLevel = 13 },
        new GunDef { key = "sonik", fx = GunFx.Sonic, color = C(120, 255, 240), width = 1.0f, damage = 0.95f, odSeconds = 3.5f, recharge = 5f, price = 6800, reqLevel = 14 },
        new GunDef { key = "kamci", fx = GunFx.Whip, color = C(255, 80, 200), width = 1.0f, damage = 1.0f, odSeconds = 4f, recharge = 5f, price = 7500, reqLevel = 15 },
        new GunDef { key = "kuasar", fx = GunFx.Quasar, color = C(255, 235, 140), width = 1.1f, damage = 1.0f, odSeconds = 8f, recharge = 9f, pMax = 2.5f, price = 8300, reqLevel = 16 },
        new GunDef { key = "toksik", fx = GunFx.Toxic, color = C(140, 255, 60), width = 1.1f, damage = 0.9f, odSeconds = 4f, recharge = 5f, price = 9000, reqLevel = 17 },
        new GunDef { key = "foton", fx = GunFx.Photon, color = C(150, 175, 255), width = 0.9f, damage = 1.1f, odSeconds = 3.5f, recharge = 4.5f, price = 9800, reqLevel = 18 },
        new GunDef { key = "firtina", fx = GunFx.Storm, color = C(110, 145, 255), width = 0.9f, damage = 0.9f, odSeconds = 4f, recharge = 5f, price = 10800, reqLevel = 19 },
        new GunDef { key = "galaksi", fx = GunFx.Galaxy, color = C(200, 110, 255), width = 1.2f, damage = 1.1f, odSeconds = 5f, recharge = 5f, pMax = 2.5f, price = 12500, reqLevel = 20 },
    };

    public static GunDef Get(int i) => All[Mathf.Clamp(i, 0, All.Length - 1)];

    static Guns()
    {
        // the higher the level a gun unlocks at, the stronger and faster it is
        for (int i = 1; i < All.Length; i++)
        {
            All[i].damage = Mathf.Round(All[i].damage * (1f + 0.045f * i) * 100f) / 100f;
            All[i].speed = Mathf.Round((1f + 0.04f * i) * 100f) / 100f;
            if (All[i].fx == GunFx.Photon) All[i].speed = Mathf.Round(All[i].speed * 1.25f * 100f) / 100f; // the fast one
        }
        // market prices are 20% higher than the base table
        foreach (var g in All) g.price = Cosmetics.Raise(g.price, 1.2f);
    }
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

public enum AbilityKind { Rapid, Joker, TimeWarp, Bot, SlowTime, Shield, Emp, MegaBeam, Precision }

/// <summary>A consumable ability bought in packs in the market and attached to guns in the
/// inventory; during a level it appears as a small button on the right of the screen.</summary>
public class AbilityDef
{
    public string key;
    public AbilityKind kind;
    public Color color;
    public int pack, price, reqLevel;
    public float duration;
    /// <summary>Only offered in Blast (it works on the bots or the Blast cutting rules).</summary>
    public bool blastOnly;
}

public static class Abilities
{
    public static readonly AbilityDef[] All =
    {
        new AbilityDef { key = "rapid", kind = AbilityKind.Rapid, color = new Color(1f, 0.82f, 0.2f), pack = 3, price = 150, reqLevel = 1, duration = 5f },
        new AbilityDef { key = "joker", kind = AbilityKind.Joker, color = new Color(1f, 0.4f, 0.62f), pack = 5, price = 450, reqLevel = 3 },
        new AbilityDef { key = "timewarp", kind = AbilityKind.TimeWarp, color = new Color(0.4f, 0.72f, 1f), pack = 3, price = 200, reqLevel = 2, duration = 8f },
        new AbilityDef { key = "bot", kind = AbilityKind.Bot, color = new Color(0.35f, 1f, 0.7f), pack = 1, price = 900, reqLevel = 5 },
        new AbilityDef { key = "slowtime", kind = AbilityKind.SlowTime, color = new Color(0.78f, 0.55f, 1f), pack = 3, price = 220, reqLevel = 2, duration = 8f },
        new AbilityDef { key = "mega", kind = AbilityKind.MegaBeam, color = new Color(1f, 0.36f, 0.32f), pack = 3, price = 240, reqLevel = 4, duration = 6f },
        new AbilityDef { key = "precision", kind = AbilityKind.Precision, color = new Color(0.66f, 0.95f, 0.3f), pack = 3, price = 320, reqLevel = 7, duration = 8f, blastOnly = true },
        new AbilityDef { key = "emp", kind = AbilityKind.Emp, color = new Color(1f, 0.58f, 0.2f), pack = 2, price = 380, reqLevel = 8, blastOnly = true },
        new AbilityDef { key = "shield", kind = AbilityKind.Shield, color = new Color(0.25f, 0.88f, 0.86f), pack = 3, price = 300, reqLevel = 12, duration = 10f, blastOnly = true },
    };

    // ability packs cost 60% more than the base table
    static Abilities() { foreach (var a in All) a.price = Cosmetics.Raise(a.price, 1.6f); }

    public static AbilityDef Get(int i) => All[Mathf.Clamp(i, 0, All.Length - 1)];

    /// <summary>Index of an ability by key, -1 if there is none.</summary>
    public static int IndexOf(string key) { for (int i = 0; i < All.Length; i++) if (All[i].key == key) return i; return -1; }

    public static int Count(int i) => PlayerPrefs.GetInt("ab_n_" + Get(i).key, 0);

    static void SetCount(int i, int n) { PlayerPrefs.SetInt("ab_n_" + Get(i).key, Mathf.Max(0, n)); PlayerPrefs.Save(); }

    public static bool CanBuy(int i) => Progress.Level >= Get(i).reqLevel && Progress.Gold >= Get(i).price;

    public static bool Buy(int i)
    {
        if (!CanBuy(i)) return false;
        Progress.Gold -= Get(i).price;
        SetCount(i, Count(i) + Get(i).pack);
        return true;
    }

    /// <summary>Admin build: a pack for free.</summary>
    public static void Grant(int i) => SetCount(i, Count(i) + Get(i).pack);

    public static bool Use(int i)
    {
        if (Count(i) <= 0) return false;
        SetCount(i, Count(i) - 1);
        return true;
    }

    /// <summary>Is the ability attached to this gun?</summary>
    public static bool OnGun(int gun, int i) => PlayerPrefs.GetInt("ab_on_" + Guns.Get(gun).key + "_" + Get(i).key, 0) == 1;

    public static void SetOnGun(int gun, int i, bool on)
    {
        PlayerPrefs.SetInt("ab_on_" + Guns.Get(gun).key + "_" + Get(i).key, on ? 1 : 0);
        PlayerPrefs.Save();
    }
}

/// <summary>A colour skin of the alien pilot (the pilot is always the same character).</summary>
public class CharDef { public string key; public Color body, accent; public int price, reqLevel, style; }

/// <summary>A 2D decal skin painted on the gun barrel.</summary>
public class SkinDef { public string key; public Color a, b; public int price, reqLevel, pattern; }

public enum UpgradeKind { Power, Width, Speed, Overdrive, DoubleShot }

/// <summary>An outfit the alien pilot wears (index 0 = its original look).</summary>
public class OutfitDef { public string key; public Color main, trim; public int price, reqLevel, style; }

/// <summary>Characters, gun skins and per-gun upgrades bought with gold.</summary>
public static class Cosmetics
{
    static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

    /// <summary>A price raised by a factor, rounded to a round number (tens).</summary>
    public static int Raise(int price, float k) => Mathf.RoundToInt(price * k / 10f) * 10;

    // market prices are 20% higher than the base tables
    static Cosmetics()
    {
        foreach (var c in Chars) c.price = Raise(c.price, 1.2f);
        foreach (var k in Skins) k.price = Raise(k.price, 1.2f);
        foreach (var o in Outfits) o.price = Raise(o.price, 1.2f);
    }

    public static readonly CharDef[] Chars =
    {
        new CharDef { key = "zip", body = C(93, 212, 170), accent = C(255, 230, 80), price = 0, reqLevel = 1, style = 0 },
        new CharDef { key = "bulut", body = C(110, 180, 255), accent = C(255, 255, 255), price = 400, reqLevel = 2, style = 0 },
        new CharDef { key = "ahtapot", body = C(255, 120, 200), accent = C(255, 200, 240), price = 800, reqLevel = 4, style = 0 },
        new CharDef { key = "kask", body = C(255, 205, 60), accent = C(255, 240, 160), price = 1300, reqLevel = 6, style = 0 },
        new CharDef { key = "ates", body = C(255, 140, 60), accent = C(255, 230, 90), price = 2000, reqLevel = 9, style = 0 },
        new CharDef { key = "kral", body = C(170, 110, 255), accent = C(255, 210, 60), price = 3500, reqLevel = 12, style = 0 },
    };

    public static readonly SkinDef[] Skins =
    {
        new SkinDef { key = "alev", a = C(255, 90, 30), b = C(255, 220, 60), price = 300, reqLevel = 1, pattern = 0 },
        new SkinDef { key = "kamuflaj", a = C(70, 100, 50), b = C(140, 160, 90), price = 400, reqLevel = 2, pattern = 1 },
        new SkinDef { key = "zebra", a = C(20, 20, 25), b = C(245, 245, 245), price = 500, reqLevel = 3, pattern = 2 },
        new SkinDef { key = "yildiz", a = C(40, 40, 120), b = C(255, 230, 90), price = 700, reqLevel = 4, pattern = 3 },
        new SkinDef { key = "neon", a = C(20, 10, 40), b = C(0, 255, 230), price = 900, reqLevel = 6, pattern = 4 },
        new SkinDef { key = "karbon", a = C(30, 30, 34), b = C(80, 80, 90), price = 1200, reqLevel = 8, pattern = 5 },
        new SkinDef { key = "varak", a = C(200, 150, 30), b = C(255, 235, 140), price = 1800, reqLevel = 10, pattern = 6 },
        new SkinDef { key = "nebula", a = C(60, 20, 110), b = C(255, 120, 220), price = 2600, reqLevel = 12, pattern = 7 },
        // v17 (the market lists skins by price, so these slot in between the old ones)
        new SkinDef { key = "dijital", a = C(104, 112, 74), b = C(186, 174, 130), price = 450, reqLevel = 3, pattern = 8 },
        new SkinDef { key = "kaplan", a = C(242, 128, 28), b = C(255, 228, 176), price = 600, reqLevel = 4, pattern = 9 },
        new SkinDef { key = "buz", a = C(70, 150, 220), b = C(215, 246, 255), price = 850, reqLevel = 5, pattern = 10 },
        new SkinDef { key = "petek", a = C(74, 82, 100), b = C(0, 225, 255), price = 1050, reqLevel = 7, pattern = 11 },
        new SkinDef { key = "devre", a = C(18, 92, 58), b = C(236, 190, 74), price = 1500, reqLevel = 9, pattern = 12 },
        new SkinDef { key = "lav", a = C(255, 84, 18), b = C(255, 226, 96), price = 2000, reqLevel = 11, pattern = 13 },
        new SkinDef { key = "ejder", a = C(14, 64, 46), b = C(64, 206, 126), price = 2400, reqLevel = 12, pattern = 14 },
        new SkinDef { key = "holo", a = C(140, 200, 255), b = C(255, 150, 240), price = 3200, reqLevel = 14, pattern = 15 },
    };

    // spacesuits (GunArt.Looks draws each style); main/trim colour the market tiles
    public static readonly OutfitDef[] Outfits =
    {
        new OutfitDef { key = "kasif", main = C(236, 238, 244), trim = C(64, 122, 230), price = 0, reqLevel = 1, style = 0 },
        new OutfitDef { key = "turuncu", main = C(255, 132, 36), trim = C(56, 104, 216), price = 300, reqLevel = 1, style = 1 },
        new OutfitDef { key = "ay", main = C(242, 242, 234), trim = C(250, 190, 66), price = 450, reqLevel = 2, style = 2 },
        new OutfitDef { key = "mars", main = C(220, 128, 82), trim = C(255, 240, 150), price = 600, reqLevel = 3, style = 3 },
        new OutfitDef { key = "muhendis", main = C(56, 102, 184), trim = C(255, 198, 52), price = 800, reqLevel = 4, style = 4 },
        new OutfitDef { key = "buz", main = C(220, 238, 255), trim = C(76, 190, 255), price = 950, reqLevel = 5, style = 5 },
        new OutfitDef { key = "derin", main = C(34, 42, 66), trim = C(76, 242, 255), price = 1100, reqLevel = 6, style = 6 },
        new OutfitDef { key = "nebula", main = C(112, 62, 184), trim = C(255, 118, 220), price = 1300, reqLevel = 7, style = 7 },
        new OutfitDef { key = "jetpack", main = C(164, 174, 190), trim = C(235, 52, 52), price = 1600, reqLevel = 8, style = 8 },
        new OutfitDef { key = "gunes", main = C(245, 194, 72), trim = C(255, 242, 180), price = 1900, reqLevel = 10, style = 9 },
        new OutfitDef { key = "komutan", main = C(244, 244, 248), trim = C(216, 36, 46), price = 2300, reqLevel = 11, style = 10 },
        new OutfitDef { key = "galaksi", main = C(28, 28, 34), trim = C(255, 205, 70), price = 2800, reqLevel = 12, style = 11 },
    };

    public static bool OutfitOwned(int i) => i == 0 || PlayerPrefs.GetInt("of_own_" + Outfits[i].key, 0) == 1;
    public static int OutfitEquipped { get { int i = PlayerPrefs.GetInt("of_eq", 0); return i >= 0 && i < Outfits.Length && OutfitOwned(i) ? i : 0; } }
    public static void EquipOutfit(int i) { if (OutfitOwned(i)) { PlayerPrefs.SetInt("of_eq", i); PlayerPrefs.Save(); } }
    public static bool CanBuyOutfit(int i) => !OutfitOwned(i) && Progress.Level >= Outfits[i].reqLevel && Progress.Gold >= Outfits[i].price;
    public static bool BuyOutfit(int i, bool free)
    {
        if (OutfitOwned(i) || (!free && !CanBuyOutfit(i))) return false;
        if (!free) Progress.Gold -= Outfits[i].price;
        PlayerPrefs.SetInt("of_own_" + Outfits[i].key, 1); PlayerPrefs.Save();
        return true;
    }

    public static readonly UpgradeKind[] Upgrades = { UpgradeKind.Power, UpgradeKind.Width, UpgradeKind.Speed, UpgradeKind.Overdrive, UpgradeKind.DoubleShot };
    public static int MaxLevel(UpgradeKind u) => u == UpgradeKind.DoubleShot ? 1 : u == UpgradeKind.Overdrive ? 2 : 3;

    // ---- characters
    public static bool CharOwned(int i) => i == 0 || PlayerPrefs.GetInt("ch_own_" + Chars[i].key, 0) == 1;
    // colour skins are no longer sold or picked: the pilot always wears its own colour
    public static int CharEquipped => 0;
    public static void EquipChar(int i) { if (CharOwned(i)) { PlayerPrefs.SetInt("ch_eq", i); PlayerPrefs.Save(); } }
    public static bool CanBuyChar(int i) => !CharOwned(i) && Progress.Level >= Chars[i].reqLevel && Progress.Gold >= Chars[i].price;
    public static bool BuyChar(int i, bool free)
    {
        if (CharOwned(i) || (!free && !CanBuyChar(i))) return false;
        if (!free) Progress.Gold -= Chars[i].price;
        PlayerPrefs.SetInt("ch_own_" + Chars[i].key, 1); PlayerPrefs.Save();
        return true;
    }

    // ---- gun skins (owned once, applied per gun)
    public static bool SkinOwned(int i) => PlayerPrefs.GetInt("sk_own_" + Skins[i].key, 0) == 1;
    public static bool CanBuySkin(int i) => !SkinOwned(i) && Progress.Level >= Skins[i].reqLevel && Progress.Gold >= Skins[i].price;
    public static bool BuySkin(int i, bool free)
    {
        if (SkinOwned(i) || (!free && !CanBuySkin(i))) return false;
        if (!free) Progress.Gold -= Skins[i].price;
        PlayerPrefs.SetInt("sk_own_" + Skins[i].key, 1); PlayerPrefs.Save();
        return true;
    }
    /// <summary>Skin index on a gun, or -1 for none.</summary>
    public static int SkinOn(int gun) { int s = PlayerPrefs.GetInt("sk_on_" + Guns.Get(gun).key, -1); return s >= 0 && s < Skins.Length && SkinOwned(s) ? s : -1; }
    public static void SetSkinOn(int gun, int skin) { PlayerPrefs.SetInt("sk_on_" + Guns.Get(gun).key, skin); PlayerPrefs.Save(); }

    // ---- per-gun upgrades
    public static int UpLevel(int gun, UpgradeKind u) => PlayerPrefs.GetInt("up_" + Guns.Get(gun).key + "_" + u, 0);
    public static bool UpEnabled(int gun, UpgradeKind u) => PlayerPrefs.GetInt("up_on_" + Guns.Get(gun).key + "_" + u, 1) == 1;
    public static void SetUpEnabled(int gun, UpgradeKind u, bool on) { PlayerPrefs.SetInt("up_on_" + Guns.Get(gun).key + "_" + u, on ? 1 : 0); PlayerPrefs.Save(); }
    /// <summary>Active level of an upgrade (0 if switched off in the inventory).</summary>
    public static int UpActive(int gun, UpgradeKind u) => UpEnabled(gun, u) ? UpLevel(gun, u) : 0;
    public static int UpPrice(int gun, UpgradeKind u)
    {
        int next = UpLevel(gun, u) + 1;
        float baseP = u == UpgradeKind.DoubleShot ? 900f : u == UpgradeKind.Overdrive ? 260f : 200f;
        return Mathf.RoundToInt(baseP * 1.2f * (1f + gun * 0.25f) * next / 10f) * 10; // +20% market prices
    }
    public static bool BuyUp(int gun, UpgradeKind u, bool free)
    {
        if (!Progress.Owned(gun) || UpLevel(gun, u) >= MaxLevel(u)) return false;
        int price = UpPrice(gun, u);
        if (!free && Progress.Gold < price) return false;
        if (!free) Progress.Gold -= price;
        PlayerPrefs.SetInt("up_" + Guns.Get(gun).key + "_" + u, UpLevel(gun, u) + 1); PlayerPrefs.Save();
        return true;
    }
}
