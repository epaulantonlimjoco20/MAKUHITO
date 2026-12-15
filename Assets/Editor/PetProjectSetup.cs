using CozyPet;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Manual layout repair only: no command polling, test runner or Play Mode automation.
public static class PetProjectSetup
{
    [MenuItem("Cozy Pet/Apply Activity Layout and Fonts")]
    public static void ApplyLayout()
    {
        if (EditorApplication.isPlaying) return;
        PetPresentation presentation = Object.FindAnyObjectByType<PetPresentation>();
        if (presentation == null) return;
        Undo.RegisterFullObjectHierarchyUndo(presentation.gameObject, "Apply pet layout and fonts");
        presentation.ApplyLayout();
        EditorSceneManager.MarkSceneDirty(presentation.gameObject.scene);
        EditorSceneManager.SaveScene(presentation.gameObject.scene);
    }
}
