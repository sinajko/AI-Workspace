using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// The SampleScene on disk has only Sun + Bootstrap and no camera, so the
// Game view says "No cameras rendering" until Play creates one. This adds
// a permanent Main Camera to the scene once, so the Game view works in
// edit mode too. BootstrapFull reuses this camera at Play (no duplicate).
[InitializeOnLoad]
public static class EnsureSceneCamera
{
    static EnsureSceneCamera()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += () => OnSceneOpened(SceneManager.GetActiveScene(), OpenSceneMode.Single);
    }

    static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path)) return;
        if (!scene.path.EndsWith("SampleScene.unity")) return;
        if (Object.FindObjectOfType<Camera>() != null) return;

        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        // Same close framing as at Play (key-art look): low over the hero.
        go.transform.position = new Vector3(0, 11, -12);
        go.transform.rotation = Quaternion.Euler(55, 0, 0);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Dungeon City: Main Camera to SampleScene added (No cameras rendering fix).");
    }
}
