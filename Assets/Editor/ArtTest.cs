using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Batch-mode contact sheet of the procedural art: alien pilots, gun skins and gun
/// icons. Run with -executeMethod ArtTest.Run -artOut &lt;png path&gt;.</summary>
public static class ArtTest
{
    static void Blit(Texture2D dst, Texture2D src, int ox, int oy, int size)
    {
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Color c = src.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size);
            Color b = dst.GetPixel(ox + x, oy + y);
            dst.SetPixel(ox + x, oy + y, Color.Lerp(b, new Color(c.r, c.g, c.b, 1f), c.a));
        }
    }

    public static void Run()
    {
        string outPath = "ArtTest.png";
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-artOut") outPath = args[i + 1];
        const int S = 180;
        int cols = 12, rows = 5;
        var sheet = new Texture2D(S * cols, S * rows, TextureFormat.RGBA32, false);
        var px = new Color[sheet.width * sheet.height];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0.16f, 0.17f, 0.26f);
        sheet.SetPixels(px);
        // row 0: pilots, row 1: skin icons, row 2: gun icons with skins, row 3: plain gun icons
        for (int i = 0; i < Cosmetics.Chars.Length; i++) Blit(sheet, GunArt.AlienIcon(i).texture, i * S + 10, 4 * S + 10, S - 20);
        for (int i = 0; i < Cosmetics.Outfits.Length; i++) Blit(sheet, GunArt.AlienIcon(i % Cosmetics.Chars.Length, i).texture, i * S + 10, 3 * S + 10, S - 20);
        for (int i = 0; i < Cosmetics.Skins.Length; i++) Blit(sheet, GunArt.SkinIcon(i).texture, i * S + 10, 2 * S + 10, S - 20);
        for (int i = 0; i < 8; i++) Blit(sheet, GunArt.Icon(1 + i * 2, i).texture, i * S + 10, 1 * S + 10, S - 20);
        for (int i = 0; i < 8; i++) Blit(sheet, GunArt.Icon(11 + i).texture, i * S + 10, 10, S - 20);
        sheet.Apply();
        File.WriteAllBytes(outPath, sheet.EncodeToPNG());
        Debug.Log("ARTTEST -> " + outPath);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    /// <summary>Every gun skin: its market icon over the full texture that wraps the gun in game
    /// (-executeMethod ArtTest.Skins -artOut &lt;png&gt;).</summary>
    public static void Skins()
    {
        string outPath = "Skins.png";
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-artOut") outPath = args[i + 1];
        const int S = 200;
        int n = Cosmetics.Skins.Length, cols = 8, rows = (n + cols - 1) / cols;
        var sheet = new Texture2D(S * cols, S * 3 * rows, TextureFormat.RGBA32, false);
        var px = new Color[sheet.width * sheet.height];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0.16f, 0.17f, 0.26f);
        sheet.SetPixels(px);
        for (int i = 0; i < n; i++)
        {
            int cx = (i % cols) * S, cy = (rows - 1 - i / cols) * S * 3;
            Blit(sheet, GunArt.SkinIcon(i).texture, cx + 6, cy + 2 * S + 6, S - 12);
            var t = GunArt.SkinFullTexture(i);
            for (int y = 0; y < 2 * S - 20; y++)
            for (int x = 0; x < S - 100; x++)
                sheet.SetPixel(cx + 50 + x, cy + 10 + y, t.GetPixelBilinear((x + 0.5f) / (S - 100), (y + 0.5f) / (2 * S - 20)));
        }
        sheet.Apply();
        File.WriteAllBytes(outPath, sheet.EncodeToPNG());
        Debug.Log("SKINS -> " + outPath);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    /// <summary>Times how long each market icon takes to build (cold cache):
    /// -executeMethod ArtTest.Perf -artOut &lt;txt&gt;.</summary>
    public static void Perf()
    {
        string outPath = "Perf.txt";
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-artOut") outPath = args[i + 1];
        var sb = new System.Text.StringBuilder();
        var sw = new System.Diagnostics.Stopwatch();
        System.Action<string, int, System.Action<int>> run = (name, n, f) =>
        {
            double tot = 0, mx = 0;
            for (int i = 0; i < n; i++)
            {
                sw.Restart(); f(i); sw.Stop();
                double ms = sw.Elapsed.TotalMilliseconds; tot += ms; mx = System.Math.Max(mx, ms);
            }
            sb.AppendLine(string.Format("{0,-14} n={1,3}  total={2,8:0.0} ms  avg={3,7:0.0}  max={4,7:0.0}", name, n, tot, tot / n, mx));
        };
        run("gun", Guns.All.Length, i => GunArt.Icon(i));
        run("skin", Cosmetics.Skins.Length, i => GunArt.SkinIcon(i));
        run("outfit", Cosmetics.Outfits.Length, i => GunArt.AlienIcon(0, i));
        run("ability", Abilities.All.Length, i => GunArt.Ability(i));
        run("pilotViews", 3, v => GunArt.AlienTexture(0, 1, v));
        run("skinTex", Cosmetics.Skins.Length, i => GunArt.SkinFullTexture(i));
        File.WriteAllText(outPath, sb.ToString());
        Debug.Log("PERF -> " + outPath + " | " + sb);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    /// <summary>Every outfit as market icon and in the three in-game views, plus the ability
    /// icons: -executeMethod ArtTest.Pilots -artOut &lt;png&gt;.</summary>
    public static void Pilots()
    {
        string outPath = "Pilots.png";
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-artOut") outPath = args[i + 1];
        const int S = 200;
        int cols = Mathf.Max(Cosmetics.Outfits.Length, Abilities.All.Length), rows = 5;
        var sheet = new Texture2D(S * cols, S * rows, TextureFormat.RGBA32, false);
        var px = new Color[sheet.width * sheet.height];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0.55f, 0.72f, 0.86f);
        sheet.SetPixels(px);
        for (int i = 0; i < Cosmetics.Outfits.Length; i++)
        {
            Blit(sheet, GunArt.AlienIcon(0, i).texture, i * S + 6, 4 * S + 6, S - 12);
            for (int v = 0; v < 3; v++) Blit(sheet, GunArt.AlienTexture(0, i, v), i * S + 6, (3 - v) * S + 6, S - 12);
        }
        for (int i = 0; i < Abilities.All.Length; i++) Blit(sheet, GunArt.Ability(i).texture, i * S + 30, 30, S - 60);
        sheet.Apply();
        File.WriteAllBytes(outPath, sheet.EncodeToPNG());
        Debug.Log("PILOTS -> " + outPath);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
