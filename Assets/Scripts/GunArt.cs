using System.Collections.Generic;
using UnityEngine;

/// <summary>Procedural coloured sprites for the market, inventory and HUD: a gold coin and an
/// icon for every beam gun (drawn like the in-game head, tilted 45°).</summary>
public static class GunArt
{
    static readonly Dictionary<int, Sprite> icons = new Dictionary<int, Sprite>();
    static Sprite coin, xpStar;

    public static Sprite Coin
    {
        get
        {
            if (coin == null)
                coin = Paint(72, p =>
                {
                    float r = p.magnitude;
                    if (r > 0.95f) return null;
                    if (r > 0.8f) return new Color(0.82f, 0.52f, 0.1f);
                    if (r > 0.68f) return new Color(1f, 0.84f, 0.3f);
                    if (r > 0.6f) return new Color(0.88f, 0.6f, 0.12f);
                    // a small shine
                    return p.x < -0.15f && p.y > 0.15f && r < 0.5f ? new Color(1f, 0.95f, 0.65f) : new Color(1f, 0.8f, 0.22f);
                });
            return coin;
        }
    }

    static Sprite burst;

    /// <summary>Sunburst rays behind the logo.</summary>
    public static Sprite Burst
    {
        get
        {
            if (burst == null)
                burst = Paint(256, p =>
                {
                    float r = p.magnitude;
                    if (r > 1f) return null;
                    float a = Mathf.Atan2(p.y, p.x);
                    bool ray = Mathf.Repeat(a / (Mathf.PI * 2f) * 16f, 1f) < 0.5f;
                    if (!ray && r > 0.22f) return null;
                    return new Color(1f, 1f, 1f, Mathf.Clamp01(1.15f - r));
                });
            return burst;
        }
    }

    public static Sprite Xp
    {
        get
        {
            if (xpStar == null)
            {
                var star = new List<Vector2>();
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI / 2 + Mathf.PI * i / 5;
                    star.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 0.95f : 0.45f));
                }
                xpStar = Paint(72, p => Geo.Inside(star, p) ? (Color?)(Geo.Inside(star, p * 1.25f) ? new Color(0.55f, 0.9f, 1f) : new Color(0.25f, 0.6f, 0.95f)) : null);
            }
            return xpStar;
        }
    }

    static readonly Dictionary<int, Sprite> abilityIcons = new Dictionary<int, Sprite>();

    /// <summary>Round icons for the abilities: lightning (2x fire), card (joker), clock (2x
    /// time), little robot (helper bot).</summary>
    public static Sprite Ability(int i)
    {
        if (abilityIcons.TryGetValue(i, out var s)) return s;
        var a = Abilities.Get(i);
        Color c = a.color, dark = Color.Lerp(a.color, Color.black, 0.55f), white = new Color(1f, 1f, 0.97f);
        var bolt = new List<Vector2> { new Vector2(0.12f, 0.7f), new Vector2(-0.38f, -0.05f), new Vector2(-0.02f, -0.05f), new Vector2(-0.16f, -0.7f), new Vector2(0.38f, 0.08f), new Vector2(0.03f, 0.08f) };
        s = Paint(128, p =>
        {
            float r = p.magnitude;
            if (r > 0.97f) return null;
            if (r > 0.86f) return dark;
            switch (a.kind)
            {
                case AbilityKind.Rapid:
                    if (Geo.Inside(bolt, p)) return white;
                    break;
                case AbilityKind.Joker:
                {
                    Vector2 q = new Vector2(p.x * 0.97f + p.y * 0.26f, -p.x * 0.26f + p.y * 0.97f); // tilted card
                    if (Mathf.Abs(q.x) < 0.36f && Mathf.Abs(q.y) < 0.52f)
                    {
                        var star = new List<Vector2>();
                        for (int k = 0; k < 10; k++)
                        {
                            float ang = Mathf.PI / 2 + Mathf.PI * k / 5;
                            star.Add(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (k % 2 == 0 ? 0.26f : 0.11f));
                        }
                        return Geo.Inside(star, q) ? c : white;
                    }
                    break;
                }
                case AbilityKind.TimeWarp:
                {
                    if (r > 0.52f && r < 0.62f) return white;
                    if (r < 0.52f)
                    {
                        // two hands
                        if (Mathf.Abs(p.x) < 0.05f && p.y > -0.04f && p.y < 0.38f) return white;
                        if (Mathf.Abs(p.y) < 0.05f && p.x > -0.04f && p.x < 0.28f) return white;
                        return dark;
                    }
                    // arrow heads on the ring
                    if (r < 0.78f && Mathf.Abs(Mathf.Atan2(p.y, p.x) - 0.7f) < 0.2f) return white;
                    break;
                }
                case AbilityKind.SlowTime:
                {
                    // hourglass
                    float ay = Mathf.Abs(p.y);
                    if (ay > 0.5f && ay < 0.6f && Mathf.Abs(p.x) < 0.4f) return white;
                    if (ay <= 0.5f && Mathf.Abs(p.x) < 0.06f + 0.6f * ay)
                        return (p.y < -0.18f || (p.y > 0.05f && p.y < 0.25f && Mathf.Abs(p.x) < 0.35f * p.y)) ? new Color(1f, 0.9f, 0.6f) : white;
                    break;
                }
                default: // Bot
                    if (Mathf.Abs(p.x) < 0.42f && p.y > -0.38f && p.y < 0.3f)
                    {
                        if ((new Vector2(Mathf.Abs(p.x) - 0.18f, p.y + 0.02f)).magnitude < 0.1f) return dark; // eyes
                        if (Mathf.Abs(p.x) < 0.2f && p.y < -0.2f && p.y > -0.27f) return dark; // mouth
                        return white;
                    }
                    if (Mathf.Abs(p.x) < 0.04f && p.y >= 0.3f && p.y < 0.52f) return white; // antenna
                    if ((p - new Vector2(0, 0.58f)).magnitude < 0.08f) return white;
                    break;
            }
            return c;
        });
        abilityIcons[i] = s;
        return s;
    }

    // ------------------------------------------------------------------ gun skins (2D decals)

    static float Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }

    /// <summary>Colour of a skin pattern at (u, v) in 0..1 (u across the barrel, v along it).</summary>
    public static Color SkinColor(int skin, float u, float v)
    {
        var d = Cosmetics.Skins[skin];
        Color a = d.a, b = d.b;
        switch (d.pattern)
        {
            case 0: // flames licking up the barrel
            {
                float edge = 0.38f + 0.14f * Mathf.Sin(u * 19f) + 0.08f * Mathf.Sin(u * 41f + 1.3f);
                if (v < edge) return Color.Lerp(b, a, v / Mathf.Max(0.01f, edge));
                return Color.Lerp(a, new Color(0.25f, 0.05f, 0.05f), (v - edge) * 0.8f);
            }
            case 1: // camouflage blobs
            {
                float n = Mathf.Sin(u * 9f + Mathf.Sin(v * 7f) * 2f) + Mathf.Sin(v * 11f + Mathf.Cos(u * 5f) * 2f);
                return n > 0.8f ? b : n < -0.7f ? new Color(0.28f, 0.22f, 0.15f) : a;
            }
            case 2: // zebra stripes
                return Mathf.Sin(v * 22f + Mathf.Sin(u * 6f) * 1.8f) > 0.1f ? a : b;
            case 3: // night sky with stars
            {
                int gx = Mathf.FloorToInt(u * 8f), gy = Mathf.FloorToInt(v * 16f);
                float fx = u * 8f - gx - 0.5f, fy = v * 16f - gy - 0.5f;
                return Hash(gx, gy) > 0.6f && Mathf.Abs(fx) + Mathf.Abs(fy) < 0.28f ? b : Color.Lerp(a, a * 0.6f, v);
            }
            case 4: // neon diagonal lines
                return Mathf.Repeat((u + v) * 6f, 1f) < 0.18f ? b : a;
            case 5: // carbon weave
            {
                int cx = Mathf.FloorToInt(u * 10f), cy = Mathf.FloorToInt(v * 20f);
                float t = ((cx + cy) & 1) == 0 ? Mathf.Repeat(u * 10f, 1f) : Mathf.Repeat(v * 20f, 1f);
                return Color.Lerp(a, b, Mathf.Sin(t * Mathf.PI));
            }
            case 6: // gold leaf
                return Hash(Mathf.FloorToInt(u * 24f), Mathf.FloorToInt(v * 48f)) > 0.8f ? b : Color.Lerp(a, b, 0.5f + 0.5f * Mathf.Sin(v * 9f + u * 4f));
            default: // nebula with stars
            {
                float n = 0.5f + 0.25f * Mathf.Sin(u * 7f + v * 5f) + 0.25f * Mathf.Sin(v * 13f - u * 3f);
                if (Hash(Mathf.FloorToInt(u * 30f), Mathf.FloorToInt(v * 60f)) > 0.93f) return Color.white;
                return Color.Lerp(a, b, n);
            }
        }
    }

    static readonly Dictionary<int, Texture2D> skinTex = new Dictionary<int, Texture2D>();
    static readonly Dictionary<int, Sprite> skinIcons = new Dictionary<int, Sprite>();

    /// <summary>Texture painted on the gun barrel in game (rounded strip with a rim).</summary>
    public static Texture2D SkinTexture(int skin)
    {
        if (skinTex.TryGetValue(skin, out var t)) return t;
        const int W = 48, H = 128;
        t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
            float dx = Mathf.Abs(u - 0.5f) * 2f, dy = Mathf.Abs(v - 0.5f) * 2f;
            bool inside = dx < 0.9f && dy < 0.96f;
            Color c = SkinColor(skin, u, v);
            c *= 0.8f + 0.35f * (1f - dx * dx); // fake cylinder shading
            c.a = inside ? 1f : 0f;
            px[y * W + x] = c;
        }
        t.SetPixels32(px); t.Apply();
        skinTex[skin] = t;
        return t;
    }

    /// <summary>Market/inventory icon: a tilted barrel wearing the skin.</summary>
    public static Sprite SkinIcon(int skin)
    {
        if (skinIcons.TryGetValue(skin, out var s)) return s;
        s = Paint(140, p =>
        {
            Vector2 q = new Vector2((p.x - p.y) * 0.7071f, (p.x + p.y) * 0.7071f);
            if (Mathf.Abs(q.x) < 0.24f && Mathf.Abs(q.y) < 0.82f)
            {
                Color c = SkinColor(skin, q.x / 0.48f + 0.5f, q.y / 1.64f + 0.5f);
                return c * (0.8f + 0.3f * (1f - Mathf.Pow(q.x / 0.24f, 2f)));
            }
            if (Mathf.Abs(q.x) < 0.3f && Mathf.Abs(q.y - 0.86f) < 0.08f) return new Color(0.3f, 0.32f, 0.42f);
            return null;
        });
        skinIcons[skin] = s;
        return s;
    }

    // ------------------------------------------------------------------ alien characters

    static readonly Dictionary<int, Sprite> alienIcons = new Dictionary<int, Sprite>();

    /// <summary>Is a point (in a unit frame, head centre at 0,0.1) part of the alien, and which colour.</summary>
    public static Color? AlienColor(int i, Vector2 p, int outfit = 0)
    {
        var c = Cosmetics.Chars[i];
        float hx = c.style == 1 ? 0.62f : 0.52f, hy = 0.44f;
        Vector2 h = new Vector2(p.x / hx, (p.y - 0.1f) / hy);
        bool inHead = h.magnitude < 1f;
        // outfit pieces worn on top (hats, eye patch, clothes) come first...
        var front = OutfitFront(outfit, p, inHead, c.style == 2);
        if (front.HasValue) return front;
        var body0 = AlienBase(c, p, h, outfit);
        if (body0.HasValue) return body0;
        // ...and capes or backpacks show only around the figure
        return OutfitBack(outfit, p);
    }

    static bool InTorso(Vector2 p) => new Vector2(p.x / 0.3f, (p.y + 0.5f) / 0.26f).magnitude < 1f;
    static bool InArm(Vector2 p) => !liveParts && new Vector2((Mathf.Abs(p.x) - 0.34f) / 0.08f, (p.y + 0.5f) / 0.13f).magnitude < 1f;

    // While painting the in-game texture, arms and pupils are left out: the game draws them as
    // moving parts (hands on the gun, eyes following the shot).
    static bool liveParts;

    /// <summary>Clothes and accessories drawn over the alien.</summary>
    static Color? OutfitFront(int o, Vector2 p, bool inHead, bool octopus)
    {
        if (o <= 0) return null;
        var d = Cosmetics.Outfits[o];
        Color m = d.main, t = d.trim, shade = Color.Lerp(d.main, Color.black, 0.18f);
        bool torso = InTorso(p), arm = InArm(p);
        switch (d.style)
        {
            case 1: // astronaut suit
                if (torso) return Mathf.Abs(p.y + 0.58f) < 0.035f ? t : (p - new Vector2(0.11f, -0.42f)).magnitude < 0.05f ? new Color(0.2f, 0.5f, 1f) : (p.x < -0.1f ? Color.Lerp(m, shade, 0.5f) : m);
                if (arm) return m;
                break;
            case 2: // super hero: mask band behind the eyes, suit with an emblem
                if (inHead && Mathf.Abs(p.y - 0.12f) < 0.09f && !IsEye(p, octopus)) return t;
                if (torso) { Vector2 q = p - new Vector2(0, -0.47f); return Mathf.Abs(q.x) + Mathf.Abs(q.y) < 0.09f ? new Color(1f, 0.85f, 0.2f) : m; }
                if (arm) return m;
                break;
            case 3: // ninja: headband with tails, black suit, red belt
                if (inHead && Mathf.Abs(p.y - 0.34f) < 0.05f) return t;
                if (p.x > 0.45f && p.x < 0.72f && Mathf.Abs(p.y - 0.34f - (p.x - 0.45f) * -0.6f) < 0.035f) return t;
                if (torso) return Mathf.Abs(p.y + 0.55f) < 0.035f ? t : m;
                if (arm) return m;
                break;
            case 4: // pirate: bandana, eye patch, striped shirt
                if (inHead && p.y > 0.36f) return t;
                if ((p - new Vector2(0.58f, 0.42f)).magnitude < 0.06f) return t;
                if ((p - new Vector2(-0.2f, 0.12f)).magnitude < 0.15f) return new Color(0.08f, 0.07f, 0.1f);
                if (inHead && Mathf.Abs(p.y - 0.12f - p.x * 0.55f) < 0.02f) return new Color(0.08f, 0.07f, 0.1f);
                if (torso) return Mathf.Sin(p.y * 70f) > 0f ? t : m;
                if (arm) return m;
                break;
            case 5: // cowboy: hat and vest
                if (new Vector2(p.x / 0.78f, (p.y - 0.5f) / 0.075f).magnitude < 1f) return Color.Lerp(m, t, 0.4f);
                if (Mathf.Abs(p.x) < 0.33f && p.y > 0.5f && p.y < 0.82f) return Mathf.Abs(p.y - 0.58f) < 0.035f ? new Color(0.95f, 0.8f, 0.3f) : (p.x < -0.12f ? Color.Lerp(m, Color.black, 0.15f) : m);
                if (torso) return Mathf.Abs(p.x) < 0.09f ? new Color(0.95f, 0.93f, 0.85f) : m;
                break;
            case 6: // scientist: lab coat and goggles on the forehead
                foreach (float sx in new[] { -0.17f, 0.17f })
                {
                    float r = (p - new Vector2(sx, 0.38f)).magnitude;
                    if (r < 0.11f) return r < 0.075f ? new Color(0.7f, 0.95f, 1f, 0.95f) : t;
                }
                if (inHead && Mathf.Abs(p.y - 0.38f) < 0.025f) return Color.Lerp(t, Color.black, 0.4f);
                if (torso) return Mathf.Abs(Mathf.Abs(p.x) - (0.02f + (p.y + 0.26f) * -0.35f)) < 0.025f && p.y > -0.55f ? Color.Lerp(m, Color.gray, 0.5f) : m;
                if (arm) return m;
                break;
            case 7: // tuxedo with a bow tie
            {
                Vector2 q = p - new Vector2(0, -0.29f);
                if (Mathf.Abs(q.y) < 0.05f + Mathf.Abs(q.x) * 0.6f && Mathf.Abs(q.x) < 0.11f) return t;
                if (torso) return Mathf.Abs(p.x) < 0.1f - (p.y + 0.27f) * -0.35f ? new Color(0.97f, 0.97f, 1f) : m;
                if (arm) return m;
                break;
            }
            case 10: // flame hair
                if (p.y > 0.42f && p.y < 0.98f && Mathf.Abs(p.x) < 0.3f * (0.98f - p.y) / 0.56f * (0.7f + 0.3f * Mathf.Sin(p.x * 30f)))
                    return Color.Lerp(t, m, (p.y - 0.42f) * 1.8f);
                break;
            case 11: // crown with a jewel
                if (p.y > 0.46f && p.y < 0.8f && Mathf.Abs(p.x) < 0.34f && (p.y < 0.58f || Mathf.Repeat((p.x + 0.34f) / 0.17f, 1f) < 0.5f - (p.y - 0.58f) * 2.2f))
                    return (p - new Vector2(0, 0.52f)).magnitude < 0.045f ? t : (p.x < -0.1f ? Color.Lerp(m, Color.white, 0.25f) : m);
                break;
            case 8: // viking: helmet with horns, fur collar
                if (inHead && p.y > 0.3f) return Mathf.Abs(p.y - 0.33f) < 0.03f ? Color.Lerp(m, Color.black, 0.3f) : (p.x < -0.15f ? Color.Lerp(m, Color.white, 0.25f) : m);
                foreach (float sx in new[] { -1f, 1f })
                {
                    float u = Mathf.InverseLerp(0.42f, 0.86f, p.y);
                    if (u > 0f && u < 1f && Mathf.Abs(p.x * sx - (0.42f + u * 0.24f + u * u * 0.05f)) < 0.07f * (1f - u)) return t;
                }
                if (Mathf.Abs(p.y + 0.27f) < 0.05f + 0.015f * Mathf.Sin(p.x * 60f) && Mathf.Abs(p.x) < 0.34f) return Color.Lerp(t, new Color(0.6f, 0.45f, 0.3f), 0.5f);
                if (torso) return Color.Lerp(new Color(0.45f, 0.3f, 0.18f), Color.black, p.x < -0.1f ? 0.25f : 0f);
                break;
        }
        return null;
    }

    static bool IsEye(Vector2 p, bool single)
    {
        if (single) return (new Vector2(p.x, (p.y - 0.12f) * 1.15f)).magnitude < 0.2f;
        foreach (float ex in new[] { -0.26f, -0.2f, 0f, 0.2f, 0.26f })
            if (new Vector2(p.x - ex, (p.y - 0.12f) * 1.15f).magnitude < 0.13f) return true;
        return false;
    }

    /// <summary>Outfit parts behind the figure (cape, backpack).</summary>
    static Color? OutfitBack(int o, Vector2 p)
    {
        if (o <= 0) return null;
        var d = Cosmetics.Outfits[o];
        if (d.style == 2 && p.y < -0.25f && p.y > -0.95f && Mathf.Abs(p.x) < 0.32f + (-0.25f - p.y) * 0.25f)
            return Color.Lerp(d.trim, Color.black, Mathf.Repeat(p.x * 6f, 1f) < 0.5f ? 0f : 0.15f);
        if (d.style == 1 && Mathf.Abs(p.x) < 0.38f && p.y < -0.28f && p.y > -0.72f) return new Color(0.7f, 0.72f, 0.78f);
        if (d.style == 9)
        {
            // glass space helmet around the head
            float r = new Vector2(p.x / 0.68f, (p.y - 0.12f) / 0.6f).magnitude;
            if (r < 1f) return new Color(d.main.r, d.main.g, d.main.b, r > 0.9f ? 0.95f : 0.3f);
        }
        return null;
    }

    static Color? AlienBase(CharDef c, Vector2 p, Vector2 h, int outfit)
    {
        Color body = c.body, dark = Color.Lerp(c.body, Color.black, 0.45f), acc = c.accent;
        Color eye = new Color(0.08f, 0.06f, 0.15f), glint = Color.white;
        // eyes
        int eyes = c.style == 1 ? 3 : c.style == 2 ? 1 : 2;
        for (int e = 0; e < eyes; e++)
        {
            float ex = eyes == 1 ? 0f : eyes == 2 ? (e == 0 ? -0.2f : 0.2f) : (e - 1) * 0.26f;
            float er = eyes == 1 ? 0.2f : 0.13f;
            Vector2 ep = new Vector2(p.x - ex, (p.y - 0.12f) * 1.15f);
            if (ep.magnitude < er)
            {
                if (liveParts) return ep.magnitude > er * 0.86f ? eye : new Color(0.97f, 0.97f, 1f); // white of the eye only
                return (ep - new Vector2(-er * 0.35f, er * 0.35f)).magnitude < er * 0.32f ? glint : eye;
            }
        }
        if (h.magnitude < 1f)
        {
            // soft top highlight and darker chin give the head some volume
            if (h.y > 0.45f && h.x < -0.1f && h.magnitude > 0.55f) return Color.Lerp(body, Color.white, 0.35f);
            return h.y < -0.3f ? Color.Lerp(body, dark, 0.25f) : body;
        }
        // helmet dome
        if (c.style == 3 && new Vector2(p.x / 0.66f, (p.y - 0.12f) / 0.58f).magnitude < 1f)
            return new Color(acc.r, acc.g, acc.b, new Vector2(p.x / 0.66f, (p.y - 0.12f) / 0.58f).magnitude > 0.9f ? 0.95f : 0.35f);
        // body: a little suit with an accent belt, arms and feet (tentacles for the octopus)
        Vector2 bq = new Vector2(p.x / 0.3f, (p.y + 0.5f) / 0.26f);
        if (bq.magnitude < 1f)
        {
            if (Mathf.Abs(p.y + 0.55f) < 0.035f) return acc;
            return p.x < -0.08f && p.y > -0.45f ? Color.Lerp(dark, body, 0.35f) : dark;
        }
        foreach (float sx in new[] { -1f, 1f })
        {
            if (!liveParts && new Vector2((p.x - 0.34f * sx) / 0.08f, (p.y + 0.5f) / 0.13f).magnitude < 1f) return Color.Lerp(body, dark, 0.2f); // arms
            if (c.style != 2 && new Vector2((p.x - 0.14f * sx) / 0.11f, (p.y + 0.8f) / 0.06f).magnitude < 1f) return Color.Lerp(dark, Color.black, 0.3f); // feet
        }
        if (c.style == 2)
            for (int t = 0; t < 4; t++)
            {
                float tx = -0.24f + t * 0.16f;
                float wav = Mathf.Sin(p.y * 14f + t * 1.7f) * 0.035f;
                if (Mathf.Abs(p.x - tx - wav) < 0.05f * (1f + (p.y + 0.9f)) && p.y < -0.66f && p.y > -0.95f) return body;
            }
        // antennae
        if (c.style == 0)
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                Vector2 tip = new Vector2(0.3f * sx, 0.86f);
                if ((p - tip).magnitude < 0.09f) return acc;
                Vector2 a0 = new Vector2(0.14f * sx, 0.5f);
                Vector2 ab = tip - a0; float tt = Mathf.Clamp01(Vector2.Dot(p - a0, ab) / ab.sqrMagnitude);
                if ((p - (a0 + ab * tt)).magnitude < 0.03f) return dark;
            }
        }
        // flame tuft
        if (c.style == 4 && p.y > 0.45f && p.y < 0.95f && Mathf.Abs(p.x) < 0.3f * (0.95f - p.y) / 0.5f * (0.7f + 0.3f * Mathf.Sin(p.x * 30f)))
            return Color.Lerp(acc, new Color(1f, 0.4f, 0.1f), (p.y - 0.45f) * 2f);
        // crown
        if (c.style == 5 && p.y > 0.48f && p.y < 0.78f && Mathf.Abs(p.x) < 0.34f && (p.y < 0.6f || Mathf.Repeat((p.x + 0.34f) / 0.17f, 1f) < 0.5f - (p.y - 0.6f) * 2.5f))
            return acc;
        return null;
    }

    /// <summary>The alien (species i) wearing an outfit, with a dark outline that keeps it
    /// readable on any background.</summary>
    public static Sprite AlienIcon(int i, int outfit = 0)
    {
        int key = i * 100 + outfit;
        if (alienIcons.TryGetValue(key, out var s)) return s;
        s = PaintOutlined(160, p => AlienColor(i, p * 1.08f, outfit), 0.035f, new Color(0.08f, 0.06f, 0.14f, 0.9f));
        alienIcons[key] = s;
        return s;
    }

    static readonly Dictionary<int, Texture2D> alienTex = new Dictionary<int, Texture2D>();

    /// <summary>Texture of the alien for the in-game character quad.</summary>
    /// <summary>In-game pilot texture: like the icon, but without arms and pupils (those move).</summary>
    public static Texture2D AlienTexture(int i, int outfit = 0)
    {
        int key = i * 100 + outfit;
        if (alienTex.TryGetValue(key, out var t)) return t;
        liveParts = true;
        try
        {
            t = PaintOutlined(192, p => AlienColor(i, p * 1.08f, outfit), 0.035f, new Color(0.08f, 0.06f, 0.14f, 0.9f)).texture;
        }
        finally { liveParts = false; }
        alienTex[key] = t;
        return t;
    }

    /// <summary>Eyes of a species in the unit frame: centre x values, y, radius.</summary>
    public static float[] EyeXs(int i)
    {
        int st = Cosmetics.Chars[i].style;
        return st == 1 ? new[] { -0.26f, 0f, 0.26f } : st == 2 ? new[] { 0f } : new[] { -0.2f, 0.2f };
    }
    public static float EyeR(int i) => Cosmetics.Chars[i].style == 2 ? 0.2f : 0.13f;
    public const float EyeY = 0.12f;

    /// <summary>Sleeve (arm) and hand colours for a species wearing an outfit.</summary>
    public static Color ArmColor(int i, int outfit)
    {
        var c = Cosmetics.Chars[i];
        if (outfit > 0)
        {
            var o = Cosmetics.Outfits[outfit];
            if (o.style != 5 && o.style != 8) return o.main;
        }
        return Color.Lerp(c.body, Color.Lerp(c.body, Color.black, 0.45f), 0.2f);
    }
    public static Color HandColor(int i, int outfit) => outfit > 0 && (Cosmetics.Outfits[outfit].style == 1 || Cosmetics.Outfits[outfit].style == 3) ? Cosmetics.Outfits[outfit].main : Cosmetics.Chars[i].body;

    static bool R(Vector2 q, float x0, float y0, float x1, float y1) => q.x >= x0 && q.x <= x1 && q.y >= y0 && q.y <= y1;

    static bool Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
        float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    /// <summary>Gun icon; with a skin index the barrel is painted with that skin.</summary>
    public static Sprite Icon(int gunIndex, int skin = -1)
    {
        int cacheKey = gunIndex * 100 + skin + 1;
        if (icons.TryGetValue(cacheKey, out var s)) return s;
        var g = Guns.Get(gunIndex);
        Color acc = g.color, accDark = Color.Lerp(acc, Color.black, 0.45f);
        Color dark = new Color(0.2f, 0.22f, 0.32f), mid = new Color(0.45f, 0.48f, 0.65f), light = new Color(0.82f, 0.86f, 0.98f);
        if (g.fx == GunFx.Midas) { dark = new Color(0.55f, 0.38f, 0.08f); mid = new Color(0.85f, 0.62f, 0.15f); light = new Color(1f, 0.86f, 0.35f); }
        if (g.fx == GunFx.Ember || g.fx == GunFx.BlackHole) { dark = new Color(0.1f, 0.09f, 0.12f); mid = new Color(0.25f, 0.23f, 0.3f); light = new Color(0.45f, 0.43f, 0.5f); }
        Vector2 p0 = new Vector2(-0.45f, -0.45f);

        s = Paint(160, p =>
        {
            Vector2 d = (p - p0) / 0.82f;
            // barrel frame: +y along the barrel
            // barrel points up-right: y along (1,1), x across it
            Vector2 q = new Vector2((d.x - d.y) * 0.7071f, (d.x + d.y) * 0.7071f);
            Color body = skin >= 0
                ? SkinColor(skin, Mathf.Clamp01(q.x / 0.3f + 0.5f), Mathf.Clamp01(q.y / 1.4f)) * (0.85f + 0.25f * (1f - Mathf.Abs(q.x) / 0.2f))
                : q.x < 0 ? light : mid;
            switch (g.fx)
            {
                case GunFx.Sniper:
                    if (R(q, -0.11f, 1.3f, 0.11f, 1.42f) || R(q, -0.14f, 0.55f, 0.14f, 0.66f)) return acc;
                    if (R(q, 0.1f, 0.35f, 0.24f, 0.75f)) return dark;
                    if (R(q, -0.08f, 0.1f, 0.08f, 1.3f)) return body;
                    break;
                case GunFx.Plasma:
                    if (Tri(q, new Vector2(-0.16f, 0.7f), new Vector2(0.34f, 1.08f), new Vector2(-0.34f, 1.08f)) ||
                        Tri(q, new Vector2(-0.16f, 0.7f), new Vector2(0.16f, 0.7f), new Vector2(0.34f, 1.08f))) return acc;
                    if (R(q, -0.22f, 0.4f, 0.22f, 0.52f)) return dark;
                    if (R(q, -0.15f, 0.1f, 0.15f, 0.7f)) return body;
                    break;
                case GunFx.Twin:
                    if (R(q, -0.26f, 0.55f, 0.26f, 0.68f)) return acc;
                    if (R(q, -0.25f, 1.0f, 0.25f, 1.1f)) return mid;
                    if (R(q, -0.22f, 0.1f, -0.03f, 1.0f)) return light;
                    if (R(q, 0.03f, 0.1f, 0.22f, 1.0f)) return mid;
                    break;
                case GunFx.Cryo:
                    foreach (float cy in new[] { 0.45f, 0.8f })
                        if (Mathf.Abs(q.x) / 0.24f + Mathf.Abs(q.y - cy) / 0.16f <= 1f) return q.x < 0 ? Color.Lerp(acc, Color.white, 0.4f) : acc;
                    if (R(q, -0.16f, 0.95f, 0.16f, 1.08f)) return Color.white;
                    if (R(q, -0.12f, 0.1f, 0.12f, 0.95f)) return body;
                    break;
                case GunFx.Pulsar:
                    for (int i = 0; i < 4; i++) { float y = 0.35f + i * 0.17f; if (R(q, -0.21f, y, 0.21f, y + 0.07f)) return acc; }
                    if (R(q, -0.12f, 0.1f, 0.12f, 1.0f)) return body;
                    break;
                case GunFx.Tesla:
                    if ((q - new Vector2(0, 1.0f)).magnitude < 0.15f) return Color.Lerp(acc, Color.white, 0.4f);
                    for (int i = 0; i < 5; i++) { float y = 0.25f + i * 0.12f; if (R(q, -0.19f, y, 0.19f, y + 0.06f)) return new Color(0.85f, 0.5f, 0.25f); }
                    if (R(q, -0.11f, 0.1f, 0.11f, 0.9f)) return body;
                    break;
                case GunFx.Ember:
                    if (Tri(q, new Vector2(-0.13f, 0.4f), new Vector2(-0.13f, 0.75f), new Vector2(-0.32f, 0.55f)) ||
                        Tri(q, new Vector2(0.13f, 0.4f), new Vector2(0.32f, 0.55f), new Vector2(0.13f, 0.75f)) ||
                        R(q, -0.18f, 0.95f, 0.18f, 1.1f)) return acc;
                    if (R(q, -0.13f, 0.1f, 0.13f, 0.95f)) return body;
                    break;
                case GunFx.Prism:
                    if (Tri(q, new Vector2(-0.24f, 0.78f), new Vector2(0.24f, 0.78f), new Vector2(0, 1.12f)))
                        return Color.HSVToRGB(Mathf.Repeat(q.x * 1.2f + 0.5f, 1f), 0.35f, 1f);
                    if (R(q, -0.12f, 0.1f, 0.12f, 0.8f)) return body;
                    break;
                case GunFx.BlackHole:
                {
                    float r = (q - new Vector2(0, 0.92f)).magnitude;
                    if (r < 0.14f) return Color.black;
                    if (r < 0.25f) return q.x < 0 ? acc : accDark;
                    if (R(q, -0.12f, 0.1f, 0.12f, 0.75f)) return body;
                    break;
                }
                case GunFx.Vortex:
                case GunFx.Photon:
                case GunFx.Galaxy:
                case GunFx.Quasar:
                case GunFx.Meteor:
                {
                    Vector2 hq = q - new Vector2(0, 0.95f);
                    float hr = hq.magnitude, ha = Mathf.Atan2(hq.y, hq.x);
                    float lim = g.fx == GunFx.Quasar ? 0.13f + 0.19f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ha * 2f)), 3f)
                        : g.fx == GunFx.Galaxy ? 0.24f + 0.04f * Mathf.Sin(ha * 5f)
                        : g.fx == GunFx.Meteor ? 0.27f + 0.04f * Mathf.Sin(ha * 7f + 1f) : 0.24f;
                    if (hr < lim)
                    {
                        if (g.fx == GunFx.Vortex && hr < 0.13f) return dark;
                        if ((g.fx == GunFx.Photon || g.fx == GunFx.Quasar) && hr < 0.09f) return Color.white;
                        if (g.fx == GunFx.Galaxy && Mathf.Repeat(ha / (Mathf.PI * 2f) * 2f + hr * 6f, 1f) < 0.3f) return Color.Lerp(acc, Color.white, 0.6f);
                        return hq.x < 0 ? acc : accDark;
                    }
                    if (R(q, -0.12f, 0.1f, 0.12f, 0.8f)) return body;
                    break;
                }
                case GunFx.Scalpel:
                    if (Tri(q, new Vector2(-0.07f, 1.35f), new Vector2(0.07f, 1.35f), new Vector2(0, 1.55f))) return acc;
                    if (R(q, -0.15f, 0.3f, 0.15f, 0.42f)) return dark;
                    if (R(q, -0.05f, 0.1f, 0.05f, 1.35f)) return Color.white;
                    break;
                case GunFx.Sonic:
                    if (q.y > 0.7f && q.y < 1.0f && Mathf.Abs(q.x) < 0.12f + (q.y - 0.7f) * 1.0f) return q.x < 0 ? acc : accDark;
                    if (R(q, -0.18f, 0.35f, 0.18f, 0.41f) || R(q, -0.18f, 0.5f, 0.18f, 0.56f)) return acc;
                    if (R(q, -0.12f, 0.1f, 0.12f, 0.7f)) return body;
                    break;
                case GunFx.Whip:
                    for (int i = 0; i < 4; i++) { float y = 0.62f + i * 0.13f, x = Mathf.Sin(i * 1.3f) * 0.06f; if (R(q, x - 0.09f, y, x + 0.09f, y + 0.1f)) return acc; }
                    if (R(q, -0.13f, 0.1f, 0.13f, 0.6f)) return body;
                    break;
                case GunFx.Toxic:
                    if (R(q, -0.2f, 0.3f, 0.2f, 0.36f)) return dark;
                    if (R(q, -0.2f, 0.1f, 0.2f, 0.62f)) return q.x < 0 ? acc : accDark;
                    if (R(q, -0.08f, 0.62f, 0.08f, 1.05f)) return body;
                    break;
                case GunFx.Storm:
                    foreach (float x in new[] { -0.12f, 0.12f })
                    {
                        if ((q - new Vector2(x, 0.98f)).magnitude < 0.1f) return Color.Lerp(acc, Color.white, 0.4f);
                        for (int i = 0; i < 4; i++) { float y = 0.3f + i * 0.13f; if (R(q, x - 0.1f, y, x + 0.1f, y + 0.05f)) return new Color(0.85f, 0.5f, 0.25f); }
                        if (R(q, x - 0.06f, 0.1f, x + 0.06f, 0.9f)) return body;
                    }
                    break;
                default:
                    if (R(q, -0.2f, 0.62f, 0.2f, 0.78f)) return g.fx == GunFx.Midas ? acc : dark;
                    if (R(q, -0.17f, 0.95f, 0.17f, 1.1f)) return mid;
                    if (R(q, -0.13f, 0.1f, 0.13f, 0.95f)) return body;
                    break;
            }
            // hovering base with a glowing core
            float rb = d.magnitude;
            if (rb < 0.22f) return Color.Lerp(acc, Color.white, 0.35f);
            if (rb < 0.32f) return light;
            if (rb < 0.5f) return d.y > -d.x ? mid : dark;
            return null;
        });
        icons[cacheKey] = s;
        return s;
    }

    /// <summary>Like Paint, plus a dark outline around the figure. Every sample is evaluated once
    /// and the outline comes from the sample mask (much faster than re-sampling neighbours;
    /// this kept the market from stalling while pilot icons were drawn).</summary>
    static Sprite PaintOutlined(int S, System.Func<Vector2, Color?> f, float outline, Color outlineCol)
    {
        const int SS = 3;
        int N = S * SS;
        var cols = new Color[N * N];
        var has = new bool[N * N];
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            var c = f(new Vector2((x + 0.5f) / N * 2 - 1, (y + 0.5f) / N * 2 - 1));
            if (c.HasValue) { cols[y * N + x] = c.Value; has[y * N + x] = true; }
        }
        int r = Mathf.Max(1, Mathf.RoundToInt(outline / (2f / N)));
        int[] ox = new int[8], oy = new int[8];
        for (int k = 0; k < 8; k++) { ox[k] = Mathf.RoundToInt(Mathf.Cos(k * Mathf.PI / 4f) * r); oy[k] = Mathf.RoundToInt(Mathf.Sin(k * Mathf.PI / 4f) * r); }
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float rr = 0, gg = 0, bb = 0, a = 0, al = 0;
            for (int sy = 0; sy < SS; sy++)
            for (int sx = 0; sx < SS; sx++)
            {
                int fx = x * SS + sx, fy = y * SS + sy, i = fy * N + fx;
                Color c;
                if (has[i]) c = cols[i];
                else
                {
                    bool edge = false;
                    for (int k = 0; k < 8 && !edge; k++)
                    {
                        int nx = fx + ox[k], ny = fy + oy[k];
                        if (nx >= 0 && ny >= 0 && nx < N && ny < N && has[ny * N + nx]) edge = true;
                    }
                    if (!edge) continue;
                    c = outlineCol;
                }
                rr += c.r; gg += c.g; bb += c.b; a += 1f; al += c.a;
            }
            if (a > 0) { rr /= a; gg /= a; bb /= a; }
            px[y * S + x] = new Color(rr, gg, bb, al / (SS * SS));
        }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100);
    }

    static Sprite Paint(int S, System.Func<Vector2, Color?> f)
    {
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        const int SS = 3;
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float r = 0, g = 0, b = 0, a = 0, al = 0;
            for (int sy = 0; sy < SS; sy++)
            for (int sx = 0; sx < SS; sx++)
            {
                var p = new Vector2((x + (sx + 0.5f) / SS) / S * 2 - 1, (y + (sy + 0.5f) / SS) / S * 2 - 1);
                var c = f(p);
                if (!c.HasValue) continue;
                r += c.Value.r; g += c.Value.g; b += c.Value.b; a += 1f; al += c.Value.a;
            }
            if (a > 0) { r /= a; g /= a; b /= a; }
            px[y * S + x] = new Color(r, g, b, al / (SS * SS));
        }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100);
    }
}
