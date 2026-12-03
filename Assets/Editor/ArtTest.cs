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
}
