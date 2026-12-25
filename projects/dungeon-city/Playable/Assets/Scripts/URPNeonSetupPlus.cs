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

    void Start(){ try { EnsurePipelineAsset(); SetupURPVolume(); } catch (System.Exception e) { Debug.LogWarning("Dungeon City: URP-Setup fehlgeschlagen (kein Bloom): " + e.Message); } }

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
            AddToProfile(profileType, prof, bloomType, bloom);
            SetFloat(bloom, "intensity", intensity);
            SetFloat(bloom, "threshold", threshold);
        }
        if (colorAdjType != null && enableColor)
        {
            var ca = ScriptableObject.CreateInstance(colorAdjType);
            AddToProfile(profileType, prof, colorAdjType, ca);
            SetFloat(ca, "postExposure", postExposure);
            SetFloat(ca, "contrast", contrast);
            SetColor(ca, "colorFilter", colorFilter);
        }

        go.transform.SetParent(transform);
    }

    // VolumeProfile.Add<T> ist generisch: GetMethod("Add", new[]{ T })
    // findet nichts (der Parameter ist T, nicht Bloom) und lieferte null
    // -> NullReferenceException, vom leeren catch in Start() geschluckt.
    // Das Volume blieb leer: kein Bloom, keine Color Adjustments.
    static void AddToProfile(System.Type profileType, object profile, System.Type componentType, object component)
    {
        System.Reflection.MethodInfo add = null;
        foreach (var m in profileType.GetMethods())
        {
            if (m.Name == "Add" && m.IsGenericMethodDefinition) { add = m; break; }
        }
        if (add == null) return;
        add.MakeGenericMethod(componentType).Invoke(profile, new object[]{ component });
    }

    // Parameter direkt setzen statt neu zu konstruieren: Bloom.intensity /
    // threshold sind MinFloatParameter (Konstruktor: value, min,
    // overrideState = 3 Argumente), ColorAdjustments.contrast ist
    // ClampedFloatParameter (4 Argumente) – der alte 2-Argumente-Aufruf
    // warf MissingMethodException (ebenfalls vom catch geschluckt).
    // value setzen + overrideState=true, sonst ignoriert das Volume den Wert.
    void SetFloat(object volComp, string field, float v)
    {
        SetParameter(volComp, field, v);
    }

    void SetColor(object volComp, string field, Color c)
    {
        SetParameter(volComp, field, c);
    }

    static void SetParameter(object volComp, string field, object value)
    {
        var f = volComp.GetType().GetField(field, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (f == null) return;
        var param = f.GetValue(volComp);
        if (param == null) return;
        var valueProp = param.GetType().GetProperty("value");
        if (valueProp != null && valueProp.CanWrite) valueProp.SetValue(param, value);
        var osField = param.GetType().GetField("overrideState");
        if (osField != null) osField.SetValue(param, true);
    }
}