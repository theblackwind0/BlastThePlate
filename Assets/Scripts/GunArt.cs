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
                case AbilityKind.Shield:
                {
                    // a heater shield with a bright rim
                    float hw = p.y > 0.08f ? 0.44f : 0.44f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((0.08f - p.y) / 0.7f, 2f)));
                    if (p.y < 0.5f && p.y > -0.62f && Mathf.Abs(p.x) < hw)
                    {
                        float hi = p.y > 0.0f ? 0.34f : 0.34f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((0.0f - p.y) / 0.5f, 2f)));
                        if (p.y < 0.4f && p.y > -0.48f && Mathf.Abs(p.x) < hi) return p.x < 0f ? Color.Lerp(c, white, 0.35f) : c;
                        return white;
                    }
                    break;
                }
                case AbilityKind.Emp:
                {
                    // a shockwave: a bright core and two broken rings rolling out
                    if (r < 0.14f) return white;
                    float ang = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f);
                    bool gap = Mathf.Repeat(ang * 4f + 0.125f, 1f) < 0.16f;
                    if (!gap && ((r > 0.27f && r < 0.35f) || (r > 0.46f && r < 0.54f))) return white;
                    if (r > 0.64f && r < 0.69f && !gap) return Color.Lerp(c, white, 0.5f);
                    break;
                }
                case AbilityKind.MegaBeam:
                {
                    // a beam that widens as it goes
                    Vector2 a0 = new Vector2(-0.5f, -0.5f), d = new Vector2(0.7071f, 0.7071f);
                    float along = Vector2.Dot(p - a0, d), across = Mathf.Abs(p.x * d.y - p.y * d.x);
                    float t = along / 1.5f;
                    if (t > 0f && t < 1f && across < 0.07f + 0.24f * t) return across < 0.03f + 0.11f * t ? white : Color.Lerp(c, white, 0.55f);
                    if ((p - new Vector2(-0.48f, -0.48f)).magnitude < 0.17f) return dark;
                    break;
                }
                case AbilityKind.Precision:
                {
                    // a crosshair over the outline
                    if (r > 0.42f && r < 0.5f) return white;
                    if (Mathf.Abs(p.x) < 0.045f && Mathf.Abs(p.y) > 0.2f && Mathf.Abs(p.y) < 0.7f) return white;
                    if (Mathf.Abs(p.y) < 0.045f && Mathf.Abs(p.x) > 0.2f && Mathf.Abs(p.x) < 0.7f) return white;
                    if (r < 0.08f) return white;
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

    /// <summary>Cellular noise: distance to the nearest and second nearest feature point, the
    /// nearest point and an id of its cell.</summary>
    static void Voronoi(float x, float y, int seed, out float f1, out float f2, out Vector2 nearest, out int id)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        f1 = f2 = 9f; nearest = Vector2.zero; id = 0;
        for (int j = -1; j <= 1; j++)
        for (int i = -1; i <= 1; i++)
        {
            int cx = ix + i, cy = iy + j;
            float px = cx + 0.12f + 0.76f * Hash(cx + seed * 977, cy), py = cy + 0.12f + 0.76f * Hash(cx, cy + seed * 593);
            float d = new Vector2(px - x, py - y).magnitude;
            if (d < f1) { f2 = f1; f1 = d; nearest = new Vector2(px, py); id = unchecked(cx * 73856093 ^ cy * 19349663); }
            else if (d < f2) f2 = d;
        }
    }

    /// <summary>Position inside the nearest hexagon (flat top and bottom, inner radius 0.5)
    /// and that hexagon's centre.</summary>
    static Vector2 HexLocal(Vector2 p, out Vector2 centre)
    {
        Vector2 r = new Vector2(1.7320508f, 1f), h = r * 0.5f;
        Vector2 a = new Vector2(p.x - r.x * Mathf.Floor(p.x / r.x), p.y - r.y * Mathf.Floor(p.y / r.y)) - h;
        Vector2 q = p - h;
        Vector2 b = new Vector2(q.x - r.x * Mathf.Floor(q.x / r.x), q.y - r.y * Mathf.Floor(q.y / r.y)) - h;
        Vector2 l = a.sqrMagnitude < b.sqrMagnitude ? a : b;
        centre = p - l;
        return l;
    }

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
            case 8: // digital camouflage: square pixel blocks in four tones
            {
                const float P = 0.05f;
                float bx = Mathf.Floor(u * 1.1f / P), by = Mathf.Floor(v * 2.2f / P);
                float n = VNoise(bx * 0.21f, by * 0.21f, 3) * 0.72f + VNoise(bx * 0.55f, by * 0.55f, 4) * 0.28f;
                float m = VNoise(bx * 0.27f + 7f, by * 0.27f, 5) * 0.74f + Hash((int)bx, (int)by) * 0.26f;
                if (n > 0.63f) return new Color(0.2f, 0.19f, 0.15f);
                if (m > 0.6f) return b;
                if (n < 0.37f) return Color.Lerp(a, b, 0.45f) * 0.85f; // (alpha is forced to 1 by the callers)
                return a;
            }
            case 9: // tiger: black stripes running in from the sides, tapering to points
            {
                float x = u * 1.1f, y = v * 2.2f;
                float side = Mathf.Abs(u - 0.5f) * 2f;
                Color fur = Color.Lerp(b, a, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(side * 1.5f)));
                float s = Mathf.Repeat(y * 4.4f + VNoise(x * 4f, y * 4f, 7) * 0.9f + side * 0.3f, 1f);
                float thick = 0.36f * Mathf.Clamp01(side * 1.7f - 0.25f + 0.35f * VNoise(x * 5f, y * 2.5f, 8));
                if (Mathf.Abs(s - 0.5f) < thick * 0.5f) return new Color(0.09f, 0.06f, 0.05f);
                return fur;
            }
            case 10: // ice crystal: bevelled facets, frosted seams and glints
            {
                float x = u * 1.1f * 4.5f, y = v * 2.2f * 4.5f;
                Voronoi(x, y, 5, out float f1, out float f2, out Vector2 cp, out int id);
                float ang = Hash(id, 17) * Mathf.PI * 2f;
                float lit = 0.5f + 1.3f * ((x - cp.x) * Mathf.Cos(ang) + (y - cp.y) * Mathf.Sin(ang));
                Color k = Color.Lerp(a, b, Mathf.Clamp01(0.15f + 0.55f * Hash(id, 29) + 0.35f * lit));
                float e = f2 - f1;
                if (e < 0.08f) k = Color.Lerp(Color.white, k, e / 0.08f * 0.7f);
                int gx = Mathf.FloorToInt(u * 40f), gy = Mathf.FloorToInt(v * 80f);
                if (Hash(gx + 300, gy) > 0.975f)
                {
                    float fx = u * 40f - gx - 0.5f, fy = v * 80f - gy - 0.5f;
                    if (Mathf.Abs(fx) + Mathf.Abs(fy) < 0.45f) k = Color.white;
                }
                return k;
            }
            case 11: // hex armour: bevelled gunmetal plates, glowing seams, a few lit cores
            {
                Vector2 p = new Vector2(u * 1.1f, v * 2.2f) * 5.2f;
                Vector2 l = HexLocal(p, out Vector2 hc);
                float hd = Mathf.Max(Mathf.Abs(l.x) * 0.866f + Mathf.Abs(l.y) * 0.5f, Mathf.Abs(l.y)); // 0 centre .. 0.5 edge
                float edge = 0.5f - hd;
                float h = Hash(Mathf.RoundToInt(hc.x * 2f), Mathf.RoundToInt(hc.y * 2f));
                Color plate = a * (0.85f + 0.3f * h); plate.a = 1f;
                if (edge < 0.045f) return Color.Lerp(b, Color.white, 0.35f * (1f - edge / 0.045f));
                if (edge < 0.1f)
                {
                    float bev = Vector2.Dot(l.normalized, new Vector2(-0.6f, 0.8f));
                    return plate * (1f + 0.35f * bev);
                }
                if (h > 0.84f && hd < 0.2f) return Color.Lerp(b, plate, hd / 0.2f);
                return plate;
            }
            case 12: // circuit board: gold traces, pads and chips on a green board
            {
                const float G = 0.085f;
                float x = u * 1.1f / G, y = v * 2.2f / G;
                int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                Color board = Color.Lerp(a, a * 0.78f, VNoise(x * 0.35f, y * 0.35f, 21)); board.a = 1f;
                // chips on a coarser grid
                int cx = Mathf.FloorToInt(x / 4f), cy = Mathf.FloorToInt(y / 3f);
                if (Hash(cx + 91, cy + 57) > 0.72f)
                {
                    float lx = x - cx * 4f, ly = y - cy * 3f;
                    if (lx > 0.9f && lx < 3.1f && ly > 0.9f && ly < 2.1f)
                        return (lx - 1.05f) * (lx - 1.05f) + (ly - 1.95f) * (ly - 1.95f) < 0.02f ? new Color(0.5f, 0.5f, 0.55f) : new Color(0.1f, 0.1f, 0.12f);
                    if (lx > 1.0f && lx < 3.0f && ((ly > 0.6f && ly <= 0.9f) || (ly >= 2.1f && ly < 2.4f)) && Mathf.Repeat(lx * 2.5f, 1f) < 0.5f)
                        return new Color(0.82f, 0.84f, 0.88f);
                }
                float fx = x - ix - 0.5f, fy = y - iy - 0.5f;
                bool R = Hash(ix * 3 + 1, iy * 7) > 0.5f, L = Hash((ix - 1) * 3 + 1, iy * 7) > 0.5f;
                bool U = Hash(ix * 5, iy * 3 + 2) > 0.55f, D = Hash(ix * 5, (iy - 1) * 3 + 2) > 0.55f;
                int links = (R ? 1 : 0) + (L ? 1 : 0) + (U ? 1 : 0) + (D ? 1 : 0);
                const float w = 0.13f;
                bool trace = (R && fx >= 0f && Mathf.Abs(fy) < w) || (L && fx <= 0f && Mathf.Abs(fy) < w)
                    || (U && fy >= 0f && Mathf.Abs(fx) < w) || (D && fy <= 0f && Mathf.Abs(fx) < w)
                    || (links >= 2 && Mathf.Abs(fx) < w && Mathf.Abs(fy) < w);
                float r = Mathf.Sqrt(fx * fx + fy * fy);
                if (links == 1 && r < 0.3f) return r < 0.12f ? board * 0.5f : Color.Lerp(b, Color.white, 0.2f);
                if (trace) return b;
                return board;
            }
            case 13: // lava: dark basalt plates split by glowing cracks
            {
                float x = u * 1.1f * 5f, y = v * 2.2f * 5f;
                float wx = x + (VNoise(x * 0.8f, y * 0.8f, 11) - 0.5f) * 0.9f, wy = y + (VNoise(x * 0.8f + 5f, y * 0.8f, 12) - 0.5f) * 0.9f;
                Voronoi(wx, wy, 2, out float f1, out float f2, out Vector2 cp, out int id);
                float e = f2 - f1;
                float rock = 0.7f + 0.3f * VNoise(x * 3f, y * 3f, 13);
                Color basalt = new Color(0.17f, 0.12f, 0.12f) * rock; basalt.a = 1f;
                if (e < 0.09f) return Color.Lerp(b, a, e / 0.09f);
                Color k = Color.Lerp(basalt, a * 0.75f, Mathf.Exp(-(e - 0.09f) * 10f) * 0.6f);
                k.a = 1f;
                return k;
            }
            case 14: // dragon scales: overlapping rows, each scale bright in the middle with a gilded rim
            {
                const float S = 0.165f, R = 0.62f;
                float x = u * 1.1f / S, y = v * 2.2f / S;
                int jHi = Mathf.FloorToInt((y + R) / 0.5f), jLo = Mathf.CeilToInt((y - R) / 0.5f);
                for (int j = jHi; j >= jLo; j--)
                {
                    float off = (j & 1) == 0 ? 0f : 0.5f;
                    float cx = Mathf.Round(x - off) + off, cy = j * 0.5f;
                    float t = new Vector2(x - cx, y - cy).magnitude / R;
                    if (t >= 1f) continue;
                    Color k = Color.Lerp(b, a, t * t);
                    k = Color.Lerp(k, new Color(0.92f, 0.78f, 0.36f), Mathf.Clamp01((t - 0.7f) / 0.14f) * 0.65f);
                    if (t > 0.9f) k = a * 0.45f;
                    k.a = 1f;
                    return k;
                }
                return a;
            }
            case 15: // hologram: iridescent foil with diagonal glints and soft scanlines
            {
                float x = u * 1.1f, y = v * 2.2f;
                float hue = Mathf.Repeat(0.55f + 0.38f * (x * 0.9f + y * 0.45f) + 0.07f * Mathf.Sin(x * 9f + y * 5f), 1f);
                Color k = Color.HSVToRGB(hue, 0.45f, 1f);
                float glint = Mathf.Pow(Mathf.Max(0f, Mathf.Sin((x - y * 0.6f) * 7f)), 10f);
                k = Color.Lerp(k, Color.white, glint * 0.65f);
                k *= 0.94f + 0.06f * Mathf.Sin(y * Mathf.PI * 2f * 30f);
                k.a = 1f;
                return k;
            }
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
        const int W = 128, H = 256;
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

    // ---------------------------------------------------------------- military outfits
    // Every outfit is a military look: a camouflage (or plain) uniform with a belt, pouches and
    // boots on the body, and a piece of headgear over the glass helmet (combat helmet, beret,
    // ghillie hood, tank or flight helmet, boonie hat, armoured helmet, officer's cap) with its
    // own details: goggles, night vision, headset, visor, badges, epaulettes...
    static readonly Vector2 HelmC = new Vector2(0f, -0.035f); // centre of the glass helmet

    class MilLook
    {
        public Color[] pal; public float scale = 26f; public bool digital;
        public Color plain, boots, belt, buckle, glove;
        public Color Sleeve => pal != null ? pal[0] : plain;
    }

    static Color C3(float r, float g, float b) => new Color(r, g, b);
    static readonly Color[] PalWood = { C3(0.42f, 0.46f, 0.26f), C3(0.24f, 0.33f, 0.17f), C3(0.43f, 0.32f, 0.2f), C3(0.14f, 0.14f, 0.11f) };
    static readonly Color[] PalDesert = { C3(0.8f, 0.7f, 0.5f), C3(0.65f, 0.52f, 0.34f), C3(0.9f, 0.83f, 0.66f) };
    static readonly Color[] PalSnow = { C3(0.94f, 0.96f, 0.98f), C3(0.75f, 0.79f, 0.84f), C3(0.57f, 0.61f, 0.67f) };
    static readonly Color[] PalUrban = { C3(0.52f, 0.54f, 0.57f), C3(0.33f, 0.34f, 0.38f), C3(0.72f, 0.73f, 0.75f), C3(0.19f, 0.19f, 0.21f) };
    static readonly Color[] PalNight = { C3(0.22f, 0.23f, 0.25f), C3(0.13f, 0.13f, 0.15f), C3(0.32f, 0.33f, 0.29f) };
    static readonly Color[] PalGhillie = { C3(0.34f, 0.41f, 0.21f), C3(0.22f, 0.3f, 0.14f), C3(0.47f, 0.44f, 0.27f), C3(0.38f, 0.29f, 0.17f) };
    static readonly Color[] PalNavy = { C3(0.25f, 0.32f, 0.47f), C3(0.15f, 0.2f, 0.32f), C3(0.43f, 0.5f, 0.63f), C3(0.09f, 0.11f, 0.18f) };
    static readonly Color[] PalMulti = { C3(0.58f, 0.54f, 0.4f), C3(0.43f, 0.46f, 0.31f), C3(0.69f, 0.61f, 0.45f), C3(0.33f, 0.29f, 0.21f) };

    static readonly Color Black = C3(0.15f, 0.15f, 0.16f), Steel = C3(0.62f, 0.64f, 0.68f), Brass = C3(0.85f, 0.7f, 0.3f);
    static readonly Color Gold = C3(1f, 0.8f, 0.28f), Cyan = C3(0.3f, 0.95f, 1f);

    // one look per outfit style (Cosmetics.Outfits[i].style)
    static readonly MilLook[] Looks =
    {
        new MilLook { pal = PalWood, boots = Black, belt = C3(0.2f, 0.21f, 0.15f), buckle = Steel, glove = Black },                                   // 0 infantry
        new MilLook { pal = PalDesert, scale = 22f, boots = C3(0.62f, 0.5f, 0.33f), belt = C3(0.5f, 0.4f, 0.26f), buckle = Brass, glove = C3(0.66f, 0.55f, 0.38f) }, // 1 desert
        new MilLook { pal = PalSnow, boots = C3(0.85f, 0.87f, 0.9f), belt = C3(0.62f, 0.65f, 0.7f), buckle = Steel, glove = C3(0.92f, 0.94f, 0.96f) },  // 2 arctic
        new MilLook { pal = PalUrban, digital = true, scale = 30f, boots = Black, belt = Black, buckle = Steel, glove = Black },                          // 3 urban
        new MilLook { pal = PalNight, boots = Black, belt = C3(0.1f, 0.1f, 0.11f), buckle = Steel, glove = Black },                                     // 4 special forces
        new MilLook { pal = PalGhillie, scale = 44f, boots = C3(0.3f, 0.24f, 0.16f), belt = C3(0.25f, 0.22f, 0.15f), buckle = Steel, glove = C3(0.28f, 0.3f, 0.18f) }, // 5 sniper
        new MilLook { plain = C3(0.31f, 0.33f, 0.22f), boots = Black, belt = C3(0.36f, 0.27f, 0.18f), buckle = Brass, glove = C3(0.36f, 0.27f, 0.18f) }, // 6 tank
        new MilLook { plain = C3(0.47f, 0.51f, 0.39f), boots = Black, belt = C3(0.3f, 0.32f, 0.25f), buckle = Steel, glove = Black },                   // 7 pilot
        new MilLook { pal = PalNavy, digital = true, scale = 30f, boots = Black, belt = C3(0.12f, 0.15f, 0.24f), buckle = Steel, glove = Black },       // 8 navy
        new MilLook { pal = PalMulti, boots = C3(0.5f, 0.42f, 0.3f), belt = C3(0.4f, 0.38f, 0.27f), buckle = Steel, glove = C3(0.42f, 0.4f, 0.28f) },  // 9 radio
        new MilLook { plain = C3(0.3f, 0.33f, 0.38f), boots = C3(0.2f, 0.22f, 0.26f), belt = C3(0.18f, 0.2f, 0.24f), buckle = Cyan, glove = C3(0.22f, 0.24f, 0.28f) }, // 10 space marine
        new MilLook { plain = C3(0.27f, 0.31f, 0.2f), boots = C3(0.07f, 0.07f, 0.08f), belt = C3(0.35f, 0.22f, 0.12f), buckle = Gold, glove = C3(0.95f, 0.95f, 0.93f) }, // 11 general
    };

    static MilLook LookFor(int style) => Looks[Mathf.Clamp(style, 0, Looks.Length - 1)];

    static float VNoise(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        int sx = seed * 131;
        float a = Hash(ix + sx, iy), b = Hash(ix + 1 + sx, iy), c = Hash(ix + sx, iy + 1), d = Hash(ix + 1 + sx, iy + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Camouflage: blotches of the palette's colours over its first one (pixel
    /// blocks for the digital patterns).</summary>
    static Color Camo(Vector2 q, Color[] pal, float scale, bool digital)
    {
        if (digital) q = new Vector2(Mathf.Floor(q.x / 0.02f), Mathf.Floor(q.y / 0.02f)) * 0.02f;
        Color c = pal[0];
        for (int j = 1; j < pal.Length; j++)
        {
            float n = VNoise(q.x * scale + j * 3.1f, q.y * scale * 1.2f - j * 1.7f, j) * 0.7f
                    + VNoise(q.x * scale * 2.3f + 5f, q.y * scale * 2.3f, j + 11) * 0.3f;
            if (n > (j == 1 ? 0.5f : j == 2 ? 0.57f : 0.64f)) c = pal[j];
        }
        return c;
    }

    static Color LookColor(MilLook L, Vector2 q) => L.pal != null ? Camo(q, L.pal, L.scale, L.digital) : L.plain;

    /// <summary>Round shading of headgear: lit from the upper left, a soft highlight.</summary>
    static Color Shade(Color c, Vector2 q, float r)
    {
        Vector2 d = (q - HelmC) / r;
        float k = Vector2.Dot(d, new Vector2(-0.45f, 0.89f));
        c *= 0.8f + 0.26f * k;
        if ((d - new Vector2(-0.38f, 0.6f)).magnitude < 0.2f) c = Color.Lerp(c, Color.white, 0.16f);
        c.a = 1f;
        return c;
    }

    /// <summary>Colour of the uniform on the alien's body (legs, torso, the icon's arms).</summary>
    static Color? SuitColor(int style, Vector2 q, int view = ViewFront)
    {
        var L = LookFor(style);
        bool back = view == ViewBack;
        if (Boots(q)) return Mathf.Abs(q.y + 0.452f) < 0.006f ? Color.Lerp(L.boots, Color.white, 0.25f) : L.boots; // boot cuff
        if (q.y > -0.394f && q.y < -0.367f) return !back && Mathf.Abs(q.x) < 0.024f ? L.buckle : L.belt;      // belt and buckle
        // ammo pouches on the belt
        if (!back && q.y >= -0.367f && q.y < -0.33f && Mathf.Abs(Mathf.Abs(q.x) - 0.078f) < 0.03f)
        {
            Color pc = Color.Lerp(L.belt, L.Sleeve, 0.45f);
            return q.y > -0.345f ? pc * 0.8f : pc;
        }
        if (style == 10 && (Mathf.Abs(q.y + 0.425f) < 0.006f || Mathf.Abs(q.x) < 0.006f && q.y > -0.36f)) return Cyan;  // armour seams
        if (style == 11 && Legs(q) && Mathf.Abs(Mathf.Abs(q.x) - 0.118f) < 0.009f) return C3(0.72f, 0.12f, 0.16f);      // general's trouser stripe
        if (style == 7 && Legs(q) && Mathf.Abs(Mathf.Abs(q.x) - 0.075f) < 0.028f && q.y > -0.44f) return L.plain * 0.85f; // flight suit leg pockets
        if (Legs(q) && Mathf.Abs(q.y + 0.415f) < 0.016f && Mathf.Abs(Mathf.Abs(q.x) - 0.075f) < 0.04f && (style == 3 || style == 4 || style == 10))
            return style == 10 ? L.plain * 1.25f : C3(0.12f, 0.12f, 0.13f);                                           // knee pads
        return LookColor(L, q);
    }

    static float Ell(Vector2 q, Vector2 c, float rx, float ry, float rotDeg = 0f)
    {
        Vector2 d = q - c;
        if (rotDeg != 0f)
        {
            float a = rotDeg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            d = new Vector2(d.x * cs + d.y * sn, -d.x * sn + d.y * cs);
        }
        return new Vector2(d.x / rx, d.y / ry).magnitude;
    }

    /// <summary>Goggles resting on the headgear: two lenses on a strap.</summary>
    static Color? Goggles(Vector2 q, float y, float fs, Color lens, bool back, float halfW)
    {
        Vector2 d = q - HelmC;
        if (!back)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 lc = new Vector2(s * 0.088f + fs, y);
                float r = (d - lc).magnitude;
                if (r < 0.062f)
                {
                    if (r > 0.046f) return C3(0.2f, 0.2f, 0.22f);
                    if ((d - lc - new Vector2(-0.018f, 0.018f)).magnitude < 0.013f) return Color.white;
                    return Color.Lerp(lens, Color.Lerp(lens, Color.black, 0.4f), Mathf.Clamp01((lc.y - d.y) / 0.09f + 0.5f));
                }
            }
        if (Mathf.Abs(d.y - y) < 0.017f && Mathf.Abs(d.x) < halfW) return C3(0.18f, 0.18f, 0.2f); // strap
        return null;
    }

    /// <summary>The standard combat helmet: a camouflaged (or plain) dome over the glass, a
    /// flared rim and a band around it.</summary>
    static Color? CombatHelmet(Vector2 q, Color[] pal, float scale, bool digital, Color plain, Color band)
    {
        Vector2 d = q - HelmC;
        float m = d.magnitude;
        if (d.y > 0.004f && d.y < 0.046f && m < 0.356f) return Shade(Color.Lerp(pal != null ? pal[0] : plain, Color.black, 0.22f), q, 0.35f); // rim
        if (d.y >= 0.046f && m < 0.338f)
        {
            if (Mathf.Abs(d.y - 0.15f) < 0.021f) return Shade(band, q, 0.34f);
            return Shade(pal != null ? Camo(q * 1.15f, pal, scale, digital) : plain, q, 0.34f);
        }
        return null;
    }

    // the sniper's ghillie hood: burlap strands around the head (precomputed)
    static Vector2[] ghA, ghB; static float[] ghAng; static Color[] ghCol;

    static void GhillieInit()
    {
        if (ghA != null) return;
        const int N = 110;
        ghA = new Vector2[N]; ghB = new Vector2[N]; ghAng = new float[N]; ghCol = new Color[N];
        for (int i = 0; i < N; i++)
        {
            float h1 = Hash(i, 17), h2 = Hash(i, 29), h3 = Hash(i, 41);
            float ang = Mathf.Lerp(-30f, 210f, (i + h1 * 0.8f) / N) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float r0 = 0.26f + h2 * 0.04f, len = 0.08f + h3 * 0.09f;
            // strands at the sides hang down a little
            Vector2 tipDir = (dir + (dir.y < 0.3f ? Vector2.down * 0.6f : Vector2.zero)).normalized;
            ghA[i] = HelmC + dir * r0;
            ghB[i] = HelmC + dir * r0 + tipDir * len + new Vector2(-dir.y, dir.x) * (h1 - 0.5f) * 0.05f;
            ghAng[i] = ang;
            ghCol[i] = PalGhillie[Mathf.FloorToInt(h2 * 3.99f)] * (0.85f + h3 * 0.3f);
            ghCol[i].a = 1f;
        }
    }

    /// <summary>The headgear and badges of an outfit, over the alien (outlined).</summary>
    static Color? FrontAcc(int style, Vector2 q, int view = ViewFront)
    {
        bool back = view == ViewBack;
        float fs = view == ViewSide ? PilotSideShift * 0.7f : 0f; // front details turn with the head
        Vector2 d = q - HelmC;
        float m = d.magnitude;
        var L = LookFor(style);
        switch (style)
        {
            case 0: // infantry: woodland combat helmet
                return CombatHelmet(q, PalWood, 30f, false, default, C3(0.13f, 0.14f, 0.1f));
            case 1: // desert: tan helmet with amber goggles on the band
            {
                var g = Goggles(q, 0.15f, fs, C3(1f, 0.62f, 0.16f), back, 0.33f);
                if (g.HasValue && m < 0.345f) return g;
                return CombatHelmet(q, null, 0f, false, C3(0.79f, 0.69f, 0.49f), C3(0.55f, 0.44f, 0.28f));
            }
            case 2: // arctic: white helmet and a knitted scarf around the collar
            {
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                if (m > 0.25f && m < 0.35f && ang < -18f && ang > -162f)
                {
                    float stripe = Mathf.Repeat(ang / 9f, 1f);
                    return Shade(stripe < 0.18f ? C3(0.6f, 0.64f, 0.7f) : (Mathf.Abs(ang + 90f) < 30f && m > 0.31f ? C3(0.78f, 0.24f, 0.24f) : C3(0.88f, 0.9f, 0.93f)), q, 0.4f);
                }
                if (!back && Mathf.Abs(q.x - 0.22f) < 0.045f && q.y < -0.3f && q.y > -0.46f + Mathf.Abs(q.x - 0.22f) * 0.6f)
                    return Mathf.Repeat(q.y * 30f, 1f) < 0.2f ? C3(0.6f, 0.64f, 0.7f) : C3(0.86f, 0.88f, 0.92f); // scarf tail
                return CombatHelmet(q, PalSnow, 26f, false, default, C3(0.62f, 0.66f, 0.72f));
            }
            case 3: // urban: black helmet with night vision flipped up and side rails
            {
                if (!back)
                {
                    Vector2 n = d - new Vector2(fs, 0f);
                    if (Mathf.Abs(n.x) < 0.052f && n.y > 0.245f && n.y < 0.3f) return C3(0.36f, 0.37f, 0.41f);     // mount
                    for (int s = -1; s <= 1; s += 2)
                        if (Mathf.Abs(n.x - s * 0.048f) < 0.036f && n.y >= 0.29f && n.y < 0.385f)
                            return n.y > 0.355f ? ((n - new Vector2(s * 0.048f, 0.368f)).magnitude < 0.02f ? C3(0.4f, 1f, 0.5f) : C3(0.1f, 0.11f, 0.12f)) : C3(0.16f, 0.17f, 0.19f); // tubes
                }
                else if (Mathf.Abs(d.x) < 0.07f && d.y > 0.16f && d.y < 0.25f) return C3(0.25f, 0.27f, 0.22f); // battery pack
                if (Mathf.Abs(Mathf.Abs(d.x) - 0.29f) < 0.035f && d.y > 0.07f && d.y < 0.12f && m < 0.345f) return C3(0.36f, 0.37f, 0.41f); // rails
                return CombatHelmet(q, null, 0f, false, C3(0.2f, 0.21f, 0.23f), C3(0.12f, 0.12f, 0.13f));
            }
            case 4: // special forces: maroon beret with a badge
            {
                if (d.y > 0.1f && d.y < 0.165f && m < 0.33f) return Shade(C3(0.2f, 0.12f, 0.09f), q, 0.33f);    // leather band
                if (!back && (d - new Vector2(-0.135f + fs, 0.22f)).magnitude < 0.045f)
                {
                    Vector2 b = d - new Vector2(-0.135f + fs, 0.22f);
                    if (b.magnitude < 0.03f) return Mathf.Abs(b.x) < 0.008f && b.y < 0.025f ? C3(0.55f, 0.1f, 0.12f) : Gold; // dagger on a gold badge
                    return C3(0.75f, 0.75f, 0.78f);
                }
                if (d.y >= 0.14f && (Ell(d, new Vector2(0.05f, 0.215f), 0.33f, 0.125f, -6f) < 1f || Ell(d, new Vector2(0.24f, 0.17f), 0.12f, 0.08f) < 1f))
                    return Shade(C3(0.52f, 0.09f, 0.15f), q, 0.36f);
                return null;
            }
            case 5: // sniper: ghillie hood of burlap strands
            {
                GhillieInit();
                if (m > 0.2f && m < 0.46f)
                {
                    // the strands are sorted by angle (-30..210 degrees): only test the nearby ones
                    float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (deg < -90f) deg += 360f;
                    int N = ghA.Length, ci = Mathf.RoundToInt((deg + 30f) / 240f * N);
                    for (int i = Mathf.Min(N - 1, ci + 16); i >= Mathf.Max(0, ci - 16); i--)
                        if (Seg(q, ghA[i], ghB[i]) < 0.012f) return ghCol[i];
                }
                if (d.y > 0.02f && m < 0.315f) return Shade(Camo(q, PalGhillie, 40f, false), q, 0.32f);
                return null;
            }
            case 6: // tank commander: padded leather helmet with ear pieces and goggles
            {
                var g = Goggles(q, 0.2f, fs, C3(0.45f, 0.6f, 0.66f), back, 0.3f);
                if (g.HasValue && m < 0.34f) return g;
                for (int s = -1; s <= 1; s += 2)
                {
                    float r = (d - new Vector2(s * 0.322f, -0.01f)).magnitude;
                    if (r < 0.072f) return r < 0.04f ? C3(0.25f, 0.23f, 0.21f) : Shade(C3(0.16f, 0.15f, 0.14f), q, 0.38f);
                }
                if (d.y > 0.0f && m < 0.338f)
                {
                    float roll = Mathf.Repeat((d.x + 0.06f) / 0.12f, 1f);
                    if (roll < 0.08f && d.y > 0.06f) return C3(0.13f, 0.11f, 0.09f);                              // seams between the pads
                    Color lc = C3(0.27f, 0.22f, 0.17f) * (0.85f + 0.3f * Mathf.Sin(roll * Mathf.PI));
                    return Shade(lc, q, 0.34f);
                }
                return null;
            }
            case 7: // fighter pilot: flight helmet with the visor up and a squadron stripe
            {
                if (!back && d.y > 0.05f && d.y < 0.165f && m < 0.352f && Mathf.Abs(d.x - fs) < 0.29f)
                {
                    float vy = (d.y - 0.05f) / 0.115f;
                    Color v = Color.Lerp(C3(0.12f, 0.13f, 0.18f), C3(0.45f, 0.38f, 0.22f), vy * 0.6f);
                    if (Mathf.Abs(d.x - fs + 0.12f - (d.y - 0.05f) * 1.2f) < 0.022f) v = Color.Lerp(v, Color.white, 0.55f); // glare
                    return v;
                }
                for (int s = -1; s <= 1; s += 2)
                    if ((d - new Vector2(s * 0.33f, 0.0f)).magnitude < 0.055f) return Shade(C3(0.75f, 0.77f, 0.8f), q, 0.38f);
                if (d.y > -0.01f && m < 0.345f)
                {
                    if (Mathf.Abs(d.x) < 0.032f && d.y > 0.1f) return Shade(C3(0.88f, 0.32f, 0.14f), q, 0.34f);    // stripe
                    return Shade(C3(0.9f, 0.91f, 0.93f), q, 0.34f);
                }
                return null;
            }
            case 8: // navy: boonie hat in blue digital camo with a chin cord
            {
                if (Ell(d, new Vector2(0f, 0.15f), 0.37f, 0.055f) < 1f) return Shade(Camo(q, PalNavy, 30f, true) * 0.92f, q, 0.4f);  // brim
                if (d.y > 0.15f && d.y < 0.19f && Mathf.Abs(d.x) < 0.205f) return C3(0.1f, 0.12f, 0.2f);                         // band
                if (d.y >= 0.15f && Ell(d, new Vector2(0f, 0.2f), 0.215f, 0.15f) < 1f) return Shade(Camo(q, PalNavy, 30f, true), q, 0.36f);
                return null;
            }
            case 9: // radio operator: helmet with a headset and a boom mic
            {
                if ((d - new Vector2(-0.33f, -0.01f)).magnitude < 0.068f)
                    return (d - new Vector2(-0.33f, -0.01f)).magnitude < 0.035f ? C3(0.32f, 0.34f, 0.3f) : C3(0.17f, 0.18f, 0.17f); // ear cup
                if (!back && Seg(d, new Vector2(-0.32f, -0.07f), new Vector2(-0.235f + fs, -0.17f)) < 0.013f) return C3(0.17f, 0.18f, 0.17f); // boom
                if (!back && (d - new Vector2(-0.228f + fs, -0.175f)).magnitude < 0.026f) return C3(0.1f, 0.1f, 0.1f);                     // mic
                return CombatHelmet(q, PalMulti, 28f, false, default, C3(0.2f, 0.2f, 0.16f));
            }
            case 10: // space marine: armoured helmet with a glowing visor slit and pauldrons
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    // domed shoulder plates with a seam and a glowing trim along the bottom
                    Vector2 e = d - new Vector2(s * 0.262f, -0.25f);
                    float a = s * -16f * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    e = new Vector2(e.x * cs + e.y * sn, -e.x * sn + e.y * cs);
                    if (new Vector2(e.x / 0.135f, e.y / 0.1f).magnitude < 1f && e.y > -0.04f)
                    {
                        if (e.y < -0.02f) return Cyan;
                        if (Mathf.Abs(e.y - 0.032f) < 0.006f) return L.plain * 0.65f;
                        return Shade(L.plain * (s < 0 ? 1.2f : 1.02f), q, 0.5f);
                    }
                }
                if (Seg(d, new Vector2(0.27f, 0.17f), new Vector2(0.34f, 0.42f)) < 0.011f) return C3(0.2f, 0.22f, 0.25f);  // antenna
                if ((d - new Vector2(0.342f, 0.43f)).magnitude < 0.022f) return C3(1f, 0.3f, 0.3f);
                if (d.y > 0.0f && m < 0.348f)
                {
                    if (!back && d.y < 0.052f && d.y > 0.026f) return Cyan;                                              // visor slit
                    if (Mathf.Abs(d.x) < 0.038f && d.y > 0.12f) return Shade(L.plain * 1.35f, q, 0.34f);                 // crest
                    if (Mathf.Abs(d.y - 0.11f) < 0.006f) return L.plain * 0.7f;
                    return Shade(L.plain * 1.1f, q, 0.34f);
                }
                return null;
            }
            case 11: // general: peaked cap with a gold badge, epaulettes on the shoulders
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 e = d - new Vector2(s * 0.27f, -0.235f);
                    float a = s * -18f * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    Vector2 r = new Vector2(e.x * cs + e.y * sn, -e.x * sn + e.y * cs);
                    if (Mathf.Abs(r.x) < 0.075f && Mathf.Abs(r.y) < 0.03f) return Mathf.Abs(r.y) < 0.007f ? C3(0.75f, 0.12f, 0.16f) : Gold;
                    if (Mathf.Abs(r.x) < 0.072f && r.y <= -0.03f && r.y > -0.068f && Mathf.Repeat(r.x / 0.018f, 1f) < 0.55f) return Brass; // fringe
                }
                if (!back && Ell(d, new Vector2(fs * 0.5f, 0.17f), 0.235f, 0.05f) < 1f && d.y < 0.175f)
                    return (d - new Vector2(-0.08f + fs * 0.5f, 0.15f)).magnitude < 0.05f ? C3(0.32f, 0.32f, 0.36f) : C3(0.08f, 0.08f, 0.09f); // visor
                if (!back)
                {
                    Vector2 b = d - new Vector2(fs, 0.285f);
                    if (b.magnitude < 0.05f)
                    {
                        float ang = Mathf.Atan2(b.y, b.x) - Mathf.PI / 2f;
                        float star = 0.022f + 0.022f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2.5f)), 3f);
                        if (b.magnitude < star) return Gold;
                    }
                    if (Ell(b, new Vector2(-0.05f, 0.0f), 0.035f, 0.016f, -20f) < 1f || Ell(b, new Vector2(0.05f, 0.0f), 0.035f, 0.016f, 20f) < 1f) return Brass; // wings
                }
                if (d.y > 0.175f && d.y < 0.228f && Mathf.Abs(d.x) < 0.25f) return Mathf.Abs(d.y - 0.222f) < 0.006f ? Gold : C3(0.13f, 0.14f, 0.1f); // band, cord
                float wTop = Mathf.Lerp(0.25f, 0.33f, Mathf.InverseLerp(0.228f, 0.33f, d.y));
                if (d.y >= 0.228f && Mathf.Abs(d.x) < wTop && Ell(d, new Vector2(0f, 0.3f), wTop + 0.001f, 0.075f) < 1f || (d.y >= 0.228f && d.y < 0.3f && Mathf.Abs(d.x) < wTop))
                    return Shade(L.plain * 1.05f, q, 0.4f);
                return null;
            }
        }
        return null;
    }

    /// <summary>Outfit parts behind the alien (radio pack and antenna).</summary>
    static Color? BackAcc(int style, Vector2 q)
    {
        if (style == 9)
        {
            if (Seg(q, new Vector2(0.17f, -0.22f), new Vector2(0.37f, 0.47f)) < 0.01f) return C3(0.12f, 0.12f, 0.12f);
            if ((q - new Vector2(0.372f, 0.475f)).magnitude < 0.02f) return C3(0.2f, 0.2f, 0.2f);
            if (Mathf.Abs(q.x) < 0.2f && q.y < -0.2f && q.y > -0.4f) return Mathf.Abs(q.y + 0.3f) < 0.008f ? C3(0.2f, 0.2f, 0.16f) : Shade(C3(0.4f, 0.42f, 0.3f), q, 0.5f);
        }
        return null;
    }

    static float OutlineFor(int style) => style == 5 ? 2f : 4.5f;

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
        int style = StyleOf(outfit);
        var px = new Color[PS * PS];
        for (int k = 0; k < px.Length; k++)
        {
            Color c = src[k];
            if (c.a > 0f && b.s[k] >= 0f)
            {
                Vector2 q = Local(k);
                Color? suit = Suit(q) ? SuitColor(style, q, view) : null;
                c = Recolor(b, k, suit ?? skin);
                c.a = src[k].a / 255f;
            }
            px[k] = c;
        }
        {
            // radio pack and antenna: behind the alien, but over its back when seen from behind
            var back = OutlinedLayer(q => BackAcc(style, q), 4.5f);
            if (back != null) for (int k = 0; k < px.Length; k++) px[k] = view == ViewBack ? Over(back[k], px[k]) : Over(px[k], back[k]);
            var front = OutlinedLayer(q => FrontAcc(style, q, view), OutlineFor(style));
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
    public static Color ArmColor(int i, int outfit) => LookFor(StyleOf(outfit)).Sleeve;

    /// <summary>Gloves.</summary>
    public static Color HandColor(int i, int outfit) => LookFor(StyleOf(outfit)).glove;

    static int StyleOf(int outfit) => outfit >= 0 && outfit < Cosmetics.Outfits.Length ? Cosmetics.Outfits[outfit].style : 0;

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
