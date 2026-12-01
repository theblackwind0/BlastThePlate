using System.Collections.Generic;
using UnityEngine;

/// <summary>Animated three-stop vertical gradient plus slowly drifting translucent shapes.
/// Each level gets its own palette; switching levels blends between palettes.</summary>
public class GradientBackground : MonoBehaviour
{
    public struct Palette
    {
        public Color top, mid, bottom;
        public float hue;
    }

    MeshObj quad;
    readonly List<MeshObj> decor = new List<MeshObj>();
    readonly List<Vector4> decorState = new List<Vector4>(); // x, y, rotSpeed, riseSpeed
    Palette from, to, cur;
    float blend = 1f;
    float halfW, halfH;
    Mesh m;
    readonly Color[] cols = new Color[6];

    public Palette Current => cur;

    public static Palette ForLevel(int level)
    {
        float h = Mathf.Repeat(0.58f + level * 0.137f, 1f);
        return new Palette
        {
            hue = h,
            top = Color.HSVToRGB(h, 0.55f, 0.98f),
            mid = Color.HSVToRGB(Mathf.Repeat(h + 0.07f, 1f), 0.62f, 0.82f),
            bottom = Color.HSVToRGB(Mathf.Repeat(h + 0.15f, 1f), 0.75f, 0.45f)
        };
    }

    Transform root;
    float k = 1f;

    public void Init(Material mat, float hw, float hh, Transform parent, float dist)
    {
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

        var rnd = new System.Random(7);
        for (int i = 0; i < 11; i++)
        {
            var d = new MeshObj("Decor" + i, mat, -90, root);
            var fam = (ShapeFamily)(i % 5);
            var spec = new ShapeSpec(fam, ShapeGen.MinCorners(fam) + i % 3, i);
            var mb = new MeshBuilder();
            var o = ShapeGen.Outline(spec);
            mb.Ring(ShapeGen.Inset(o, 0.12f), o, new Color(1, 1, 1, 0.10f), new Color(1, 1, 1, 0.16f));
            mb.Fan(ShapeGen.Inset(o, 0.12f), Vector2.zero, new Color(1, 1, 1, 0.02f), new Color(1, 1, 1, 0.06f));
            mb.Apply(d.mesh);
            float s = (0.35f + (float)rnd.NextDouble() * 0.9f) * k;
            d.tr.localScale = Vector3.one * s;
            decor.Add(d);
            decorState.Add(new Vector4(
                ((float)rnd.NextDouble() * 2 - 1) * halfW,
                ((float)rnd.NextDouble() * 2 - 1) * halfH,
                ((float)rnd.NextDouble() * 2 - 1) * 30f,
                (0.15f + (float)rnd.NextDouble() * 0.35f) * k));
        }
        cur = from = to = ForLevel(1);
    }

    public void SetLevel(int level, bool instant = false)
    {
        from = cur;
        to = ForLevel(level);
        blend = instant ? 1f : 0f;
        if (instant) cur = to;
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

        for (int i = 0; i < decor.Count; i++)
        {
            var s = decorState[i];
            s.y += s.w * dt;
            if (s.y > halfH + 1.5f * k) { s.y = -halfH - 1.5f * k; s.x = Random.Range(-halfW, halfW); }
            decorState[i] = s;
            decor[i].tr.localPosition = new Vector3(s.x + Mathf.Sin(t * 0.3f + i) * 0.4f * k, s.y, -1f);
            decor[i].tr.localRotation = Quaternion.Euler(0, 0, t * s.z);
        }
    }

    static Color Shift(Color c, float dh)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        return Color.HSVToRGB(Mathf.Repeat(h + dh, 1f), s, v);
    }
}
