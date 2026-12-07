#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ReactiveTileFieldInstaller
{
    [MenuItem("Tools/ROTS/Create Reactive Tile Field")]
    private static void CreateReactiveTileField()
    {
        GameObject existing = GameObject.Find("ROTS_ReactiveTileField");
        if (existing != null)
        {
            Selection.activeGameObject = existing;
            Debug.Log("[ROTS] Reactive Tile Field already exists in this scene.");
            return;
        }

        GameObject root = new GameObject("ROTS_ReactiveTileField");
        Undo.RegisterCreatedObjectUndo(root, "Create ROTS Reactive Tile Field");

        ReactiveTileField field = Undo.AddComponent<ReactiveTileField>(root);

        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].gameObject.name == "GameCamera")
            {
                field.targetCamera = cameras[i];
                break;
            }
        }

        GameplayManager gameplayManager = Object.FindFirstObjectByType<GameplayManager>(FindObjectsInactive.Include);
        if (gameplayManager != null)
            field.audioSource = gameplayManager.musicSource;

        if (field.audioSource == null)
        {
            MainMenu mainMenu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (mainMenu != null)
                field.audioSource = mainMenu.audioSource;
        }

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        if (field.targetCamera == null)
            Debug.LogWarning("[ROTS] GameCamera wasn't found automatically. Assign it to Target Camera in the Inspector.", root);
        if (field.audioSource == null)
            Debug.LogWarning("[ROTS] AudioSource wasn't found automatically. Assign the existing gameplay AudioSource in the Inspector.", root);

        Debug.Log("[ROTS] Tile field object created. Press Play to preview the tunnel. The GameCamera is not moved.", root);
    }
}
#endif
