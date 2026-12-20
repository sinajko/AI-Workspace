using UnityEngine;
using System;
using System.Linq;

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

    void Start(){ try { SetupURPVolume(); } catch {} }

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
            profileType.GetMethods().First(m => m.Name == "Add" && m.IsGenericMethodDefinition).MakeGenericMethod(bloomType).Invoke(prof, new object[]{ bloom });
            SetFloat(bloom, "intensity", intensity);
            SetFloat(bloom, "threshold", threshold);
        }
        if (colorAdjType != null && enableColor)
        {
            var ca = ScriptableObject.CreateInstance(colorAdjType);
            profileType.GetMethods().First(m => m.Name == "Add" && m.IsGenericMethodDefinition).MakeGenericMethod(colorAdjType).Invoke(prof, new object[]{ ca });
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