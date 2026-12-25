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

        var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(rendererData, "Assets/Settings/URP-DungeonCity-Renderer.asset");

        var pipelineAsset = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
        AssetDatabase.CreateAsset(pipelineAsset, "Assets/Settings/URP-DungeonCity.asset");
        pipelineAsset.SetRenderer(0, rendererData);

        GraphicsSettings.renderPipelineAsset = pipelineAsset;
        QualitySettings.renderPipeline = pipelineAsset;
        EditorUtility.SetDirty(pipelineAsset);
        AssetDatabase.SaveAssets();
        Debug.Log("Dungeon City: URP pipeline asset created and assigned (black/pink fix).");
    }
}
