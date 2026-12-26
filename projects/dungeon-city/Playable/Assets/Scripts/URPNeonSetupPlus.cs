using UnityEngine;
using System;

public class URPNeonSetupPlus : MonoBehaviour
{
    // Licht-Pass (Janis, 26.12.): Neon soll glühen, aber nichts
    // ausbrennen, und die dunkle Welt muss lesbar bleiben.
    // Bloom-Schwelle 0,9 -> 0,8 (auch LDR-Neonfarben glühen),
    // Intensität 1,2 -> 1,1 (weniger Ausbrennen), Exposure
    // 0,2 -> 0,4 (lesbarer, kompensiert das Tonemapping),
    // Kontrast 15 -> 10 (Schatten saufen nicht ab). Dazu
    // Tonemapping Neutral (siehe SetupURPVolume).
    [Header("Bloom")]
    public bool enableBloom = true;
    [Range(0f, 5f)] public float intensity = 1.1f;
    [Range(0f, 5f)] public float threshold = 0.8f;

    [Header("Color Adjustments")]
    public bool enableColor = true;
    [Range(-2f, 2f)] public float postExposure = 0.05f;
    [Range(-100f, 100f)] public float contrast = 24f;
    public Color colorFilter = new Color(0.94f, 0.99f, 1.05f); // neutral kuehl (Janis 22:22: Nebel war nur gruen)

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

    // Schatten-Einstellungen der aktiven URP-Pipeline (Licht-Pass
    // 26.12.): Die Sonne ist das einzige Schatten-Licht. Distanz
    // 60 m (Kamera sieht ca. 35 m weit, Level ist 120 m breit –
    // Schatten nur im Sichtbereich, mobile-ready), 2 Kaskaden.
    // Per Reflection, weil das Projekt keine URP-Referenz hat;
    // schlägt etwas fehl, bleiben die Pipeline-Defaults.
    public static void TunePipeline()
    {
        try
        {
            EnsurePipelineAsset();
            var asset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (asset == null) return;
            var type = asset.GetType();
            SetAssetFloat(type, asset, "shadowDistance", 60f);
            SetAssetInt(type, asset, "shadowCascadeCount", 2);
            // Hauptlicht-Schattenauflösung 2048, falls einstellbar.
            SetAssetInt(type, asset, "mainLightShadowmapResolution", 2048);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Dungeon City: Schatten-Setup übersprungen: " + e.Message);
        }
    }

    static void SetAssetFloat(System.Type type, object asset, string property, float value)
    {
        var p = type.GetProperty(property);
        if (p != null && p.CanWrite) p.SetValue(asset, value);
    }

    static void SetAssetInt(System.Type type, object asset, string property, int value)
    {
        var p = type.GetProperty(property);
        if (p != null && p.CanWrite) p.SetValue(asset, value);
    }

    void SetupURPVolume()
    {
        var volumeType = Type.GetType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
        var profileType = Type.GetType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
        var bloomType = Type.GetType("UnityEngine.Rendering.Universal.Bloom, Unity.RenderPipelines.Universal.Runtime");
        var colorAdjType = Type.GetType("UnityEngine.Rendering.Universal.ColorAdjustments, Unity.RenderPipelines.Universal.Runtime");
        var tonemapType = Type.GetType("UnityEngine.Rendering.Universal.Tonemapping, Unity.RenderPipelines.Universal.Runtime");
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
            SetFloat(bloom, "scatter", 0.72f);
        }
        if (colorAdjType != null && enableColor)
        {
            var ca = ScriptableObject.CreateInstance(colorAdjType);
            AddToProfile(profileType, prof, colorAdjType, ca);
            SetFloat(ca, "postExposure", postExposure);
            SetFloat(ca, "contrast", contrast);
            SetColor(ca, "colorFilter", colorFilter);
            // Sättigung rauf (Polish 26.12.): Neon-Farben knallen
            // wie im Trailer, ohne dass Schatten absaufen.
            SetFloat(ca, "saturation", -6f);
        }
        // Tonemapping Neutral (Licht-Pass 26.12.): Lichter und Neon
        // brennen nicht mehr hart auf Weiss aus, Farben bleiben
        // erhalten (ACES würde sie entsättigen). Die höhere
        // Exposure oben gleicht die Abdunklung aus.
        if (tonemapType != null)
        {
            var tm = ScriptableObject.CreateInstance(tonemapType);
            AddToProfile(profileType, prof, tonemapType, tm);
            SetEnum(tm, "mode", "Neutral");
        }

        // Vignette + dezente chromatische Aberration + Filmkorn
        // (Polish 26.12.): Kino-Rand wie Returnal/Trailer, Werte
        // klein, damit nichts matschig wird. Fehlt ein Typ in
        // der URP-Version, wird er einfach übersprungen.
        AddEffect(profileType, prof, "Vignette", new System.Collections.Generic.Dictionary<string, float>
        {
            { "intensity", 0.46f }, { "smoothness", 0.55f }
        });
        AddEffect(profileType, prof, "ChromaticAberration", new System.Collections.Generic.Dictionary<string, float>
        {
            { "intensity", 0.16f }
        });
        AddEffect(profileType, prof, "FilmGrain", new System.Collections.Generic.Dictionary<string, float>
        {
            { "intensity", 0.22f }, { "response", 0.65f }
        });

        go.transform.SetParent(transform);
    }

    void AddEffect(System.Type profileType, object profile, string typeName,
        System.Collections.Generic.Dictionary<string, float> values)
    {
        try
        {
            var type = System.Type.GetType(
                "UnityEngine.Rendering.Universal." + typeName +
                ", Unity.RenderPipelines.Universal.Runtime");
            if (type == null) return;
            var comp = ScriptableObject.CreateInstance(type);
            AddToProfile(profileType, profile, type, comp);
            foreach (var kv in values) SetFloat(comp, kv.Key, kv.Value);
        }
        catch { }
    }

    // VolumeProfile.Add<T> ist generisch: GetMethod("Add", new[]{ T })
    // findet nichts (der Parameter ist T, nicht Bloom) und lieferte null
    // -> NullReferenceException, vom leeren catch in Start() geschluckt.
    // Das Volume blieb leer: kein Bloom, keine Color Adjustments.
    static void AddToProfile(System.Type profileType, object profile, System.Type componentType, object component)
    {
        // ACHTUNG (Log 26.12. 22:18): VolumeProfile hat ZWEI
        // generische Add-Methoden: Add<T>(bool) und Add<T>(T).
        // Die erste gefundene war Add<T>(bool) -> Bloom liess
        // sich nicht in Boolean umwandeln, das ganze Volume
        // (Bloom/Farben/Vignette) lief nie. Nur die Methode
        // nehmen, deren Parameter der generische Typ selbst ist.
        System.Reflection.MethodInfo add = null;
        foreach (var m in profileType.GetMethods())
        {
            if (m.Name != "Add" || !m.IsGenericMethodDefinition) continue;
            var ps = m.GetParameters();
            if (ps.Length == 1 && ps[0].ParameterType.IsGenericParameter)
            { add = m; break; }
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

    // Enum-Parameter (z. B. Tonemapping.mode) per Name setzen.
    static void SetEnum(object volComp, string field, string enumName)
    {
        var f = volComp.GetType().GetField(field, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (f == null) return;
        var param = f.GetValue(volComp);
        if (param == null) return;
        var valueProp = param.GetType().GetProperty("value");
        if (valueProp == null || !valueProp.CanWrite) return;
        object value = System.Enum.Parse(valueProp.PropertyType, enumName);
        valueProp.SetValue(param, value);
        var osField = param.GetType().GetField("overrideState");
        if (osField != null) osField.SetValue(param, true);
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