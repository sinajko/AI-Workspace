#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class DungeonCityBuild
{
    public static void BuildWindows()
    {
        const string scenePath = "Assets/Scenes/SampleScene.unity";
        if (!File.Exists(scenePath))
            ARPGSampleSceneCreator.CreateSampleScene();

        AssetDatabase.Refresh();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };

        PlayerSettings.productName = "Dungeon City";
        PlayerSettings.companyName = "Sinajko";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = true;

        string outputDirectory = Path.GetFullPath("Builds/Windows");
        Directory.CreateDirectory(outputDirectory);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = Path.Combine(outputDirectory, "DungeonCity.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("Dungeon City build result: " + report.summary.result);
        Debug.Log("Dungeon City build output: " + options.locationPathName);

        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Dungeon City Windows build failed. Check the Unity Editor log.");
    }
}
#endif
