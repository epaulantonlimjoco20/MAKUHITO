using UnityEditor;
using UnityEngine;
public sealed class PetArtworkImporter : AssetPostprocessor
{
    public override uint GetVersion() { return 2; }
    private void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Sprites/")) return;
        TextureImporter importer=(TextureImporter)assetImporter;
        importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Single;
        importer.spritePixelsPerUnit=100f;
        importer.filterMode=FilterMode.Point;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.mipmapEnabled=false;
        importer.alphaIsTransparency=true;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=2048;
        importer.npotScale=TextureImporterNPOTScale.None;
        TextureImporterPlatformSettings platform=importer.GetDefaultPlatformTextureSettings();
        platform.textureCompression=TextureImporterCompression.Uncompressed;
        platform.format=TextureImporterFormat.RGBA32;
        importer.SetPlatformTextureSettings(platform);
    }
}
