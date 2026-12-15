using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Remove only the pale background connected to the edges during import.
// Source PNGs are preserved; Unity's imported sprites are transparent in Edit and Play modes.
public sealed class PetSpriteImporter : AssetPostprocessor
{
    private bool IsPetSprite => assetPath.StartsWith("Assets/makuhitacsel/") && assetPath.EndsWith(".png");
    public override uint GetVersion() { return 1; }

    private void OnPreprocessTexture()
    {
        if (!IsPetSprite) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.isReadable = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        TextureImporterPlatformSettings platform = importer.GetDefaultPlatformTextureSettings();
        platform.format = TextureImporterFormat.RGBA32;
        platform.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SetPlatformTextureSettings(platform);
    }

    private void OnPostprocessTexture(Texture2D texture)
    {
        if (!IsPetSprite) return;
        int width = texture.width, height = texture.height;
        Color32[] pixels = texture.GetPixels32();
        bool[] visited = new bool[pixels.Length];
        Queue<int> pending = new Queue<int>();
        for (int x = 0; x < width; x++) { Add(x); Add((height - 1) * width + x); }
        for (int y = 0; y < height; y++) { Add(y * width); Add(y * width + width - 1); }
        while (pending.Count > 0)
        {
            int index = pending.Dequeue();
            Color32 pixel = pixels[index]; pixel.a = 0; pixels[index] = pixel;
            int x = index % width, y = index / width;
            if (x > 0) Add(index - 1); if (x + 1 < width) Add(index + 1);
            if (y > 0) Add(index - width); if (y + 1 < height) Add(index + width);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, false);

        void Add(int index)
        {
            if (visited[index]) return;
            visited[index] = true;
            Color32 p = pixels[index];
            int lightest = Mathf.Max(p.r, Mathf.Max(p.g, p.b));
            int darkest = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
            if (p.a == 0 || (darkest >= 180 && lightest - darkest <= 70)) pending.Enqueue(index);
        }
    }
}
