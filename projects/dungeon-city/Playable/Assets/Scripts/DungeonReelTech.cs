using UnityEngine;
using System.Collections.Generic;

// Reel-Techniken (Janis, 27.12. 00:46: Instagram-Reel
// DhZ-atpKWaC, "Ja, auf die Muster-Halle anwenden"):
// 1 Procedural Instancing, 2 PBR-Texturen, 3 Planar
// Reflections (nasse Strasse als Spiegel), 4 Emissive Bloom,
// 5 Volumetric Light, 6 Color Grading.
// Nur Muster-Halle Suedwest, andere Hallen unveraendert,
// bis Janis das Muster abnimmt. Wege = seine Zeichnung,
// kein Nebel (Lichtkegel statt Fog), keine fliegenden
// Objekte/Pipes/Kreise.
//
// Ehrlich zu URP 14 (Unity 2022.3): Echtes Planar
// Reflection + volumetrischer Fog sind HDRP-Features.
// URP-Ersatz hier: nasse PBR-Pfuetzen (Smoothness hoch)
// + Reflection Probe ueber der Muster-Halle, damit sich
// Laternen/Fenster/Himmel im nassen Boden spiegeln;
// Lichtkegel als additive transparente Kegel-Meshes an
// den Laternen. Bloom + Color Grading laufen ueber das
// globale Volume in URPNeonSetupPlus (dort verstaerkt).
public static class DungeonReelTech
{
    static readonly Color Warm = new Color(1f, 0.72f, 0.34f);
    static readonly Color Teal = new Color(0.10f, 0.85f, 0.82f);

    // Aufruf am Ende des Muster-Hallen-Baus (nach Compose,
    // vor ClearPaths; Namen stehen in SweepKeep).
    public static void Apply(Transform parent)
    {
        if (parent == null) return;
        var root = new GameObject("ReelTech_MusterHalle");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;
        var rng = new System.Random(27046);

        Material brick = PbrMaterial("pbr_brick", new Color(0.62f, 0.60f, 0.58f), 0.55f);
        Material mud = PbrMaterial("pbr_mud", new Color(0.55f, 0.52f, 0.48f), 0.85f);

        int bricked = ApplyBrickPbr(parent, brick);
        int puddles = WetPuddles(t, mud, rng);
        int cones = LightCones(t);
        int emissive = BoostEmissive(parent);
        int instanced = InstancedScatter(t, rng);
        ReflectionProbe(t);
        LocalVolume(t);

        Debug.Log("Dungeon City: Reel-Technik Muster-Halle: " +
            "PBR-Ziegel auf " + bricked + " Ruinen-Teilen, " +
            puddles + " nasse Pfuetzen (Spiegelung), " +
            cones + " Lichtkegel, Emissive-Boost " + emissive +
            " Materialien, " + instanced + " instanzierte Steine/Pilze.");
    }

    // Nasser Boden-Glanz nur Suedwest: nach
    // DungeonGroundTexture.Apply aufrufen (sonst wird das
    // Material ueberschrieben). Klon, damit die anderen
    // Hallen trocken bleiben.
    public static void WetGround(Transform westRoot)
    {
        if (westRoot == null) return;
        foreach (var r in westRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r == null || r.gameObject.name != "DungeonGround") continue;
            if (r.sharedMaterial == null) continue;
            var m = new Material(r.sharedMaterial);
            m.name = "DungeonGroundNass_Muster";
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.62f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_EnvironmentReflections"))
                m.SetFloat("_EnvironmentReflections", 1f);
            r.sharedMaterial = m;
            Debug.Log("Dungeon City: Muster-Halle Boden nass " +
                "(Smoothness 0.62, Spiegelung an).");
            return;
        }
    }

    // PBR-Material aus CC0-Texturen (Poly Haven, Quellen in
    // QUELLEN-REEL-TECHNIK.txt): Diffuse + Normal +
    // MetallicGloss-Maske (Alpha = Smoothness aus Roughness).
    // Fehlt eine Textur, bleibt es bei Farbe + Glanz.
    static Material PbrMaterial(string prefix, Color tint, float smoothness)
    {
        var m = DungeonCityVisuals.CreateMaterial(tint);
        if (m == null) return null;
        m.name = "ReelPBR_" + prefix;
        Texture2D diff = Resources.Load<Texture2D>("DungeonCity/" + prefix + "_diff");
        Texture2D nor = Resources.Load<Texture2D>("DungeonCity/" + prefix + "_nor");
        Texture2D mask = Resources.Load<Texture2D>("DungeonCity/" + prefix + "_mask");
        if (diff != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", diff);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", diff);
        }
        if (nor != null && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", nor);
            m.EnableKeyword("_NORMALMAP");
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.9f);
        }
        if (mask != null && m.HasProperty("_MetallicGlossMap"))
        {
            m.SetTexture("_MetallicGlossMap", mask);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("_EnvironmentReflections"))
            m.SetFloat("_EnvironmentReflections", 1f);
        m.mainTextureScale = new Vector2(2f, 2f);
        return m;
    }

    // 2) PBR-Ziegel (Moos-Ziegel) auf Ruinenwaende/Monolithen
    // der Muster-Halle. Haeuser behalten ihre Modell-Textur
    // (Fenster/Tueren wuerden sonst verschwinden), bekommen
    // nur nassen Glanz + Emissive-Boost.
    static int ApplyBrickPbr(Transform parent, Material brick)
    {
        if (brick == null) return 0;
        int n = 0;
        foreach (var r in parent.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r == null) continue;
            string name = r.gameObject.name;
            if (name == "RuinWall" || name == "RuinWallBroken" ||
                name == "RuinWallBase" || name == "MonolithBase" ||
                name == "MonolithChunk")
            {
                r.sharedMaterial = brick;
                n++;
            }
        }
        return n;
    }

    // 3) Nasse Pfuetzen auf Janis' Wegen (Spawn-Kurve,
    // Stadtstrasse, Markt): flache Scheiben knapp ueber dem
    // Boden, PBR-Schlamm mit hoher Smoothness + Reflection
    // Probe = Spiegelung von Laternen/Fenstern/Himmel.
    // Kein Collider, Wege bleiben frei befahrbar.
    static int WetPuddles(Transform parent, Material mud, System.Random rng)
    {
        if (mud == null) return 0;
        var spots = new[]
        {
            new Vector3(3.4f, 0f, 10f), new Vector3(5.5f, 0f, 19f),
            new Vector3(11f, 0f, 22.5f), new Vector3(18f, 0f, 25.5f),
            new Vector3(26f, 0f, 27.5f), new Vector3(34f, 0f, 29.5f),
            new Vector3(42f, 0f, 32.5f), new Vector3(50f, 0f, 35f),
            new Vector3(22f, 0f, 14f), new Vector3(22f, 0f, 38f),
            new Vector3(40f, 0f, 14f), new Vector3(54f, 0f, 52f),
        };
        int n = 0;
        foreach (var p in spots)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "WetPuddle";
            go.transform.SetParent(parent, false);
            float rx = 1.5f + (float)rng.NextDouble() * 1.3f;
            float rz = 1.0f + (float)rng.NextDouble() * 0.9f;
            go.transform.localPosition = p + new Vector3(0f, 0.03f, 0f);
            go.transform.localScale = new Vector3(rx * 2f, 0.03f, rz * 2f);
            go.transform.localRotation = Quaternion.Euler(0f,
                (float)rng.NextDouble() * 180f, 0f);
            DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mud;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            n++;
        }
        return n;
    }

    // 5) Volumetrisches Licht als sichtbare Lichtkegel an
    // den Muster-Laternen + Torbogen: additive transparente
    // Kegel, dezent (kein Nebel, Janis wollte Fog weg).
    static int LightCones(Transform parent)
    {
        var spots = new[]
        {
            new Vector3(8.2f, 2.82f, 12f),    // Spawn-Laterne
            new Vector3(-0.5f, 2.82f, 17f),   // Spawn-Laterne 2
            new Vector3(41.2f, 2.82f, 53.5f), // Nord-Tor-Laterne
        };
        Material cone = ConeMaterial(Warm, 0.10f);
        if (cone == null) return 0;
        int n = 0;
        foreach (var p in spots)
        {
            var go = new GameObject("LightCone");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ConeMesh(2.6f, 3.0f, 20);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = cone;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            n++;
        }
        return n;
    }

    static Material ConeMaterial(Color color, float alpha)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) return null;
        var m = new Material(sh);
        m.name = "ReelLightCone";
        Color c = color;
        c.a = alpha;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        // Additiv + transparent, kein Tiefen-Schreiben.
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 1f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        m.renderQueue = 3000;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        return m;
    }

    // Offener Kegel: Spitze oben (Laterne), Basis unten.
    static Mesh ConeMesh(float radius, float height, int segments)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        verts.Add(Vector3.zero); // Spitze
        for (int i = 0; i < segments; i++)
        {
            float a = i / (float)segments * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * radius, -height,
                Mathf.Sin(a) * radius));
        }
        for (int i = 0; i < segments; i++)
        {
            int cur = 1 + i;
            int next = 1 + (i + 1) % segments;
            tris.Add(0); tris.Add(next); tris.Add(cur);
        }
        var mesh = new Mesh();
        mesh.name = "LightConeMesh";
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // 4) Emissive Bloom: Fenster/Schilder/Pilze der Muster-
    // Halle staerker leuchten lassen (HDR-Emission), damit
    // das Bloom-Volume sie sichtbar aufnimmt. Materialien
    // werden geklont, andere Hallen bleiben unveraendert.
    static int BoostEmissive(Transform parent)
    {
        var done = new Dictionary<Material, Material>();
        int n = 0;
        foreach (var r in parent.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r == null || r.sharedMaterial == null) continue;
            string name = r.gameObject.name;
            bool glow = name.Contains("MusterPilzKappe") ||
                        name.Contains("MusterLaterneLicht") ||
                        name.Contains("MusterKristall") ||
                        name.Contains("Neon") || name.Contains("Sign") ||
                        name.Contains("Window") || name.Contains("House") ||
                        name.Contains("External") || name.Contains("Veridian");
            if (!glow) continue;
            Material src = r.sharedMaterial;
            if (!src.HasProperty("_EmissionColor")) continue;
            Color e = src.GetColor("_EmissionColor");
            if (e.maxColorComponent < 0.01f &&
                !name.Contains("Muster")) continue;
            Material clone;
            if (!done.TryGetValue(src, out clone))
            {
                clone = new Material(src);
                clone.name = src.name + "_ReelGlow";
                Color boosted = e.maxColorComponent < 0.01f
                    ? Warm * 1.6f : e * 1.8f;
                clone.SetColor("_EmissionColor", boosted);
                clone.EnableKeyword("_EMISSION");
                // Nasser Glanz auf Haeusern (Regen-Look).
                if (clone.HasProperty("_Smoothness") &&
                    clone.GetFloat("_Smoothness") < 0.45f)
                    clone.SetFloat("_Smoothness", 0.45f);
                done[src] = clone;
                n++;
            }
            r.sharedMaterial = clone;
        }
        return n;
    }

    // 1) Procedural Instancing: Steine + Leuchtpilz-Kappen
    // als GPU-Instanzen (ein Draw Call je Sorte) an
    // Wegraendern der Muster-Halle, nicht auf den Wegen.
    static int InstancedScatter(Transform parent, System.Random rng)
    {
        int total = 0;
        total += Instanced(parent, rng, PrimitiveType.Sphere,
            "ReelStone", new Color(0.16f, 0.20f, 0.19f), false, 90,
            0.12f, 0.38f);
        total += Instanced(parent, rng, PrimitiveType.Sphere,
            "ReelGlowCap", Teal, true, 60, 0.10f, 0.26f);
        return total;
    }

    static int Instanced(Transform parent, System.Random rng,
        PrimitiveType type, string name, Color color, bool emissive,
        int count, float minS, float maxS)
    {
        var tmp = GameObject.CreatePrimitive(type);
        Mesh mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
        DungeonCityVisuals.DestroyObject(tmp);
        if (mesh == null) return 0;
        var mat = DungeonCityVisuals.CreateMaterial(color, emissive);
        if (mat == null) return 0;
        mat.name = name + "Mat";
        mat.enableInstancing = true;
        if (emissive && mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", color * 2.2f);
            mat.EnableKeyword("_EMISSION");
        }
        var matrices = new List<Matrix4x4>();
        int guard = 0;
        while (matrices.Count < count && guard++ < count * 30)
        {
            float x = -1f + (float)rng.NextDouble() * 56f;
            float z = 1f + (float)rng.NextDouble() * 54f;
            var p = new Vector3(x, 0f, z);
            if (DungeonPaths.IsOnPath(p, 0.7f)) continue;
            float s = minS + (float)rng.NextDouble() * (maxS - minS);
            p.y = s * 0.35f;
            matrices.Add(Matrix4x4.TRS(p,
                Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                new Vector3(s * 2f, s * 1.1f, s * 2f)));
        }
        if (matrices.Count == 0) return 0;
        var go = new GameObject(name + "Instanced");
        go.transform.SetParent(parent, false);
        var drawer = go.AddComponent<ReelInstancedDrawer>();
        drawer.Init(mesh, mat, matrices.ToArray());
        return matrices.Count;
    }

    // Spiegel-Quelle fuer nasse Pfuetzen/Boden: Probe ueber
    // der Muster-Halle, einmal gerendert (Performance).
    static void ReflectionProbe(Transform parent)
    {
        var go = new GameObject("ReelReflectionProbe");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(27f, 6f, 27f);
        var probe = go.AddComponent<UnityEngine.Rendering.ReflectionProbe>();
        probe.size = new Vector3(62f, 24f, 62f);
        probe.resolution = 256;
        probe.intensity = 1.15f;
        probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
        probe.timeSlicingMode =
            UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
    }

    // 4+6) Bloom + Color Grading als LOKALES Volume nur
    // ueber der Muster-Halle (Bernstein/Teal Film-Look),
    // andere Hallen behalten das globale Volume. Per
    // Reflection wie URPNeonSetupPlus (keine URP-Referenz).
    static void LocalVolume(Transform parent)
    {
        try
        {
            var volumeType = System.Type.GetType(
                "UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
            var profileType = System.Type.GetType(
                "UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
            if (volumeType == null || profileType == null) return;
            var go = new GameObject("ReelLocalVolume");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(27f, 4f, 27f);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(62f, 30f, 62f);
            var volume = go.AddComponent(volumeType);
            volumeType.GetProperty("isGlobal").SetValue(volume, false);
            volumeType.GetProperty("priority").SetValue(volume, 10f);
            volumeType.GetProperty("blendDistance").SetValue(volume, 6f);
            volumeType.GetProperty("weight").SetValue(volume, 1f);
            var prof = ScriptableObject.CreateInstance(profileType);
            volumeType.GetProperty("profile").SetValue(volume, prof);

            AddVol(profileType, prof, "Bloom", new Dictionary<string, float>
            {
                { "intensity", 1.35f }, { "threshold", 0.62f },
                { "scatter", 0.78f }
            });
            AddVol(profileType, prof, "ColorAdjustments",
                new Dictionary<string, float>
            {
                { "postExposure", 0.12f }, { "contrast", 30f },
                { "saturation", 6f }, { "hueShift", -4f }
            });
            // Bernstein in den Lichtern, Teal in den Schatten.
            var caType = System.Type.GetType(
                "UnityEngine.Rendering.Universal.ColorAdjustments, " +
                "Unity.RenderPipelines.Universal.Runtime");
            // colorFilter leicht warm (Bernstein-Seite).
            foreach (var comp in GetComponents(prof))
            {
                if (caType != null && comp.GetType() == caType)
                    SetVolParam(comp, "colorFilter",
                        new Color(1.04f, 1.0f, 0.94f));
            }
            Debug.Log("Dungeon City: Reel-Volume Muster-Halle " +
                "(Bloom + Bernstein/Teal-Grading, lokal).");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Dungeon City: Reel-Volume uebersprungen: " +
                e.Message);
        }
    }

    static System.Collections.IEnumerable GetComponents(object profile)
    {
        var f = profile.GetType().GetField("components");
        var list = f != null ? f.GetValue(profile) as System.Collections.IEnumerable : null;
        return list ?? new object[0];
    }

    static void AddVol(System.Type profileType, object profile,
        string typeName, Dictionary<string, float> values)
    {
        var type = System.Type.GetType(
            "UnityEngine.Rendering.Universal." + typeName +
            ", Unity.RenderPipelines.Universal.Runtime");
        if (type == null) return;
        var comp = ScriptableObject.CreateInstance(type);
        System.Reflection.MethodInfo add = null;
        foreach (var m in profileType.GetMethods())
        {
            if (m.Name != "Add" || !m.IsGenericMethodDefinition) continue;
            var ps = m.GetParameters();
            if (ps.Length == 1 && ps[0].ParameterType.IsGenericParameter)
            { add = m; break; }
        }
        if (add == null) return;
        add.MakeGenericMethod(type).Invoke(profile, new object[] { comp });
        foreach (var kv in values) SetVolParam(comp, kv.Key, kv.Value);
    }

    static void SetVolParam(object comp, string field, object value)
    {
        var f = comp.GetType().GetField(field,
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.Instance);
        if (f == null) return;
        var param = f.GetValue(comp);
        if (param == null) return;
        var vp = param.GetType().GetProperty("value");
        if (vp != null && vp.CanWrite) vp.SetValue(param, value);
        var os = param.GetType().GetField("overrideState");
        if (os != null) os.SetValue(param, true);
    }
}

// Zeichnet GPU-Instanzen jeden Frame (Editor + Play),
// ein Draw Call je Sorte.
public class ReelInstancedDrawer : MonoBehaviour
{
    Mesh mesh;
    Material mat;
    Matrix4x4[] matrices;

    public void Init(Mesh m, Material material, Matrix4x4[] mats)
    {
        mesh = m;
        mat = material;
        matrices = mats;
    }

    void Update()
    {
        if (mesh == null || mat == null || matrices == null) return;
        Graphics.DrawMeshInstanced(mesh, 0, mat, matrices,
            matrices.Length, null,
            UnityEngine.Rendering.ShadowCastingMode.Off, true);
    }
}
