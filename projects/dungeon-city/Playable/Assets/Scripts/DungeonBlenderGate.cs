using UnityEngine;

// Blender-Ruinen-Tor (Janis, 27.12. 00:50: "kannst du was
// mit blender anfangen?" - "ja klar"). Erstes eigenes
// Blender-Modell statt Code-Kisten: ueberwuchertes Tor mit
// gebrochenem Ring wie Returnal Biom 1, zwei gemauerte
// Saeulen, Glyphen-Leuchten, Ranken, Moos, Truemmer.
// Gebaut per Blender-Python (build_gate.py), FBX auf Janis'
// PC in Assets/Resources/ExternalBlender/, PBR-Texturen
// CC0 Poly Haven (QUELLEN-BLENDER.txt). Nur Muster-Halle
// Suedwest als Blickfang in der Spawn-Blickachse, neben
// Janis' Weg-Kurve (Wege bleiben frei, Name enthaelt
// "Gate" = SweepKeep). Fehlt das Modell, Code-Fallback.
public static class DungeonBlenderGate
{
    // Oestlich der Spawn-Kurve (3,8)->(8,21), Blick vom
    // Spawn nach Nordosten faellt aufs Tor, Weg bleibt frei.
    static readonly Vector3 Pos = new Vector3(13.5f, 0f, 16.5f);
    static readonly Vector3 Spawn = new Vector3(3f, 0f, 6f);

    public static void Place(Transform parent)
    {
        if (parent == null) return;
        if (parent.Find("BlenderRuinGate") != null) return;

        var prefab = Resources.Load<GameObject>(
            "ExternalBlender/BlenderRuinGate");
        GameObject gate;
        if (prefab != null)
        {
            gate = Object.Instantiate(prefab);
            gate.name = "BlenderRuinGate";
            gate.transform.SetParent(parent, false);
            gate.transform.localPosition = Pos;
            gate.transform.localScale = Vector3.one * 0.92f;
            // Front (Stufen/Glyphen) zum Spawn drehen.
            Vector3 toSpawn = Spawn - Pos; toSpawn.y = 0f;
            gate.transform.localRotation =
                Quaternion.LookRotation(toSpawn.normalized, Vector3.up);
            ApplyMaterials(gate);
            AddColliders(gate);
            Debug.Log("Dungeon City: Blender-Ruinen-Tor in " +
                "Muster-Halle (eigenes Blender-Modell, " +
                "Spawn-Blickachse).");
        }
        else
        {
            gate = BuildFallback(parent);
            Debug.Log("Dungeon City: Blender-Modell fehlt, " +
                "Code-Fallback-Tor in Muster-Halle.");
        }

        // Farne am Fuss, wie ueberall in der Muster-Halle.
        var rng = new System.Random(27050);
        DungeonMoss.FernCluster(gate.transform,
            new Vector3(-3.4f, 0f, 1.2f), 1.2f, rng);
        DungeonMoss.FernCluster(gate.transform,
            new Vector3(3.4f, 0f, 1.2f), 1.2f, rng);
    }

    // Materialien per Name ersetzen: FBX-Materialien kaemen
    // sonst als Built-in-Rosa in URP. Stein bekommt die
    // CC0-PBR-Ziegel der Reel-Technik, Glyphen leuchten
    // (Bloom der Muster-Halle), Moos/Metall als Farbe.
    static void ApplyMaterials(GameObject gate)
    {
        Material stone = StonePbr(new Color(0.62f, 0.60f, 0.56f));
        Material stoneDark = StonePbr(new Color(0.34f, 0.38f, 0.36f));
        Material moss = DungeonCityVisuals.CreateMaterial(
            new Color(0.10f, 0.30f, 0.12f));
        Material metal = DungeonCityVisuals.CreateMaterial(
            new Color(0.12f, 0.14f, 0.16f));
        if (metal != null)
        {
            if (metal.HasProperty("_Metallic"))
                metal.SetFloat("_Metallic", 0.85f);
            if (metal.HasProperty("_Smoothness"))
                metal.SetFloat("_Smoothness", 0.55f);
        }
        Material glowTeal = Glow(new Color(0.05f, 0.85f, 0.85f), 2.6f);
        Material glowAmber = Glow(new Color(1f, 0.55f, 0.15f), 2.0f);

        foreach (var r in gate.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name : "";
                if (n.Contains("GateGlowAmber")) mats[i] = glowAmber;
                else if (n.Contains("GateGlow")) mats[i] = glowTeal;
                else if (n.Contains("GateMoss")) mats[i] = moss;
                else if (n.Contains("GateMetal")) mats[i] = metal;
                else if (n.Contains("GateStoneDark")) mats[i] = stoneDark;
                else if (n.Contains("GateStone")) mats[i] = stone;
                else mats[i] = stone;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    static Material StonePbr(Color tint)
    {
        var m = DungeonCityVisuals.CreateMaterial(tint);
        if (m == null) return null;
        Texture2D diff = Resources.Load<Texture2D>(
            "DungeonCity/pbr_brick_diff");
        Texture2D nor = Resources.Load<Texture2D>(
            "DungeonCity/pbr_brick_nor");
        Texture2D mask = Resources.Load<Texture2D>(
            "DungeonCity/pbr_brick_mask");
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
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.5f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        return m;
    }

    static Material Glow(Color color, float strength)
    {
        var m = DungeonCityVisuals.CreateMaterial(color);
        if (m == null) return null;
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * strength);
        }
        return m;
    }

    // Zwei Saeulen-Collider + Ring oben, Oeffnung bleibt
    // begehbar. Masse aus dem Blender-Modell (Saeulen bei
    // x = +-2.9, Ring-Mitte y = 3.95, Radius 2.75).
    static void AddColliders(GameObject gate)
    {
        foreach (float x in new[] { -2.9f, 2.9f })
        {
            var c = gate.AddComponent<BoxCollider>();
            c.center = new Vector3(x, 2.6f, 0f);
            c.size = new Vector3(1.9f, 5.2f, 1.7f);
        }
        var top = gate.AddComponent<BoxCollider>();
        top.center = new Vector3(0f, 6.1f, 0f);
        top.size = new Vector3(4.6f, 1.4f, 0.8f);
    }

    // Code-Fallback ohne FBX: zwei Saeulen + Balken +
    // Leuchtstreifen, gleiche Stelle/Groesse.
    static GameObject BuildFallback(Transform parent)
    {
        var gate = new GameObject("BlenderRuinGate");
        gate.transform.SetParent(parent, false);
        gate.transform.localPosition = Pos;
        Vector3 toSpawn = Spawn - Pos; toSpawn.y = 0f;
        gate.transform.localRotation =
            Quaternion.LookRotation(toSpawn.normalized, Vector3.up);
        Material stone = StonePbr(new Color(0.5f, 0.52f, 0.48f));
        Material glow = Glow(new Color(0.05f, 0.85f, 0.85f), 2.6f);
        foreach (float x in new[] { -2.9f, 2.9f })
            Part(gate.transform, new Vector3(x, 2.6f, 0f),
                new Vector3(1.6f, 5.2f, 1.3f), stone);
        Part(gate.transform, new Vector3(0f, 5.6f, 0f),
            new Vector3(7.4f, 0.8f, 1.1f), stone);
        Part(gate.transform, new Vector3(0f, 5.6f, 0.58f),
            new Vector3(3.2f, 0.14f, 0.06f), glow);
        AddColliders(gate);
        return gate;
    }

    static void Part(Transform parent, Vector3 pos, Vector3 scale,
        Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "BlenderGateFallbackTeil";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
        if (material != null)
            go.GetComponent<Renderer>().material = material;
    }
}
