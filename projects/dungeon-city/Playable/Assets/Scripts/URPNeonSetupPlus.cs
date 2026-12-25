using UnityEngine;
using System;

public class URPNeonSetupPlus : MonoBehaviour
{
    [Header("Bloom")]
    public bool enableBloom = true;
    [Range(0f, 5f)] public float intensity = 1.2f;
    [Range(0f, 5f)] public float threshold = 0.9f;

    [Header("Color Adjustments")]
    public bool enableColor = true;
    [Range(-2f, 2f)] public float postExposure = 0.2f;
    [Range(-100f, 100f)] public float contrast = 15f;
    public Color colorFilter = new Color(0.95f, 1.0f, 1.1f);

    void Start(){ try { EnsurePipelineAsset(); SetupURPVolume(); } catch {} }

    // Runtime fallback for the editor script: if no render pipeline is
    // assigned when the game starts, every URP material renders pink.
    // Creates an in-memory URP asset and activates it before first render.
    public static void EnsurePipelineAsset()
    {
        if (UnityEngine.Rendering.GraphicsSettings.renderPipelineAsset != null) return;
        var assetType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
        var rendererType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
        if (assetType == null || rendererType == null) return;
        var asset = ScriptableObject.CreateInstance(assetType);
        var renderer = ScriptableObject.CreateInstance(rendererType);
        // URP 14 has no public SetRenderer API; assign the renderer via
        // the internal m_RendererDataList field instead.
        var field = assetType.GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            var srDataType = Type.GetType("UnityEngine.Rendering.Universal.ScriptableRendererData, Unity.RenderPipelines.Universal.Runtime");
            if (srDataType != null)
            {
                var arr = System.Array.CreateInstance(srDataType, 1);
                arr.SetValue(renderer, 0);
                field.SetValue(asset, arr);
            }
        }
        UnityEngine.Rendering.GraphicsSettings.renderPipelineAsset = (UnityEngine.Rendering.RenderPipelineAsset)asset;
    }

    void SetupURPVolume()
    {
        var volumeType = Type.GetType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
        var profileType = Type.GetType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
        var bloomType = Type.GetType("UnityEngine.Rendering.Universal.Bloom, Unity.RenderPipelines.Universal.Runtime");
        var colorAdjType = Type.GetType("UnityEngine.Rendering.Universal.ColorAdjustments, Unity.RenderPipelines.Universal.Runtime");
        if (volumeType == null || profileType == null) return;

        var go = new GameObject("URP Volume (Full)");
        var volume = go.AddComponent(volumeType);
        volumeType.GetProperty("isGlobal").SetValue(volume, true);
        var prof = ScriptableObject.CreateInstance(profileType);
        volumeType.GetProperty("profile").SetValue(volume, prof);

        if (bloomType != null && enableBloom)
        {
            var bloom = ScriptableObject.CreateInstance(bloomType);
            profileType.GetMethod("Add", new Type[]{ bloomType }).Invoke(prof, new object[]{ bloom });
            SetFloat(bloom, "intensity", intensity);
            SetFloat(bloom, "threshold", threshold);
        }
        if (colorAdjType != null && enableColor)
        {
            var ca = ScriptableObject.CreateInstance(colorAdjType);
            profileType.GetMethod("Add", new Type[]{ colorAdjType }).Invoke(prof, new object[]{ ca });
            SetFloat(ca, "postExposure", postExposure);
            SetFloat(ca, "contrast", contrast);
            SetColor(ca, "colorFilter", colorFilter);
        }

        go.transform.SetParent(transform);
    }

    void SetFloat(object volComp, string field, float v)
    {
        var fType = volComp.GetType().GetField(field, System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance)?.FieldType;
        if (fType == null) return;
        var p = Activator.CreateInstance(fType, new object[]{ v, true });
        volComp.GetType().GetField(field).SetValue(volComp, p);
    }

    void SetColor(object volComp, string field, Color c)
    {
        var fType = volComp.GetType().GetField(field, System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance)?.FieldType;
        if (fType == null) return;
        var p = Activator.CreateInstance(fType, new object[]{ c, true });
        volComp.GetType().GetField(field).SetValue(volComp, p);
    }
}