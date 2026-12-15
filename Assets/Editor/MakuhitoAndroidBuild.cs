using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class MakuhitoAndroidBuild
{
    private const string SourceIcon = "Assets/makuhitacsel/makuhita icon.png";
    private const string IconDirectory = "Assets/Settings/AndroidIcons";

    [MenuItem("Makuhito/Configure Android Icon and Portrait")]
    public static void Configure()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!source.LoadImage(File.ReadAllBytes(SourceIcon)))
            throw new InvalidOperationException("Could not read the Makuhito icon.");

        Directory.CreateDirectory(IconDirectory);
        var backgroundColor = new Color32(255, 244, 210, 255);
        Texture2D background = WriteIcon("Background", source, 0, backgroundColor);
        Texture2D foreground = WriteIcon("Foreground", source, 3, new Color32(0, 0, 0, 0));
        Texture2D legacy = WriteIcon("Legacy", source, 4, backgroundColor);
        UnityEngine.Object.DestroyImmediate(source);

        var target = NamedBuildTarget.Android;
        foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(target))
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (PlatformIcon icon in icons)
            {
                var layers = new Texture2D[icon.maxLayerCount];
                if (icon.maxLayerCount >= 2)
                {
                    layers[0] = background;
                    layers[1] = foreground;
                }
                else
                {
                    layers[0] = legacy;
                }
                icon.SetTextures(layers);
            }
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("MAKUHITO: Android launcher icons configured; orientation is upright Portrait.");
    }

    private static Texture2D WriteIcon(string name, Texture2D source, int scale, Color32 background)
    {
        const int size = 512;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = Enumerable.Repeat(background, size * size).ToArray();
        if (scale > 0)
        {
            // Integer scaling preserves the supplied pixel artwork. Adaptive foreground
            // padding keeps the ears and face inside Android's launcher mask safe area.
            Color32[] sourcePixels = source.GetPixels32();
            int width = source.width * scale;
            int height = source.height * scale;
            if (width > size || height > size)
                throw new InvalidOperationException("The source icon is larger than expected.");
            int left = (size - width) / 2;
            int bottom = (size - height) / 2;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Color32 color = sourcePixels[(y / scale) * source.width + x / scale];
                Color under = pixels[(bottom + y) * size + left + x];
                float alpha = color.a / 255f;
                pixels[(bottom + y) * size + left + x] = background.a == 0
                    ? color
                    : (Color32)new Color(color.r / 255f * alpha + under.r * (1f - alpha),
                        color.g / 255f * alpha + under.g * (1f - alpha),
                        color.b / 255f * alpha + under.b * (1f - alpha), 1f);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        string path = IconDirectory + "/Makuhito" + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem("Makuhito/Build Android APK")]
    public static void Build()
    {
        BuildApk("makuhitopogi.apk");
    }

    [MenuItem("Makuhito/Build Smaller Android APK")]
    public static void BuildSmaller()
    {
        var target = NamedBuildTarget.Android;
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Medium);
        PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
        BuildApk("makuhitopogi-small.apk");
    }

    private static void BuildApk(string filename)
    {
        Configure();
        EditorUserBuildSettings.buildAppBundle = false;
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
            .Select(scene => scene.path).ToArray();
        if (scenes.Length == 0)
            throw new InvalidOperationException("No enabled scenes in Build Settings.");
        string output = Path.GetFullPath(filename);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Android APK build failed: " + report.summary.result);
        Debug.Log("MAKUHITO APK BUILD SUCCEEDED: " + output);
    }
}
