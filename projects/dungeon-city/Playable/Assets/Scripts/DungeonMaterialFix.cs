using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Pink-Fix (Janis, 26.12.: „Guck mal nach diesen lilanen Sachen"):
// Pack-Materialien mit Built-in-Render-Pipeline-Shadern rendern in
// URP pink/lila – Gridness-Props (Kessel, Töpfe, Tränke, Regal,
// Banner) nutzen „Standard", PurePoly-/Armory-Waffen ebenso, der
// Inferno-Lava-Shadergraph kann in 2022.3 kaputt sein. Janis soll
// NICHT manuell „Upgrade Project Materials" klicken müssen, deshalb
// stellt der Code solche Materialien automatisch auf URP-
// Äquivalente um: beim Levelbau im Editor (LevelBuilderEditor),
// an Pack-Waffen beim Anhängen (DungeonAssetProps) und als
// Sicherheitsnetz beim Spielstart über die ganze Szene
// (BootstrapFull).
//
// Original-Assets auf der Platte bleiben unverändert – ersetzt
// werden nur die Material-Slots der Renderer im gebauten Level /
// in der Szene, mit gecachten Kopien (ein Pack-Material = ein
// URP-Material, egal wie oft es verbaut ist). Farbe, Textur,
// Normal-/Metallic-/Emission-Maps, Tiling, Alpha-Modus und
// Cull-Modus werden so weit wie möglich übernommen.
public static class DungeonMaterialFix
{
    static readonly Dictionary<Material, Material> Cache = new Dictionary<Material, Material>();
    static Material defaultConverted;

    // Alle Renderer unter root prüfen und pinke Materialien
    // umstellen. Rückgabe: Anzahl umgestellter Material-Slots.
    public static int FixUnder(GameObject root)
    {
        if (root == null) return 0;
        return FixRenderers(root.GetComponentsInChildren<Renderer>(true));
    }

    // Sicherheitsnetz: ganze Szene (auch inaktive Objekte), z. B.
    // wenn Janis ein altes Szenen-Level ohne Neubau spielt.
    public static int FixScene()
    {
        return FixRenderers(Object.FindObjectsByType<Renderer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None));
    }

    static int FixRenderers(Renderer[] renderers)
    {
        int fixedSlots = 0;
        if (renderers == null) return 0;
        foreach (var renderer in renderers)
        {
            if (renderer == null) continue;
            // TextMesh (FloatingText u. ä.) nie anfassen: das
            // Font-Material braucht seinen eigenen Shader.
            if (renderer.GetComponent<TextMesh>() != null) continue;
            Material[] mats = renderer.sharedMaterials;
            if (mats == null || mats.Length == 0) continue;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!NeedsConversion(mats[i])) continue;
                Material converted = Convert(mats[i]);
                if (converted == null || converted == mats[i]) continue;
                mats[i] = converted;
                changed = true;
                fixedSlots++;
            }
            if (changed) renderer.sharedMaterials = mats;
        }
        if (fixedSlots > 0)
            Debug.Log("Dungeon City: " + fixedSlots +
                      " pinke Material-Slots automatisch auf URP umgestellt (kein manuelles Upgrade nötig).");
        return fixedSlots;
    }

    // Pink wird alles, was keinen URP-Pass hat: Built-in-Shader
    // („Standard", Legacy, Unlit, Particles, Mobile, Nature,
    // Skybox ...), der interne Fehler-Shader und kaputte
    // Shadergraphs (isSupported = false). URP-Shader, Sprites und
    // TextMeshPro laufen in URP und bleiben unberührt.
    static bool NeedsConversion(Material mat)
    {
        if (mat == null) return true; // leerer Slot = pink
        Shader shader = mat.shader;
        if (shader == null) return true;
        string name = shader.name;
        if (name.StartsWith("Universal Render Pipeline/")) return false;
        if (name.StartsWith("Sprites/")) return false;
        if (name.StartsWith("TextMeshPro/")) return false;
        if (name.StartsWith("Shader Graphs/")) return !shader.isSupported;
        return true;
    }

    static Material Convert(Material src)
    {
        if (src == null) return DefaultConverted();
        Material cached;
        if (Cache.TryGetValue(src, out cached) && cached != null) return cached;

        string shaderName = src.shader != null ? src.shader.name : "";
        bool particles = shaderName.Contains("Particles");
        bool unlit = !particles &&
            (shaderName.Contains("Unlit") || shaderName.Contains("Self-Illumin"));

        Shader target = null;
        if (particles) target = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (target == null && (particles || unlit))
            target = Shader.Find("Universal Render Pipeline/Unlit");
        if (target == null) target = Shader.Find("Universal Render Pipeline/Lit");
        // Kein URP im Projekt: Original behalten statt kaputt machen.
        if (target == null) return src;

        var dst = new Material(target);
        dst.name = src.name + " (URP)";

        // Farbe + Haupttextur (+ Tiling/Offset) übernehmen.
        Color color = Color.white;
        if (src.HasProperty("_BaseColor")) color = src.GetColor("_BaseColor");
        else if (src.HasProperty("_Color")) color = src.GetColor("_Color");
        else if (src.HasProperty("_TintColor")) color = src.GetColor("_TintColor");
        if (dst.HasProperty("_BaseColor")) dst.SetColor("_BaseColor", color);
        if (dst.HasProperty("_Color")) dst.SetColor("_Color", color);

        Texture tex = null;
        if (src.HasProperty("_BaseMap")) tex = src.GetTexture("_BaseMap");
        if (tex == null && src.HasProperty("_MainTex")) tex = src.GetTexture("_MainTex");
        if (tex != null)
        {
            if (dst.HasProperty("_BaseMap")) dst.SetTexture("_BaseMap", tex);
            if (dst.HasProperty("_MainTex")) dst.SetTexture("_MainTex", tex);
            dst.mainTextureScale = src.mainTextureScale;
            dst.mainTextureOffset = src.mainTextureOffset;
        }

        if (!particles && !unlit) CopyLitProperties(src, dst);

        // Alpha-Modus: Cutout (Alpha-Test) oder transparent/fade.
        bool cutout = src.IsKeywordEnabled("_ALPHATEST_ON");
        bool transparent = src.IsKeywordEnabled("_ALPHABLEND_ON") ||
                           src.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON");
        if (src.HasProperty("_Mode"))
        {
            float mode = src.GetFloat("_Mode"); // Standard: 0 opaque, 1 cutout, 2 fade, 3 transparent
            if (mode > 0.5f && mode < 1.5f) cutout = true;
            else if (mode > 1.5f) transparent = true;
        }
        if (shaderName.Contains("Transparent") || shaderName.Contains("Additive"))
            transparent = true;
        if (src.renderQueue >= (int)RenderQueue.Transparent && !cutout)
            transparent = true;

        if (particles)
        {
            // URP Particles/Unlit: _Surface 1 = transparent,
            // _Blend 2 = additiv, 0 = Alpha.
            if (dst.HasProperty("_Surface")) dst.SetFloat("_Surface", 1f);
            if (dst.HasProperty("_Blend"))
                dst.SetFloat("_Blend", shaderName.Contains("Additive") ? 2f : 0f);
            dst.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (dst.HasProperty("_ZWrite")) dst.SetFloat("_ZWrite", 0f);
            dst.renderQueue = (int)RenderQueue.Transparent;
        }
        else if (transparent)
        {
            SetTransparent(dst, shaderName.Contains("Additive"));
        }
        else if (cutout)
        {
            if (dst.HasProperty("_AlphaClip")) dst.SetFloat("_AlphaClip", 1f);
            if (src.HasProperty("_Cutoff") && dst.HasProperty("_Cutoff"))
                dst.SetFloat("_Cutoff", src.GetFloat("_Cutoff"));
            dst.EnableKeyword("_ALPHATEST_ON");
            dst.renderQueue = (int)RenderQueue.AlphaTest;
        }

        // Doppelseitig (Banner, Flaggen, Blätter) übernehmen.
        if (src.HasProperty("_Cull") && dst.HasProperty("_Cull"))
            dst.SetFloat("_Cull", src.GetFloat("_Cull"));

        Cache[src] = dst;
        return dst;
    }

    // Standard/Legacy-Lit-Eigenschaften auf URP Lit übertragen.
    static void CopyLitProperties(Material src, Material dst)
    {
        CopyTexture(src, dst, "_BumpMap", "_NORMALMAP");
        if (src.HasProperty("_BumpScale") && dst.HasProperty("_BumpScale"))
            dst.SetFloat("_BumpScale", src.GetFloat("_BumpScale"));

        CopyTexture(src, dst, "_MetallicGlossMap", "_METALLICSPECGLOSSMAP");
        if (src.HasProperty("_Metallic") && dst.HasProperty("_Metallic"))
            dst.SetFloat("_Metallic", src.GetFloat("_Metallic"));
        // Standard nennt es _Glossiness, URP Lit _Smoothness.
        if (dst.HasProperty("_Smoothness"))
        {
            if (src.HasProperty("_Smoothness"))
                dst.SetFloat("_Smoothness", src.GetFloat("_Smoothness"));
            else if (src.HasProperty("_Glossiness"))
                dst.SetFloat("_Smoothness", src.GetFloat("_Glossiness"));
        }

        CopyTexture(src, dst, "_OcclusionMap", "_OCCLUSIONMAP");
        if (src.HasProperty("_OcclusionStrength") && dst.HasProperty("_OcclusionStrength"))
            dst.SetFloat("_OcclusionStrength", src.GetFloat("_OcclusionStrength"));

        // Height/Parallax heisst je nach Shader anders – beides probieren.
        if (!CopyTexture(src, dst, "_ParallaxMap", "_PARALLAXMAP"))
            CopyTexture(src, dst, "_HeightMap", "_PARALLAXMAP", "_ParallaxMap");
        if (src.HasProperty("_Parallax") && dst.HasProperty("_Parallax"))
            dst.SetFloat("_Parallax", src.GetFloat("_Parallax"));

        bool hasEmissionMap = CopyTexture(src, dst, "_EmissionMap", null);
        Color emission = Color.black;
        if (src.HasProperty("_EmissionColor"))
            emission = src.GetColor("_EmissionColor");
        if (dst.HasProperty("_EmissionColor"))
            dst.SetColor("_EmissionColor", emission);
        if (hasEmissionMap || emission.maxColorComponent > 0.001f)
            dst.EnableKeyword("_EMISSION");
    }

    static bool CopyTexture(Material src, Material dst, string property, string keyword)
    {
        return CopyTexture(src, dst, property, keyword, property);
    }

    static bool CopyTexture(Material src, Material dst, string srcProperty,
                            string keyword, string dstProperty)
    {
        if (!src.HasProperty(srcProperty) || !dst.HasProperty(dstProperty)) return false;
        Texture tex = src.GetTexture(srcProperty);
        if (tex == null) return false;
        dst.SetTexture(dstProperty, tex);
        if (!string.IsNullOrEmpty(keyword)) dst.EnableKeyword(keyword);
        return true;
    }

    static void SetTransparent(Material dst, bool additive)
    {
        if (dst.HasProperty("_Surface")) dst.SetFloat("_Surface", 1f);
        if (dst.HasProperty("_SrcBlend"))
            dst.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
        if (dst.HasProperty("_DstBlend"))
            dst.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        if (dst.HasProperty("_ZWrite")) dst.SetFloat("_ZWrite", 0f);
        dst.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        dst.renderQueue = (int)RenderQueue.Transparent;
    }

    // Leerer Material-Slot: neutrales URP-Grau statt Pink.
    static Material DefaultConverted()
    {
        if (defaultConverted != null) return defaultConverted;
        Shader target = Shader.Find("Universal Render Pipeline/Lit");
        if (target == null) return null;
        defaultConverted = new Material(target);
        defaultConverted.name = "DungeonDefault (URP)";
        if (defaultConverted.HasProperty("_BaseColor"))
            defaultConverted.SetColor("_BaseColor", new Color(0.45f, 0.45f, 0.48f));
        return defaultConverted;
    }
}
