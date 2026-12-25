using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The project has the URP package installed (manifest: 14.0.11) but no
// pipeline asset assigned (GraphicsSettings m_CustomRenderPipeline was
// empty). Without an active pipeline every URP-shader material renders
// magenta/pink and the game looks black + pink. This creates the pipeline
// asset once on project load and assigns it.
[InitializeOnLoad]
public static class EnsureURPPipeline
{
    static EnsureURPPipeline()
    {
        EditorApplication.delayCall += Ensure;
    }

    static void Ensure()
    {
        if (GraphicsSettings.renderPipelineAsset != null) return;

        if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            AssetDatabase.CreateFolder("Assets", "Settings");

        // Nur erstellen, wenn die Datei noch nicht existiert: CreateAsset
        // schlägt fehl, wenn das Asset schon da ist (z.B. nach einem
        // Re-Import) – dann blieb die Pipeline nur im Speicher und das
        // Projekt renderte weiter pink.
        var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/URP-DungeonCity-Renderer.asset");
        if (rendererData == null)
        {
            rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, "Assets/Settings/URP-DungeonCity-Renderer.asset");
        }

        var pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URP-DungeonCity.asset");
        if (pipelineAsset == null)
        {
            pipelineAsset = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            AssetDatabase.CreateAsset(pipelineAsset, "Assets/Settings/URP-DungeonCity.asset");
        }
        // URP 14 has no public SetRenderer API; assign the renderer via
        // the serialized m_RendererDataList field instead.
        var so = new SerializedObject(pipelineAsset);
        var list = so.FindProperty("m_RendererDataList");
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
        so.ApplyModifiedProperties();

        GraphicsSettings.renderPipelineAsset = pipelineAsset;
        QualitySettings.renderPipeline = pipelineAsset;
        EditorUtility.SetDirty(pipelineAsset);
        AssetDatabase.SaveAssets();
        Debug.Log("Dungeon City: URP pipeline asset created and assigned (black/pink fix).");
    }
}
