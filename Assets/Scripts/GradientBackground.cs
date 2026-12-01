using System.Collections.Generic;
using UnityEngine;

/// <summary>Animated three-stop vertical gradient plus an animated decoration layer. Every level
/// gets its own look: a palette from a hand-picked list and one of eight decoration themes
/// (floating shapes, bubbles, stars, stripes, grid, metal tools, rings, confetti). Switching
/// levels blends the colours and swaps the decoration.</summary>
public class GradientBackground : MonoBehaviour
{
    public struct Palette
    {
        public Color top, mid, bottom;
        public float hue;
    }

    enum Theme { Shapes, Bubbles, Stars, Stripes, Grid, Tools, Rings, Confetti }
    const int ThemeCount = 8;

    class Item
    {
        public MeshObj m;
        public Vector4 st;      // x, y, rotation speed, move speed
        public float phase, scale;
        public Color[] baseCols;
    }

    MeshObj quad;
    readonly List<Item> items = new List<Item>();
    Palette from, to, cur;
    float blend = 1f;
    float halfW, halfH;
    Mesh m;
    readonly Color[] cols = new Color[6];
    Material mat;
    Theme theme = (Theme)(-1);
    System.Threading.Tasks.Task<List<List<Vector2>>> toolOutlines;

    public Palette Current => cur;

    static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    // top, mid, bottom: strongly different neighbours so consecutive levels never look alike
    static readonly Color[][] Palettes =
    {
        new[] { H("#6FB8FF"), H("#5C6CF2"), H("#3B2A8C") }, // ocean blue
        new[] { H("#FF9A8B"), H("#FF6A88"), H("#7B2C6F") }, // coral sunset
        new[] { H("#7CF5C8"), H("#2FB8A8"), H("#14505E") }, // mint lagoon
        new[] { H("#FFD36E"), H("#FF8F4F"), H("#8A2E3B") }, // orange dusk
        new[] { H("#C79BFF"), H("#8656F0"), H("#2B1C6E") }, // violet
        new[] { H("#9BE15D"), H("#3FB06B"), H("#145236") }, // lime forest
        new[] { H("#FF8AD8"), H("#C451D6"), H("#4A1D6B") }, // candy
        new[] { H("#5EE7DF"), H("#4C8BF5"), H("#1E2A78") }, // aqua
        new[] { H("#FFB199"), H("#FF5E62"), H("#5C1A33") }, // fire
        new[] { H("#A1C4FD"), H("#7F7FD5"), H("#2E3168") }, // periwinkle
        new[] { H("#F6D365"), H("#C9A227"), H("#4D3A0A") }, // gold
        new[] { H("#84FAB0"), H("#8FD3F4"), H("#2F5A8A") }, // fresh
        new[] { H("#FBC2EB"), H("#A18CD1"), H("#3D2C6B") }, // lavender
        new[] { H("#2BC0E4"), H("#1E6FD9"), H("#0B1E4F") }, // deep sea
        new[] { H("#FDA085"), H("#E05A7A"), H("#3A1440") }, // berry
        new[] { H("#43E97B"), H("#28B5A0"), H("#0F3D3E") }, // emerald
    };

    public static Palette ForLevel(int level)
    {
        var p = Palettes[((level - 1) * 7 + 3) % Palettes.Length];
        Color.RGBToHSV(p[1], out float h, out _, out _);
        return new Palette { top = p[0], mid = p[1], bottom = p[2], hue = h };
    }

    static Theme ThemeFor(int level) => (Theme)((level - 1) % ThemeCount);

    Transform root;
    float k = 1f;

    public void Init(Material material, float hw, float hh, Transform parent, float dist)
    {
        mat = material;
        halfW = hw + 0.5f; halfH = hh + 0.5f;
        k = hh / 8f;
        root = new GameObject("BackgroundRoot").transform;
        root.SetParent(parent, false);
        root.localPosition = new Vector3(0, 0, dist);
        quad = new MeshObj("Background", mat, -100, root);
        quad.tr.localPosition = Vector3.zero;
        m = quad.mesh;
        m.SetVertices(new List<Vector3>
        {
            new Vector3(-halfW, -halfH), new Vector3(halfW, -halfH),
            new Vector3(-halfW, 0), new Vector3(halfW, 0),
            new Vector3(-halfW, halfH), new Vector3(halfW, halfH)
        });
        m.SetColors(cols);
        m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3, 3, 4, 5 }, 0);
        m.bounds = new Bounds(Vector3.zero, new Vector3(halfW * 2, halfH * 2, 1));

        // metal tool silhouettes for the "tools" theme are prepared on a worker thread
        toolOutlines = System.Threading.Tasks.Task.Run(() =>
        {
            var list = new List<List<Vector2>>();
            foreach (var s in new[] { MetalShape.Hook, MetalShape.Horseshoe, MetalShape.Medal, MetalShape.Flange, MetalShape.Scroll, MetalShape.Sprocket })
                list.Add(new Mold(new MoldSpec(s, 2, 5)).Outline);
            return list;
        });
        cur = from = to = ForLevel(1);
        BuildTheme(Theme.Shapes);
    }

    public void SetLevel(int level, bool instant = false)
    {
        from = cur;
        to = ForLevel(level);
        blend = instant ? 1f : 0f;
        if (instant) cur = to;
        var th = ThemeFor(level);
        if (th == Theme.Tools && !(toolOutlines != null && toolOutlines.IsCompleted && !toolOutlines.IsFaulted)) th = Theme.Shapes;
        if (th != theme) BuildTheme(th);
    }

    // ------------------------------------------------------------------ themes

    Item Add(MeshBuilder mb, float x, float y, float rot, float speed, float scale, int order = -90)
    {
        var it = new Item { m = new MeshObj("Decor", mat, order, root) };
        mb.Apply(it.m.mesh);
        it.baseCols = it.m.mesh.colors;
        it.st = new Vector4(x, y, rot, speed);
        it.scale = scale;
        it.phase = Random.Range(0f, 10f);
        it.m.tr.localScale = Vector3.one * scale;
        items.Add(it);
        return it;
    }

    float RX => Random.Range(-halfW, halfW);
    float RY => Random.Range(-halfH, halfH);

    void BuildTheme(Theme th)
    {
        foreach (var it in items) Destroy(it.m.go);
        items.Clear();
        theme = th;
        Color line = new Color(1, 1, 1, 0.16f), fillA = new Color(1, 1, 1, 0.02f), fillB = new Color(1, 1, 1, 0.06f);
        switch (th)
        {
            case Theme.Shapes:
                for (int i = 0; i < 11; i++)
                {
                    var fam = (ShapeFamily)(i % 5);
                    var o = ShapeGen.Outline(new ShapeSpec(fam, ShapeGen.MinCorners(fam) + i % 3, i));
                    var mb = new MeshBuilder();
                    mb.Ring(ShapeGen.Inset(o, 0.12f), o, new Color(1, 1, 1, 0.10f), line);
                    mb.Fan(ShapeGen.Inset(o, 0.12f), Vector2.zero, fillA, fillB);
                    Add(mb, RX, RY, Random.Range(-30f, 30f), Random.Range(0.15f, 0.5f) * k, Random.Range(0.35f, 1.25f) * k);
                }
                break;
            case Theme.Bubbles:
                for (int i = 0; i < 16; i++)
                {
                    var mb = new MeshBuilder();
                    mb.Ring(MeshBuilder.CirclePts(Vector2.zero, 0.86f, 28), MeshBuilder.CirclePts(Vector2.zero, 1f, 28), new Color(1, 1, 1, 0.08f), new Color(1, 1, 1, 0.2f));
                    mb.Fan(MeshBuilder.CirclePts(Vector2.zero, 0.86f, 28), Vector2.zero, new Color(1, 1, 1, 0.02f), new Color(1, 1, 1, 0.08f));
                    mb.Circle(new Vector2(-0.35f, 0.4f), 0.16f, 12, new Color(1, 1, 1, 0.35f), new Color(1, 1, 1, 0.05f));
                    Add(mb, RX, RY, 0f, Random.Range(0.3f, 0.8f) * k, Random.Range(0.15f, 0.8f) * k);
                }
                break;
            case Theme.Stars:
                for (int g = 0; g < 3; g++)
                {
                    var mb = new MeshBuilder();
                    for (int i = 0; i < 34; i++)
                    {
                        float r = Random.Range(0.03f, 0.09f) * k;
                        mb.Circle(new Vector2(RX, RY), r, 6, new Color(1, 1, 1, 0.85f), new Color(1, 1, 1, 0f));
                    }
                    Add(mb, 0, 0, 0f, 0f, 1f).phase = g * 2.1f;
                }
                for (int i = 0; i < 3; i++)
                {
                    // a few large soft "planets"
                    var mb = new MeshBuilder();
                    mb.Circle(Vector2.zero, 1f, 32, new Color(1, 1, 1, 0.1f), new Color(1, 1, 1, 0.02f));
                    Add(mb, RX, RY, 0f, 0.05f * k, Random.Range(0.8f, 1.6f) * k);
                }
                break;
            case Theme.Stripes:
            {
                var mb = new MeshBuilder();
                float sp = 1.6f * k, w = 0.55f * k, L = halfH * 3f;
                for (float x = -halfW * 2f; x < halfW * 2f; x += sp)
                    mb.Quad3(new Vector3(x - L, -L), new Vector3(x - L + w, -L), new Vector3(x + L + w, L), new Vector3(x + L, L), Vector3.back,
                        new Color(1, 1, 1, 0.05f), new Color(1, 1, 1, 0.05f), new Color(1, 1, 1, 0.11f), new Color(1, 1, 1, 0.11f));
                Add(mb, 0, 0, 0f, 0.35f * k, 1f).phase = sp;
                break;
            }
            case Theme.Grid:
            {
                var mb = new MeshBuilder();
                float sp = 1.1f * k, w = 0.03f * k;
                Color c = new Color(1, 1, 1, 0.1f);
                for (float x = -halfW - sp; x < halfW + sp; x += sp) mb.Quad3(new Vector3(x - w, -halfH - sp * 2), new Vector3(x + w, -halfH - sp * 2), new Vector3(x + w, halfH + sp * 2), new Vector3(x - w, halfH + sp * 2), Vector3.back, c, c, c, c);
                for (float y = -halfH - sp * 2; y < halfH + sp * 2; y += sp) mb.Quad3(new Vector3(-halfW, y - w), new Vector3(halfW, y - w), new Vector3(halfW, y + w), new Vector3(-halfW, y + w), Vector3.back, c, c, c, c);
                Add(mb, 0, 0, 0f, 0.4f * k, 1f).phase = sp;
                // glowing nodes
                for (int i = 0; i < 8; i++)
                {
                    var nb = new MeshBuilder();
                    nb.Circle(Vector2.zero, 1f, 16, new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0f));
                    Add(nb, RX, RY, 0f, 0f, 0.25f * k);
                }
                break;
            }
            case Theme.Tools:
            {
                var outlines = toolOutlines.Result;
                for (int i = 0; i < 10; i++)
                {
                    var o = outlines[i % outlines.Count];
                    var mb = new MeshBuilder();
                    mb.Ring(PolyUtil.Offset(o, -0.07f), o, new Color(1, 1, 1, 0.09f), new Color(1, 1, 1, 0.2f));
                    Add(mb, RX, RY, Random.Range(-25f, 25f), Random.Range(0.15f, 0.4f) * k, Random.Range(0.4f, 1.0f) * k);
                }
                break;
            }
            case Theme.Rings:
                for (int i = 0; i < 6; i++)
                {
                    var mb = new MeshBuilder();
                    mb.Ring(MeshBuilder.CirclePts(Vector2.zero, 0.94f, 40), MeshBuilder.CirclePts(Vector2.zero, 1f, 40), new Color(1, 1, 1, 0.25f), new Color(1, 1, 1, 0.25f));
                    var it = Add(mb, RX * 0.7f, RY * 0.7f, 0f, 0f, 0.2f * k);
                    it.phase = i / 6f;
                }
                break;
            default: // Confetti
                for (int i = 0; i < 26; i++)
                {
                    var mb = new MeshBuilder();
                    Color c = Color.HSVToRGB(Random.value, 0.45f, 1f); c.a = 0.32f;
                    mb.Quad(new Vector2(-0.5f, -0.22f), new Vector2(0.5f, 0.22f), c, c);
                    Add(mb, RX, RY, Random.Range(-160f, 160f), -Random.Range(0.4f, 1.0f) * k, Random.Range(0.2f, 0.42f) * k);
                }
                break;
        }
    }

    void Tint(Item it, float alpha)
    {
        var c = it.m.mesh.colors;
        for (int i = 0; i < c.Length; i++) { var b = it.baseCols[i]; c[i] = new Color(b.r, b.g, b.b, b.a * alpha); }
        it.m.mesh.colors = c;
    }

    void Update()
    {
        if (m == null) return;
        float dt = Time.unscaledDeltaTime;
        if (blend < 1f)
        {
            blend = Mathf.Min(1f, blend + dt / 1.4f);
            float e = blend * blend * (3 - 2 * blend);
            cur.top = Color.Lerp(from.top, to.top, e);
            cur.mid = Color.Lerp(from.mid, to.mid, e);
            cur.bottom = Color.Lerp(from.bottom, to.bottom, e);
            cur.hue = to.hue;
        }
        float t = Time.unscaledTime;
        // animated breathing of the gradient stops
        Color top = Shift(cur.top, 0.035f * Mathf.Sin(t * 0.5f));
        Color mid = Shift(cur.mid, 0.045f * Mathf.Sin(t * 0.37f + 1.3f));
        Color bot = Shift(cur.bottom, 0.03f * Mathf.Sin(t * 0.29f + 2.1f));
        float wobble = Mathf.Sin(t * 0.8f) * 0.12f;
        cols[0] = bot; cols[1] = Color.Lerp(bot, mid, 0.25f + wobble);
        cols[2] = mid; cols[3] = Color.Lerp(mid, top, 0.2f - wobble);
        cols[4] = Color.Lerp(top, mid, 0.15f + wobble); cols[5] = top;
        m.SetColors(cols);

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            var s = it.st;
            switch (theme)
            {
                case Theme.Stars:
                    if (it.scale == 1f) { Tint(it, 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 0.9f + it.phase))); continue; }
                    s.y += s.w * dt;
                    break;
                case Theme.Stripes:
                    s.x = Mathf.Repeat(t * s.w, it.phase);
                    break;
                case Theme.Grid:
                    if (it.scale == 1f) { s.y = -Mathf.Repeat(t * s.w, it.phase); break; }
                    Tint(it, 0.3f + 0.7f * Mathf.Abs(Mathf.Sin(t * 1.3f + it.phase)));
                    break;
                case Theme.Rings:
                {
                    float p = Mathf.Repeat(t * 0.12f + it.phase, 1f);
                    if (p < 0.02f && it.st.z == 0f) { s.x = RX * 0.7f; s.y = RY * 0.7f; s.z = 1f; }
                    if (p > 0.5f) s.z = 0f;
                    it.m.tr.localScale = Vector3.one * Mathf.Lerp(0.2f, 4.5f, p) * k;
                    Tint(it, 1f - p);
                    break;
                }
                default:
                    s.y += s.w * dt;
                    break;
            }
            float wrap = 1.5f * k + it.scale;
            if (s.y > halfH + wrap) { s.y = -halfH - wrap; s.x = RX; }
            if (s.y < -halfH - wrap) { s.y = halfH + wrap; s.x = RX; }
            it.st = s;
            float sway = theme == Theme.Bubbles || theme == Theme.Shapes || theme == Theme.Tools ? Mathf.Sin(t * 0.3f + i) * 0.4f * k : 0f;
            it.m.tr.localPosition = new Vector3(s.x + sway, s.y, -1f);
            if (theme != Theme.Rings && theme != Theme.Stripes && theme != Theme.Grid) it.m.tr.localRotation = Quaternion.Euler(0, 0, t * s.z);
        }
    }

    static Color Shift(Color c, float dh)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        return Color.HSVToRGB(Mathf.Repeat(h + dh, 1f), s, v);
    }
}
