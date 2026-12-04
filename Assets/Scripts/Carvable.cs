using System.Collections.Generic;
using UnityEngine;

/// <summary>A falling 3D piece stored as a cell mask. The front face is a textured quad
/// (alpha-clipped), the side walls are rebuilt from the mask so carving shows real depth.
/// Each cell has durability, so the ray gun heats and then removes material gradually.</summary>
public class Carvable
{
    public const int N = 96;
    public const float Depth = 0.95f;
    public readonly GameObject go;
    public readonly Transform tr;
    public float half = 2f;
    public int solid;
    public float hardness = 1f;

    readonly bool[] cells = new bool[N * N];
    readonly float[] hp = new float[N * N];
    // 0 = fits, 1 = sticks out a little (tight fit, small penalty), 2 = sticks out too far
    readonly byte[] outside = new byte[N * N];
    // Where each cell lies relative to the hole, computed once per piece (the piece always falls
    // straight onto its hole, so this never changes while it falls): 0 = inside the target
    // shape, 1 = inside the craft-protected band, 2 = inside the clean-fit band, 3 = inside the
    // tolerance band, 4 = outside. Replaces thousands of polygon tests per frame.
    readonly byte[] zone = new byte[N * N];
    readonly bool[] orig = new bool[N * N]; // material the piece started with
    public bool ZonesReady { get; private set; }
    readonly Texture2D tex;
    readonly Color32[] px = new Color32[N * N];
    readonly Mesh front, walls;
    Color fill;
    bool wallsDirty;
    // dirty rectangle of the texture (only this part is recoloured)
    int dx0 = N, dy0 = N, dx1 = -1, dy1 = -1;
    readonly MeshBuilder wb = new MeshBuilder();

    public float CellSize => half * 2f / N;
    public float SolidArea => solid * CellSize * CellSize;

    public Carvable(Material litMat, int order)
    {
        go = new GameObject("Piece");
        tr = go.transform;
        tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        front = new Mesh { name = "PieceFront" };
        go.AddComponent<MeshFilter>().sharedMesh = front;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = new Material(litMat) { mainTexture = tex };
        mr.sortingOrder = order;

        var wgo = new GameObject("PieceWalls");
        wgo.transform.SetParent(tr, false);
        walls = new Mesh { name = "PieceWalls" };
        walls.MarkDynamic();
        wgo.AddComponent<MeshFilter>().sharedMesh = walls;
        var wmr = wgo.AddComponent<MeshRenderer>();
        wmr.sharedMaterial = litMat;
        wmr.sortingOrder = order;
    }

    public void Build(List<List<Vector2>> polys, float halfExtent, Color color)
    {
        half = halfExtent;
        fill = color;
        solid = 0;
        // rasterise the material with scanlines (the zone array is reused as scratch space)
        for (int i = 0; i < zone.Length; i++) zone[i] = 1;
        foreach (var poly in polys) Stamp(poly, 0);
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            int i = y * N + x;
            bool on = zone[i] == 0;
            cells[i] = on;
            orig[i] = on;
            hp[i] = hardness = 1f;
            outside[i] = 0;
            if (on) solid++;
        }
        ZonesReady = false;
        front.Clear();
        front.vertices = new[]
        {
            new Vector3(-half, -half), new Vector3(half, -half), new Vector3(half, half), new Vector3(-half, half)
        };
        front.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        front.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        front.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        front.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        front.RecalculateBounds();
        MarkAllDirty();
        wallsDirty = true;
        Refresh();
    }

    /// <summary>Sets how much beam energy each cell needs before it breaks.</summary>
    public void SetHardness(float h)
    {
        hardness = Mathf.Max(0.1f, h);
        for (int i = 0; i < hp.Length; i++) hp[i] = hardness;
        MarkAllDirty();
    }

    public void SetColor(Color c)
    {
        fill = c;
        MarkAllDirty();
        wallsDirty = true;
    }

    void MarkAllDirty() { dx0 = 0; dy0 = 0; dx1 = N - 1; dy1 = N - 1; }

    void MarkDirty(int x, int y)
    {
        if (x < dx0) dx0 = x;
        if (x > dx1) dx1 = x;
        if (y < dy0) dy0 = y;
        if (y > dy1) dy1 = y;
    }

    public Vector2 CellCenter(int x, int y) =>
        new Vector2(-half + (x + 0.5f) * CellSize, -half + (y + 0.5f) * CellSize);

    public bool Get(int x, int y) => x >= 0 && y >= 0 && x < N && y < N && cells[y * N + x];

    bool Exposed(int x, int y) => !Get(x - 1, y) || !Get(x + 1, y) || !Get(x, y - 1) || !Get(x, y + 1);

    /// <summary>True if any solid cell lies within r of the local point.</summary>
    public bool NearSolid(Vector2 local, float r)
    {
        float cs = CellSize;
        int cx = Mathf.FloorToInt((local.x + half) / cs), cy = Mathf.FloorToInt((local.y + half) / cs);
        int rr = Mathf.CeilToInt(r / cs);
        for (int y = cy - rr; y <= cy + rr; y++)
        for (int x = cx - rr; x <= cx + rr; x++)
            if (Get(x, y) && (CellCenter(x, y) - local).sqrMagnitude <= r * r) return true;
        return false;
    }

    /// <summary>True if the local point lies on a solid cell.</summary>
    public bool SolidAt(Vector2 local)
    {
        int x = Mathf.FloorToInt((local.x + half) / CellSize), y = Mathf.FloorToInt((local.y + half) / CellSize);
        return Get(x, y);
    }

    /// <summary>Applies beam damage around a local point (linear falloff). Destroyed cell
    /// centres (local space) are appended to removed. Returns true if anything was hit.
    /// insideMul scales the damage on the target shape's cells (zones 0–1), so the shape can
    /// resist the beam while the excess around it breaks easily.</summary>
    public bool Damage(Vector2 local, float r, float amount, List<Vector2> removed, bool edgesOnly = false, float insideMul = 1f)
    {
        bool zoned = ZonesReady && insideMul != 1f;
        float cs = CellSize;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((local.x - r + half) / cs));
        int x1 = Mathf.Min(N - 1, Mathf.CeilToInt((local.x + r + half) / cs));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((local.y - r + half) / cs));
        int y1 = Mathf.Min(N - 1, Mathf.CeilToInt((local.y + r + half) / cs));
        bool hit = false;
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            int i = y * N + x;
            if (!cells[i]) continue;
            if (edgesOnly && !Exposed(x, y)) continue;
            float d = (CellCenter(x, y) - local).magnitude;
            if (d > r) continue;
            hit = true;
            hp[i] -= amount * (zoned && zone[i] <= 1 ? insideMul : 1f) * (1f - 0.6f * d / r);
            MarkDirty(x, y);
            if (hp[i] <= 0f)
            {
                cells[i] = false;
                solid--;
                wallsDirty = true;
                removed?.Add(CellCenter(x, y));
            }
        }
        return hit;
    }

    /// <summary>Craft mode: damages cells around a local point but never inside the protected
    /// polygon (the clean original shape).</summary>
    public bool DamageOutside(Vector2 local, float r, float amount, List<Vector2> removed, List<Vector2> protect)
    {
        float cs = CellSize;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((local.x - r + half) / cs));
        int x1 = Mathf.Min(N - 1, Mathf.CeilToInt((local.x + r + half) / cs));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((local.y - r + half) / cs));
        int y1 = Mathf.Min(N - 1, Mathf.CeilToInt((local.y + r + half) / cs));
        bool hit = false;
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            int i = y * N + x;
            if (!cells[i]) continue;
            Vector2 c = CellCenter(x, y);
            float d = (c - local).magnitude;
            if (d > r || (protect == null ? zone[i] <= 1 : Geo.Inside(protect, c))) continue;
            hit = true;
            hp[i] -= amount * (1f - 0.5f * d / r);
            MarkDirty(x, y);
            if (hp[i] <= 0f)
            {
                cells[i] = false;
                solid--;
                wallsDirty = true;
                removed?.Add(c);
            }
        }
        return hit;
    }

    /// <summary>Precomputes the zone of every cell (all polygons in piece-local space,
    /// nested: hole ⊂ protect ⊂ strict ⊂ loose).</summary>
    public void SetZones(List<Vector2> hole, List<Vector2> protect, List<Vector2> strict, List<Vector2> loose)
    {
        for (int i = 0; i < zone.Length; i++) zone[i] = 4;
        // nested polygons: each one overwrites the band of the one around it
        Stamp(loose, 3);
        Stamp(strict, 2);
        Stamp(protect, 1);
        Stamp(hole, 0);
        ZonesReady = true;
    }

    readonly List<float> xs = new List<float>();

    /// <summary>Scanline fill: sets zone = value for every cell centre inside the polygon
    /// (even-odd rule, same as Geo.Inside) — one pass over the edges per row.</summary>
    void Stamp(List<Vector2> poly, byte value)
    {
        float cs = CellSize;
        int n = poly.Count;
        for (int y = 0; y < N; y++)
        {
            float py = -half + (y + 0.5f) * cs;
            xs.Clear();
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > py) != (b.y > py)) xs.Add((b.x - a.x) * (py - a.y) / (b.y - a.y) + a.x);
            }
            if (xs.Count < 2) continue;
            xs.Sort();
            for (int k = 0; k + 1 < xs.Count; k += 2)
            {
                int x0 = Mathf.Max(0, Mathf.CeilToInt((xs[k] + half) / cs - 0.5f));
                int x1 = Mathf.Min(N - 1, Mathf.FloorToInt((xs[k + 1] + half) / cs - 0.5f));
                for (int x = x0; x <= x1; x++) zone[y * N + x] = value;
            }
        }
    }

    /// <summary>Number of solid cells outside the polygon (fast scanline test).</summary>
    public int CountOutside(List<Vector2> poly)
    {
        var keep = new byte[zone.Length];
        System.Array.Copy(zone, keep, zone.Length);
        for (int i = 0; i < zone.Length; i++) zone[i] = 1;
        Stamp(poly, 0);
        int c = 0;
        for (int i = 0; i < cells.Length; i++) if (cells[i] && zone[i] == 1) c++;
        System.Array.Copy(keep, zone, zone.Length);
        return c;
    }

    public int ZoneAt(Vector2 local)
    {
        int x = Mathf.FloorToInt((local.x + half) / CellSize), y = Mathf.FloorToInt((local.y + half) / CellSize);
        return x >= 0 && y >= 0 && x < N && y < N ? zone[y * N + x] : 4;
    }

    public byte ZoneOf(int x, int y) => zone[y * N + x];

    /// <summary>Same result as Evaluate, from the precomputed zones.</summary>
    public float EvaluateZones(float holeArea, bool mark, out int overStrict, out int overLoose)
    {
        int inter = 0;
        overStrict = overLoose = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            if (!cells[i]) continue;
            byte z = zone[i];
            byte o = z <= 2 ? (byte)0 : z == 3 ? (byte)1 : (byte)2;
            if (z == 0) inter++;
            if (o >= 1) overStrict++;
            if (o == 2) overLoose++;
            if (mark && outside[i] != o) { outside[i] = o; MarkDirty(i % N, i / N); }
        }
        return Mathf.Clamp01(inter * CellSize * CellSize / Mathf.Max(0.0001f, holeArea));
    }

    /// <summary>Balance test autoplayer: the nearest remaining cell of material at or beyond
    /// a zone (3 = sticking out of the hole's tolerance band).</summary>
    public bool NearestExcess(Vector2 from, int minZone, out Vector2 target)
    {
        target = from;
        float best = float.MaxValue;
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            int i = y * N + x;
            if (!cells[i] || zone[i] < minZone) continue;
            Vector2 c = CellCenter(x, y);
            float d = (c - from).sqrMagnitude;
            if (d < best) { best = d; target = c; }
        }
        return best < float.MaxValue;
    }

    /// <summary>Balance test: indices of every remaining cell at or beyond a zone.</summary>
    public void CollectExcess(int minZone, List<int> into)
    {
        into.Clear();
        for (int i = 0; i < cells.Length; i++) if (cells[i] && zone[i] >= minZone) into.Add(i);
    }

    public Vector2 CellCenterOf(int i) => CellCenter(i % N, i / N);

    public int CellIndexAt(Vector2 local)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt((local.x + half) / CellSize), 0, N - 1), y = Mathf.Clamp(Mathf.FloorToInt((local.y + half) / CellSize), 0, N - 1);
        return y * N + x;
    }

    public int CountOutsideTarget()
    {
        int n = 0;
        for (int i = 0; i < cells.Length; i++) if (cells[i] && zone[i] > 0) n++;
        return n;
    }

    /// <summary>Worker bots: the nearest cut-away excess cell (outside the tolerance band, part of
    /// the original piece, touching remaining material) to weld back.</summary>
    public bool FindRestorable(Vector2 from, out Vector2 target)
    {
        target = from;
        float best = float.MaxValue;
        for (int y = 0; y < N; y += 1)
        for (int x = 0; x < N; x++)
        {
            int i = y * N + x;
            if (cells[i] || !orig[i] || zone[i] < 3) continue;
            if (!Get(x - 1, y) && !Get(x + 1, y) && !Get(x, y - 1) && !Get(x, y + 1)) continue;
            Vector2 c = CellCenter(x, y);
            float d = (c - from).sqrMagnitude;
            if (d < best) { best = d; target = c; }
        }
        return best < float.MaxValue;
    }

    /// <summary>Welds back one cell (and its cut-away neighbours) around a local point.</summary>
    public bool Restore(Vector2 local)
    {
        int cx = Mathf.FloorToInt((local.x + half) / CellSize), cy = Mathf.FloorToInt((local.y + half) / CellSize);
        bool any = false;
        for (int y = cy - 1; y <= cy + 1; y++)
        for (int x = cx - 1; x <= cx + 1; x++)
        {
            if (x < 0 || y < 0 || x >= N || y >= N) continue;
            int i = y * N + x;
            if (cells[i] || !orig[i] || zone[i] < 3) continue;
            cells[i] = true;
            hp[i] = hardness;
            solid++;
            any = true;
            MarkDirty(x, y);
        }
        if (any) wallsDirty = true;
        return any;
    }

    /// <summary>Removes every cell whose zone is above maxZone.</summary>
    public void RemoveOutsideZone(int maxZone, List<Vector2> removed)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            if (!cells[i] || zone[i] <= maxZone) continue;
            cells[i] = false;
            solid--;
            removed?.Add(CellCenter(i % N, i / N));
        }
        MarkAllDirty();
        wallsDirty = true;
    }

    /// <summary>Fills the piece with exactly the target shape (joker ability).</summary>
    public void FillTarget()
    {
        solid = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = zone[i] == 0;
            hp[i] = hardness;
            outside[i] = 0;
            if (cells[i]) solid++;
        }
        MarkAllDirty();
        wallsDirty = true;
    }

    /// <summary>Damages exposed cells around a point, but only cells whose zone is at least
    /// minZone (the helper bot never touches the target shape or the clean band).</summary>
    public bool DamageZone(Vector2 local, float r, float amount, List<Vector2> removed, int minZone)
    {
        float cs = CellSize;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((local.x - r + half) / cs));
        int x1 = Mathf.Min(N - 1, Mathf.CeilToInt((local.x + r + half) / cs));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((local.y - r + half) / cs));
        int y1 = Mathf.Min(N - 1, Mathf.CeilToInt((local.y + r + half) / cs));
        bool hit = false;
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            int i = y * N + x;
            if (!cells[i] || zone[i] < minZone || !Exposed(x, y)) continue;
            Vector2 c = CellCenter(x, y);
            float d = (c - local).magnitude;
            if (d > r) continue;
            hit = true;
            hp[i] -= amount * (1f - 0.5f * d / r);
            MarkDirty(x, y);
            if (hp[i] <= 0f)
            {
                cells[i] = false;
                solid--;
                wallsDirty = true;
                removed?.Add(c);
            }
        }
        return hit;
    }

    readonly Queue<int> bfs = new Queue<int>();
    readonly bool[] seen = new bool[N * N];

    /// <summary>Removes every piece of material that is no longer connected to the core
    /// (cells inside the given polygon), so cut-off chunks drop away.</summary>
    public int RemoveDetached(List<Vector2> core, List<Vector2> removed)
    {
        System.Array.Clear(seen, 0, seen.Length);
        bfs.Clear();
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            int i = y * N + x;
            if (cells[i] && (core == null ? zone[i] <= 1 : Geo.Inside(core, CellCenter(x, y)))) { seen[i] = true; bfs.Enqueue(i); }
        }
        if (bfs.Count == 0) return 0;
        while (bfs.Count > 0)
        {
            int i = bfs.Dequeue();
            int x = i % N, y = i / N;
            TryVisit(x - 1, y); TryVisit(x + 1, y); TryVisit(x, y - 1); TryVisit(x, y + 1);
        }
        int count = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            if (!cells[i] || seen[i]) continue;
            cells[i] = false;
            solid--;
            count++;
            removed?.Add(CellCenter(i % N, i / N));
        }
        if (count > 0) { MarkAllDirty(); wallsDirty = true; }
        return count;
    }

    void TryVisit(int x, int y)
    {
        if (x < 0 || y < 0 || x >= N || y >= N) return;
        int i = y * N + x;
        if (!cells[i] || seen[i]) return;
        seen[i] = true;
        bfs.Enqueue(i);
    }

    /// <summary>Removes every cell for which the predicate is true (local cell centre).</summary>
    public void RemoveWhere(System.Func<Vector2, bool> pred, List<Vector2> removed)
    {
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            int i = y * N + x;
            if (!cells[i]) continue;
            Vector2 c = CellCenter(x, y);
            if (!pred(c)) continue;
            cells[i] = false;
            solid--;
            removed?.Add(c);
        }
        MarkAllDirty();
        wallsDirty = true;
    }

    static void Bounds(List<Vector2> poly, out Vector2 min, out Vector2 max)
    {
        min = new Vector2(float.MaxValue, float.MaxValue); max = -min;
        foreach (var p in poly) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
    }

    /// <summary>Checks the piece against the hole (all polygons in this piece's local space).
    /// strict = hole grown by about a cell (counts as a clean fit); loose = hole grown a bit
    /// more (a tight fit that still goes through with a penalty). Returns how much of the
    /// hole the piece fills (0..1). mark tints the cells that stick out.</summary>
    public float Evaluate(List<Vector2> hole, List<Vector2> strict, List<Vector2> loose, float holeArea, bool mark,
        out int overStrict, out int overLoose)
    {
        int inter = 0;
        overStrict = overLoose = 0;
        Bounds(loose, out var lmin, out var lmax);
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            int i = y * N + x;
            if (!cells[i]) continue;
            Vector2 c = CellCenter(x, y);
            byte o;
            // cheap bounding-box reject before the polygon tests
            if (c.x < lmin.x || c.x > lmax.x || c.y < lmin.y || c.y > lmax.y || !Geo.Inside(loose, c)) o = 2;
            else if (!Geo.Inside(strict, c)) o = 1;
            else { o = 0; if (Geo.Inside(hole, c)) inter++; }
            if (o >= 1) overStrict++;
            if (o == 2) overLoose++;
            if (mark && outside[i] != o) { outside[i] = o; MarkDirty(x, y); }
        }
        return Mathf.Clamp01(inter * CellSize * CellSize / Mathf.Max(0.0001f, holeArea));
    }

    /// <summary>Recolours the dirty part of the texture; side walls are rebuilt only when
    /// rebuildWalls is true (the caller can throttle this, it is the expensive part).</summary>
    public void Refresh(bool rebuildWalls = true)
    {
        if (dx1 >= dx0 && dy1 >= dy0)
        {
            Color32 empty = new Color32(0, 0, 0, 0);
            Color hot = new Color(1f, 0.55f, 0.15f);
            Color white = new Color(1f, 0.97f, 0.85f);
            Color red = new Color(1f, 0.22f, 0.3f), orange = new Color(1f, 0.62f, 0.15f);
            for (int y = dy0; y <= dy1; y++)
            for (int x = dx0; x <= dx1; x++)
            {
                int i = y * N + x;
                if (!cells[i]) { px[i] = empty; continue; }
                float shade = 0.94f + 0.12f * ((float)y / N) - 0.06f * ((float)x / N);
                Color c = fill * shade;
                if (outside[i] == 2) c = Color.Lerp(c, red, 0.5f);
                else if (outside[i] == 1) c = Color.Lerp(c, orange, 0.4f);
                float heat = 1f - hp[i] / hardness;
                if (heat > 0) c = Color.Lerp(c, heat > 0.6f ? white : hot, Mathf.Clamp01(heat * 1.4f));
                c.a = 1;
                px[i] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            dx0 = dy0 = N; dx1 = dy1 = -1;
        }
        if (wallsDirty && rebuildWalls)
        {
            wallsDirty = false;
            BuildWalls();
        }
    }

    void BuildWalls()
    {
        wb.Clear();
        float cs = CellSize;
        Color side = fill * 0.85f; side.a = 1;
        Color back = fill * 0.55f; back.a = 1;
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            if (!cells[y * N + x]) continue;
            float x0 = -half + x * cs, x1 = x0 + cs, y0 = -half + y * cs, y1 = y0 + cs;
            if (!Get(x, y + 1))
                wb.Quad3(new Vector3(x0, y1, 0), new Vector3(x1, y1, 0), new Vector3(x1, y1, Depth), new Vector3(x0, y1, Depth),
                    Vector3.up, side, side, back, back);
            if (!Get(x, y - 1))
                wb.Quad3(new Vector3(x0, y0, 0), new Vector3(x1, y0, 0), new Vector3(x1, y0, Depth), new Vector3(x0, y0, Depth),
                    Vector3.down, side, side, back, back);
            if (!Get(x - 1, y))
                wb.Quad3(new Vector3(x0, y0, 0), new Vector3(x0, y1, 0), new Vector3(x0, y1, Depth), new Vector3(x0, y0, Depth),
                    Vector3.left, side, side, back, back);
            if (!Get(x + 1, y))
                wb.Quad3(new Vector3(x1, y0, 0), new Vector3(x1, y1, 0), new Vector3(x1, y1, Depth), new Vector3(x1, y0, Depth),
                    Vector3.right, side, side, back, back);
        }
        wb.Apply(walls);
    }

    public void SetVisible(bool v) => go.SetActive(v);
}
