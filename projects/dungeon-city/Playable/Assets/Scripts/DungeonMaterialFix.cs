using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Pink-Fix (Janis, 26.12.: „Guck mal nach diesen lilanen Sachen"):
// Pack-Materialien mit Built-in-Render-Pipeline-Shadern rendern in
// URP pink/lila – Gridness-Props (Kessel, Töpfe, Tränke, Regal,
// Banner) nutzen „Standard", PurePoly-/Armory-Waffen ebenso, der
// Inferno-Lava-Shadergraph kann in 2022.3 kaputt sein. Janis soll
// WICHTIG (Folgefehler 26.12., weiße Bäume): Nicht jeder Shader,
// der nicht „Universal Render Pipeline/..." oder „Shader Graphs/..."
// heißt, ist Built-in. Idyllic Fantasy Nature nutzt eigene
// Shadergraph-Namen („Vegetation", „Surface" o. ä.) mit eigenen
// Properties (_Texture, _TopColor/_BottomColor). Die erste Version
// hat sie trotzdem auf URP Lit umgestellt und dabei Blattfarbe und
// Blatt-Textur verloren – Bäume weiß. Darum: unterstützte Custom-/
// Shadergraph-Shader bleiben unberührt; umgestellt werden nur
// bekannte Built-in-Shader, der Fehler-Shader und Shader, die in
// URP nicht unterstützt werden. Muss doch umgestellt werden,
// werden die Custom-Properties der Packs mit übertragen (siehe
// Convert), damit Blätter grün und Stämme braun bleiben.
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
        // Nur grosse Laeufe loggen (Janis, 27.12. 00:16): pro
        // platziertem Prop eine Log-Zeile mit Stacktrace hat den
        // Levelbau spuerbar gebremst (tausende Zeilen im Log).
        if (fixedSlots >= 20)
            Debug.Log("Dungeon City: " + fixedSlots +
                      " pinke Material-Slots automatisch auf URP umgestellt (kein manuelles Upgrade nötig).");
        return fixedSlots;
    }

    // Pink wird alles ohne URP-Pass: bekannte Built-in-Shader
    // („Standard", Legacy, Unlit, Particles, Mobile, Nature,
    // Skybox ...), der interne Fehler-Shader und Shader, die URP
    // nicht unterstützt (kaputte Shadergraphs, isSupported =
    // false). URP-Shader, Sprites, TextMeshPro und unterstützte
    // Custom-Shader/Shadergraphs der Packs (Idyllic „Vegetation"/
    // „Surface" – eigene Namen ohne „Shader Graphs/"-Präfix!)
    // laufen in URP und bleiben unberührt. Genau die wurden vorher
    // fälschlich umgestellt: _BaseColor ist bei den Blättern weiß,
    // die echte Farbe steht in _TopColor/_BottomColor – Ergebnis
    // waren weiße Bäume (Janis, 26.12.).
    static bool NeedsConversion(Material mat)
    {
        if (mat == null) return true; // leerer Slot = pink
        Shader shader = mat.shader;
        if (shader == null) return true;
        string name = shader.name;
        if (name == "Hidden/InternalErrorShader") return true;
        if (name.StartsWith("Universal Render Pipeline/")) return false;
        if (name.StartsWith("Sprites/")) return false;
        if (name.StartsWith("TextMeshPro/")) return false;
        // Explizit für URP gebaut (Shadergraphs tragen dieses Tag).
        if (mat.GetTag("RenderPipeline", false, "") == "UniversalPipeline")
            return false;
        if (!shader.isSupported) return true;
        if (IsBuiltInShader(name)) return true;
        // Janis' Uebersichts-Bild 26.12. 23:05: grosse PINK
        // Flaechen (Backdrop-Felsen oben links) + pinke Flecken
        // in der Map, obwohl der Fix lief. Ursache: Custom-/
        // Shadergraph-Shader neuer Packs (TerrainDemo/Holotna/
        // Vegetation u. a.) heissen nicht wie Built-in-Shader,
        // sind "supported", haben aber keinen URP-Pass -> pink.
        // Darum jetzt: Jeder Shader ohne URP-Tag wird auf URP
        // Lit umgestellt (Farbe/Textur/Custom-Properties nimmt
        // Convert mit) – AUSSER echte Vegetations-Shader mit
        // _TopColor/_BottomColor (Idyllic-Blaetter, die laufen
        // in URP und wuerden sonst weiss).
        if (HasVegetationProperties(mat)) return false;
        string lower = name.ToLowerInvariant();
        if (lower.Contains("vegetation") || lower.Contains("leaf") ||
            lower.Contains("leaves") || lower.Contains("grass") ||
            lower.Contains("wind"))
            return false;
        return true;
    }

    static bool IsBuiltInShader(string name)
    {
        return name == "Standard" ||
               name == "Standard (Specular setup)" ||
               name.StartsWith("Legacy Shaders/") ||
               name.StartsWith("Unlit/") ||
               name.StartsWith("Particles/") ||
               name.StartsWith("Mobile/") ||
               name.StartsWith("Nature/") ||
               name.StartsWith("Skybox/") ||
               name.StartsWith("GUI/") ||
               name.StartsWith("FX/") ||
               name.StartsWith("Tree Creator/") ||
               name.StartsWith("Hidden/") ||
               name.StartsWith("HDRP/");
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

        // Farbe + Haupttextur (+ Tiling/Offset) übernehmen. Die
        // Packs nutzen eigene Property-Namen: Idyllic-Blätter
        // haben weiße _BaseColor/_Color, die echte Blattfarbe
        // steht in _TopColor/_BottomColor und die Blatt-Textur in
        // _Texture (Broadleaf hat gar keine _BaseMap). Wer nur
        // _BaseColor/_BaseMap kopiert, bekommt weiße Bäume –
        // genau der Folgefehler vom 26.12. Darum alle Kandidaten.
        Color color = ResolveBaseColor(src);
        if (dst.HasProperty("_BaseColor")) dst.SetColor("_BaseColor", color);
        if (dst.HasProperty("_Color")) dst.SetColor("_Color", color);

        string texProperty;
        Texture tex = FirstTexture(src, out texProperty,
            "_BaseMap", "_MainTex", "_Texture", "_Albedo",
            "_Base_Map", "_AlbedoMap", "_DiffuseMap", "_ColorMap",
            "_Coverage_Base_Map");
        if (tex != null)
        {
            if (dst.HasProperty("_BaseMap")) dst.SetTexture("_BaseMap", tex);
            if (dst.HasProperty("_MainTex")) dst.SetTexture("_MainTex", tex);
            dst.mainTextureScale = src.GetTextureScale(texProperty);
            dst.mainTextureOffset = src.GetTextureOffset(texProperty);
        }

        if (!particles && !unlit) CopyLitProperties(src, dst);

        // Alpha-Modus: Cutout (Alpha-Test) oder transparent/fade.
        bool cutout = src.IsKeywordEnabled("_ALPHATEST_ON") ||
                      (src.HasProperty("_AlphaClip") && src.GetFloat("_AlphaClip") > 0.5f);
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
            if (dst.HasProperty("_Cutoff"))
                dst.SetFloat("_Cutoff", FirstFloat(src, 0.5f,
                    "_Cutoff", "_Alpha_Cutoff", "_AlphaCutoff",
                    "_AlphaClipThreshold"));
            dst.EnableKeyword("_ALPHATEST_ON");
            dst.renderQueue = (int)RenderQueue.AlphaTest;
        }

        // Doppelseitig (Banner, Flaggen, Blätter) übernehmen.
        // Vegetation ohne _Cull-Property trotzdem doppelseitig,
        // sonst fehlen Blatt-Rückseiten.
        if (dst.HasProperty("_Cull"))
        {
            if (src.HasProperty("_Cull"))
                dst.SetFloat("_Cull", src.GetFloat("_Cull"));
            else if (HasVegetationProperties(src))
                dst.SetFloat("_Cull", 0f);
        }
        // Blätter/Gras matt: kein weißer Glanzschleier von der Sonne.
        if (HasVegetationProperties(src) && dst.HasProperty("_Smoothness"))
            dst.SetFloat("_Smoothness", 0f);

        Cache[src] = dst;
        return dst;
    }

    // Standard/Legacy-Lit-Eigenschaften auf URP Lit übertragen.
    static void CopyLitProperties(Material src, Material dst)
    {
        if (!CopyTexture(src, dst, "_BumpMap", "_NORMALMAP"))
            if (!CopyTexture(src, dst, "_Normal_Map", "_NORMALMAP", "_BumpMap"))
                CopyTexture(src, dst, "_Normal", "_NORMALMAP", "_BumpMap");
        if (src.HasProperty("_BumpScale") && dst.HasProperty("_BumpScale"))
            dst.SetFloat("_BumpScale", src.GetFloat("_BumpScale"));

        if (!CopyTexture(src, dst, "_MetallicGlossMap", "_METALLICSPECGLOSSMAP"))
            CopyTexture(src, dst, "_Metallic_Map", "_METALLICSPECGLOSSMAP",
                        "_MetallicGlossMap");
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


    // Echte Grundfarbe eines Pack-Materials finden. Reihenfolge:
    // Standard-Properties, dann Custom-Namen. Ist die Grundfarbe
    // (fast) weiß und das Material trägt Vegetations-Farben
    // (_TopColor/_BottomColor, Idyllic), ist Weiß nur der
    // neutrale Multiplikator – die Blattfarbe ist der Blend aus
    // Bottom (dunkel) und Top (hell). Eine echte Nicht-Weiß-
    // Grundfarbe (Gras_01 ist schon grün) bleibt dagegen stehen,
    // und Blumen (weiß + weiße Top/Bottom, Farbe in der Textur)
    // bleiben weiß.
    static Color ResolveBaseColor(Material src)
    {
        Color color = Color.white;
        bool found = false;
        foreach (string prop in new[]
                 { "_BaseColor", "_Color", "_TintColor", "_AlbedoColor",
                   "_MainColor", "_DiffuseColor" })
        {
            if (!src.HasProperty(prop)) continue;
            color = src.GetColor(prop);
            found = true;
            break;
        }
        if (IsNearWhite(color) && HasVegetationProperties(src))
        {
            Color top = FirstColor(src, Color.white, "_TopColor", "_Top_Color");
            Color bottom = FirstColor(src, top, "_BottomColor", "_Bottom_Color");
            Color leaf = Color.Lerp(bottom, top, 0.62f);
            leaf.a = 1f;
            if (!IsNearWhite(leaf)) color = leaf;
        }
        if (!found || IsNearWhite(color))
        {
            // Letzte Rettung nach Materialname, damit nie wieder
            // ein Baum weiß wird, nur weil ein Pack seine Farbe
            // in einer Property versteckt, die wir nicht kennen.
            string n = src.name.ToLowerInvariant();
            if (n.Contains("broadleaf") || n.Contains("willow") ||
                n.Contains("leaf") || n.Contains("leaves") ||
                n.Contains("bush") || n.Contains("grass"))
                color = new Color(0.08f, 0.32f, 0.05f, 1f);
            else if (n.Contains("bark") || n.Contains("trunk"))
                color = new Color(0.36f, 0.24f, 0.14f, 1f);
        }
        return color;
    }

    static bool HasVegetationProperties(Material src)
    {
        return src.HasProperty("_TopColor") || src.HasProperty("_Top_Color") ||
               src.HasProperty("_BottomColor") || src.HasProperty("_Bottom_Color");
    }

    static bool IsNearWhite(Color c)
    {
        return c.r > 0.92f && c.g > 0.92f && c.b > 0.92f;
    }

    static Color FirstColor(Material src, Color fallback, params string[] props)
    {
        foreach (string prop in props)
            if (src.HasProperty(prop)) return src.GetColor(prop);
        return fallback;
    }

    static float FirstFloat(Material src, float fallback, params string[] props)
    {
        foreach (string prop in props)
            if (src.HasProperty(prop)) return src.GetFloat(prop);
        return fallback;
    }

    static Texture FirstTexture(Material src, out string property,
                                params string[] props)
    {
        foreach (string prop in props)
        {
            if (!src.HasProperty(prop)) continue;
            Texture tex = src.GetTexture(prop);
            if (tex != null) { property = prop; return tex; }
        }
        property = null;
        return null;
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
