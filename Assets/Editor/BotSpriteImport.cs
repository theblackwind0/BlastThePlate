using UnityEditor;
using UnityEngine;

/// <summary>Import settings for the pilot art in Resources/Pilot (readable and uncompressed,
/// because skins and outfits recolour it at runtime) and the bot sprites in Resources/Bots:
/// no power-of-two rescaling (the drone atlases are 1584x832), no mipmaps, clamped,
/// high-quality compression.</summary>
public class BotSpriteImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        string path = assetPath.Replace('\\', '/');
        if (path.Contains("/Resources/Pilot/"))
        {
            var pi = (TextureImporter)assetImporter;
            pi.textureType = TextureImporterType.Default;
            pi.isReadable = true;
            pi.npotScale = TextureImporterNPOTScale.None;
            pi.mipmapEnabled = false;
            pi.alphaIsTransparency = true;
            pi.wrapMode = TextureWrapMode.Clamp;
            pi.filterMode = FilterMode.Bilinear;
            pi.textureCompression = TextureImporterCompression.Uncompressed;
            return;
        }
        if (!path.Contains("/Resources/Bots/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
