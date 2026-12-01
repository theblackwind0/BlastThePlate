using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Batch-mode check of the 20 metal molds: outline, offsets and triangulation, plus a
/// contact sheet PNG. Run with -executeMethod ShapeTest.Run -shapeOut &lt;png path&gt;.</summary>
public static class ShapeTest
{
    static float TriArea(IList<Vector2> p, List<int> t)
    {
        float a = 0;
        for (int i = 0; i + 2 < t.Count; i += 3)
        {
            Vector2 A = p[t[i]], B = p[t[i + 1]], C = p[t[i + 2]];
            a += ((B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x)) * 0.5f;
        }
        return a;
    }

    public static void Run()
    {
        string outPath = "ShapeTest.png";
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-shapeOut") outPath = args[i + 1];

        const int cell = 220, cols = 5, rows = 4;
        var tex = new Texture2D(cell * cols, cell * rows, TextureFormat.RGBA32, false);
        var px = new Color32[tex.width * tex.height];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(30, 34, 52, 255);
        bool allOk = true;

        for (int s = 0; s < MetalShapes.Count; s++)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var mold = new Mold(new MoldSpec((MetalShape)s, 3, 7));
            float tBuild = sw.ElapsedMilliseconds;
            var o = mold.Outline;
            var strict = mold.Grown(0.12f / 0.9f);
            var loose = mold.Grown(0.32f / 0.9f);
            var trace = mold.Grown((0.06f + 0.112f) / 0.9f);
            sw.Restart();
            var rim = PolyUtil.Offset(strict, 0.1f);
            var outer = PolyUtil.Offset(PolyUtil.Hull(rim), 0.155f);
            var band = PolyUtil.Bridge(outer, strict);
            var bandTris = PolyUtil.EarClip(band);
            var floorTris = PolyUtil.EarClip(strict);
            float tTri = sw.ElapsedMilliseconds;
            float aOuter = Geo.Area(outer), aHole = Geo.Area(strict);
            float aBand = TriArea(band, bandTris), aFloor = TriArea(strict, floorTris);
            float maxR = 0; foreach (var p in o) maxR = Mathf.Max(maxR, p.magnitude);
            bool ok = o.Count >= 3 && Mathf.Abs(aBand - (aOuter - aHole)) < 0.02f * aOuter && Mathf.Abs(aFloor - aHole) < 0.02f * aHole
                      && Geo.Inside(outer, Vector2.zero);
            allOk &= ok;
            Debug.Log($"SHAPE {(MetalShape)s}: pts={o.Count} strict={strict.Count} loose={loose.Count} trace={trace.Count} area={mold.Area:0.00} maxR={maxR:0.00} " +
                      $"band={aBand:0.000}/{aOuter - aHole:0.000} floor={aFloor:0.000}/{aHole:0.000} build={tBuild}ms tri={tTri}ms {(ok ? "OK" : "FAIL")}");

            // draw: loose band (orange), strict (white-ish), shape (blue)
            int cx = (s % cols) * cell + cell / 2, cy = (rows - 1 - s / cols) * cell + cell / 2;
            float k = cell / 4.4f;
            for (int y = -cell / 2; y < cell / 2; y++)
            for (int x = -cell / 2; x < cell / 2; x++)
            {
                var p = new Vector2(x / k, y / k);
                Color32 c;
                if (Geo.Inside(o, p)) c = new Color32(95, 200, 245, 255);
                else if (Geo.Inside(strict, p)) c = new Color32(200, 220, 235, 255);
                else if (Geo.Inside(loose, p)) c = new Color32(120, 90, 60, 255);
                else if (Geo.Inside(outer, p)) c = new Color32(48, 54, 80, 255);
                else continue;
                px[(cy + y) * tex.width + (cx + x)] = c;
            }
            foreach (var p in trace)
            {
                int x = cx + Mathf.RoundToInt(p.x * k), y = cy + Mathf.RoundToInt(p.y * k);
                if (x >= 0 && y >= 0 && x < tex.width && y < tex.height) px[y * tex.width + x] = new Color32(90, 255, 120, 255);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Debug.Log("SHAPETEST " + (allOk ? "ALL OK" : "SOME FAILED") + " -> " + outPath);
        if (Application.isBatchMode) EditorApplication.Exit(allOk ? 0 : 1);
    }
}
