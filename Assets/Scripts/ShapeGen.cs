using System.Collections.Generic;
using UnityEngine;

public enum ShapeFamily { Polygon, Star, Cross, Gear, Blob, Jagged }

[System.Serializable]
public struct ShapeSpec
{
    public ShapeFamily family;
    public int corners;
    public int seed;

    public ShapeSpec(ShapeFamily f, int c, int s) { family = f; corners = c; seed = s; }
}

/// <summary>Procedural shape outlines. Every outline is star-shaped around the origin,
/// counter-clockwise, and normalised to the same area so morphing keeps the size stable.</summary>
public static class ShapeGen
{
    public const float TargetArea = 2.4f;

    public static int MinCorners(ShapeFamily f)
    {
        switch (f)
        {
            case ShapeFamily.Star: return 4;
            case ShapeFamily.Cross: return 3;
            case ShapeFamily.Gear: return 5;
            case ShapeFamily.Blob: return 5;
            case ShapeFamily.Jagged: return 9;
            default: return 3;
        }
    }

    public static int MaxCorners(ShapeFamily f)
    {
        switch (f)
        {
            case ShapeFamily.Star: return 8;
            case ShapeFamily.Cross: return 6;
            case ShapeFamily.Gear: return 10;
            case ShapeFamily.Blob: return 9;
            case ShapeFamily.Jagged: return 16;
            default: return 8;
        }
    }

    public static List<Vector2> Outline(ShapeSpec s)
    {
        var pts = new List<Vector2>();
        int n = Mathf.Clamp(s.corners, MinCorners(s.family), MaxCorners(s.family));
        float up = Mathf.PI * 0.5f;
        switch (s.family)
        {
            case ShapeFamily.Polygon:
                for (int i = 0; i < n; i++) pts.Add(Dir(up + Mathf.PI * 2f * i / n));
                break;
            case ShapeFamily.Star:
                for (int i = 0; i < n * 2; i++)
                    pts.Add(Dir(up + Mathf.PI * i / n) * (i % 2 == 0 ? 1f : 0.48f));
                break;
            case ShapeFamily.Cross:
            {
                float w = n <= 3 ? 0.34f : 0.28f;
                float half = Mathf.PI / n;
                float ri = w / Mathf.Sin(half);
                for (int i = 0; i < n; i++)
                {
                    float a = up + Mathf.PI * 2f * i / n;
                    Vector2 d = Dir(a);
                    Vector2 p = new Vector2(-d.y, d.x);
                    pts.Add(Dir(a - half) * ri);
                    pts.Add(d - p * w);
                    pts.Add(d + p * w);
                }
                break;
            }
            case ShapeFamily.Gear:
            {
                float T = Mathf.PI * 2f / n;
                for (int i = 0; i < n; i++)
                {
                    float a0 = up + T * i;
                    pts.Add(Dir(a0) * 0.74f);
                    pts.Add(Dir(a0 + T * 0.18f));
                    pts.Add(Dir(a0 + T * 0.52f));
                    pts.Add(Dir(a0 + T * 0.70f) * 0.74f);
                }
                break;
            }
            case ShapeFamily.Blob:
            {
                var rnd = new System.Random(s.seed * 31 + n * 7);
                float step = Mathf.PI * 2f / n;
                for (int i = 0; i < n; i++)
                {
                    float a = up + step * i + ((float)rnd.NextDouble() - 0.5f) * step * 0.5f;
                    float r = 0.65f + (float)rnd.NextDouble() * 0.5f;
                    pts.Add(Dir(a) * r);
                }
                break;
            }
            case ShapeFamily.Jagged:
            {
                // compact shape with a busy, irregular edge: alternating teeth of random depth
                var rnd = new System.Random(s.seed * 17 + n * 3);
                float step = Mathf.PI / n;
                for (int i = 0; i < n * 2; i++)
                {
                    float a = up + step * i + ((float)rnd.NextDouble() - 0.5f) * step * 0.35f;
                    float r = i % 2 == 0 ? 0.92f + (float)rnd.NextDouble() * 0.12f : 0.7f + (float)rnd.NextDouble() * 0.12f;
                    pts.Add(Dir(a) * r);
                }
                break;
            }
        }
        float area = Mathf.Abs(Geo.Area(pts));
        float k = Mathf.Sqrt(TargetArea / Mathf.Max(area, 0.0001f));
        for (int i = 0; i < pts.Count; i++) pts[i] *= k;
        return pts;
    }

    static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

    /// <summary>Moves every point toward the origin by a fixed radial amount.</summary>
    public static List<Vector2> Inset(IList<Vector2> pts, float amount)
    {
        var r = new List<Vector2>(pts.Count);
        foreach (var p in pts)
        {
            float m = p.magnitude;
            r.Add(m < 0.0001f ? p : p * Mathf.Max(0.05f, (m - amount) / m));
        }
        return r;
    }
}

public static class Geo
{
    public static float Area(IList<Vector2> p)
    {
        float a = 0;
        for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += p[j].x * p[i].y - p[i].x * p[j].y;
        return a * 0.5f;
    }

    public static bool Inside(IList<Vector2> poly, Vector2 pt)
    {
        bool c = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            Vector2 a = poly[i], b = poly[j];
            if (((a.y > pt.y) != (b.y > pt.y)) &&
                (pt.x < (b.x - a.x) * (pt.y - a.y) / (b.y - a.y) + a.x)) c = !c;
        }
        return c;
    }

    public static List<Vector2> Transform(IList<Vector2> pts, Vector2 pos, float rotDeg, float scale)
    {
        float r = rotDeg * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
        var o = new List<Vector2>(pts.Count);
        foreach (var p in pts)
            o.Add(pos + new Vector2(p.x * cs - p.y * sn, p.x * sn + p.y * cs) * scale);
        return o;
    }

    /// <summary>Intersection-over-union of two polygons by grid sampling. Also returns
    /// the share of shape A that lies inside B.</summary>
    public static float IoU(IList<Vector2> a, IList<Vector2> b, int res, out float aInsideB)
    {
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
        foreach (var p in a) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        foreach (var p in b) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        int inter = 0, uni = 0, inA = 0;
        Vector2 size = max - min;
        for (int y = 0; y < res; y++)
        {
            float py = min.y + size.y * (y + 0.5f) / res;
            for (int x = 0; x < res; x++)
            {
                var pt = new Vector2(min.x + size.x * (x + 0.5f) / res, py);
                bool ia = Inside(a, pt), ib = Inside(b, pt);
                if (ia) inA++;
                if (ia && ib) inter++;
                if (ia || ib) uni++;
            }
        }
        aInsideB = inA == 0 ? 0 : (float)inter / inA;
        return uni == 0 ? 0 : (float)inter / uni;
    }
}

public class MeshBuilder
{
    public readonly List<Vector3> v = new List<Vector3>();
    public readonly List<Vector3> n = new List<Vector3>();
    public readonly List<Color> c = new List<Color>();
    public readonly List<int> t = new List<int>();
    static readonly Vector3 Back = new Vector3(0, 0, -1);

    public float z; // depth used by the flat 2D helpers

    void V(Vector3 p, Vector3 nrm, Color col) { v.Add(p); n.Add(nrm); c.Add(col); }
    Vector3 P(Vector2 p) => new Vector3(p.x, p.y, z);

    public void Clear() { v.Clear(); n.Clear(); c.Clear(); t.Clear(); }

    public void Fan(IList<Vector2> pts, Vector2 center, Color cc, Color ec)
    {
        int b = v.Count;
        V(P(center), Back, cc);
        foreach (var p in pts) V(P(p), Back, ec);
        int cnt = pts.Count;
        for (int i = 0; i < cnt; i++)
        {
            t.Add(b); t.Add(b + 1 + (i + 1) % cnt); t.Add(b + 1 + i);
        }
    }

    /// <summary>Flat triangles from a point list and counter-clockwise index triples.</summary>
    public void Tris(IList<Vector2> pts, IList<int> idx, System.Func<Vector2, Color> col)
    {
        int b = v.Count;
        foreach (var p in pts) V(P(p), Back, col(p));
        for (int i = 0; i + 2 < idx.Count; i += 3)
        {
            t.Add(b + idx[i]); t.Add(b + idx[i + 2]); t.Add(b + idx[i + 1]);
        }
    }

    public void Ring(IList<Vector2> inner, IList<Vector2> outer, Color ci, Color co)
    {
        int b = v.Count, cnt = inner.Count;
        for (int i = 0; i < cnt; i++) { V(P(inner[i]), Back, ci); V(P(outer[i]), Back, co); }
        for (int i = 0; i < cnt; i++)
        {
            int i0 = b + i * 2, i1 = b + ((i + 1) % cnt) * 2;
            t.Add(i0); t.Add(i1); t.Add(i0 + 1);
            t.Add(i1); t.Add(i1 + 1); t.Add(i0 + 1);
        }
    }

    public void Quad(Vector2 min, Vector2 max, Color bottom, Color top)
    {
        Quad3(P(new Vector2(min.x, min.y)), P(new Vector2(max.x, min.y)), P(new Vector2(max.x, max.y)),
            P(new Vector2(min.x, max.y)), Back, bottom, bottom, top, top);
    }

    public void Quad3(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Vector3 nrm, Color ca, Color cb, Color cc, Color cd)
    {
        int i = v.Count;
        V(a, nrm, ca); V(b, nrm, cb); V(c2, nrm, cc); V(d, nrm, cd);
        t.Add(i); t.Add(i + 2); t.Add(i + 1);
        t.Add(i); t.Add(i + 3); t.Add(i + 2);
    }

    public void Circle(Vector2 center, float r, int seg, Color cc, Color ec)
    {
        Fan(CirclePts(center, r, seg), center, cc, ec);
    }

    public static List<Vector2> CirclePts(Vector2 center, float r, int seg)
    {
        var pts = new List<Vector2>();
        for (int i = 0; i < seg; i++)
        {
            float a = Mathf.PI * 2f * i / seg;
            pts.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }
        return pts;
    }

    /// <summary>Solid prism: front cap at z0 plus side walls back to z1 (CCW outline).</summary>
    public void Extrude(IList<Vector2> pts, Vector2 center, float z0, float z1, Color front, Color side)
    {
        float old = z;
        z = z0;
        Fan(pts, center, front, front);
        z = old;
        Walls(pts, z0, z1, side, side, false);
    }

    /// <summary>Side walls of an outline between two depths. inward=true flips the normals
    /// (used for the inside of a hole).</summary>
    public void Walls(IList<Vector2> pts, float z0, float z1, Color c0, Color c1, bool inward)
    {
        int cnt = pts.Count;
        for (int i = 0; i < cnt; i++)
        {
            Vector2 p0 = pts[i], p1 = pts[(i + 1) % cnt];
            Vector2 e = p1 - p0;
            Vector3 nrm = new Vector3(e.y, -e.x, 0).normalized;
            if (inward) nrm = -nrm;
            Quad3(new Vector3(p0.x, p0.y, z0), new Vector3(p1.x, p1.y, z0), new Vector3(p1.x, p1.y, z1),
                new Vector3(p0.x, p0.y, z1), nrm, c0, c0, c1, c1);
        }
    }

    public void Apply(Mesh m)
    {
        m.Clear();
        m.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetColors(c);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
    }
}
public class MeshObj
{
    public GameObject go;
    public Transform tr;
    public Mesh mesh;
    public MeshRenderer mr;

    public MeshObj(string name, Material mat, int order, Transform parent = null)
    {
        go = new GameObject(name);
        tr = go.transform;
        if (parent != null) tr.SetParent(parent, false);
        mesh = new Mesh { name = name };
        mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.sortingOrder = order;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }
}
