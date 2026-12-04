using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>Procedural coloured sprites for the market, inventory and HUD: a gold coin and an
/// icon for every beam gun (drawn like the in-game head, tilted 45°).</summary>
public static class GunArt
{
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


    /// <summary>Round icons for the abilities: lightning (2x fire), card (joker), clock (2x
    /// time), little robot (helper bot).</summary>
    public static Sprite Ability(int i) => ArtSprite(ArtKind.Ability, i, 0, 0);

    static Color32[] AbilityPixels(int i)
    {
        var a = Abilities.Get(i);
        Color c = a.color, dark = Color.Lerp(a.color, Color.black, 0.55f), white = new Color(1f, 1f, 0.97f);
        var bolt = new List<Vector2> { new Vector2(0.12f, 0.7f), new Vector2(-0.38f, -0.05f), new Vector2(-0.02f, -0.05f), new Vector2(-0.16f, -0.7f), new Vector2(0.38f, 0.08f), new Vector2(0.03f, 0.08f) };
        return PaintPx(128, p =>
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


    static PilotBase LoadBase(string name)
    {
        var tex = Resources.Load<Texture2D>("Pilot/" + name);
        var b = new PilotBase { px = tex.GetPixels32() };
        Resources.UnloadAsset(tex); // only its pixels are needed
        int n = b.px.Length, w = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(n)));
        b.h = new float[n]; b.s = new float[n]; b.v = new float[n];
        Color.RGBToHSV(SkinRef, out float rh, out _, out _);
        Rows((n + w - 1) / w, y =>
        {
            for (int i = y * w, e = Mathf.Min(n, i + w); i < e; i++)
            {
                Color c = b.px[i];
                Color.RGBToHSV(c, out float h, out float s, out float v);
                bool skin = c.a > 0.5f && s > 0.18f && v > 0.2f && Mathf.Abs(h - rh) < 0.07f;
                b.h[i] = h; b.s[i] = skin ? s : -1f; b.v[i] = v;
            }
        });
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

    // ---------------------------------------------------------------- astronaut outfits
    // Every outfit is a spacesuit: on the body a suit with a chest control unit, mission patch,
    // waist ring, knee joints and moon boots; around the glass dome a metal neck ring and
    // themed helmet hardware (shells, visors, lamps, antennas, a thermal hood, a planet ring);
    // behind the pilot a life-support pack (a jetpack or solar wings on some suits).
    static readonly Vector2 HelmC = new Vector2(0f, -0.03f); // centre of the glass helmet

    class SpaceLook
    {
        public Color suit, trim, joint, boots, glove, collar, pack;
        public Color Sleeve => suit;
    }

    static Color C3(float r, float g, float b) => new Color(r, g, b);
    static readonly Color Steel = C3(0.7f, 0.73f, 0.78f), Gold = C3(1f, 0.8f, 0.28f), Cyan = C3(0.3f, 0.95f, 1f);
    static readonly Color Lens = C3(1f, 0.95f, 0.6f), DarkMetal = C3(0.22f, 0.24f, 0.28f);

    // one look per outfit style (Cosmetics.Outfits[i].style)
    static readonly SpaceLook[] Looks =
    {
        new SpaceLook { suit = C3(0.93f, 0.94f, 0.96f), trim = C3(0.25f, 0.48f, 0.9f), joint = C3(0.66f, 0.7f, 0.76f), boots = C3(0.86f, 0.87f, 0.9f), glove = C3(0.9f, 0.91f, 0.93f), collar = Steel, pack = C3(0.88f, 0.89f, 0.92f) },                   // 0 explorer
        new SpaceLook { suit = C3(1f, 0.52f, 0.14f), trim = C3(0.2f, 0.4f, 0.85f), joint = C3(0.78f, 0.38f, 0.1f), boots = C3(0.16f, 0.16f, 0.18f), glove = C3(0.94f, 0.94f, 0.95f), collar = C3(0.22f, 0.42f, 0.88f), pack = C3(0.9f, 0.9f, 0.92f) },   // 1 launch crew
        new SpaceLook { suit = C3(0.95f, 0.95f, 0.92f), trim = C3(0.85f, 0.22f, 0.2f), joint = C3(0.74f, 0.74f, 0.72f), boots = C3(0.66f, 0.66f, 0.68f), glove = C3(0.3f, 0.36f, 0.52f), collar = C3(0.85f, 0.26f, 0.22f), pack = C3(0.92f, 0.92f, 0.9f) },  // 2 moonwalker
        new SpaceLook { suit = C3(0.86f, 0.5f, 0.32f), trim = C3(0.32f, 0.28f, 0.26f), joint = C3(0.58f, 0.32f, 0.2f), boots = C3(0.32f, 0.24f, 0.2f), glove = C3(0.36f, 0.3f, 0.27f), collar = C3(0.56f, 0.57f, 0.6f), pack = C3(0.5f, 0.42f, 0.38f) },     // 3 mars colonist
        new SpaceLook { suit = C3(0.22f, 0.4f, 0.72f), trim = C3(1f, 0.78f, 0.2f), joint = C3(0.15f, 0.27f, 0.5f), boots = C3(0.16f, 0.16f, 0.18f), glove = C3(0.98f, 0.76f, 0.2f), collar = Steel, pack = C3(0.62f, 0.66f, 0.72f) },                       // 4 station engineer
        new SpaceLook { suit = C3(0.86f, 0.93f, 1f), trim = C3(0.3f, 0.75f, 1f), joint = C3(0.66f, 0.78f, 0.92f), boots = C3(0.52f, 0.64f, 0.8f), glove = C3(0.58f, 0.74f, 0.95f), collar = C3(0.6f, 0.78f, 0.95f), pack = C3(0.8f, 0.88f, 0.98f) },     // 5 ice ranger
        new SpaceLook { suit = C3(0.13f, 0.16f, 0.26f), trim = Cyan, joint = C3(0.08f, 0.1f, 0.16f), boots = C3(0.08f, 0.09f, 0.13f), glove = C3(0.11f, 0.13f, 0.2f), collar = C3(0.18f, 0.21f, 0.3f), pack = C3(0.16f, 0.19f, 0.28f) },                // 6 deep space
        new SpaceLook { suit = C3(0.44f, 0.24f, 0.72f), trim = C3(1f, 0.46f, 0.86f), joint = C3(0.3f, 0.15f, 0.52f), boots = C3(0.2f, 0.11f, 0.32f), glove = C3(0.96f, 0.56f, 0.9f), collar = C3(0.86f, 0.5f, 0.95f), pack = C3(0.34f, 0.2f, 0.56f) },      // 7 nebula voyager
        new SpaceLook { suit = C3(0.64f, 0.68f, 0.74f), trim = C3(0.92f, 0.2f, 0.2f), joint = C3(0.45f, 0.48f, 0.54f), boots = C3(0.2f, 0.2f, 0.22f), glove = C3(0.9f, 0.22f, 0.2f), collar = C3(0.9f, 0.22f, 0.2f), pack = C3(0.5f, 0.53f, 0.6f) },        // 8 jetpack pilot
        new SpaceLook { suit = C3(0.96f, 0.76f, 0.28f), trim = C3(1f, 0.95f, 0.7f), joint = C3(0.72f, 0.52f, 0.16f), boots = C3(0.6f, 0.44f, 0.14f), glove = C3(0.98f, 0.88f, 0.55f), collar = Gold, pack = C3(0.9f, 0.9f, 0.92f) },                       // 9 solar shield
        new SpaceLook { suit = C3(0.96f, 0.96f, 0.97f), trim = C3(0.85f, 0.14f, 0.18f), joint = C3(0.72f, 0.74f, 0.8f), boots = C3(0.86f, 0.87f, 0.9f), glove = C3(0.94f, 0.94f, 0.95f), collar = Gold, pack = C3(0.92f, 0.92f, 0.94f) },                 // 10 mission commander
        new SpaceLook { suit = C3(0.11f, 0.11f, 0.13f), trim = Gold, joint = C3(0.22f, 0.19f, 0.13f), boots = C3(0.07f, 0.07f, 0.08f), glove = C3(0.3f, 0.26f, 0.16f), collar = Gold, pack = C3(0.14f, 0.14f, 0.16f) },                                     // 11 galaxy guardian
    };

    static SpaceLook LookFor(int style) => Looks[Mathf.Clamp(style, 0, Looks.Length - 1)];

    static float VNoise(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        int sx = seed * 131;
        float a = Hash(ix + sx, iy), b = Hash(ix + 1 + sx, iy), c = Hash(ix + sx, iy + 1), d = Hash(ix + 1 + sx, iy + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Round shading of helmet parts: lit from the upper left, a soft highlight.</summary>
    static Color Shade(Color c, Vector2 q, float r)
    {
        Vector2 d = (q - HelmC) / r;
        float k = Vector2.Dot(d, new Vector2(-0.45f, 0.89f));
        c *= 0.82f + 0.24f * k;
        if ((d - new Vector2(-0.38f, 0.6f)).magnitude < 0.2f) c = Color.Lerp(c, Color.white, 0.18f);
        c.a = 1f;
        return c;
    }

    /// <summary>Colour of the spacesuit on the alien's body (legs, torso, the icon's arms).</summary>
    static Color? SuitColor(int style, Vector2 q, int view = ViewFront)
    {
        var L = LookFor(style);
        bool front = view != ViewBack;
        float bx = q.x - (view == ViewSide ? 0.02f : 0f);
        float ax = Mathf.Abs(q.x);
        bool arm = ax > 0.142f && q.y > -0.385f;          // only the icon art has arms
        if (arm && ax > 0.196f) return L.glove;
        if (arm && Mathf.Abs(ax - 0.188f) < 0.008f) return L.joint;  // glove ring
        // boots: chunky moon boots with a dark sole
        if (q.y < -0.446f) return q.y < -0.466f ? C3(0.17f, 0.17f, 0.19f) : (q.y > -0.453f ? L.boots * 0.82f : L.boots);
        // waist ring with a buckle
        if (q.y > -0.392f && q.y < -0.377f && !arm)
            return front && Mathf.Abs(bx) < 0.026f ? L.trim : (q.y > -0.381f ? Color.Lerp(L.joint, Color.white, 0.3f) : L.joint);
        // knee joints
        if (q.y > -0.43f && q.y < -0.418f) return L.joint;

        Color c = L.suit * (0.95f + 0.05f * Mathf.Sin(q.x * 90f)); // soft folds
        switch (style)
        {
            case 2: // moon dust on the legs
                if (q.y < -0.39f) c = Color.Lerp(c, C3(0.6f, 0.6f, 0.62f), Mathf.Clamp01(VNoise(q.x * 45f, q.y * 45f, 33) * 1.8f - 0.75f));
                break;
            case 3: // red dust
                c = Color.Lerp(c, C3(0.6f, 0.33f, 0.22f), Mathf.Clamp01(VNoise(q.x * 40f, q.y * 40f, 31) * 1.7f - 0.8f) * (q.y < -0.39f ? 1f : 0.6f));
                break;
            case 5: // quilted insulation
                if (Mathf.Repeat(q.y * 55f, 1f) < 0.18f) c *= 0.84f;
                break;
            case 6: // deep space: glowing seams
                if (Mathf.Abs(ax - 0.068f) < 0.006f) return Cyan;
                break;
            case 7: // nebula: violet clouds and stars
                c = Color.Lerp(L.suit, L.trim * 0.75f, VNoise(q.x * 22f, q.y * 22f, 37) * 0.55f);
                if (Hash(Mathf.FloorToInt(q.x * 95f) + 500, Mathf.FloorToInt(q.y * 95f)) > 0.94f) return Color.white;
                break;
            case 8: // jetpack pilot: racing stripes down the legs and arms
                if ((q.y < -0.39f && Mathf.Abs(ax - 0.112f) < 0.009f) || (arm && Mathf.Abs(ax - 0.17f) < 0.008f)) return L.trim;
                break;
            case 9: // gold foil crinkle
                c *= 0.8f + 0.36f * VNoise(q.x * 75f, q.y * 75f, 35);
                break;
            case 10: // commander stripes on the legs and arms
                if ((q.y < -0.39f && Mathf.Abs(ax - 0.108f) < 0.01f) || (arm && Mathf.Abs(ax - 0.168f) < 0.01f)) return L.trim;
                break;
            case 11: // gold seams
                if (Mathf.Abs(ax - 0.068f) < 0.005f) return Gold;
                break;
        }
        if (front && !arm)
        {
            // chest control unit with status lights
            if (Mathf.Abs(bx) < 0.046f && q.y > -0.373f && q.y < -0.342f)
            {
                if (q.y > -0.365f && q.y < -0.351f)
                    for (int k = -1; k <= 1; k++)
                        if (Mathf.Abs(bx - k * 0.026f) < 0.008f) return k < 0 ? C3(1f, 0.3f, 0.28f) : k == 0 ? C3(0.4f, 1f, 0.5f) : L.trim;
                return Mathf.Abs(q.y + 0.345f) < 0.004f ? C3(0.42f, 0.45f, 0.52f) : DarkMetal;
            }
            // mission patch
            float pr = new Vector2(bx + 0.088f, q.y + 0.356f).magnitude;
            if (pr < 0.02f) return pr > 0.014f ? Color.white : (Mathf.Abs(bx + 0.088f) < 0.004f || q.y + 0.356f > 0.004f ? L.trim : L.trim * 0.6f);
        }
        c.a = 1f;
        return c;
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

    /// <summary>The metal neck ring the helmet locks onto, with two latches.</summary>
    static Color? Collar(Vector2 q, Color col)
    {
        Vector2 d = q - HelmC;
        float m = d.magnitude;
        if (m < 0.274f || m > 0.31f || d.y > -0.12f) return null;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        if (ang > -32f || ang < -148f) return null;
        float t = (m - 0.274f) / 0.036f;
        Color c = col * (0.74f + 0.34f * Mathf.Sin(t * Mathf.PI));
        if (Mathf.Abs(t - 0.34f) < 0.09f) c = Color.Lerp(c, Color.white, 0.45f);
        if ((Mathf.Abs(ang + 64f) < 4.5f || Mathf.Abs(ang + 116f) < 4.5f) && t > 0.12f && t < 0.88f) c = col * 0.5f;
        c.a = 1f;
        return c;
    }

    /// <summary>A hard shell over the top of the glass dome; its lower edge is the visor seal.</summary>
    static Color? Shell(Vector2 q, float edgeY, Color col)
    {
        Vector2 d = q - HelmC;
        if (d.magnitude > 0.318f || d.y < edgeY) return null;
        if (d.y < edgeY + 0.016f) return Shade(col * 0.6f, q, 0.32f);
        return Shade(col, q, 0.32f);
    }

    /// <summary>A visor pulled down over the top of the glass, a curved lower edge and a glare.</summary>
    static Color? Visor(Vector2 q, float fs, float bottomY, Color tint)
    {
        Vector2 d = q - HelmC;
        if (d.magnitude > 0.244f) return null;
        float vx = d.x - fs;
        float edge = bottomY - 0.035f * (1f - Mathf.Clamp01(vx * vx / 0.0576f));
        if (d.y < edge) return null;
        float k = Mathf.Clamp01((d.y - edge) / 0.24f);
        Color c = Color.Lerp(tint, tint * 0.5f, k);
        if (Mathf.Abs(d.y - edge - 0.05f) < 0.012f) c = Color.Lerp(c, Color.white, 0.25f);   // horizon reflection
        if (Mathf.Abs(vx + 0.07f + (d.y - 0.1f) * 0.9f) < 0.02f) c = Color.Lerp(c, Color.white, 0.6f); // glare
        c.a = 1f;
        return c;
    }

    /// <summary>A round lamp: a housing with a bright lens (only the housing from behind).</summary>
    static Color? Lamp(Vector2 q, Vector2 at, float r, Color housing, bool lensOn)
    {
        Vector2 e = q - HelmC - at;
        float k = e.magnitude;
        if (k > r) return null;
        if (lensOn && k < r * 0.62f) return (e - new Vector2(-r * 0.2f, r * 0.2f)).magnitude < r * 0.2f ? Color.white : Lens;
        return Shade(housing, q, 0.36f);
    }

    static Color? Antenna(Vector2 q, Vector2 a, Vector2 b, Color tip)
    {
        Vector2 d = q - HelmC;
        if ((d - b).magnitude < 0.022f) return tip;
        if (Seg(d, a, b) < 0.009f) return C3(0.32f, 0.34f, 0.38f);
        return null;
    }

    /// <summary>The helmet hardware of an outfit, over the alien (outlined).</summary>
    static Color? FrontAcc(int style, Vector2 q, int view = ViewFront)
    {
        bool back = view == ViewBack;
        float fs = view == ViewSide ? PilotSideShift * 0.7f : 0f; // front details turn with the head
        Vector2 d = q - HelmC;
        float m = d.magnitude;
        var L = LookFor(style);
        // the neck ring (from behind only beside the pack, which is nearer)
        var col = back && Mathf.Abs(q.x) < 0.19f ? null : Collar(q, L.collar);
        if (col.HasValue) return col;
        switch (style)
        {
            case 0: // explorer: lamp pods on both sides and an antenna
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 e = d - new Vector2(s * 0.292f, 0.05f);
                    if (Mathf.Abs(e.x) < 0.034f && Mathf.Abs(e.y) < 0.058f)
                        return !back && Mathf.Abs(e.x) < 0.02f && e.y > -0.008f && e.y < 0.036f ? Lens : Shade(L.pack, q, 0.36f);
                }
                return Antenna(q, new Vector2(0.18f, 0.2f), new Vector2(0.26f, 0.39f), C3(1f, 0.3f, 0.3f));
            }
            case 1: // launch crew: white pressure helmet shell with a blue stripe
            {
                if (Shell(q, 0.11f, C3(0.94f, 0.95f, 0.97f)) is Color sh)
                    return Mathf.Abs(d.x - fs) < 0.026f && d.y > 0.15f ? Shade(L.trim, q, 0.32f) : sh;
                return null;
            }
            case 2: // moonwalker: white shell, gold visor down, a lamp on the shell
            {
                var lamp = Lamp(q, new Vector2(-0.2f, 0.25f), 0.045f, DarkMetal, !back);
                if (lamp.HasValue) return lamp;
                var sh = Shell(q, 0.15f, C3(0.95f, 0.95f, 0.93f));
                if (sh.HasValue) return sh;
                return back ? null : Visor(q, fs, 0.0f, C3(0.98f, 0.74f, 0.26f));
            }
            case 3: // mars colonist: rugged frame and twin headlamps
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var lamp = Lamp(q, new Vector2(s * 0.175f, 0.235f), 0.05f, C3(0.3f, 0.29f, 0.29f), !back);
                    if (lamp.HasValue) return lamp;
                }
                if (m > 0.238f && m < 0.3f && d.y > -0.05f) return Shade(C3(0.42f, 0.38f, 0.36f), q, 0.32f);
                return null;
            }
            case 4: // station engineer: headlamp on a strap and a comms ear cup
            {
                Vector2 h = d - new Vector2(fs * 0.5f, 0.296f);
                if (Mathf.Abs(h.x) < 0.06f && Mathf.Abs(h.y) < 0.034f)
                    return !back && Mathf.Abs(h.x) < 0.036f && Mathf.Abs(h.y) < 0.018f ? Lens : Shade(C3(0.28f, 0.3f, 0.34f), q, 0.34f);
                float er = (d - new Vector2(-0.3f, 0.0f)).magnitude;
                if (er < 0.06f) return er < 0.032f ? L.trim : Shade(C3(0.3f, 0.32f, 0.36f), q, 0.36f);
                return Antenna(q, new Vector2(-0.33f, 0.04f), new Vector2(-0.37f, 0.2f), L.trim);
            }
            case 5: // ice ranger: a puffy quilted thermal hood
            {
                if (m > 0.262f && m < 0.36f)
                {
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (ang < -145f) ang += 360f;
                    if (ang > -35f)
                    {
                        float sg = Mathf.Repeat((ang + 35f) / 21f, 1f), puff = Mathf.Sin(sg * Mathf.PI);
                        if (m < 0.318f + 0.03f * puff)
                        {
                            if (sg < 0.07f || sg > 0.93f) return C3(0.62f, 0.78f, 0.95f);
                            return Shade(C3(0.9f, 0.95f, 1f) * (0.8f + 0.24f * puff), q, 0.4f);
                        }
                    }
                }
                return null;
            }
            case 6: // deep space: dark armoured shell with a glowing strip and a sensor
            {
                if (Shell(q, 0.07f, L.pack * 1.2f) is Color sh)
                {
                    if (d.y < 0.095f && d.y > 0.083f) return Cyan;
                    if (Mathf.Abs(d.x - fs) < 0.02f && d.y > 0.24f) return Cyan;
                    return sh;
                }
                return null;
            }
            case 7: // nebula voyager: a tilted planet ring around the helmet
            {
                float a = -14f * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                Vector2 e = new Vector2(d.x * cs + d.y * sn, -d.x * sn + d.y * cs);
                float k = new Vector2(e.x / 0.44f, e.y / 0.115f).magnitude;
                if (k > 0.8f && k < 1f)
                {
                    bool behind = (back ? e.y < 0f : e.y > 0f) && m < 0.3f;
                    if (!behind)
                    {
                        Color rc = Color.Lerp(L.trim, C3(0.6f, 0.4f, 1f), (k - 0.8f) / 0.2f);
                        if (Mathf.Abs(k - 0.9f) < 0.012f) rc = Color.Lerp(rc, Color.white, 0.5f);
                        if (Hash(Mathf.FloorToInt(q.x * 120f) + 900, Mathf.FloorToInt(q.y * 120f)) > 0.9f) rc = Color.white;
                        return rc;
                    }
                }
                return null;
            }
            case 8: // jetpack pilot: shell with twin racing stripes
            {
                if (Shell(q, 0.11f, C3(0.94f, 0.95f, 0.97f)) is Color sh)
                    return Mathf.Abs(Mathf.Abs(d.x - fs) - 0.045f) < 0.017f && d.y > 0.14f ? Shade(L.trim, q, 0.32f) : sh;
                return null;
            }
            case 9: // solar shield: gold sun visor under a thin shell
            {
                var sh = Shell(q, 0.2f, C3(0.94f, 0.94f, 0.95f));
                if (sh.HasValue) return sh;
                return back ? null : Visor(q, fs, 0.02f, C3(1f, 0.8f, 0.3f));
            }
            case 10: // mission commander: shell with a gold visor sliver, star and two antennas
            {
                var an = Antenna(q, new Vector2(-0.2f, 0.2f), new Vector2(-0.27f, 0.39f), Gold) ?? Antenna(q, new Vector2(0.2f, 0.2f), new Vector2(0.27f, 0.39f), C3(1f, 0.3f, 0.3f));
                if (an.HasValue) return an;
                if (Shell(q, 0.1f, C3(0.95f, 0.95f, 0.96f)) is Color sh)
                {
                    if (d.y < 0.14f && d.y > 0.116f) return Gold;
                    if (!back)
                    {
                        Vector2 b = d - new Vector2(fs, 0.215f);
                        float ang = Mathf.Atan2(b.y, b.x) - Mathf.PI / 2f;
                        if (b.magnitude < 0.022f + 0.024f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2.5f)), 3f)) return Gold;
                    }
                    if (Mathf.Abs(d.y - 0.15f) < 0.008f) return L.trim;
                    return sh;
                }
                return null;
            }
            case 11: // galaxy guardian: black armour, gold trim and crest, glowing visor rim, gold shoulder plates
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 e = d - new Vector2(s * 0.262f, -0.25f);
                    float a = s * -16f * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    e = new Vector2(e.x * cs + e.y * sn, -e.x * sn + e.y * cs);
                    if (new Vector2(e.x / 0.13f, e.y / 0.095f).magnitude < 1f && e.y > -0.035f)
                        return e.y < -0.016f ? C3(0.75f, 0.45f, 1f) : Shade(e.y > 0.03f ? Gold : C3(0.16f, 0.15f, 0.14f), q, 0.5f);
                }
                if (Mathf.Abs(d.x) < 0.03f - (d.y - 0.28f) * 0.08f && d.y > 0.24f && d.y < 0.38f) return Shade(Gold, q, 0.36f); // crest
                if (Shell(q, 0.06f, C3(0.12f, 0.12f, 0.14f)) is Color sh)
                {
                    if (d.y < 0.088f) return C3(0.75f, 0.45f, 1f);
                    if (d.y < 0.1f || d.magnitude > 0.3f) return Gold;
                    return sh;
                }
                return null;
            }
        }
        return null;
    }

    /// <summary>What the pilot carries on its back: a life-support pack, a jetpack or solar
    /// wings. Behind the alien, but over it when seen from behind.</summary>
    static Color? BackAcc(int style, Vector2 q, int view = ViewFront)
    {
        var L = LookFor(style);
        bool back = view == ViewBack;
        float ax = Mathf.Abs(q.x);
        if (style == 8)
        {
            // twin thrusters with nozzles and flames
            for (int s = -1; s <= 1; s += 2)
            {
                float cx = s * 0.17f, lx = (q.x - cx) / 0.062f;
                if (Mathf.Abs(lx) < 1f && q.y < -0.21f + 0.03f * Mathf.Sqrt(1f - lx * lx) && q.y > -0.4f)
                {
                    Color b = Mathf.Abs(q.y + 0.26f) < 0.012f || Mathf.Abs(q.y + 0.35f) < 0.012f ? L.trim : L.pack;
                    return b * (0.75f + 0.35f * Mathf.Cos(lx * 1.3f) - 0.12f * lx);
                }
                if (Mathf.Abs(q.x - cx) < 0.045f && q.y <= -0.4f && q.y > -0.44f) return DarkMetal * (1.2f - 0.4f * Mathf.Abs(q.x - cx) / 0.045f);
                float fy = (q.y + 0.44f) / -0.06f; // 0 at the nozzle .. 1 at the tip
                if (fy > 0f && fy < 1f && Mathf.Abs(q.x - cx) < 0.036f * (1f - fy * fy))
                    return Color.Lerp(C3(1f, 0.95f, 0.6f), C3(1f, 0.45f, 0.1f), fy + Mathf.Abs(q.x - cx) / 0.036f * 0.5f);
            }
            if (ax < 0.11f && q.y < -0.25f && q.y > -0.39f) return L.pack * 0.85f;
            return null;
        }
        if (style == 9)
        {
            // solar wings on struts
            for (int s = -1; s <= 1; s += 2)
            {
                float x = q.x * s;
                if (x > 0.2f && x < 0.45f && q.y > -0.34f && q.y < -0.16f)
                {
                    if (x < 0.212f || x > 0.438f || q.y < -0.328f || q.y > -0.172f) return Gold;
                    float gx = Mathf.Repeat((x - 0.212f) / 0.0565f, 1f), gy = Mathf.Repeat((q.y + 0.328f) / 0.052f, 1f);
                    if (gx < 0.08f || gy < 0.1f) return C3(0.55f, 0.7f, 0.95f);
                    Color cell = Color.Lerp(C3(0.1f, 0.2f, 0.5f), C3(0.2f, 0.35f, 0.75f), (q.y + 0.34f) / 0.18f);
                    if (Mathf.Abs((x - 0.3f) + (q.y + 0.25f) * 1.2f) < 0.018f) cell = Color.Lerp(cell, Color.white, 0.35f);
                    return cell;
                }
                if (x >= 0.15f && x <= 0.2f && Mathf.Abs(q.y + 0.3f) < 0.012f) return C3(0.45f, 0.47f, 0.52f);
            }
        }
        // life-support pack: a rounded box with vents and status lights (seen from behind)
        Vector2 p = new Vector2(Mathf.Max(0f, ax - 0.125f), Mathf.Max(0f, Mathf.Max(-0.385f - q.y, q.y + 0.285f)));
        if (p.magnitude < 0.04f)
        {
            Color c = L.pack * (0.85f + 0.25f * (q.y + 0.425f) / 0.18f - 0.15f * ax / 0.165f);
            if (back)
            {
                if (q.y > -0.3f && q.y < -0.274f && Mathf.Abs(ax - 0.05f) < 0.016f) return q.x < 0f ? C3(0.4f, 1f, 0.5f) : L.trim; // lights
                if (q.y < -0.33f && q.y > -0.4f && ax < 0.1f && Mathf.Repeat(q.y / 0.018f, 1f) < 0.35f) return c * 0.6f;       // vents
                if (Mathf.Abs(ax - 0.14f) < 0.006f) return c * 0.7f;                                                             // panel seams
            }
            c.a = 1f;
            return c;
        }
        return null;
    }

    static float OutlineFor(int style) => 4.5f;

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
        int any = 0;
        Rows(N, y =>
        {
            bool hit = false;
            for (int x = 0; x < N; x++)
            {
                var c = f(new Vector2((x + 0.5f) / N - 0.5f, (y + 0.5f) / N - 0.5f));
                if (c.HasValue) { cols[y * N + x] = c.Value; has[y * N + x] = true; hit = true; }
            }
            if (hit) any = 1;
        });
        if (any == 0) return null;
        int r = Mathf.Max(1, Mathf.RoundToInt(outlinePx * SS));
        var ox = new int[12]; var oy = new int[12];
        for (int k = 0; k < 12; k++) { ox[k] = Mathf.RoundToInt(Mathf.Cos(k * Mathf.PI / 6f) * r); oy[k] = Mathf.RoundToInt(Mathf.Sin(k * Mathf.PI / 6f) * r); }
        var layer = new Color[PS * PS];
        Rows(PS, y =>
        {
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
        });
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
    static Color32[] PilotPixels(int i, int outfit, bool live, int view)
    {
        LoadPilot();
        var b = !live ? pilotFull : view == ViewSide ? pilotSide : view == ViewBack ? pilotBack : pilotLive;
        float fs = view == ViewSide ? PilotSideShift : 0f;
        var src = b.px;
        Color skin = Cosmetics.Chars[Mathf.Clamp(i, 0, Cosmetics.Chars.Length - 1)].body;
        int style = StyleOf(outfit);
        var px = new Color[PS * PS];
        Rows(PS, y =>
        {
            for (int k = y * PS, e = k + PS; k < e; k++)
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
        });
        {
            // life-support pack, jetpack or solar wings: behind the alien, over its back when seen from behind
            var back = OutlinedLayer(q => BackAcc(style, q, view), 4.5f);
            if (back != null) for (int k = 0; k < px.Length; k++) px[k] = view == ViewBack ? Over(back[k], px[k]) : Over(px[k], back[k]);
            var front = OutlinedLayer(q => FrontAcc(style, q, view), OutlineFor(style));
            if (front != null) for (int k = 0; k < px.Length; k++) px[k] = Over(front[k], px[k]);
        }
        var outPx = new Color32[px.Length];
        for (int k = 0; k < px.Length; k++) outPx[k] = px[k];
        return outPx;
    }

    /// <summary>Market / HUD icon of the pilot.</summary>
    public static Sprite AlienIcon(int i, int outfit = 0) => ArtSprite(ArtKind.PilotIcon, i, outfit, 0);

    /// <summary>In-game pilot texture in one of the views (ViewFront/Side/Back): no arms and
    /// eyes (those move). The side view faces right; the game mirrors it for the left.</summary>
    public static Texture2D AlienTexture(int i, int outfit = 0, int view = ViewFront) => ArtTexture(ArtKind.PilotLive, i, outfit, view);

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
    public static Sprite Icon(int gunIndex, int skin = -1) => ArtSprite(ArtKind.Gun, gunIndex, skin, 0);

    static Color32[] IconPixels(int gunIndex, int skin)
    {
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
        return PaintPx(160, p =>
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
    }

    static Sprite Paint(int S, System.Func<Vector2, Color?> f)
    {
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(PaintPx(S, f));
        tex.Apply(false, !Application.isEditor); // GPU copy only
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100);
    }

    /// <summary>Paints an image 3x3 supersampled, its rows spread over all cores.</summary>
    static Color32[] PaintPx(int S, System.Func<Vector2, Color?> f)
    {
        var px = new Color32[S * S];
        const int SS = 3;
        Rows(S, y =>
        {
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
        });
        return px;
    }

    // ------------------------------------------------------------------ art cache
    // Every icon is pure maths over its pixels, so it is built off the main thread: the rows of
    // one image spread over all cores when the screen needs it right now, or whole images in
    // the background (one core each) while the menu is up. Finished images are kept as GPU-only
    // textures (no second copy in RAM) and on disk, so later launches only read them back.

    enum ArtKind { Gun, Ability, PilotIcon, PilotLive }

    static string ArtName(ArtKind k, int a, int b, int c) =>
        k == ArtKind.Gun ? "g" + a + "_" + b : k == ArtKind.Ability ? "a" + a : k == ArtKind.PilotIcon ? "p" + a + "_" + b : "l" + a + "_" + b + "_" + c;

    static int ArtSize(ArtKind k) => k == ArtKind.Gun ? 160 : k == ArtKind.Ability ? 128 : PS;

    static Color32[] BuildArt(ArtKind k, int a, int b, int c)
    {
        switch (k)
        {
            case ArtKind.Gun: return IconPixels(a, b);
            case ArtKind.Ability: return AbilityPixels(a);
            case ArtKind.PilotIcon: return PilotPixels(a, b, false, ViewFront);
            default: return PilotPixels(a, b, true, c);
        }
    }

    static readonly Dictionary<string, Texture2D> artTex = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Sprite> artSprite = new Dictionary<string, Sprite>();

    class ArtJob
    {
        public ArtKind k; public int a, b, c; public string key; public bool urgent;
        public Task<Color32[]> task;
        public System.Action<Sprite> done;
    }
    static readonly Dictionary<string, ArtJob> artJobs = new Dictionary<string, ArtJob>();
    static readonly List<ArtJob> artTmp = new List<ArtJob>();

    static byte[] ToRaw(Color32[] px)
    {
        var raw = new byte[px.Length * 4];
        for (int i = 0, o = 0; i < px.Length; i++, o += 4) { var c = px[i]; raw[o] = c.r; raw[o + 1] = c.g; raw[o + 2] = c.b; raw[o + 3] = c.a; }
        return raw;
    }

    static Color32[] JobResult(ArtJob j)
    {
        if (j == null || j.task == null) return null;
        try { return j.task.Result; } // waits if it is still being built
        catch (System.Exception e) { Debug.LogWarning("art job failed: " + e.Message); return null; }
    }

    /// <summary>The texture of a piece of art: from memory, from disk or built now.</summary>
    static Texture2D ArtTexture(ArtKind k, int a, int b, int c)
    {
        string key = ArtName(k, a, b, c);
        if (artTex.TryGetValue(key, out var t) && t != null) return t;
        int S = ArtSize(k);
        byte[] raw = ArtDisk.Read(key, S * S * 4);
        if (raw == null)
        {
            artJobs.TryGetValue(key, out var job);
            var px = JobResult(job);
            if (px == null)
            {
                if (k >= ArtKind.PilotIcon) LoadPilot();
                px = BuildArt(k, a, b, c);
            }
            raw = ToRaw(px);
            ArtDisk.Write(key, raw);
        }
        t = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = key };
        t.LoadRawTextureData(raw);
        t.Apply(false, !Application.isEditor); // GPU copy only: frees the pixels in RAM
        artTex[key] = t;
        return t;
    }

    static Sprite ArtSprite(ArtKind k, int a, int b, int c)
    {
        string key = ArtName(k, a, b, c);
        if (artSprite.TryGetValue(key, out var s) && s != null) return s;
        var t = ArtTexture(k, a, b, c);
        s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100);
        artSprite[key] = s;
        return s;
    }

    /// <summary>Hands over a piece of art at once when it is ready (memory or disk), else
    /// builds it in the background and hands it over on a later frame. urgent = on screen now.
    /// Without done it only makes sure the art gets built (to disk) for later.</summary>
    static bool Request(ArtKind k, int a, int b, int c, bool urgent, System.Action<Sprite> done)
    {
        string key = ArtName(k, a, b, c);
        bool ready = artSprite.ContainsKey(key) || artTex.ContainsKey(key) || ArtDisk.Has(key);
        if (ready)
        {
            if (done != null) done(ArtSprite(k, a, b, c));
            return true;
        }
        if (!artJobs.TryGetValue(key, out var j)) { j = new ArtJob { k = k, a = a, b = b, c = c, key = key }; artJobs[key] = j; }
        j.urgent |= urgent;
        if (done != null) j.done += done;
        return false;
    }

    public static bool IconAsync(int gun, int skin, System.Action<Sprite> done) => Request(ArtKind.Gun, gun, skin, 0, true, done);
    public static bool AbilityAsync(int i, System.Action<Sprite> done) => Request(ArtKind.Ability, i, 0, 0, true, done);
    public static bool AlienIconAsync(int i, int outfit, System.Action<Sprite> done) => Request(ArtKind.PilotIcon, i, outfit, 0, true, done);

    /// <summary>Queues every icon the market, the inventory and the game will ask for, to be
    /// built in the background while the menu is up (in the order they are likely needed).</summary>
    public static void WarmUp(int charIndex, int outfit)
    {
        for (int v = 0; v < 3; v++) Request(ArtKind.PilotLive, charIndex, outfit, v, false, null);
        Request(ArtKind.PilotIcon, charIndex, outfit, 0, false, null);
        for (int i = 0; i < Guns.All.Length; i++)
        {
            Request(ArtKind.Gun, i, -1, 0, false, null);
            if (Progress.Owned(i) && Cosmetics.SkinOn(i) >= 0) Request(ArtKind.Gun, i, Cosmetics.SkinOn(i), 0, false, null);
        }
        for (int i = 0; i < Abilities.All.Length; i++) Request(ArtKind.Ability, i, 0, 0, false, null);
        for (int i = 0; i < Cosmetics.Skins.Length; i++) Request(ArtKind.Gun, 0, i, 0, false, null);
        for (int i = 0; i < Cosmetics.Outfits.Length; i++) Request(ArtKind.PilotIcon, charIndex, i, 0, false, null);
    }

    static int ArtWorkers => Mathf.Clamp(System.Environment.ProcessorCount - 1, 1, 6);

    /// <summary>Called once a frame: hands over finished art (a texture upload each, at most
    /// three a frame) and starts queued builds while cores are free, on-screen ones first.</summary>
    public static void Pump()
    {
        if (artJobs.Count == 0) return;
        artTmp.Clear();
        artTmp.AddRange(artJobs.Values);
        int busy = 0, handed = 0;
        foreach (var j in artTmp)
        {
            bool ready = artTex.ContainsKey(j.key) || (j.task != null && j.task.IsCompleted);
            if (ready && handed < 3) { handed++; Finish(j); continue; }
            if (j.task != null && !j.task.IsCompleted) busy++;
        }
        for (int pass = 0; pass < 2 && busy < ArtWorkers; pass++)
            foreach (var j in artTmp)
            {
                if (busy >= ArtWorkers) break;
                if (j.task != null || j.urgent != (pass == 0) || !artJobs.ContainsKey(j.key)) continue;
                if (j.k >= ArtKind.PilotIcon) LoadPilot(); // Resources: main thread only
                ArtKind k = j.k; int a = j.a, b = j.b, c = j.c;
                try
                {
                    j.task = Task.Run(() =>
                    {
                        oneCore = true; // whole images side by side, one core each
                        try { return BuildArt(k, a, b, c); }
                        finally { oneCore = false; }
                    });
                }
                catch (System.Exception) { ArtTexture(k, a, b, c); } // no threads: build it here
                busy++;
            }
    }

    static void Finish(ArtJob j)
    {
        if (j.done == null && j.k != ArtKind.PilotLive && !artTex.ContainsKey(j.key) && ArtDisk.Enabled)
        {
            // nobody is waiting: keep it on disk only, it costs no memory until it is shown
            var px = JobResult(j);
            if (px != null) ArtDisk.Write(j.key, ToRaw(px));
            artJobs.Remove(j.key);
            return;
        }
        Sprite s = j.done != null ? ArtSprite(j.k, j.a, j.b, j.c) : null;
        if (s == null) ArtTexture(j.k, j.a, j.b, j.c);
        artJobs.Remove(j.key);
        j.done?.Invoke(s);
    }

    // ------------------------------------------------------------------ all cores
    [System.ThreadStatic] static bool oneCore;

    class RowsJob
    {
        public int n, next = -1, done;
        public System.Action<int> row;
        public System.Exception error;
        public readonly ManualResetEventSlim finished = new ManualResetEventSlim(false);
    }

    /// <summary>Runs row(y) for every y in 0..n-1, spread over all cores (the calling thread
    /// works too, so it never waits on a busy pool).</summary>
    static void Rows(int n, System.Action<int> row)
    {
        int helpers = oneCore ? 0 : Mathf.Min(System.Environment.ProcessorCount - 1, 7);
        if (helpers <= 0 || n < 8)
        {
            for (int y = 0; y < n; y++) row(y);
            return;
        }
        var job = new RowsJob { n = n, row = row };
        try { for (int h = 0; h < helpers; h++) ThreadPool.QueueUserWorkItem(RowsWork, job); }
        catch (System.Exception) { } // no pool: this thread does every row itself
        RowsWork(job);
        job.finished.Wait();
        if (job.error != null) throw job.error;
    }

    static void RowsWork(object o)
    {
        var job = (RowsJob)o;
        int y;
        while ((y = Interlocked.Increment(ref job.next)) < job.n)
        {
            try { job.row(y); }
            catch (System.Exception e) { job.error = e; }
            if (Interlocked.Increment(ref job.done) == job.n) job.finished.Set();
        }
    }

    // ------------------------------------------------------------------ disk cache
    static class ArtDisk
    {
        static string dir;
        static bool init, off;

        public static bool Enabled { get { if (!init) Init(); return !off; } }

        static void Init()
        {
            init = true;
            // the editor always builds fresh art; a new game build starts a new cache
            if (Application.isEditor) { off = true; return; }
            try
            {
                dir = System.IO.Path.Combine(Application.persistentDataPath, "art");
                string ver = Application.version + "|" + Application.buildGUID;
                string vf = System.IO.Path.Combine(dir, "version.txt");
                if (!System.IO.Directory.Exists(dir) || !System.IO.File.Exists(vf) || System.IO.File.ReadAllText(vf) != ver)
                {
                    if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
                    System.IO.Directory.CreateDirectory(dir);
                    System.IO.File.WriteAllText(vf, ver);
                }
            }
            catch { off = true; }
        }

        static string PathOf(string key) => System.IO.Path.Combine(dir, key + ".raw");

        static readonly HashSet<string> known = new HashSet<string>(); // main thread only

        public static bool Has(string key)
        {
            if (!Enabled) return false;
            if (known.Contains(key)) return true;
            if (!System.IO.File.Exists(PathOf(key))) return false;
            known.Add(key);
            return true;
        }

        public static byte[] Read(string key, int size)
        {
            if (!Enabled) return null;
            try
            {
                string p = PathOf(key);
                if (!System.IO.File.Exists(p)) return null;
                var b = System.IO.File.ReadAllBytes(p);
                return b.Length == size ? b : null;
            }
            catch { return null; }
        }

        /// <summary>Saves in the background (written to a temp file, then renamed, so a half
        /// written file is never read).</summary>
        public static void Write(string key, byte[] raw)
        {
            if (!Enabled || raw == null) return;
            string p = PathOf(key);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string tmp = p + "." + Thread.CurrentThread.ManagedThreadId + ".tmp";
                    System.IO.File.WriteAllBytes(tmp, raw);
                    if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
                    System.IO.File.Move(tmp, p);
                }
                catch { }
            });
        }
    }
}
