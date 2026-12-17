using UnityEditor;

/// <summary>Oyun görselleri: 2'nin kuvvetine ölçeklenmesin (en-boy oranı bozulmasın), mipmap olmasın, saydamlık korunsun.</summary>
public class ArtImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Art") && !assetPath.StartsWith("Assets/Resources/Icons") && !assetPath.StartsWith("Assets/Art")) return;
        var ti = (TextureImporter)assetImporter;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    }
}
