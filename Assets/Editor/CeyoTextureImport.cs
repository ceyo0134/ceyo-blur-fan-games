using UnityEditor;
using UnityEngine;

// Yuksek kalite doku icegi: Resources/Tex (PBR) ve Resources/Sky (HDRI panoramalar) Android'de
// ASTC 4x4 (en yuksek kalite, en az bozulma) ile paketlenir. Bu, APK'yi buyutur ama gorunum keskin kalir.
public class CeyoTextureImport : AssetPostprocessor
{
    public override uint GetVersion() { return 7; }

    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Resources/UI/"))
        {
            // HUD panelleri: keskin, sikistirmasiz, mip'siz
            var ui = (TextureImporter)assetImporter;
            ui.textureType = TextureImporterType.Default;
            ui.alphaIsTransparency = true;
            ui.npotScale = TextureImporterNPOTScale.None;   // 2'nin kuvvetine yuvarlama: paneller ezilmesin
            ui.mipmapEnabled = false;
            ui.wrapMode = TextureWrapMode.Clamp;
            ui.filterMode = FilterMode.Bilinear;
            ui.textureCompression = TextureImporterCompression.Uncompressed;
            ui.maxTextureSize = 2048;
            return;
        }
        bool props = assetPath.StartsWith("Assets/Resources/Props/");
        if (!assetPath.StartsWith("Assets/Resources/Tex/") && !assetPath.StartsWith("Assets/Resources/Sky/") && !props) return;
        var ti = (TextureImporter)assetImporter;
        if (props && assetPath.Contains("_n.")) ti.textureType = TextureImporterType.NormalMap;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.compressionQuality = 100;
        ti.anisoLevel = Mathf.Max(ti.anisoLevel, 8);
        var android = new TextureImporterPlatformSettings
        {
            name = "Android",
            overridden = true,
            maxTextureSize = 2048,
            format = TextureImporterFormat.ASTC_4x4,
            compressionQuality = 100,
            textureCompression = TextureImporterCompression.CompressedHQ
        };
        ti.SetPlatformTextureSettings(android);
        if (assetPath.StartsWith("Assets/Resources/Sky/"))
        {
            ti.mipmapEnabled = false;          // panorama mip'siz ornekleniyor
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Bilinear;
        }
    }
}
