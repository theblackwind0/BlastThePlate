using System.Collections.Generic;
using UnityEngine;

/// <summary>The 20 real-world metal objects used as holes (molds) in both modes.</summary>
public enum MetalShape
{
    BottleCap, CanLid, Funnel, Shovel, Flange, Badge, Medal, Sprocket, SawBlade, Axe,
    WingNut, Spatula, Pickaxe, Hammer, Sword, Horseshoe, Scissors, Hook, Anchor, Scroll
}

public struct MoldSpec
{
    public MetalShape shape;
    public int variant;
    public int seed;
    public MoldSpec(MetalShape s, int v, int sd) { shape = s; variant = v; seed = sd; }
}

/// <summary>Builds metal-object outlines from signed distance primitives. The outline is
/// extracted with marching squares, so any silhouette works (U, J, S, scissors...), not only
/// star-shaped ones. Grown (offset) outlines come from the same distance field, which keeps
/// tolerance bands, the craft beam path and the plate hole correct for concave shapes.
/// Inner holes (rings, eyes) are always filled: only the outer boundary is kept.</summary>
public static class MetalShapes
{
    public const int Count = 20;

    // first level each shape appears in (index = MetalShape)
    static readonly int[] BlastUnlock = { 1, 1, 4, 4, 1, 5, 3, 7, 9, 10, 12, 13, 14, 15, 20, 20, 25, 25, 30, 35 };
    static readonly int[] CraftUnlock = { 1, 1, 3, 4, 1, 5, 3, 6, 8, 9, 10, 11, 12, 13, 16, 16, 20, 20, 24, 28 };

    public static int UnlockLevel(MetalShape s, bool craft) => (craft ? CraftUnlock : BlastUnlock)[(int)s];

    /// <summary>Picks a shape for the level: every unlocked shape can come, the newest ones
    /// are more likely, and the same shape never comes twice in a row.</summary>
    public static MoldSpec Pick(int level, bool craft, MetalShape? last)
    {
        var pool = new List<MetalShape>();
        var w = new List<float>();
        float total = 0f;
        for (int i = 0; i < Count; i++)
        {
            int u = UnlockLevel((MetalShape)i, craft);
            if (u > level) continue;
            if (last.HasValue && (int)last.Value == i) continue;
            float weight = 1f + 2.5f * u / Mathf.Max(1f, level);
            pool.Add((MetalShape)i); w.Add(weight); total += weight;
        }
        if (pool.Count == 0) { pool.Add(MetalShape.BottleCap); w.Add(1); total = 1; }
        float r = Random.value * total;
        var s = pool[pool.Count - 1];
        for (int i = 0; i < pool.Count; i++) { r -= w[i]; if (r <= 0f) { s = pool[i]; break; } }
        return new MoldSpec(s, Random.Range(0, 1000), Random.Range(0, 100000));
    }

    // ------------------------------------------------------------------ distance field

    public class Sdf
    {
        readonly List<System.Func<Vector2, float>> add = new List<System.Func<Vector2, float>>();
        readonly List<System.Func<Vector2, float>> sub = new List<System.Func<Vector2, float>>();

        public float Eval(Vector2 p)
        {
            float d = 1e9f;
            for (int i = 0; i < add.Count; i++) d = Mathf.Min(d, add[i](p));
            for (int i = 0; i < sub.Count; i++) d = Mathf.Max(d, -sub[i](p));
            return d;
        }

        public void Circle(Vector2 c, float r, bool cut = false) => (cut ? sub : add).Add(p => (p - c).magnitude - r);

        public void Seg(Vector2 a, Vector2 b, float r) => add.Add(p => SegDist(p, a, b) - r);

        public void Box(Vector2 c, Vector2 h, float round = 0f)
        {
            add.Add(p =>
            {
                Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - h + new Vector2(round, round);
                return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - round;
            });
        }

        public void Poly(List<Vector2> pts)
        {
            var arr = pts.ToArray();
            add.Add(p =>
            {
                float d = float.MaxValue;
                for (int i = 0, j = arr.Length - 1; i < arr.Length; j = i++) d = Mathf.Min(d, SegDist(p, arr[j], arr[i]));
                return Geo.Inside(arr, p) ? -d : d;
            });
        }

        /// <summary>Thick circular arc from angle a0 counter-clockwise to a1 (degrees), half thickness t.</summary>
        public void Arc(Vector2 c, float R, float a0, float a1, float t)
        {
            Vector2 e0 = c + Dir(a0 * Mathf.Deg2Rad) * R, e1 = c + Dir(a1 * Mathf.Deg2Rad) * R;
            add.Add(p =>
            {
                Vector2 q = p - c;
                float ang = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg;
                while (ang < a0) ang += 360f;
                while (ang >= a0 + 360f) ang -= 360f;
                if (ang <= a1) return Mathf.Abs(q.magnitude - R) - t;
                return Mathf.Min((p - e0).magnitude, (p - e1).magnitude) - t;
            });
        }
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
        return (p - (a + ab * t)).magnitude;
    }

    static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

    static Vector2 V(float x, float y) => new Vector2(x, y);

    /// <summary>Raw (un-normalised) distance field of a shape, roughly inside [-1.4, 1.4].</summary>
    public static Sdf Build(MoldSpec s)
    {
        var f = new Sdf();
        var rnd = new System.Random(s.seed);
        System.Func<float, float> J = x => x * (1f + ((float)rnd.NextDouble() - 0.5f) * 0.12f);
        int v = Mathf.Abs(s.variant);
        switch (s.shape)
        {
            case MetalShape.BottleCap:
            {
                int n = 18 + v % 9;
                f.Circle(Vector2.zero, 0.78f);
                for (int i = 0; i < n; i++) f.Circle(Dir(Mathf.PI * 2f * i / n) * 0.8f, 0.095f);
                break;
            }
            case MetalShape.CanLid:
                f.Circle(V(0, -0.18f), 0.74f);
                f.Box(V(0, 0.68f), V(J(0.22f), 0.2f), 0.1f);
                f.Box(V(0, 0.5f), V(0.1f, 0.12f));
                break;
            case MetalShape.Funnel:
            {
                float top = J(0.85f);
                f.Poly(new List<Vector2> { V(-top, 0.85f), V(-0.17f, -0.05f), V(0.17f, -0.05f), V(top, 0.85f) });
                f.Box(V(0, 0.86f), V(top + 0.07f, 0.07f), 0.03f);
                f.Box(V(0, -0.5f), V(0.15f, 0.5f), 0.02f);
                break;
            }
            case MetalShape.Shovel:
            {
                var pts = new List<Vector2>();
                float w0 = J(0.7f);
                const int steps = 12;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    pts.Add(V(w0 * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(t, 2.4f))), 0.35f - 1.35f * t));
                }
                for (int i = steps - 1; i >= 0; i--)
                {
                    float t = (float)i / steps;
                    pts.Add(V(-w0 * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(t, 2.4f))), 0.35f - 1.35f * t));
                }
                f.Poly(pts);
                f.Box(V(0, 0.72f), V(0.13f, 0.4f), 0.03f);
                break;
            }
            case MetalShape.Flange:
            {
                int n = 4 + v % 5;
                f.Circle(Vector2.zero, 0.85f);
                for (int i = 0; i < n; i++) f.Circle(Dir(Mathf.PI * 2f * (i + 0.5f) / n) * 0.86f, 0.15f, true);
                break;
            }
            case MetalShape.Badge:
            {
                int n = 5 + v % 3;
                var pts = new List<Vector2>();
                for (int i = 0; i < n * 2; i++)
                    pts.Add(Dir(Mathf.PI * 0.5f + Mathf.PI * i / n) * (i % 2 == 0 ? 0.8f : 0.45f));
                f.Poly(pts);
                for (int i = 0; i < n; i++) f.Circle(Dir(Mathf.PI * 0.5f + Mathf.PI * 2f * i / n) * 0.86f, 0.12f);
                break;
            }
            case MetalShape.Medal:
                f.Circle(V(0, -0.3f), J(0.62f));
                f.Poly(new List<Vector2> { V(-0.34f, 0.95f), V(-0.17f, 0.2f), V(0.17f, 0.2f), V(0.34f, 0.95f) });
                break;
            case MetalShape.Sprocket:
            {
                int n = 12 + v % 9;
                f.Circle(Vector2.zero, 0.84f);
                for (int i = 0; i < n; i++) f.Circle(Dir(Mathf.PI * 2f * i / n) * 0.87f, 0.085f, true);
                break;
            }
            case MetalShape.SawBlade:
            {
                int n = 14 + v % 9;
                var pts = new List<Vector2>();
                float st = Mathf.PI * 2f / n;
                for (int i = 0; i < n; i++)
                {
                    float a = st * i;
                    pts.Add(Dir(a) * 0.92f);
                    pts.Add(Dir(a + st * 0.3f) * 0.84f);
                    pts.Add(Dir(a + st * 0.82f) * 0.7f);
                }
                f.Poly(pts);
                break;
            }
            case MetalShape.Axe:
            {
                var pts = new List<Vector2>();
                float R = J(1.05f);
                for (int i = 0; i <= 12; i++)
                {
                    float a = Mathf.Lerp(140f, 220f, i / 12f) * Mathf.Deg2Rad;
                    pts.Add(V(0.15f, 0) + Dir(a) * R);
                }
                pts.Add(V(-0.05f, -0.26f)); pts.Add(V(0.85f, -0.26f)); pts.Add(V(0.85f, 0.26f)); pts.Add(V(-0.05f, 0.26f));
                f.Poly(pts);
                break;
            }
            case MetalShape.WingNut:
                f.Box(V(0, -0.25f), V(0.32f, 0.3f), 0.08f);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    f.Circle(V(0.6f * sgn, 0.32f), J(0.34f));
                    f.Seg(V(0.15f * sgn, -0.1f), V(0.55f * sgn, 0.28f), 0.2f);
                }
                break;
            case MetalShape.Spatula:
                f.Box(V(0, 0.5f), V(J(0.42f), 0.45f), 0.07f);
                f.Poly(new List<Vector2> { V(-0.2f, 0.08f), V(-0.09f, -0.12f), V(0.09f, -0.12f), V(0.2f, 0.08f) });
                f.Box(V(0, -0.58f), V(0.09f, 0.6f), 0.04f);
                break;
            case MetalShape.Pickaxe:
            {
                var pts = new List<Vector2>();
                const int steps = 14;
                for (int i = 0; i <= steps; i++)
                {
                    float x = Mathf.Lerp(-1.15f, 1.15f, (float)i / steps);
                    pts.Add(V(x, 0.42f - 0.48f * x * x));
                }
                for (int i = steps - 1; i > 0; i--)
                {
                    float x = Mathf.Lerp(-1.15f, 1.15f, (float)i / steps);
                    pts.Add(V(x, 0.18f - 0.3f * x * x));
                }
                f.Poly(pts);
                f.Box(V(0, 0.12f), V(0.17f, 0.32f), 0.04f);
                f.Box(V(0, -0.35f), V(0.12f, 0.45f), 0.03f);
                break;
            }
            case MetalShape.Hammer:
                f.Poly(new List<Vector2> { V(-0.6f, 0.98f), V(-0.6f, 0.55f), V(0.35f, 0.55f), V(0.62f, 0.62f), V(0.62f, 0.86f), V(0.35f, 0.98f) });
                f.Box(V(-0.66f, 0.765f), V(0.1f, 0.25f), 0.04f);
                f.Box(V(0, -0.3f), V(0.1f, 0.9f), 0.05f);
                break;
            case MetalShape.Sword:
                f.Poly(new List<Vector2> { V(-0.13f, -0.42f), V(0.13f, -0.42f), V(0.13f, 1.1f), V(0, 1.4f), V(-0.13f, 1.1f) });
                f.Box(V(0, -0.38f), V(J(0.46f), 0.07f), 0.05f);
                f.Circle(V(-0.5f, -0.38f), 0.1f);
                f.Circle(V(0.5f, -0.38f), 0.1f);
                f.Box(V(0, -0.72f), V(0.09f, 0.3f));
                f.Circle(V(0, -1.08f), 0.13f);
                break;
            case MetalShape.Horseshoe:
                f.Arc(V(0, 0.05f), J(0.65f), -55f, 235f, 0.17f);
                break;
            case MetalShape.Scissors:
                f.Circle(Vector2.zero, 0.13f);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    f.Circle(V(0.34f * sgn, -0.8f), 0.24f);
                    f.Seg(V(0.3f * sgn, -0.58f), V(0, -0.05f), 0.08f);
                    Vector2 tip = V(-0.42f * sgn, 1.2f);
                    Vector2 d = tip.normalized, n = new Vector2(-d.y, d.x);
                    Vector2 b0 = -d * 0.1f;
                    f.Poly(new List<Vector2> { b0 + n * 0.11f, d * 0.75f + n * 0.08f, tip, d * 0.75f - n * 0.08f, b0 - n * 0.11f });
                }
                break;
            case MetalShape.Hook:
                f.Seg(V(0.38f, 0.05f), V(0.38f, 1.0f), 0.12f);
                f.Circle(V(0.38f, 1.12f), 0.19f);
                f.Arc(V(0, 0.05f), 0.38f, 160f, 360f, 0.12f);
                break;
            case MetalShape.Anchor:
                f.Circle(V(0, 1.05f), 0.17f);
                f.Box(V(0, 0.2f), V(0.09f, 0.85f));
                f.Box(V(0, 0.72f), V(J(0.42f), 0.07f), 0.03f);
                f.Arc(V(0, 0.1f), 0.72f, 200f, 340f, 0.09f);
                f.Poly(new List<Vector2> { V(-0.84f, -0.2f), V(-0.6f, -0.26f), V(-0.8f, 0.1f) });
                f.Poly(new List<Vector2> { V(0.84f, -0.2f), V(0.8f, 0.1f), V(0.6f, -0.26f) });
                break;
            default: // Scroll: an S of two arcs with round curls at the ends
                f.Arc(V(0, 0.4f), 0.4f, 0f, 270f, 0.09f);
                f.Arc(V(0, -0.4f), 0.4f, -180f, 90f, 0.09f);
                f.Circle(V(0.4f, 0.4f), 0.14f);
                f.Circle(V(-0.4f, -0.4f), 0.14f);
                break;
        }
        return f;
    }

    // ------------------------------------------------------------------ contour extraction

    /// <summary>Marching squares: the largest closed loop of the iso-line field = L,
    /// counter-clockwise, in grid world coordinates.</summary>
    public static List<Vector2> Contour(float[] v, int W, float x0, float cell, float L)
    {
        var pos = new Dictionary<int, Vector2>();
        var nb = new Dictionary<int, int[]>();
        System.Func<int, Vector2> edgePos = e =>
        {
            int h = e >> 1;
            int i = h % W, j = h / W;
            float a = v[j * W + i];
            if ((e & 1) == 0)
            {
                float b = v[j * W + i + 1];
                float t = Mathf.Clamp01((L - a) / (b - a));
                return new Vector2(x0 + (i + t) * cell, x0 + j * cell);
            }
            else
            {
                float b = v[(j + 1) * W + i];
                float t = Mathf.Clamp01((L - a) / (b - a));
                return new Vector2(x0 + i * cell, x0 + (j + t) * cell);
            }
        };
        System.Action<int, int> link = (e1, e2) =>
        {
            foreach (var e in new[] { e1, e2 })
            {
                if (!nb.ContainsKey(e)) { nb[e] = new[] { -1, -1 }; pos[e] = edgePos(e); }
            }
            var n1 = nb[e1]; if (n1[0] < 0) n1[0] = e2; else n1[1] = e2;
            var n2 = nb[e2]; if (n2[0] < 0) n2[0] = e1; else n2[1] = e1;
        };

        for (int j = 0; j < W - 1; j++)
        for (int i = 0; i < W - 1; i++)
        {
            float a = v[j * W + i], b = v[j * W + i + 1], c = v[(j + 1) * W + i + 1], d = v[(j + 1) * W + i];
            int cs = (a < L ? 1 : 0) | (b < L ? 2 : 0) | (c < L ? 4 : 0) | (d < L ? 8 : 0);
            if (cs == 0 || cs == 15) continue;
            int eB = (j * W + i) * 2, eT = ((j + 1) * W + i) * 2, eL = (j * W + i) * 2 + 1, eR = (j * W + i + 1) * 2 + 1;
            bool centerIn = (a + b + c + d) * 0.25f < L;
            switch (cs)
            {
                case 1: case 14: link(eL, eB); break;
                case 2: case 13: link(eB, eR); break;
                case 3: case 12: link(eL, eR); break;
                case 4: case 11: link(eR, eT); break;
                case 6: case 9: link(eB, eT); break;
                case 7: case 8: link(eL, eT); break;
                case 5:
                    if (centerIn) { link(eB, eR); link(eT, eL); } else { link(eL, eB); link(eR, eT); }
                    break;
                case 10:
                    if (centerIn) { link(eL, eB); link(eR, eT); } else { link(eB, eR); link(eT, eL); }
                    break;
            }
        }

        var visited = new HashSet<int>();
        List<Vector2> best = null;
        float bestArea = 0f;
        foreach (var start in nb.Keys)
        {
            if (visited.Contains(start)) continue;
            var loop = new List<Vector2>();
            int prev = -1, cur = start;
            bool closed = false;
            for (int guard = 0; guard < 200000; guard++)
            {
                visited.Add(cur);
                loop.Add(pos[cur]);
                var n = nb[cur];
                int next = n[0] != prev ? n[0] : n[1];
                if (next < 0) break;
                if (next == start) { closed = true; break; }
                if (visited.Contains(next)) break;
                prev = cur; cur = next;
            }
            if (!closed || loop.Count < 3) continue;
            float ar = Mathf.Abs(Geo.Area(loop));
            if (ar > bestArea) { bestArea = ar; best = loop; }
        }
        if (best == null) return new List<Vector2>();
        if (Geo.Area(best) < 0) best.Reverse();
        return best;
    }

    /// <summary>Douglas–Peucker simplification of a closed polygon.</summary>
    public static List<Vector2> Simplify(List<Vector2> p, float tol)
    {
        int n = p.Count;
        if (n < 12) return p;
        int far = 0; float fd = 0;
        for (int i = 1; i < n; i++) { float d = (p[i] - p[0]).sqrMagnitude; if (d > fd) { fd = d; far = i; } }
        var keep = new bool[n];
        keep[0] = keep[far] = true;
        Dp(p, 0, far, tol, keep);
        Dp(p, far, n, tol, keep);
        var r = new List<Vector2>();
        for (int i = 0; i < n; i++) if (keep[i]) r.Add(p[i]);
        return r;
    }

    static void Dp(List<Vector2> p, int a, int b, float tol, bool[] keep)
    {
        if (b - a < 2) return;
        Vector2 A = p[a % p.Count], B = p[b % p.Count];
        int idx = -1; float md = tol;
        for (int i = a + 1; i < b; i++)
        {
            float d = SegDist(p[i % p.Count], A, B);
            if (d > md) { md = d; idx = i; }
        }
        if (idx < 0) return;
        keep[idx % p.Count] = true;
        Dp(p, a, idx, tol, keep);
        Dp(p, idx, b, tol, keep);
    }
}

/// <summary>One mold: the metal object's outline normalised for the game, plus outward
/// offsets of it (cached) taken from the same sampled distance field.</summary>
public class Mold
{
    public const float TargetArea = 2.4f, MaxRadius = 1.55f;
    const float Box = 2.2f;
    const int W = 161;

    public readonly MoldSpec spec;
    public readonly List<Vector2> Outline;
    public readonly float Area;
    public readonly float Scale; // raw units -> local units
    readonly float[] field = new float[W * W];
    readonly Vector2 center;
    readonly float cell;
    readonly Dictionary<int, List<Vector2>> cache = new Dictionary<int, List<Vector2>>();

    public Mold(MoldSpec s)
    {
        spec = s;
        var sdf = MetalShapes.Build(s);
        cell = Box * 2f / (W - 1);
        // Coarse pass first: the field changes by at most the distance moved (1-Lipschitz),
        // so fine samples are only computed where a contour (levels 0..0.8) can pass nearby.
        const int st = 4;
        int cw = (W - 1) / st + 1;
        var coarse = new float[cw * cw];
        for (int j = 0; j < cw; j++)
        for (int i = 0; i < cw; i++)
            coarse[j * cw + i] = sdf.Eval(new Vector2(-Box + i * st * cell, -Box + j * st * cell));
        float reach = cell * st * 0.75f;
        for (int j = 0; j < W; j++)
        for (int i = 0; i < W; i++)
        {
            int ci = Mathf.Min(cw - 1, (i + st / 2) / st), cj = Mathf.Min(cw - 1, (j + st / 2) / st);
            float dc = coarse[cj * cw + ci];
            field[j * W + i] = dc - reach > 0.85f || dc + reach < -0.05f
                ? dc
                : sdf.Eval(new Vector2(-Box + i * cell, -Box + j * cell));
        }

        var raw = MetalShapes.Contour(field, W, -Box, cell, 0f);
        // centroid of the filled outline
        float a = 0; Vector2 c = Vector2.zero;
        for (int i = 0, j = raw.Count - 1; i < raw.Count; j = i++)
        {
            float cr = raw[j].x * raw[i].y - raw[i].x * raw[j].y;
            a += cr; c += (raw[j] + raw[i]) * cr;
        }
        a *= 0.5f;
        center = Mathf.Abs(a) > 1e-5f ? c / (6f * a) : Vector2.zero;
        float maxR = 0.01f;
        foreach (var p in raw) maxR = Mathf.Max(maxR, (p - center).magnitude);
        // same area as the old shapes, but long objects (sword, anchor...) must stay on screen
        Scale = Mathf.Min(Mathf.Sqrt(TargetArea / Mathf.Max(0.01f, Mathf.Abs(a))), MaxRadius / maxR);
        Outline = ToLocal(MetalShapes.Simplify(raw, 0.004f));
        Area = Mathf.Abs(Geo.Area(Outline));
    }

    List<Vector2> ToLocal(List<Vector2> raw)
    {
        var r = new List<Vector2>(raw.Count);
        foreach (var p in raw) r.Add((p - center) * Scale);
        return r;
    }

    /// <summary>The outline grown outward by g (local units).</summary>
    public List<Vector2> Grown(float g)
    {
        if (g <= 0.0005f) return Outline;
        int key = Mathf.RoundToInt(g * 500f);
        if (cache.TryGetValue(key, out var r)) return r;
        float level = Mathf.Min(key / 500f / Scale, 0.8f);
        var raw = MetalShapes.Contour(field, W, -Box, cell, level);
        r = raw.Count >= 3 ? ToLocal(MetalShapes.Simplify(raw, 0.004f)) : Outline;
        cache[key] = r;
        return r;
    }
}

/// <summary>Triangulation and outline helpers for arbitrary (concave) polygons.</summary>
public static class PolyUtil
{
    static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);

    public static List<Vector2> Hull(IList<Vector2> pts)
    {
        var p = new List<Vector2>(pts);
        p.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        if (p.Count < 3) return p;
        var h = new List<Vector2>();
        for (int i = 0; i < p.Count; i++)
        {
            while (h.Count >= 2 && Cross(h[h.Count - 2], h[h.Count - 1], p[i]) <= 0) h.RemoveAt(h.Count - 1);
            h.Add(p[i]);
        }
        int lower = h.Count + 1;
        for (int i = p.Count - 2; i >= 0; i--)
        {
            while (h.Count >= lower && Cross(h[h.Count - 2], h[h.Count - 1], p[i]) <= 0) h.RemoveAt(h.Count - 1);
            h.Add(p[i]);
        }
        h.RemoveAt(h.Count - 1);
        return h; // counter-clockwise
    }

    /// <summary>Offsets a counter-clockwise polygon outward (d &gt; 0) with clamped miters.
    /// Meant for drawing lines and rings, not for exact geometry.</summary>
    public static List<Vector2> Offset(IList<Vector2> p, float d)
    {
        int n = p.Count;
        var r = new List<Vector2>(n);
        for (int i = 0; i < n; i++)
        {
            Vector2 a = p[(i - 1 + n) % n], b = p[i], c = p[(i + 1) % n];
            Vector2 e0 = (b - a), e1 = (c - b);
            Vector2 n0 = e0.sqrMagnitude > 1e-12f ? new Vector2(e0.y, -e0.x).normalized : Vector2.zero;
            Vector2 n1 = e1.sqrMagnitude > 1e-12f ? new Vector2(e1.y, -e1.x).normalized : Vector2.zero;
            Vector2 m = (n0 + n1);
            if (m.sqrMagnitude < 1e-6f) m = n1; else m.Normalize();
            float dot = Mathf.Max(0.4f, Vector2.Dot(m, n1));
            r.Add(b + m * (d / dot));
        }
        return r;
    }

    /// <summary>Ear clipping of a counter-clockwise polygon (weakly simple polygons with
    /// bridge edges work too). Returns triangles as index triples, counter-clockwise.</summary>
    public static List<int> EarClip(IList<Vector2> p)
    {
        var tris = new List<int>();
        var idx = new List<int>();
        for (int i = 0; i < p.Count; i++) idx.Add(i);
        int guard = 0;
        while (idx.Count > 3 && guard++ < 100000)
        {
            bool clipped = false;
            int m = idx.Count;
            for (int k = 0; k < m; k++)
            {
                int i0 = idx[(k - 1 + m) % m], i1 = idx[k], i2 = idx[(k + 1) % m];
                Vector2 a = p[i0], b = p[i1], c = p[i2];
                if (Cross(a, b, c) <= 1e-9f) continue;
                bool empty = true;
                for (int q = 0; q < m; q++)
                {
                    int iq = idx[q];
                    if (iq == i0 || iq == i1 || iq == i2) continue;
                    Vector2 pt = p[iq];
                    if (pt == a || pt == b || pt == c) continue;
                    if (Cross(a, b, pt) > 1e-9f && Cross(b, c, pt) > 1e-9f && Cross(c, a, pt) > 1e-9f) { empty = false; break; }
                }
                if (!empty) continue;
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
                idx.RemoveAt(k);
                clipped = true;
                break;
            }
            if (!clipped)
            {
                // degenerate leftovers (collinear runs): drop the flattest vertex
                int bestK = 0; float best = float.MaxValue;
                for (int k = 0; k < m; k++)
                {
                    float cr = Mathf.Abs(Cross(p[idx[(k - 1 + m) % m]], p[idx[k]], p[idx[(k + 1) % m]]));
                    if (cr < best) { best = cr; bestK = k; }
                }
                idx.RemoveAt(bestK);
            }
        }
        if (idx.Count == 3 && Cross(p[idx[0]], p[idx[1]], p[idx[2]]) > 0) { tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]); }
        return tris;
    }

    /// <summary>Joins a counter-clockwise outer polygon and a counter-clockwise hole inside
    /// it into one weakly simple polygon (a bridge from the hole's right-most point straight
    /// to the right), ready for EarClip.</summary>
    public static List<Vector2> Bridge(IList<Vector2> outer, IList<Vector2> hole)
    {
        int mi = 0;
        for (int i = 1; i < hole.Count; i++) if (hole[i].x > hole[mi].x) mi = i;
        Vector2 M = hole[mi];
        int edge = -1; float bestX = float.MaxValue; Vector2 I = M;
        for (int i = 0; i < outer.Count; i++)
        {
            Vector2 a = outer[i], b = outer[(i + 1) % outer.Count];
            if ((a.y > M.y) == (b.y > M.y)) continue;
            float x = a.x + (M.y - a.y) / (b.y - a.y) * (b.x - a.x);
            if (x >= M.x && x < bestX) { bestX = x; edge = i; I = new Vector2(x, M.y); }
        }
        var r = new List<Vector2>();
        if (edge < 0) { r.AddRange(outer); return r; }
        for (int i = 0; i <= edge; i++) r.Add(outer[i]);
        r.Add(I);
        // the hole runs clockwise inside the combined polygon
        for (int k = 0; k <= hole.Count; k++) r.Add(hole[((mi - k) % hole.Count + hole.Count) % hole.Count]);
        r.Add(I);
        for (int i = edge + 1; i < outer.Count; i++) r.Add(outer[i]);
        return r;
    }
}
