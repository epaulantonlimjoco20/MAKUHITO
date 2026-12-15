using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CozyPet;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MakuhitoWindowsBuild
{
    [MenuItem("Makuhito/Build Windows + ZIP")]
    public static void BuildAndZip()
    {
        Build();
        string folder = Path.GetFullPath("build/Makuhito-Windows");
        string archive = Path.GetFullPath("build/Makuhito-Windows.zip");
        string temporary = archive + ".tmp";
        if (File.Exists(temporary)) File.Delete(temporary);
        ZipFile.CreateFromDirectory(folder, temporary, System.IO.Compression.CompressionLevel.Optimal, true);
        using (ZipArchive zip = ZipFile.OpenRead(temporary))
        {
            if (zip.GetEntry("Makuhito-Windows/Makuhito.exe") == null ||
                zip.GetEntry("Makuhito-Windows/UnityPlayer.dll") == null ||
                !zip.Entries.Any(entry => entry.FullName.StartsWith("Makuhito-Windows/Makuhito_Data/")))
                throw new InvalidOperationException("ZIP is missing required game files.");
        }
        File.Copy(temporary, archive, true);
        File.Delete(temporary);
        Debug.Log("MAKUHITO WINDOWS ZIP READY: " + archive);
        if (!Application.isBatchMode) EditorUtility.RevealInFinder(archive);
    }

    [MenuItem("Makuhito/Build Windows Landscape Fullscreen")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new OperationCanceledException("Windows build cancelled to preserve unsaved scenes.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 &&
            !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            throw new InvalidOperationException("Could not switch to Windows x86-64. Install Windows Build Support in Unity Hub.");
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = false;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Settings/AndroidIcons/MakuhitoLegacy.png");
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { icon }, IconKind.Any);

        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length == 0) throw new InvalidOperationException("No enabled scenes in Build Settings.");
        foreach (string path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path);
            foreach (var presentation in UnityEngine.Object.FindObjectsByType<PetPresentation>(FindObjectsInactive.Include))
                presentation.ApplyLayout();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();

        string folder = Path.GetFullPath("build/Makuhito-Windows");
        Directory.CreateDirectory(folder);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, "Makuhito.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CompressWithLz4HC
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Windows build failed: " + report.summary.result);

        File.WriteAllText(Path.Combine(folder, "README.txt"),
            "MAKUHITO - Windows 64-bit portable build\r\n\r\n" +
            "Extract the entire ZIP, then open Makuhito.exe. Keep all files and folders together.\r\n" +
            "The game starts in landscape, borderless fullscreen. No installer is required.\r\n\r\n" +
            "P = Play\r\nE = Eat\r\nL = Sleep\r\nT = Study\r\n" +
            "Press the same key again to stop the current activity. Each action key plays a click.\r\n" +
            "Mouse clicks and arrow keys + Enter also work. Alt+F4 closes the game.\r\n\r\n" +
            "Sleep unlocks at 20 stamina or less. Play requires more than 20 stamina; Study requires at least 20.\r\n");
        Directory.CreateDirectory("Documentation");
        File.WriteAllText("Documentation/WindowsBuildReport.txt",
            "Result: " + report.summary.result + "\nTarget: Windows x86-64\n" +
            "Display: landscape, borderless fullscreen, native monitor resolution\n" +
            "Executable: " + Path.Combine(folder, "Makuhito.exe") + "\n" +
            "Size: " + report.summary.totalSize + " bytes\n" +
            "Errors: " + report.summary.totalErrors + "\nWarnings: " + report.summary.totalWarnings + "\n" +
            "Build time: " + report.summary.totalTime + "\n");
        Debug.Log("MAKUHITO WINDOWS BUILD SUCCEEDED: " + folder);
    }
}
