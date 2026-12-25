#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ARPGSampleSceneCreator
{
    [MenuItem("ARPG/Create Sample Scene")]
    public static void CreateSampleScene()
    {
        // NewScene only works when Play mode is stopped. Clicking this
        // during Play used to throw InvalidOperationException, so stop Play
        // first instead of failing.
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Dungeon City", "Bitte zuerst Play stoppen, dann ARPG > Create Sample Scene ausführen.", "OK");
            Debug.LogWarning("Dungeon City: Create Sample Scene geht nur, wenn Play gestoppt ist.");
            return;
        }
        // Never wipe a built level by accident: this button always starts
        // from an empty scene and overwrites SampleScene.unity. If a level
        // already stands in this scene, ask first.
        if (GameObject.Find("DungeonCity_Level") != null || GameObject.Find("DungeonCity_Level2") != null)
        {
            bool overwrite = EditorUtility.DisplayDialog("Dungeon City",
                "In dieser Szene steht schon ein Level (DungeonCity_Level / Level 2). " +
                "Create Sample Scene baut eine komplett neue, leere Szene und überschreibt SampleScene.unity — " +
                "dein gebautes Level und alle Hand-Edits gehen verloren. Wirklich neu anfangen?",
                "Ja, neu anfangen", "Abbrechen");
            if (!overwrite) return;
        }
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "SampleScene";

        GameObject sunObject = new GameObject("Sun");
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 0.9f;
        sun.color = new Color(0.9f, 0.85f, 1f);
        sunObject.transform.rotation = Quaternion.Euler(60f, 30f, 0f);

        // Permanent camera in the scene, so the Game view is never black
        // even before Play creates anything at runtime. BootstrapFull
        // reuses this camera instead of creating a second one.
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.AddComponent<Camera>();
        cameraObject.transform.position = new Vector3(0, 16, -16);
        cameraObject.transform.rotation = Quaternion.Euler(55f, 0f, 0f);

        // BootstrapFull creates the player, camera, floor controller and runtime systems.
        new GameObject("Bootstrap").AddComponent<BootstrapFull>();

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.03f;
        RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.03f);
        RenderSettings.ambientLight = new Color(0.09f, 0.09f, 0.12f);

        const string folder = "Assets/Scenes";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        string path = folder + "/SampleScene.unity";
        if (EditorSceneManager.SaveScene(scene, path, true))
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            Debug.Log("Dungeon City: Sample scene saved and added to Build Settings at " + path);
        }
        else
            Debug.LogWarning("Dungeon City: Could not save sample scene at " + path);

        EditorUtility.FocusProjectWindow();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(path);
    }
}
#endif