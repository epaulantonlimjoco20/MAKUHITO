using System.Collections.Generic;
using System.IO;
using CozyPet;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PetUIComponentRepair
{

    [MenuItem("Cozy Pet/Repair UI Rendering Components")]
    public static void RepairLoadedUI()
    {
        int repaired = 0;
        var affected = new Dictionary<Scene, bool>();
        foreach (Graphic graphic in Resources.FindObjectsOfTypeAll<Graphic>())
        {
            if (graphic == null || EditorUtility.IsPersistent(graphic)) continue;
            Scene scene = graphic.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded) continue;
            if (graphic.GetComponentInParent<PetPresentation>(true) == null) continue;
            if (graphic.GetComponent<CanvasRenderer>() != null) continue;
            if (!affected.ContainsKey(scene)) affected.Add(scene, scene.isDirty);
            CanvasRenderer renderer = PetUIComponents.EnsureRenderer(graphic.gameObject);
            if (!Application.isPlaying) { EditorUtility.SetDirty(renderer); EditorUtility.SetDirty(graphic.gameObject); }
            repaired++;
        }
        if (!Application.isPlaying)
        {
            foreach (var entry in affected)
            {
                EditorSceneManager.MarkSceneDirty(entry.Key);
                if (!entry.Value && entry.Key.path == "Assets/Scenes/SampleScene.unity")
                    EditorSceneManager.SaveScene(entry.Key);
            }
        }
        Directory.CreateDirectory("Documentation");
        File.WriteAllText("Documentation/UIRepair.status", "Missing CanvasRenderer components repaired: " + repaired);
    }
}
