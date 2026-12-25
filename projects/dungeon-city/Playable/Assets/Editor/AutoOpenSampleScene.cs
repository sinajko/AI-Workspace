#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Opens the real game scene automatically when the editor is sitting in
// an empty "Untitled" scene (e.g. after File > New Scene). That way Play
// always starts Dungeon City, never an empty scene.
[InitializeOnLoad]
public static class AutoOpenSampleScene
{
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    static AutoOpenSampleScene()
    {
        EditorApplication.delayCall += OpenSampleSceneIfNeeded;
    }

    private static void OpenSampleSceneIfNeeded()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name == "Untitled" || active.name == "")
        {
            if (System.IO.File.Exists(SampleScenePath))
            {
                EditorSceneManager.OpenScene(SampleScenePath);
                Debug.Log("Dungeon City: SampleScene automatisch geöffnet.");
            }
        }
    }
}
#endif
