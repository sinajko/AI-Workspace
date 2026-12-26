using UnityEngine;

// Muster-Halle Suedwest (Janis, 27.12. 00:43: "wir muessen
// die lvl richtig designen" - gewaehlt: "Eine Halle als
// Muster richtig schoen machen"). Plan:
// projects/dungeon-city/MUSTER-HALLE-PLAN.md
//
// Prinzip statt Stueckwerk: Zonen (Spawn-Platz, Stadtstrasse,
// Markt/Quest, Park/Fluss, Kampfplatz, Tore), Deko nur in
// Gruppen an Raendern/Ecken/Plaetzen, Plaetze und Wege frei,
// eine Lichtsprache (warmes Bernstein gegen tiefes Teal).
// Die Zufalls-Streuung wird in ReturnalBiome ueber
// MusterHall stark reduziert; hier kommen die kuratierten
// Gruppen dazu. Nur Suedwest-Halle, andere Hallen unveraendert,
// bis Janis das Muster abnimmt. Wege = seine Zeichnung.
public static class DungeonMusterHalle
{
    static readonly Color Warm = new Color(1f, 0.75f, 0.35f);
    static readonly Color Teal = new Color(0.06f, 0.50f, 0.52f);
    static readonly Color PinkNeon = new Color(0.85f, 0.30f, 0.55f);
    static readonly Color WoodDark = new Color(0.30f, 0.19f, 0.09f);
    static readonly Color Stone = new Color(0.10f, 0.14f, 0.13f);

    public static void Compose(Transform parent)
    {
        if (parent == null) return;
        var root = new GameObject("MusterHalle_Gruppen");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;
        var rng = new System.Random(27012);

        // 1. Spawn-Vista: Weg-Kurve (3,8)->(4,16) wird von
        // Laternen gerahmt, Leuchtpilz-Gruppen im Vordergrund
        // links/rechts wie im Trailer (stadt.webp), Wegweiser
        // am Spawn. Mitte bleibt frei - Blick nach Norden auf
        // Haeuserzeile, Torbogen und Klippen.
        Lantern(t, new Vector3(7.5f, 0f, 12f), Warm, true);
        Lantern(t, new Vector3(-1.2f, 0f, 17f), Warm, false);
        MushroomGroup(t, new Vector3(-1.6f, 0f, 5f), rng, 5);
        MushroomGroup(t, new Vector3(8.2f, 0f, 5.2f), rng, 4);
        Signpost(t, new Vector3(6.2f, 0f, 2.6f));

        // 2. Stadtstrasse: Pilz-Gruppen an den Hausfronten
        // suedlich der Kurve, eine Gruppe je Haus-Luecke -
        // nicht auf der Strasse, nicht einzeln verstreut.
        MushroomGroup(t, new Vector3(19f, 0f, 21.5f), rng, 3);
        MushroomGroup(t, new Vector3(32f, 0f, 22.5f), rng, 3);
        DungeonMoss.FernCluster(t, new Vector3(38.5f, 0f, 24f), 1.2f, rng);

        // 3. Markt-Rand: Kisten/Faesser als EINE Lager-Gruppe
        // suedostlich vom Markt, statt einzeln in der Halle.
#if UNITY_EDITOR
        DungeonAssetProps.TryPlaceCrateAt(t, new Vector3(33.6f, 0f, 22.6f), 15f, false);
        DungeonAssetProps.TryPlaceCrateAt(t, new Vector3(34.6f, 0f, 23.4f), -10f, true);
        DungeonAssetProps.TryPlaceBarrelAt(t, new Vector3(33.2f, 0f, 24.1f), 0f);
        DungeonAssetProps.TryPlaceBarrelAt(t, new Vector3(34.3f, 0f, 21.8f), 0f);
#endif

        // 4. Park/Fluss (Nordwest): Farne am Ostufer, ruhige
        // Zone, Statue bleibt das Ziel.
        DungeonMoss.FernCluster(t, new Vector3(15f, 0f, 44f), 1.4f, rng);
        DungeonMoss.FernCluster(t, new Vector3(18f, 0f, 50f), 1.2f, rng);
        MushroomGroup(t, new Vector3(12.5f, 0f, 47f), rng, 4);

        // 5. Kampfplatz (Ost-Mitte): Flaeche bewusst offen.
        // Nur die Suedost-Ecke bekommt eine Kristall-Gruppe
        // als Blickpunkt, Rand statt Mitte.
        CrystalGroup(t, new Vector3(52f, 0f, 7.5f), rng);
        DungeonMoss.FernCluster(t, new Vector3(50f, 0f, 10f), 1.1f, rng);

        // 6. Tore flankieren statt blockieren: Farne neben
        // Ost-Tor (z 24..36) und Nord-Tor (x 24..36),
        // Blickachsen und Fahrspuren bleiben frei.
        DungeonMoss.FernCluster(t, new Vector3(54f, 0f, 21.5f), 1.2f, rng);
        DungeonMoss.FernCluster(t, new Vector3(54f, 0f, 39.5f), 1.2f, rng);
        DungeonMoss.FernCluster(t, new Vector3(20.5f, 0f, 54.5f), 1.2f, rng);
        Lantern(t, new Vector3(40.5f, 0f, 53.5f), Warm, false);

        Debug.Log("Dungeon City: Muster-Halle Suedwest komponiert " +
            "(Zonen + Gruppen, Wege frei).");
    }

    // Warme Laterne: Holzpfosten, Arm, haengende Leuchte.
    // Echtes Licht nur am Spawn (Performance), sonst emissiv.
    static void Lantern(Transform parent, Vector3 pos, Color glow, bool realLight)
    {
        var g = new GameObject("MusterLaterne");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        Transform t = g.transform;
        Part(t, PrimitiveType.Cylinder, "MusterLaternePfosten",
            new Vector3(0f, 1.6f, 0f), new Vector3(0.14f, 3.2f, 0.14f),
            WoodDark, true);
        Part(t, PrimitiveType.Cube, "MusterLaterneArm",
            new Vector3(0.35f, 3.15f, 0f), new Vector3(0.85f, 0.09f, 0.09f),
            WoodDark, false);
        Part(t, PrimitiveType.Cube, "MusterLaterneGehaeuse",
            new Vector3(0.72f, 2.82f, 0f), new Vector3(0.34f, 0.46f, 0.34f),
            Stone, false);
        Part(t, PrimitiveType.Sphere, "MusterLaterneLicht",
            new Vector3(0.72f, 2.82f, 0f), new Vector3(0.24f, 0.32f, 0.24f),
            glow, false, true);
        if (realLight)
        {
            var lightGo = new GameObject("MusterLaterneLichtQuelle");
            lightGo.transform.SetParent(t, false);
            lightGo.transform.localPosition = new Vector3(0.72f, 2.82f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = glow;
            light.range = 11f;
            light.intensity = 2.2f;
        }
    }

    // Leuchtpilz-Gruppe wie Trailer-Vordergrund: grosse und
    // kleine Pilze eng zusammen, Teal + ein Pink-Akzent.
    static void MushroomGroup(Transform parent, Vector3 pos,
        System.Random rng, int count)
    {
        var g = new GameObject("MusterPilzGruppe");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        Transform t = g.transform;
        for (int i = 0; i < count; i++)
        {
            float s = i == 0 ? 1.5f : 0.55f + (float)rng.NextDouble() * 0.8f;
            Vector3 p = new Vector3(
                (float)rng.NextDouble() * 1.6f - 0.8f, 0f,
                (float)rng.NextDouble() * 1.6f - 0.8f);
            Part(t, PrimitiveType.Cylinder, "MusterPilzStiel",
                p + new Vector3(0f, 0.32f * s, 0f),
                new Vector3(0.16f * s, 0.64f * s, 0.16f * s),
                new Color(0.75f, 0.78f, 0.72f), false);
            Color cap = i == 1 ? PinkNeon : Teal;
            Part(t, PrimitiveType.Sphere, "MusterPilzKappe",
                p + new Vector3(0f, 0.72f * s, 0f),
                new Vector3(0.85f * s, 0.38f * s, 0.85f * s),
                cap, false, true);
        }
        DungeonMoss.FernCluster(t, new Vector3(0.9f, 0f, 0.4f), 0.9f, rng);
    }

    // Kristall-Gruppe in der Kampfplatz-Ecke: drei schiefe
    // Teal-Kristalle auf Stein-Sockel, ein Blickpunkt.
    static void CrystalGroup(Transform parent, Vector3 pos, System.Random rng)
    {
        var g = new GameObject("MusterKristallGruppe");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        Transform t = g.transform;
        Part(t, PrimitiveType.Sphere, "MusterKristallSockel",
            new Vector3(0f, 0.18f, 0f), new Vector3(1.7f, 0.5f, 1.7f),
            Stone, true);
        float[] heights = { 1.9f, 1.25f, 0.85f };
        for (int i = 0; i < heights.Length; i++)
        {
            float h = heights[i];
            var c = Part(t, PrimitiveType.Cube, "MusterKristall",
                new Vector3((i - 1) * 0.45f, h * 0.5f + 0.25f, (i % 2) * 0.3f - 0.15f),
                new Vector3(0.34f, h, 0.34f), Teal, false, true);
            c.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 14f - 7f, i * 35f,
                (float)rng.NextDouble() * 14f - 7f);
        }
    }

    // Wegweiser am Spawn: Stadt nach Norden, Markt nach Osten.
    static void Signpost(Transform parent, Vector3 pos)
    {
        var g = new GameObject("MusterWegweiser");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        Transform t = g.transform;
        Part(t, PrimitiveType.Cylinder, "MusterWegweiserPfosten",
            new Vector3(0f, 1.2f, 0f), new Vector3(0.14f, 2.4f, 0.14f),
            WoodDark, true);
        var north = Part(t, PrimitiveType.Cube, "MusterWegweiserNord",
            new Vector3(0f, 2.05f, 0.55f), new Vector3(0.08f, 0.28f, 1.3f),
            Warm, false, true);
        north.transform.localRotation = Quaternion.Euler(0f, 0f, 3f);
        var east = Part(t, PrimitiveType.Cube, "MusterWegweiserOst",
            new Vector3(0.55f, 1.65f, 0f), new Vector3(1.3f, 0.28f, 0.08f),
            Teal, false, true);
        east.transform.localRotation = Quaternion.Euler(0f, 0f, -3f);
    }

    static GameObject Part(Transform parent, PrimitiveType type, string name,
        Vector3 pos, Vector3 scale, Color color, bool keepCollider,
        bool unlit = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (!keepCollider)
            DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
        var m = DungeonCityVisuals.CreateMaterial(color, unlit);
        if (m != null) go.GetComponent<Renderer>().material = m;
        return go;
    }
}
