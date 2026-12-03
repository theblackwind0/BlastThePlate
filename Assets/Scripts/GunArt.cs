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

    /// <summary>The skin as it covers the whole gun in game: one tile spread flat over the gun
    /// (1.1 wide, 2.2 long in the gun's own units; see the LitSkin shader).</summary>
    public static Texture2D SkinFullTexture(int skin)
    {
        if (skinTex.TryGetValue(skin, out var t)) return t;
        const int W = 96, H = 192;
        t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            Color c = SkinColor(skin, (x + 0.5f) / W, (y + 0.5f) / H);
            c.a = 1f;
            px[y * W + x] = c;
        }
        t.SetPixels32(px); t.Apply();
        skinTex[skin] = t;
        return t;
    }

    /// <summary>Market/inventory icon of a skin: the standard gun wearing it all over.</summary>
    public static Sprite SkinIcon(int skin) => Icon(0, skin);

    // ------------------------------------------------------------------ the pilot

    // The pilot is Kenney's green astronaut alien ("New Platformer Pack", CC0), front pose,
    // 256 px. pilot_full is the art as drawn (market icons); pilot_live has no arms and eyes,
    // because the game draws arms reaching to the gun and eyes that follow the shot. The game
    // also turns the pilot toward the shot: pilot_side is the head turned right (3/4 view, the
    // face slid PilotSideShift to the right; mirrored for the left) and pilot_back is the
    // alien seen from behind (no face). Colour
    // skins recolour the alien's skin, outfits recolour its suit below the helmet and add
    // accessories in the same outlined style.
    const int PS = 256;
    /// <summary>One base image and, per pixel, the HSV of the alien's skin (s < 0: not skin).</summary>
    class PilotBase { public Color32[] px; public float[] h, s, v; }
    static PilotBase pilotFull, pilotLive, pilotSide, pilotBack;
    static readonly Color SkinRef = new Color32(93, 212, 170, 255);
    public static readonly Color PilotOutline = new Color32(53, 53, 65, 255);

    // eyes and shoulders in the pilot quad's local space (-0.5..0.5, y up)
    public const float PilotEyeX = 0.0742f, PilotEyeY = -0.131f, PilotEyeR = 0.043f;
    public const float ShoulderX = 0.125f, ShoulderY = -0.30f;
    /// <summary>How far the face slides right in the side view (pilot_side.png, 13 px).</summary>
    public const float PilotSideShift = 13f / 256f;
    public const int ViewFront = 0, ViewSide = 1, ViewBack = 2;

    static readonly Dictionary<int, Sprite> alienIcons = new Dictionary<int, Sprite>();
    static readonly Dictionary<int, Texture2D> alienTex = new Dictionary<int, Texture2D>();

    static PilotBase LoadBase(string name)
    {
        var b = new PilotBase { px = Resources.Load<Texture2D>("Pilot/" + name).GetPixels32() };
        int n = b.px.Length;
        b.h = new float[n]; b.s = new float[n]; b.v = new float[n];
        Color.RGBToHSV(SkinRef, out float rh, out _, out _);
        for (int i = 0; i < n; i++)
        {
            Color c = b.px[i];
            Color.RGBToHSV(c, out float h, out float s, out float v);
            bool skin = c.a > 0.5f && s > 0.18f && v > 0.2f && Mathf.Abs(h - rh) < 0.07f;
            b.h[i] = h; b.s[i] = skin ? s : -1f; b.v[i] = v;
        }
        return b;
    }

    static void LoadPilot()
    {
        if (pilotFull != null) return;
        pilotFull = LoadBase("pilot_full");
        pilotLive = LoadBase("pilot_live");
        pilotSide = LoadBase("pilot_side");
        pilotBack = LoadBase("pilot_back");
    }

    /// <summary>Recolours one skin pixel to a target colour, keeping its shading.</summary>
    static Color Recolor(PilotBase b, int i, Color target)
    {
        Color.RGBToHSV(SkinRef, out float rh, out float rs, out float rv);
        Color.RGBToHSV(target, out float th, out float ts, out float tv);
        float h = Mathf.Repeat(th + (b.h[i] - rh), 1f);
        float s = Mathf.Clamp01(b.s[i] * ts / Mathf.Max(0.01f, rs));
        float v = Mathf.Clamp01(b.v[i] * tv / Mathf.Max(0.01f, rv));
        return Color.HSVToRGB(h, s, v);
    }

    static Vector2 Local(int i) => new Vector2((i % PS + 0.5f) / PS - 0.5f, (i / PS + 0.5f) / PS - 0.5f);
    static bool InHelmet(Vector2 q) => q.magnitude < 0.305f;            // helmet circle with its rim
    static bool InFace(Vector2 q) => q.magnitude < 0.25f;               // seen through the glass
    static bool Suit(Vector2 q) => !InHelmet(q) && q.y < -0.2f;         // torso, arms and legs
    static bool Legs(Vector2 q) => q.y < -0.39f;
    static bool Boots(Vector2 q) => q.y < -0.45f;

    /// <summary>Colour of the suit an outfit puts on (null: the alien's own skin).</summary>
    static Color? SuitColor(int style, Vector2 q, int view = ViewFront)
    {
        if (view == ViewBack && (style == 5 || style == 7)) q.x = 1f; // no shirt / vest opening on the back
        switch (style)
        {
            case 1: return Mathf.Abs(q.y + 0.375f) < 0.014f ? new Color(1f, 0.55f, 0.15f) : new Color(0.94f, 0.96f, 0.98f);   // astronaut, orange belt
            case 2: return Boots(q) ? new Color(0.9f, 0.16f, 0.2f) : new Color(0.16f, 0.35f, 0.86f);                             // super hero
            case 3: return Mathf.Abs(q.y + 0.375f) < 0.013f ? new Color(0.86f, 0.16f, 0.2f) : new Color(0.17f, 0.17f, 0.22f);  // ninja, red belt
            case 4: return Legs(q) ? new Color(0.35f, 0.24f, 0.16f) : (Mathf.Repeat(q.y * 42f, 1f) < 0.5f ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.82f, 0.13f, 0.17f)); // pirate stripes
            case 5: return Legs(q) ? new Color(0.25f, 0.42f, 0.75f) : (Mathf.Abs(q.x) < 0.03f ? new Color(0.96f, 0.94f, 0.86f) : new Color(0.55f, 0.33f, 0.16f)); // cowboy vest, jeans
            case 6: return Legs(q) ? new Color(0.45f, 0.47f, 0.55f) : new Color(0.97f, 0.97f, 0.99f);                           // lab coat
            case 7: return Mathf.Abs(q.x) < 0.045f - (q.y + 0.27f) * 0.3f && !Legs(q) ? new Color(0.97f, 0.97f, 1f) : new Color(0.13f, 0.13f, 0.18f); // tuxedo
            case 8: return q.y > -0.29f ? new Color(0.6f, 0.45f, 0.3f) : new Color(0.5f, 0.32f, 0.17f);                          // viking fur collar, leather
        }
        return null;
    }

    /// <summary>Outlined accessories in front of the alien (hats, horns, crown, goggles...).</summary>
    static Color? FrontAcc(int style, Vector2 q, int view = ViewFront)
    {
        bool back = view == ViewBack;
        Vector2 qf = view == ViewSide ? q - new Vector2(PilotSideShift, 0f) : q; // face features
        switch (style)
        {
            case 2: // superhero emblem on the chest
                if (!back && Mathf.Abs(q.x) + Mathf.Abs(q.y + 0.33f) < 0.035f) return new Color(1f, 0.85f, 0.2f);
                break;
            case 3: // ninja headband across the helmet, tails flying to the side
            {
                if (Mathf.Abs(q.y - 0.07f) < 0.03f && q.magnitude < 0.315f) return new Color(0.86f, 0.16f, 0.2f);
                for (int t = 0; t < 2; t++)
                {
                    Vector2 a = new Vector2(0.29f, 0.07f), b = new Vector2(0.45f, t == 0 ? 0.13f : -0.01f);
                    if (Seg(q, a, b) < 0.022f) return new Color(0.78f, 0.12f, 0.16f);
                }
                break;
            }
            case 4: // pirate bandana over the helmet top, with a knot; patch over the left eye
            {
                if (q.magnitude < 0.33f && q.y > 0.19f) return Mathf.Repeat((q.x + q.y) * 18f, 1f) < 0.18f ? new Color(1f, 0.95f, 0.95f) : new Color(0.82f, 0.13f, 0.17f);
                if ((q - new Vector2(0.3f, 0.21f)).magnitude < 0.04f) return new Color(0.7f, 0.1f, 0.14f);
                if (Seg(q, new Vector2(0.3f, 0.21f), new Vector2(0.42f, 0.12f)) < 0.02f) return new Color(0.78f, 0.12f, 0.16f);
                if (!back && (qf - new Vector2(-PilotEyeX, PilotEyeY)).magnitude < 0.054f) return new Color(0.1f, 0.09f, 0.12f);
                if (!back && InFace(q) && Mathf.Abs(qf.y - (PilotEyeY + 0.03f) - (qf.x + PilotEyeX) * 0.45f) < 0.008f && qf.x > -0.2f && qf.x < 0.2f) return new Color(0.1f, 0.09f, 0.12f);
                break;
            }
            case 5: // cowboy hat on the helmet
                if (new Vector2(q.x / 0.37f, (q.y - 0.245f) / 0.048f).magnitude < 1f) return new Color(0.5f, 0.3f, 0.13f);
                if (Mathf.Abs(q.x) < 0.16f - Mathf.Max(0f, q.y - 0.36f) * 0.8f && q.y > 0.245f && q.y < 0.41f)
                    return Mathf.Abs(q.y - 0.28f) < 0.016f ? new Color(0.95f, 0.78f, 0.3f) : (q.x < -0.06f ? new Color(0.5f, 0.3f, 0.13f) : new Color(0.6f, 0.38f, 0.17f));
                break;
            case 6: // goggles on the helmet top
                foreach (float sx in new[] { -0.1f, 0.1f })
                {
                    if (back) break; // from behind only the strap shows
                    float r = (q - new Vector2(sx, 0.2f)).magnitude;
                    if (r < 0.068f) return r < 0.046f ? ((q - new Vector2(sx - 0.018f, 0.218f)).magnitude < 0.014f ? Color.white : new Color(0.65f, 0.92f, 1f)) : new Color(0.3f, 0.75f, 0.95f);
                }
                if (Mathf.Abs(q.y - 0.2f) < 0.016f && q.magnitude < 0.3f) return new Color(0.25f, 0.35f, 0.45f);
                break;
            case 7: // tuxedo bow tie
            {
                if (back) break;
                Vector2 b = q - new Vector2(0f, -0.285f);
                if (Mathf.Abs(b.x) < 0.055f && Mathf.Abs(b.y) < 0.012f + Mathf.Abs(b.x) * 0.45f) return new Color(0.86f, 0.12f, 0.2f);
                break;
            }
            case 8: // viking: horned cap over the helmet top
            {
                if (q.magnitude < 0.32f && q.y > 0.13f) return Mathf.Abs(q.y - 0.15f) < 0.02f ? new Color(0.45f, 0.46f, 0.52f) : (q.x < -0.08f ? new Color(0.72f, 0.74f, 0.8f) : new Color(0.62f, 0.64f, 0.7f));
                foreach (float sx in new[] { -1f, 1f })
                {
                    float u = Mathf.InverseLerp(0.17f, 0.44f, q.y);
                    if (u > 0f && u < 1f && Mathf.Abs(q.x * sx - (0.26f + u * 0.15f + u * u * 0.04f)) < 0.05f * (1f - u * 0.85f)) return new Color(0.96f, 0.92f, 0.8f);
                }
                break;
            }
            case 9: // golden helmet: an antenna with a red light on top
                if ((q - new Vector2(0f, 0.4f)).magnitude < 0.036f) return (q - new Vector2(-0.01f, 0.41f)).magnitude < 0.012f ? new Color(1f, 0.8f, 0.8f) : new Color(1f, 0.3f, 0.3f);
                if (Mathf.Abs(q.x) < 0.013f && q.y > 0.22f && q.y < 0.39f) return new Color(0.95f, 0.75f, 0.25f);
                if (new Vector2(q.x / 0.05f, (q.y - 0.245f) / 0.022f).magnitude < 1f) return new Color(0.85f, 0.62f, 0.18f);
                break;
            case 10: // flames: three tongues rising from the helmet top
            {
                for (int f = 0; f < 3; f++)
                {
                    float cx = (f - 1) * 0.12f, h = f == 1 ? 0.3f : 0.21f, w0 = f == 1 ? 0.085f : 0.065f, y0 = f == 1 ? 0.2f : 0.17f;
                    float u = (q.y - y0) / h;
                    if (u < 0f || u > 1f) continue;
                    float half = w0 * Mathf.Pow(1f - u, 0.85f) * Mathf.Min(1f, 0.55f + u * 2.2f);
                    float dx = q.x - cx - Mathf.Sin(u * 3.2f + f) * 0.025f * u;
                    if (Mathf.Abs(dx) < half)
                    {
                        float inner = 1f - Mathf.Abs(dx) / half;
                        return Color.Lerp(Color.Lerp(new Color(1f, 0.4f, 0.12f), new Color(0.95f, 0.18f, 0.1f), u), new Color(1f, 0.9f, 0.35f), Mathf.Clamp01(inner * 1.6f - u));
                    }
                }
                break;
            }
            case 11: // crown on the helmet
                if (q.y > 0.21f && q.y < 0.39f && Mathf.Abs(q.x) < 0.17f &&
                    (q.y < 0.27f || Mathf.Repeat((q.x + 0.17f) / 0.113f, 1f) < 0.5f - (q.y - 0.27f) * 3.4f))
                    return (q - new Vector2(0f, 0.24f)).magnitude < 0.02f ? new Color(0.9f, 0.2f, 0.35f) : (q.x < -0.06f ? new Color(1f, 0.88f, 0.4f) : new Color(1f, 0.78f, 0.22f));
                break;
        }
        return null;
    }

    /// <summary>Outfit parts behind the alien (cape, backpack).</summary>
    static Color? BackAcc(int style, Vector2 q)
    {
        if (style == 1 && Mathf.Abs(q.x) < 0.2f && q.y < -0.18f && q.y > -0.4f) return q.x < -0.08f ? new Color(0.62f, 0.64f, 0.7f) : new Color(0.72f, 0.74f, 0.8f);
        if (style == 2 && q.y < -0.18f && q.y > -0.49f && Mathf.Abs(q.x) < 0.16f + (-0.18f - q.y) * 0.45f)
            return Mathf.Repeat(q.x * 9f, 1f) < 0.5f ? new Color(0.88f, 0.15f, 0.2f) : new Color(0.75f, 0.1f, 0.15f);
        return null;
    }

    static float Seg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
        return (p - (a + ab * t)).magnitude;
    }

    /// <summary>Paints a shape (2x2 supersampled) with Kenney's dark outline into a layer.</summary>
    static Color[] OutlinedLayer(System.Func<Vector2, Color?> f, float outlinePx)
    {
        const int SS = 2;
        int N = PS * SS;
        var cols = new Color[N * N];
        var has = new bool[N * N];
        bool any = false;
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            var c = f(new Vector2((x + 0.5f) / N - 0.5f, (y + 0.5f) / N - 0.5f));
            if (c.HasValue) { cols[y * N + x] = c.Value; has[y * N + x] = true; any = true; }
        }
        if (!any) return null;
        int r = Mathf.Max(1, Mathf.RoundToInt(outlinePx * SS));
        var ox = new int[12]; var oy = new int[12];
        for (int k = 0; k < 12; k++) { ox[k] = Mathf.RoundToInt(Mathf.Cos(k * Mathf.PI / 6f) * r); oy[k] = Mathf.RoundToInt(Mathf.Sin(k * Mathf.PI / 6f) * r); }
        var layer = new Color[PS * PS];
        for (int y = 0; y < PS; y++)
        for (int x = 0; x < PS; x++)
        {
            float rr = 0, gg = 0, bb = 0, n = 0;
            for (int sy = 0; sy < SS; sy++)
            for (int sx = 0; sx < SS; sx++)
            {
                int fx = x * SS + sx, fy = y * SS + sy, i = fy * N + fx;
                Color c;
                if (has[i]) c = cols[i];
                else
                {
                    bool edge = false;
                    for (int k = 0; k < 12 && !edge; k++)
                    {
                        int nx = fx + ox[k], ny = fy + oy[k];
                        if (nx >= 0 && ny >= 0 && nx < N && ny < N && has[ny * N + nx]) edge = true;
                    }
                    if (!edge) continue;
                    c = PilotOutline;
                }
                rr += c.r; gg += c.g; bb += c.b; n += 1f;
            }
            if (n > 0) layer[y * PS + x] = new Color(rr / n, gg / n, bb / n, n / (SS * SS));
        }
        return layer;
    }

    static Color Over(Color top, Color under)
    {
        float a = top.a + under.a * (1f - top.a);
        if (a <= 0.0001f) return new Color(0, 0, 0, 0);
        Color c = (top * top.a + under * under.a * (1f - top.a)) / a;
        c.a = a;
        return c;
    }

    /// <summary>The pilot in colour skin i wearing an outfit: icon art (with arms and eyes) or
    /// the in-game art (live: arms and eyes are drawn by the game).</summary>
    static Texture2D BuildPilot(int i, int outfit, bool live, int view = ViewFront)
    {
        LoadPilot();
        var b = !live ? pilotFull : view == ViewSide ? pilotSide : view == ViewBack ? pilotBack : pilotLive;
        float fs = view == ViewSide ? PilotSideShift : 0f;
        var src = b.px;
        Color skin = Cosmetics.Chars[Mathf.Clamp(i, 0, Cosmetics.Chars.Length - 1)].body;
        int style = outfit > 0 && outfit < Cosmetics.Outfits.Length ? Cosmetics.Outfits[outfit].style : 0;
        var px = new Color[PS * PS];
        for (int k = 0; k < px.Length; k++)
        {
            Color c = src[k];
            if (c.a > 0f && b.s[k] >= 0f)
            {
                Vector2 q = Local(k);
                Color? suit = Suit(q) ? SuitColor(style, q, view) : null;
                if (style == 2 && view != ViewBack && InFace(q) && Mathf.Abs(q.y - PilotEyeY) < 0.04f && Mathf.Abs(q.x - fs) < 0.15f) suit = new Color(0.86f, 0.14f, 0.2f); // hero mask
                c = Recolor(b, k, suit ?? skin);
                c.a = src[k].a / 255f;
            }
            else if (style == 9 && c.a > 0.5f)
            {
                // golden helmet rim: the light rim pixels turn gold, keeping their shading
                Vector2 q = Local(k);
                Color.RGBToHSV(c, out _, out float s, out float v);
                if (s < 0.3f && v > 0.62f && q.magnitude > 0.235f && q.magnitude < 0.31f) c = Color.HSVToRGB(0.12f, 0.62f, v * 0.98f);
            }
            px[k] = c;
        }
        if (style > 0)
        {
            // cape / backpack: behind the alien, but over its back when seen from behind
            var back = OutlinedLayer(q => BackAcc(style, q), 5f);
            if (back != null) for (int k = 0; k < px.Length; k++) px[k] = view == ViewBack ? Over(back[k], px[k]) : Over(px[k], back[k]);
            var front = OutlinedLayer(q => FrontAcc(style, q, view), style == 2 || style == 7 ? 2.5f : 5f);
            if (front != null) for (int k = 0; k < px.Length; k++) px[k] = Over(front[k], px[k]);
        }
        var tex = new Texture2D(PS, PS, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    /// <summary>Market / HUD icon of the pilot.</summary>
    public static Sprite AlienIcon(int i, int outfit = 0)
    {
        int key = i * 100 + outfit;
        if (alienIcons.TryGetValue(key, out var s)) return s;
        var t = BuildPilot(i, outfit, false);
        s = Sprite.Create(t, new Rect(0, 0, PS, PS), new Vector2(0.5f, 0.5f), 100);
        alienIcons[key] = s;
        return s;
    }

    /// <summary>In-game pilot texture in one of the views (ViewFront/Side/Back): no arms and
    /// eyes (those move). The side view faces right; the game mirrors it for the left.</summary>
    public static Texture2D AlienTexture(int i, int outfit = 0, int view = ViewFront)
    {
        int key = (i * 100 + outfit) * 4 + view;
        if (alienTex.TryGetValue(key, out var t)) return t;
        t = BuildPilot(i, outfit, true, view);
        alienTex[key] = t;
        return t;
    }

    /// <summary>Sleeve (arm) and hand colours for a colour skin wearing an outfit.</summary>
    public static Color ArmColor(int i, int outfit)
    {
        int style = outfit > 0 ? Cosmetics.Outfits[outfit].style : 0;
        var suit = style > 0 ? SuitColor(style, new Vector2(0.2f, -0.3f)) : null;
        if (style == 4) suit = new Color(0.95f, 0.95f, 0.95f);
        if (style == 5) suit = new Color(0.96f, 0.94f, 0.86f);
        if (style == 7) suit = new Color(0.13f, 0.13f, 0.18f);
        return suit ?? Cosmetics.Chars[i].body;
    }

    public static Color HandColor(int i, int outfit)
    {
        int style = outfit > 0 ? Cosmetics.Outfits[outfit].style : 0;
        if (style == 1) return new Color(0.94f, 0.96f, 0.98f);
        if (style == 2) return new Color(0.9f, 0.16f, 0.2f);
        if (style == 3) return new Color(0.17f, 0.17f, 0.22f);
        return Cosmetics.Chars[i].body;
    }

    // the turret housing of every gun (same outline as Game.GunHousing)
    static readonly Vector2[] Housing =
    {
        new Vector2(-0.24f, -0.12f), new Vector2(0.24f, -0.12f), new Vector2(0.33f, 0.0f), new Vector2(0.3f, 0.36f),
        new Vector2(0.17f, 0.5f), new Vector2(-0.17f, 0.5f), new Vector2(-0.3f, 0.36f), new Vector2(-0.33f, 0.0f),
    };

    static bool InPoly(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
        return inside;
    }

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

        System.Func<Vector2, Color?> plain = p =>
        {
            Vector2 d = (p - p0) / 0.82f;
            // barrel frame: +y along the barrel
            // barrel points up-right: y along (1,1), x across it
            Vector2 q = new Vector2((d.x - d.y) * 0.7071f, (d.x + d.y) * 0.7071f);
            Color body = q.x < 0 ? light : mid;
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
            // sci-fi turret housing with swept fins, neon strips and a glowing power cell
            // (glow pixels carry alpha 0.5: a skin leaves them lit)
            Color neon = Color.Lerp(acc, Color.white, 0.45f); neon.a = 0.5f;
            if ((q - new Vector2(0f, 0.02f)).magnitude < 0.075f) return Color.Lerp(Color.white, neon, (q - new Vector2(0f, 0.02f)).magnitude / 0.075f);
            if (Mathf.Abs(Mathf.Abs(q.x) - 0.2f) < 0.022f && q.y > 0.04f && q.y < 0.38f) return neon;
            if (InPoly(q, Housing)) return q.x < 0 ? mid : Color.Lerp(mid, dark, 0.5f);
            Vector2 fq = new Vector2(Mathf.Abs(q.x), q.y);
            if (Tri(fq, new Vector2(0.28f, 0.36f), new Vector2(0.56f, 0.02f), new Vector2(0.54f, -0.14f)) ||
                Tri(fq, new Vector2(0.28f, 0.36f), new Vector2(0.54f, -0.14f), new Vector2(0.3f, 0.06f))) return q.x < 0 ? acc : accDark;
            // hover platform: octagonal deck, thruster pods, neon ring and reactor core
            float rb = d.magnitude;
            float ang = Mathf.Atan2(d.y, d.x);
            float oct = 0.5f * Mathf.Cos(Mathf.PI / 8f) / Mathf.Cos(Mathf.Repeat(ang + Mathf.PI / 8f, Mathf.PI / 4f) - Mathf.PI / 8f);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                float pr = (d - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.47f).magnitude;
                if (pr < 0.045f) return new Color(0.35f, 0.95f, 1f, 0.5f);
                if (pr < 0.1f) return light;
            }
            if (rb < 0.14f) return Color.Lerp(Color.white, new Color(0.35f, 0.95f, 1f), rb / 0.14f) * new Color(1f, 1f, 1f, 0.5f);
            if (rb < 0.3f) return light;
            if (rb > 0.36f && rb < 0.42f) return new Color(0.35f, 0.95f, 1f, 0.5f);
            if (rb < oct) return d.y > -d.x ? mid : dark;
            return null;
        };
        s = Paint(160, p =>
        {
            var c = plain(p);
            if (c == null) return null;
            if (skin < 0 || c.Value.a < 0.9f) { var o = c.Value; o.a = 1f; return o; } // glow keeps its colour
            // the skin covers the whole gun, the gun's own colours only set its light and shade
            Vector2 d = (p - p0) / 0.82f;
            Vector2 q = new Vector2((d.x - d.y) * 0.7071f, (d.x + d.y) * 0.7071f);
            Color k = c.Value;
            float luma = k.r * 0.3f + k.g * 0.59f + k.b * 0.11f;
            Color sc = SkinColor(skin, Mathf.Clamp01(q.x / 1.1f + 0.5f), Mathf.Clamp01((q.y + 0.55f) / 2.2f)) * (0.5f + 0.8f * luma);
            sc.a = 1f;
            return sc;
        });
        icons[cacheKey] = s;
        return s;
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
