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

    static bool R(Vector2 q, float x0, float y0, float x1, float y1) => q.x >= x0 && q.x <= x1 && q.y >= y0 && q.y <= y1;

    static bool Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
        float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    public static Sprite Icon(int gunIndex)
    {
        if (icons.TryGetValue(gunIndex, out var s)) return s;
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
            // hovering base with a glowing core
            float rb = d.magnitude;
            if (rb < 0.22f) return Color.Lerp(acc, Color.white, 0.35f);
            if (rb < 0.32f) return light;
            if (rb < 0.5f) return d.y > -d.x ? mid : dark;
            return null;
        });
        icons[gunIndex] = s;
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
