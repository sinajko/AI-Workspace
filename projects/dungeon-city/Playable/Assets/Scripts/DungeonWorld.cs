using UnityEngine;

// DungeonWorld: aus dem Level eine schöne Welt machen (Janis,
// 26.12.: "Jetzt nimm das alles und mach eine schöne Welt draus"
// + "Ein Weg, der von vorne bis hinten durchgeht").
//
// Die Hauptstraße selbst baut ArenaRooms (breite Avenue vom Spawn
// durch den Durchgang bis ans hintere Ende der Ost-Halle, siehe
// dort) – hier kommt die Welt darum herum:
// - West-Halle = bewohnte Stadt: Marktplatz am Safe Room (Stände,
//   Bänke, Pflanzkübel, Banner, warmes Licht), Lagerfeuer-Platz,
//   Brunnen, Park-Ecke im Nordwesten, warme Laternen an der
//   Hauptstraße.
// - Ost-Halle = wilde Ruinen-Landschaft: Friedhof im Südosten,
//   Ruinen im Nordwesten, kaputter Karren, Schrott-Haufen, kalte
//   Cyan-Laternen und Runensteine als Wegführung.
// - Durchgang = Tor-Moment: zwei Säulen mit Balken und Neon-
//   Streifen, Banner, Kohlenbecken, Runen-Ring und Wegweiser auf
//   einem kleinen Platz (BuildPassagePlaza, Welt-Koordinaten).
//   Dazu springen kleine elektrische Lichtbögen zwischen den
//   Glühkugeln der Torsäulen (GateElectricArc, nur Play Mode).
// - Flussufer: Steine und Schilf entlang beider Flüsse, damit die
//   Ufer nicht kahl sind (Brücken bleiben frei).
//
// Alles aus Code-Primitiven plus Pack-Props (EMBERHOLD/Gridness,
// nur im Editor – im Player-Build bleibt die Code-Deko). Alle
// Positionen per Skript geprüft: nichts auf Wegen (Hauptstraße,
// Ring, Abzweige), nichts in Flüssen, nichts auf Spawn/Safe Room/
// Questgeber/Cyborg-Wache/Lava, nichts unter y=0. Kleine Deko ohne
// Collider, grosse Stücke (Brunnen, Ruinenmauern, Torsäulen) mit
// Collider – der Pfadfinder-Grid baut sich danach neu und routet
// drumherum. Echte Lichter nur wenige (Markt, Lagerfeuer,
// Friedhof, Ruinen; Laternen leuchten nur emissiv) – mobile-ready.
public static class DungeonWorld
{
    static readonly Color WarmGlow = new Color(1f, 0.75f, 0.35f);
    static readonly Color ColdGlow = new Color(0.08f, 0.38f, 0.48f);
    static readonly Color Wood = new Color(0.42f, 0.28f, 0.13f);
    static readonly Color WoodDark = new Color(0.30f, 0.19f, 0.09f);
    static readonly Color StoneGrey = new Color(0.32f, 0.31f, 0.30f);

    // Deko einer Level-Hälfte. parent steht beim Bau auf (0,0,0),
    // alle Positionen sind lokale Hallen-Koordinaten (Ost-Halle
    // wird danach um 60 m verschoben, wie alles andere auch).
    // Läuft NACH ArenaRooms/ReturnalBiome/Props, damit IsOnPath und
    // IsInRiver die fertigen Wege/Flüsse kennen.
    public static void BuildHalfDeco(Transform parent, ArenaRooms.Room[] rooms, int seed, bool east)
    {
        if (parent == null) return;
        var rng = new System.Random(seed + 999);
        var root = new GameObject(east ? "WeltDeko_Wildnis" : "WeltDeko_Stadt");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;

        MainRoadLamps(t, east, rng);
        MainRoadEdgeStones(t, east, rng);
        LanternStrings(t); // Lichterketten ueber der Hauptstrasse, alle Hallen
        StrayStreet(t, east, rng); // Stray-Gassenstadt an der Avenue
        Riverbanks(t, rng);

        if (!east)
        {
            MarketPlace(t, rng);
            CampfirePlace(t, rng);
            Fountain(t, new Vector3(21.5f, 0f, 34f));
            ParkCorner(t, rng);
        }
        else
        {
            Graveyard(t, rng);
            Ruins(t, rng);
            BrokenCart(t, new Vector3(36f, 0f, 26.8f), -25f, rng);
            ScrapPile(t, new Vector3(8f, 0f, 34f), rng);
            ScrapPile(t, new Vector3(32f, 0f, 8.5f), rng);
            ScrapPile(t, new Vector3(48f, 0f, 40f), rng);
            // End-Platz der Hauptstraße vor Haus 2: Stein-Scheibe
            // mit Runen-Ring, damit das hintere Ende der Welt ein
            // Ziel ist und nicht einfach aufhört.
            EndPlaza(t, new Vector3(49.8f, 0f, 27.5f));
        }
    }

    // Tor-Platz am Durchgang zwischen West- und Ost-Halle
    // (Welt-Koordinaten, parent steht auf (0,0,0)): zwei Säulen in
    // der Wandlinie (Öffnung z=24..36 bleibt frei), Balken mit
    // Neon-Streifen darüber, Banner, Kohlenbecken, Runen-Ring,
    // Wegweiser und zwei Laternen am Verbinder-Weg. GateElectricArc
    // lässt im Play Mode kleine Lichtbögen zwischen den Säulen-
    // Glühkugeln springen (kein Collider, Öffnung bleibt frei).
    // zOffset: 0 = Süd-Tor (z=30), 60 = Nord-Tor (z=90) der
    // doppelt so großen Map. Alle Positionen unten sind relativ
    // zu z=30 gebaut und werden um zOffset verschoben.
    public static void BuildPassagePlaza(Transform parent, float zOffset = 0f)
    {
        if (parent == null) return;
        var root = new GameObject("WeltDeko_Tor");
        root.transform.position = new Vector3(0f, 0f, zOffset);
        root.transform.SetParent(parent, false);
        root.AddComponent<GateElectricArc>();
        Transform t = root.transform;
        var rng = new System.Random(4711);

        // Platz-Scheibe unter dem Verbinder-Weg.
        var disc = Part(t, PrimitiveType.Cylinder, "WorldGatePlaza",
            new Vector3(57f, 0.025f, 30f), new Vector3(8.4f, 0.05f, 8.4f),
            new Color(0.30f, 0.27f, 0.24f), false);
        var discMat = DungeonAssetProps.CobbleMaterial(3, new Vector2(3f, 3f),
            new Color(0.88f, 0.82f, 0.72f));
        if (discMat == null)
            discMat = DungeonCityVisuals.CreateTexturedMaterial("floor_stone", new Vector2(3f, 3f));
        if (discMat != null)
        {
            if (discMat.HasProperty("_BaseColor")) discMat.SetColor("_BaseColor", new Color(0.85f, 0.78f, 0.68f));
            if (discMat.HasProperty("_Color")) discMat.SetColor("_Color", new Color(0.85f, 0.78f, 0.68f));
            disc.GetComponent<Renderer>().material = discMat;
        }
        // Runen-Ring auf dem Platz (Wegführung durchs Tor).
        // Runen-Ring entfernt (Janis, 26.12. 22:32: „runray").

        // Torsäulen in der Wandlinie, ausserhalb der Öffnung.
        GatePillar(t, new Vector3(57f, 0f, 23f));
        GatePillar(t, new Vector3(57f, 0f, 37f));
        // Balken über der Öffnung mit Neon-Streifen darunter.
        Part(t, PrimitiveType.Cube, "WorldGateBeam",
            new Vector3(57f, 3.75f, 30f), new Vector3(0.9f, 0.5f, 14.5f), WoodDark, false);
        Part(t, PrimitiveType.Cube, "WorldGateNeon",
            new Vector3(57f, 3.45f, 30f), new Vector3(0.2f, 0.08f, 13f), ColdGlow, false, true);

#if UNITY_EDITOR
        // Banner an den Säulen (Westseite) + Kohlenbecken an den
        // vier Platz-Ecken. Fehlt das Pack, bleibt das Tor wie es ist.
        // Kleine Banner flach an der Westseite der Tor-Säulen
        // (Oberkante y=3,25, Skala 0,5 – vorher Riesenteile bei
        // y=0, die aus dem Level hingen, Janis 26.12.).
        DungeonAssetProps.TryPlaceBannerAt(t, new Vector3(56.28f, 3.25f, 23f), -90f, 0.5f);
        DungeonAssetProps.TryPlaceBannerAt(t, new Vector3(56.28f, 3.25f, 37f), -90f, 0.5f);
        DungeonAssetProps.TryPlaceBrazierAt(t, new Vector3(55.6f, 0f, 24.6f), 0f);
        DungeonAssetProps.TryPlaceBrazierAt(t, new Vector3(55.6f, 0f, 35.4f), 0f);
        DungeonAssetProps.TryPlaceBrazierAt(t, new Vector3(58.4f, 0f, 24.6f), 0f);
        DungeonAssetProps.TryPlaceBrazierAt(t, new Vector3(58.4f, 0f, 35.4f), 0f);
#endif

        // Wegweiser westlich vom Tor: Stadt zurück, Wildnis vor.
        Signpost(t, new Vector3(54.8f, 0f, 32.8f));
        // Laternen am Verbinder-Weg (warm West, kalt Ost).
        Lamp(t, new Vector3(52f, 0f, 31.2f), WarmGlow);
        Lamp(t, new Vector3(62f, 0f, 31.2f), ColdGlow);
        _ = rng;
    }

    // Tor-Platz am Nord-Durchgang (Map doppelt so groß):
    // Säulen in der Wandlinie z=57 bei gateX-7/gateX+7 (Öffnung
    // x 24..36 bzw. 84..96 bleibt frei), Balken mit Neon darüber,
    // Runen-Ring und Laternen am Verbinder-Weg.
    public static void BuildNorthGatePlaza(Transform parent, float gateX)
    {
        if (parent == null) return;
        var root = new GameObject("WeltDeko_NordTor");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;
        float gz = 57f;
        var disc = Part(t, PrimitiveType.Cylinder, "WorldNorthGatePlaza",
            new Vector3(gateX, 0.025f, gz), new Vector3(8.4f, 0.05f, 8.4f),
            new Color(0.30f, 0.27f, 0.24f), false);
        var discMat = DungeonAssetProps.CobbleMaterial(7, new Vector2(3f, 3f),
            new Color(0.88f, 0.82f, 0.72f));
        if (discMat == null)
            discMat = DungeonCityVisuals.CreateTexturedMaterial("floor_stone", new Vector2(3f, 3f));
        if (discMat != null)
        {
            if (discMat.HasProperty("_BaseColor")) discMat.SetColor("_BaseColor", new Color(0.85f, 0.78f, 0.68f));
            if (discMat.HasProperty("_Color")) discMat.SetColor("_Color", new Color(0.85f, 0.78f, 0.68f));
            disc.GetComponent<Renderer>().material = discMat;
        }
        // Runen-Ring entfernt (Janis, 26.12. 22:32: „runray").
        GatePillar(t, new Vector3(gateX - 7f, 0f, gz));
        GatePillar(t, new Vector3(gateX + 7f, 0f, gz));
        Part(t, PrimitiveType.Cube, "WorldNorthGateBeam",
            new Vector3(gateX, 3.75f, gz), new Vector3(14.5f, 0.5f, 0.9f), WoodDark, false);
        Part(t, PrimitiveType.Cube, "WorldNorthGateNeon",
            new Vector3(gateX, 3.45f, gz), new Vector3(13f, 0.08f, 0.2f), ColdGlow, false, true);
#if UNITY_EDITOR
        DungeonAssetProps.TryPlaceBannerAt(t, new Vector3(gateX - 7f, 3.25f, gz - 0.72f), 0f, 0.5f);
        DungeonAssetProps.TryPlaceBannerAt(t, new Vector3(gateX + 7f, 3.25f, gz - 0.72f), 0f, 0.5f);
        DungeonAssetProps.TryPlaceBrazierAt(t, new Vector3(gateX - 5.4f, 0f, gz - 1.4f), 0f);
        DungeonAssetProps.TryPlaceBrazierAt(t, new Vector3(gateX + 5.4f, 0f, gz - 1.4f), 0f);
        DungeonAssetProps.TryPlaceBrazierAt(t, new Vector3(gateX - 5.4f, 0f, gz + 1.4f), 0f);
        DungeonAssetProps.TryPlaceBrazierAt(t, new Vector3(gateX + 5.4f, 0f, gz + 1.4f), 0f);
#endif
        Signpost(t, new Vector3(gateX + 4.6f, 0f, gz - 2.2f)); // neben der Fahrspur (Tor-Schneise frei, Janis 26.12. 20:05)
        Lamp(t, new Vector3(gateX - 3.4f, 0f, gz - 5f), WarmGlow);
        Lamp(t, new Vector3(gateX - 3.4f, 0f, gz + 5f), ColdGlow);
        // Leucht-Säulen/Lichtstrahlen über den Nord-Toren entfernt
        // (Janis, 26.12. 22:33: „sunray ist ja immernoch da") –
        // keine Strahlen mehr, Laternen + Wegweiser zeigen den Weg.
    }

    // Laternen-Spur + Wegweiser zu den Nord-Toren (Welt-
    // Koordinaten, beide Routen): ab der Wegkreuzung in der
    // Hallenmitte (27,42) bzw. (87,42) – dort zweigt der Nord-
    // Verbinder vom Ring-Weg ab – führen warme Laternen und ein
    // Wegweiser zum Tor, damit man die neuen Nord-Hallen auch
    // findet (Janis, 26.12. 20:01). Laternen stehen neben dem
    // Weg (x-2,4), nichts blockiert Weg/Auto, kein Collider.
    public static void BuildNorthTrail(Transform parent)
    {
        if (parent == null) return;
        var root = new GameObject("WeltDeko_NordSpur");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;
        for (int hall = 0; hall < 2; hall++)
        {
            float ox = hall * 60f;
            Signpost(t, new Vector3(24.6f + ox, 0f, 43.6f));
            Lamp(t, new Vector3(25.4f + ox, 0f, 45f), WarmGlow);
            Lamp(t, new Vector3(26.1f + ox, 0f, 50f), WarmGlow);
            Lamp(t, new Vector3(26.1f + ox, 0f, 54.5f), ColdGlow);
        }
    }

    static void GatePillar(Transform parent, Vector3 pos)
    {
        Part(parent, PrimitiveType.Cube, "WorldGatePillarBase",
            pos + new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 1.6f), StoneGrey, true);
        var shaft = Part(parent, PrimitiveType.Cube, "WorldGatePillar",
            pos + new Vector3(0f, 2.1f, 0f), new Vector3(1.1f, 3.2f, 1.1f), StoneGrey, true);
        var shaftMat = DungeonCityVisuals.CreateTexturedMaterial("ground_dark", new Vector2(1f, 2f));
        if (shaftMat != null) shaft.GetComponent<Renderer>().material = shaftMat;
        Part(parent, PrimitiveType.Cube, "WorldGatePillarTop",
            pos + new Vector3(0f, 3.9f, 0f), new Vector3(1.5f, 0.4f, 1.5f), StoneGrey, false);
        Part(parent, PrimitiveType.Sphere, "WorldGateOrb",
            pos + new Vector3(0f, 4.35f, 0f), new Vector3(0.4f, 0.4f, 0.4f), WarmGlow, false, true);
    }

    static void Signpost(Transform parent, Vector3 pos)
    {
        Part(parent, PrimitiveType.Cylinder, "WorldSignpost",
            pos + new Vector3(0f, 1.2f, 0f), new Vector3(0.14f, 2.4f, 0.14f), WoodDark, false);
        // Zwei Pfeil-Bretter: warm = Stadt (Westen), kalt = Wildnis (Osten).
        var west = Part(parent, PrimitiveType.Cube, "WorldSignWest",
            pos + new Vector3(-0.55f, 2.05f, 0f), new Vector3(1.3f, 0.28f, 0.08f), Wood, false);
        west.transform.localRotation = Quaternion.Euler(0f, 0f, 4f);
        Part(parent, PrimitiveType.Cube, "WorldSignWestTip",
            pos + new Vector3(-1.25f, 2.05f, 0f), new Vector3(0.18f, 0.18f, 0.1f), WarmGlow, false, true);
        var eastSign = Part(parent, PrimitiveType.Cube, "WorldSignEast",
            pos + new Vector3(0.55f, 1.65f, 0f), new Vector3(1.3f, 0.28f, 0.08f), Wood, false);
        eastSign.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
        Part(parent, PrimitiveType.Cube, "WorldSignEastTip",
            pos + new Vector3(1.25f, 1.65f, 0f), new Vector3(0.18f, 0.18f, 0.1f), ColdGlow, false, true);
    }

    // Hauptstraßen-Verlauf je Halle (lokal) – muss zu ArenaRooms
    // passen (Spawn-Abzweig + erstes Ring-Segment + Avenue).
    static Vector3[] MainRoadPoints(bool east)
    {
        return east
            ? new[]
            {
                new Vector3(7f, 0f, 27f), new Vector3(10f, 0f, 21.5f),
                new Vector3(20f, 0f, 22.5f), new Vector3(34f, 0f, 22.5f),
                new Vector3(44f, 0f, 24.5f), new Vector3(47f, 0f, 27f),
                new Vector3(49.5f, 0f, 27.5f),
            }
            : new[]
            {
                new Vector3(1f, 0f, 1f), new Vector3(6.9f, 0f, 12f),
                new Vector3(16.8f, 0f, 11f), new Vector3(20f, 0f, 22.5f),
                new Vector3(34f, 0f, 22.5f), new Vector3(44f, 0f, 24.5f),
                new Vector3(47f, 0f, 27f),
            };
    }

    // Laternen an der Hauptstraße: alle 11 m, Seite wechselt.
    // Blockiert eine Seite (Fluss, Ring-Weg, Turm), wird die andere
    // probiert, sonst fällt die Laterne weg. Nur emissiv – echte
    // Lichter gibt es an Markt/Lagerfeuer/Friedhof/Ruinen/Tor.
    static void MainRoadLamps(Transform parent, bool east, System.Random rng)
    {
        // Dichter + Trailer-Farben (20:10): alle 8 m statt 11 m,
        // West warm mit Pink/Cyan dazwischen wie in den Video-
        // Bildern, Ost Magenta/Cyan im Wechsel. Nur emissiv.
        // Biom 1 einheitlich: warmes Bernstein + tiefes Teal
        // in allen Hallen, Ost nur Reihenfolge getauscht.
        Color[] palette = east
            ? new[] { ColdGlow, WarmGlow, ColdGlow,
                      new Color(1f, 0.62f, 0.20f) }
            : new[] { WarmGlow, ColdGlow, WarmGlow,
                      new Color(1f, 0.62f, 0.20f) };
        int side = 1;
        int i = 0;
        foreach (var spot in WalkPolyline(MainRoadPoints(east), 5f, 8f))
        {
            Vector3 p = spot.point + spot.perp * (2.75f * side);
            if (!LampSpotFree(p)) p = spot.point - spot.perp * (2.75f * side);
            if (LampSpotFree(p)) Lamp(parent, p, palette[i % palette.Length]);
            side = -side;
            i++;
        }
        _ = rng;
    }

    // Lichterketten quer über die Hauptstraße der Stadt-Hallen
    // (Trailer-Look, 20:10): durchhängende Ketten mit warmen/
    // pinken/cyanen Kugeln in 4,6 m Höhe – Auto (1,65 m) und
    // Held fahren/laufen drunter durch, kein Collider. Nur an
    // der geraden Avenue (z=22,5), nicht über Markt/Fluss.
    static void LanternStrings(Transform parent)
    {
        Color[] colors =
        {
            WarmGlow, ColdGlow,
            new Color(1f, 0.62f, 0.20f), ColdGlow,
        };
        foreach (float x in new[] { 20.5f, 32.5f, 37.5f, 42f }) // Masten frei von Marktständen
        {
            var root = new GameObject("WorldLanternString");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, 22.5f);
            var sway = root.AddComponent<WindSway>();
            sway.amplitude = 0.7f;
            sway.phase = x * 0.8f;
            Transform t = root.transform;
            // Masten beidseits der Straße (ausserhalb der Fahrspur).
            foreach (float side in new[] { -1f, 1f })
                Part(t, PrimitiveType.Cylinder, "WorldStringPole",
                    new Vector3(0f, 2.5f, side * 3.1f),
                    new Vector3(0.11f, 5f, 0.11f), WoodDark, false);
            const int bulbs = 9;
            for (int i = 0; i < bulbs; i++)
            {
                float f = i / (float)(bulbs - 1); // 0..1 quer zur Straße
                float z = -3.1f + f * 6.2f;
                float sag = Mathf.Sin(f * Mathf.PI) * 0.55f;
                Part(t, PrimitiveType.Sphere, "WorldStringBulb",
                    new Vector3(0f, 4.95f - sag, z),
                    new Vector3(0.17f, 0.21f, 0.17f),
                    colors[i % colors.Length], false, true);
                if (i > 0)
                {
                    float pf = (i - 1) / (float)(bulbs - 1);
                    float pz = -3.1f + pf * 6.2f;
                    float py = 4.95f - Mathf.Sin(pf * Mathf.PI) * 0.55f;
                    float cy = 4.95f - sag;
                    var wire = Part(t, PrimitiveType.Cylinder, "WorldStringWire",
                        new Vector3(0f, (py + cy) * 0.5f + 0.10f, (pz + z) * 0.5f),
                        new Vector3(0.025f, 0.80f, 0.025f),
                        new Color(0.08f, 0.08f, 0.09f), false);
                    wire.transform.localRotation = Quaternion.Euler(
                        90f + Mathf.Atan2(cy - py, z - pz) * Mathf.Rad2Deg, 0f, 0f);
                }
            }
        }
    }

    // Stray-Stadt (Janis, 26.12. 22:49): dichte vertikale
    // Neon-Gasse an der Hauptstrasse – senkrechte Neon-
    // Schilder an den Hausfronten, Kabel quer ueber die
    // Strasse mit Haengelaternen, Klima-Kaesten/Rohre,
    // Plakate, Kisten/Tonnen/Pflanzen am Rand. Warmes
    // Bernstein gegen kuehles Teal, kein Pink/Hellblau.
    // Alles ueber/naeben der Fahrspur, kein Collider an
    // Schildern/Kabeln, Rand-Deko geprueft frei von Wegen.
    static void StrayStreet(Transform parent, bool east,
                            System.Random rng)
    {
        Color[] neon =
        {
            new Color(1f, 0.62f, 0.20f),   // Bernstein
            ColdGlow,                       // tiefes Teal
            new Color(1f, 0.42f, 0.18f),   // Orange-Rot
            new Color(1f, 0.22f, 0.55f),   // Trailer-Pink-Neon
            WarmGlow,
        };
        var darkMetal = new Color(0.16f, 0.17f, 0.19f);
        // Senkrechte Schilder beidseitig, versetzt, 3,2-5,2 m hoch.
        int idx = 0;
        for (float x = 20f; x <= 44f; x += 3.4f)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                if ((idx + (side > 0 ? 1 : 0)) % 3 == 2) continue;
                float z = 22.5f + side * 3.55f;
                float h = 3.4f + (float)rng.NextDouble() * 1.8f;
                Color c = neon[idx % neon.Length];
                // Halterung zur Hausfront + Schildtafel quer.
                Part(parent, PrimitiveType.Cube, "StraySignArm",
                    new Vector3(x, h + 0.55f, z + side * 0.35f),
                    new Vector3(0.08f, 0.08f, 0.8f), darkMetal, false);
                Part(parent, PrimitiveType.Cube, "StrayNeonSign",
                    new Vector3(x, h, z),
                    new Vector3(0.55f, 1.5f, 0.10f), c, false, true);
                // Glyphen-Balken auf der Tafel (Schrift-Anmutung).
                for (int g = 0; g < 3; g++)
                    Part(parent, PrimitiveType.Cube, "StraySignGlyph",
                        new Vector3(x, h + 0.45f - g * 0.45f,
                                    z - side * 0.07f),
                        new Vector3(0.34f, 0.16f, 0.03f),
                        new Color(0.08f, 0.08f, 0.09f), false);
                idx++;
            }
        }
        // Kabel quer ueber die Strasse, durchhaengend, mit
        // Haengelaternen – Stray-Kabelgewirr ueber der Gasse.
        foreach (float x in new[] { 22f, 27.5f, 33f, 38.5f, 43f })
        {
            float topY = 5.6f + (float)rng.NextDouble() * 1.0f;
            const int seg = 8;
            for (int i = 0; i < seg; i++)
            {
                float f0 = i / (float)seg, f1 = (i + 1) / (float)seg;
                float z0 = 18.6f + f0 * 7.8f, z1 = 18.6f + f1 * 7.8f;
                float y0 = topY - Mathf.Sin(f0 * Mathf.PI) * 0.8f;
                float y1 = topY - Mathf.Sin(f1 * Mathf.PI) * 0.8f;
                var wire = Part(parent, PrimitiveType.Cylinder,
                    "StrayCable",
                    new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
                    new Vector3(0.035f, 0.55f, 0.035f),
                    new Color(0.07f, 0.07f, 0.08f), false);
                wire.transform.localRotation = Quaternion.Euler(
                    90f + Mathf.Atan2(y1 - y0, z1 - z0) * Mathf.Rad2Deg,
                    0f, 0f);
            }
            foreach (float f in new[] { 0.3f, 0.55f, 0.8f })
            {
                float z = 18.6f + f * 7.8f;
                float y = topY - Mathf.Sin(f * Mathf.PI) * 0.8f;
                Part(parent, PrimitiveType.Cylinder, "StrayLanternDrop",
                    new Vector3(x, y - 0.22f, z),
                    new Vector3(0.03f, 0.45f, 0.03f), darkMetal, false);
                Part(parent, PrimitiveType.Sphere, "StrayLantern",
                    new Vector3(x, y - 0.55f, z),
                    new Vector3(0.30f, 0.36f, 0.30f),
                    neon[(int)(x + f * 10f) % neon.Length], false, true);
            }
        }
        // Details auf Augenhoehe am Strassenrand: Klima-Kaesten,
        // Rohre, Plakate an Fronten; Kisten/Tonnen/Pflanzen
        // nur wo frei (nicht auf Weg/Fluss).
        for (float x = 19f; x <= 45f; x += 4.3f)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float z = 22.5f + side * 3.9f;
                Part(parent, PrimitiveType.Cube, "StrayAcUnit",
                    new Vector3(x + 1.2f, 2.6f, z),
                    new Vector3(0.9f, 0.7f, 0.35f),
                    new Color(0.42f, 0.44f, 0.46f), false);
                Part(parent, PrimitiveType.Cylinder, "StrayPipe",
                    new Vector3(x - 1.4f, 2.2f, z),
                    new Vector3(0.14f, 4.4f, 0.14f), darkMetal, false);
                var poster = Part(parent, PrimitiveType.Cube,
                    "StrayPoster",
                    new Vector3(x + 0.2f, 1.5f, z - side * 0.15f),
                    new Vector3(0.8f, 1.1f, 0.04f),
                    neon[(int)x % neon.Length], false, true);
                poster.transform.localRotation = Quaternion.Euler(
                    0f, 0f, (float)rng.NextDouble() * 8f - 4f);
                Vector3 edge = new Vector3(x + 2f, 0f,
                                           22.5f + side * 3.05f);
                if (!LampSpotFree(edge)) continue;
                int kind = (int)(x + (side > 0 ? 1 : 0)) % 3;
                if (kind == 0)
                {
                    Part(parent, PrimitiveType.Cube, "StrayCrate",
                        edge + new Vector3(0f, 0.35f, 0f),
                        new Vector3(0.7f, 0.7f, 0.7f), Wood, true);
                    Part(parent, PrimitiveType.Cube, "StrayCrateTop",
                        edge + new Vector3(0.1f, 0.95f, 0f),
                        new Vector3(0.5f, 0.5f, 0.5f), WoodDark, false);
                }
                else if (kind == 1)
                    Part(parent, PrimitiveType.Cylinder, "StrayBarrel",
                        edge + new Vector3(0f, 0.45f, 0f),
                        new Vector3(0.55f, 0.9f, 0.55f),
                        new Color(0.25f, 0.35f, 0.38f), true);
                else
                {
                    Part(parent, PrimitiveType.Cylinder, "StrayPlantPot",
                        edge + new Vector3(0f, 0.25f, 0f),
                        new Vector3(0.5f, 0.5f, 0.5f),
                        new Color(0.45f, 0.25f, 0.15f), false);
                    Part(parent, PrimitiveType.Sphere, "StrayPlant",
                        edge + new Vector3(0f, 0.75f, 0f),
                        new Vector3(0.65f, 0.55f, 0.65f),
                        new Color(0.10f, 0.26f, 0.12f), false);
                }
            }
        }
        // Leuchtpilz-Gruppen am Strassenrand wie im Trailer
        // (stadt.webp: grosse Cyan-/Pink-Pilze im Vordergrund).
        foreach (float mx in new[] { 21f, 30f, 39f })
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 mp = new Vector3(mx, 0f, 22.5f + side * 3.3f);
                if (!LampSpotFree(mp)) continue;
                for (int i = 0; i < 4; i++)
                {
                    float h = 0.35f + (float)rng.NextDouble() * 0.55f;
                    Vector3 pp = mp + new Vector3(
                        (float)rng.NextDouble() * 0.9f - 0.45f, 0f,
                        (float)rng.NextDouble() * 0.6f - 0.3f);
                    Part(parent, PrimitiveType.Cylinder, "StrayShroomStem",
                        pp + new Vector3(0f, h * 0.5f, 0f),
                        new Vector3(0.09f, h, 0.09f),
                        new Color(0.75f, 0.78f, 0.80f), false);
                    Part(parent, PrimitiveType.Sphere, "StrayShroomCap",
                        pp + new Vector3(0f, h + 0.05f, 0f),
                        new Vector3(0.42f, 0.16f, 0.42f),
                        i % 2 == 0 ? ColdGlow
                                   : new Color(1f, 0.22f, 0.55f),
                        false, true);
                }
            }
        }
        _ = east;
    }

    static bool LampSpotFree(Vector3 p)
    {
        if (p.x < -2f || p.x > 56f || p.z < -2f || p.z > 56f) return false;
        if (DungeonPaths.IsOnPath(p, 0.85f)) return false;
        if (ReturnalBiome.IsInRiver(p, 0.4f)) return false;
        if (ReturnalBiome.NearTower(p, 3.4f)) return false;
        return true;
    }

    // Kleine Randsteine an der Hauptstraße (Wegführung): alle
    // 3,5 m, Seite wechselt. West schlichte Steine mit seltenem
    // Bernstein-Glitzer, Ost Runensteine mit Cyan-Glühen.
    static void MainRoadEdgeStones(Transform parent, bool east, System.Random rng)
    {
        int side = 1;
        int i = 0;
        foreach (var spot in WalkPolyline(MainRoadPoints(east), 2f, 3.5f))
        {
            Vector3 p = spot.point + spot.perp * (2.35f * side);
            side = -side;
            i++;
            if (p.x < -2f || p.x > 56f || p.z < -2f || p.z > 56f) continue;
            if (DungeonPaths.IsOnPath(p, 0.45f)) continue;
            if (ReturnalBiome.IsInRiver(p, 0.3f)) continue;
            if (ReturnalBiome.NearTower(p, 3.2f)) continue;
            // Keine Runensteine mehr (22:32), nur schlichte
            // Randsteine.
            var stone = Part(parent, PrimitiveType.Cube,
                "WorldEdgeStone",
                p + new Vector3(0f, 0.14f, 0f), new Vector3(0.34f, 0.28f, 0.34f),
                StoneGrey, false, false);
            stone.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        }
    }

    struct PolySpot { public Vector3 point; public Vector3 perp; }

    // Punkte entlang einer Polyline: erster bei startDist, dann
    // alle step Meter. perp zeigt links zur Laufrichtung.
    static System.Collections.Generic.List<PolySpot> WalkPolyline(Vector3[] points, float startDist, float step)
    {
        var result = new System.Collections.Generic.List<PolySpot>();
        float next = startDist;
        float walked = 0f;
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 a = points[i], b = points[i + 1];
            float len = Vector3.Distance(a, b);
            if (len < 0.01f) continue;
            Vector3 dir = (b - a) / len;
            while (next <= walked + len)
            {
                result.Add(new PolySpot
                {
                    point = a + dir * (next - walked),
                    perp = new Vector3(dir.z, 0f, -dir.x),
                });
                next += step;
            }
            walked += len;
        }
        return result;
    }

    static void Lamp(Transform parent, Vector3 pos, Color glow)
    {
        Part(parent, PrimitiveType.Cylinder, "WorldLampPost",
            pos + new Vector3(0f, 1.3f, 0f), new Vector3(0.14f, 2.6f, 0.14f),
            new Color(0.12f, 0.12f, 0.14f), false);
        Part(parent, PrimitiveType.Sphere, "WorldLampOrb",
            pos + new Vector3(0f, 2.75f, 0f), new Vector3(0.42f, 0.42f, 0.42f), glow, false, true);
        var cap = Part(parent, PrimitiveType.Cylinder, "WorldLampCap",
            pos + new Vector3(0f, 3.05f, 0f), new Vector3(0.55f, 0.18f, 0.55f),
            new Color(0.12f, 0.12f, 0.14f), false);
        cap.transform.localScale = new Vector3(0.55f, 0.18f, 0.55f);
    }

    // Flussufer: Steine und Schilf entlang beider Flüsse (beide
    // Seiten, Abstand 2,2 m zur Flussmitte = am Bett-Rand), plus
    // Steinring ums Quell-Becken. Brücken-Zugänge bleiben frei
    // (IsOnPath mit Margin), ebenso Türme und Lava.
    static void Riverbanks(Transform parent, System.Random rng)
    {
        foreach (var line in ReturnalBiome.RiverPolylines())
        {
            foreach (var spot in WalkPolyline(line, 2f, 4f))
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float off = 2.1f + (float)rng.NextDouble() * 0.5f;
                    Vector3 p = spot.point + spot.perp * (off * side);
                    if (!BankSpotFree(p)) continue;
                    if (rng.NextDouble() < 0.5) ReedCluster(parent, p, rng);
                    else BankStones(parent, p, rng);
                }
            }
        }
        // Steinring ums Quell-Becken (Ostfluss).
        for (int i = 0; i < 10; i++)
        {
            float ang = i * Mathf.PI * 2f / 10f + 0.3f;
            Vector3 p = ReturnalBiome.BasinCenter +
                new Vector3(Mathf.Cos(ang) * 2.9f, 0f, Mathf.Sin(ang) * 2.9f);
            if (!BankSpotFree(p)) continue;
            BankStones(parent, p, rng);
        }
    }

    static bool BankSpotFree(Vector3 p)
    {
        if (p.x < -2f || p.x > 56f || p.z < -2f || p.z > 56f) return false;
        if (DungeonPaths.IsOnPath(p, 1.6f)) return false;
        if (ReturnalBiome.NearTower(p, 3.2f)) return false;
        // Lava-Tümpel und Sonderstellen frei halten.
        Vector3[] keepOut =
        {
            new Vector3(37.5f, 0f, 52f), new Vector3(46.5f, 0f, 54f),
            new Vector3(52f, 0f, 12.5f), new Vector3(0f, 0f, 0f),
            new Vector3(27f, 0f, 31f), new Vector3(24f, 0f, 30f),
        };
        foreach (var k in keepOut)
            if (Vector3.Distance(p, k) < 3f) return false;
        return true;
    }

    static void ReedCluster(Transform parent, Vector3 pos, System.Random rng)
    {
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = pos + new Vector3(
                (float)rng.NextDouble() * 0.5f - 0.25f, 0f,
                (float)rng.NextDouble() * 0.5f - 0.25f);
            float h = 0.9f + (float)rng.NextDouble() * 0.5f;
            var reed = Part(parent, PrimitiveType.Cylinder, "WorldReed",
                p + new Vector3(0f, h * 0.5f, 0f), new Vector3(0.07f, h, 0.07f),
                new Color(0.10f, 0.35f, 0.12f), false);
            reed.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 14f - 7f, 0f, (float)rng.NextDouble() * 14f - 7f);
            Part(parent, PrimitiveType.Cylinder, "WorldReedTip",
                p + new Vector3(0f, h + 0.12f, 0f), new Vector3(0.11f, 0.28f, 0.11f),
                new Color(0.35f, 0.22f, 0.10f), false);
        }
    }

    static void BankStones(Transform parent, Vector3 pos, System.Random rng)
    {
        for (int i = 0; i < 2; i++)
        {
            float s = 0.35f + (float)rng.NextDouble() * 0.45f;
            var stone = Part(parent, PrimitiveType.Sphere, "WorldBankStone",
                pos + new Vector3((float)rng.NextDouble() * 0.6f - 0.3f, 0.10f * s,
                    (float)rng.NextDouble() * 0.6f - 0.3f),
                new Vector3(s, s * 0.55f, s * 0.85f), StoneGrey, false);
            stone.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        }
    }

    // --- West-Halle: Stadt ---

    // Marktplatz südlich vom Safe Room, am Markt-Abzweig der
    // Hauptstraße: Platz-Scheibe, zwei Stände, Bänke, Pflanzkübel,
    // Banner und warmes Flickerlicht. Questgeber (24,30), Vendor
    // (27,31) und Cyborg-Wache (27,32) bleiben frei.
    static void MarketPlace(Transform parent, System.Random rng)
    {
        var disc = Part(parent, PrimitiveType.Cylinder, "WorldMarketPlaza",
            new Vector3(27f, 0.035f, 25f), new Vector3(6.4f, 0.07f, 6.4f),
            new Color(0.32f, 0.28f, 0.24f), false);
        var discMat = DungeonAssetProps.CobbleMaterial(11, new Vector2(3f, 3f),
            new Color(0.88f, 0.82f, 0.72f));
        if (discMat == null)
            discMat = DungeonCityVisuals.CreateTexturedMaterial("floor_stone", new Vector2(3f, 3f));
        if (discMat != null)
        {
            if (discMat.HasProperty("_BaseColor")) discMat.SetColor("_BaseColor", new Color(0.9f, 0.82f, 0.7f));
            if (discMat.HasProperty("_Color")) discMat.SetColor("_Color", new Color(0.9f, 0.82f, 0.7f));
            disc.GetComponent<Renderer>().material = discMat;
        }
        MarketStall(parent, new Vector3(23.2f, 0f, 26f), 90f, new Color(0.55f, 0.12f, 0.08f), rng);
        MarketStall(parent, new Vector3(30.8f, 0f, 26f), -90f, new Color(0.10f, 0.30f, 0.35f), rng);
        // Markt dichter (20:10): dritter Stand an der Südseite,
        // Front zum Platz – Hauptstraße (z=22,5) bleibt frei,
        // Questgeber/Vendor/Cyborg nördlich unberührt.
        MarketStall(parent, new Vector3(27f, 0f, 28.9f), 180f, new Color(0.45f, 0.20f, 0.45f), rng);
        Planter(parent, new Vector3(24.2f, 0f, 28.6f), rng);
        Planter(parent, new Vector3(29.8f, 0f, 28.6f), rng);
        Bench(parent, new Vector3(24.6f, 0f, 26.8f), 180f);
        Bench(parent, new Vector3(29.4f, 0f, 26.8f), 180f);
        Planter(parent, new Vector3(25.1f, 0f, 24.5f), rng);
        Planter(parent, new Vector3(28.9f, 0f, 24.5f), rng);
#if UNITY_EDITOR
        // Kleine Banner an der Rückseite der Marktstände
        // (Oberkante y=2,55, Skala 0,42), Front zum Markt.
        DungeonAssetProps.TryPlaceBannerAt(parent, new Vector3(23.2f, 2.55f, 27.55f), 180f, 0.42f);
        DungeonAssetProps.TryPlaceBannerAt(parent, new Vector3(30.8f, 2.55f, 27.55f), 180f, 0.42f);
        DungeonAssetProps.TryPlaceCrateAt(parent, new Vector3(22.2f, 0f, 24.2f), 20f, false);
        DungeonAssetProps.TryPlaceBarrelAt(parent, new Vector3(31.9f, 0f, 24.4f), 0f);
#endif
        DungeonLights.AddFlickerLight(parent, new Vector3(27f, 3f, 25f),
            new Color(1f, 0.65f, 0.25f), 12f, 3.0f); // Licht-Pass 26.12.: 1,7 -> 3,0
    }

    // Marktstand: Pfosten + gestreifte Markise + Theke (Pack-Tisch
    // im Editor, sonst Code-Theke) + Ware (Pack-Tränke/Kisten im
    // Editor, sonst bunte Code-Ware). facing = Blickrichtung.
    static void MarketStall(Transform parent, Vector3 pos, float rotY, Color awning, System.Random rng)
    {
        var stall = new GameObject("WorldMarketStall");
        stall.transform.SetParent(parent, false);
        stall.transform.localPosition = pos;
        stall.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Transform t = stall.transform;
        foreach (float sx in new[] { -1.15f, 1.15f })
            foreach (float sz in new[] { -0.85f, 0.85f })
                Part(t, PrimitiveType.Cylinder, "WorldStallPole",
                    new Vector3(sx, 1.1f, sz), new Vector3(0.1f, 2.2f, 0.1f), WoodDark, false);
        var roof = Part(t, PrimitiveType.Cube, "WorldStallAwning",
            new Vector3(0f, 2.35f, 0f), new Vector3(2.7f, 0.08f, 2.1f), awning, false);
        roof.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        var stripe = Part(t, PrimitiveType.Cube, "WorldStallAwningStripe",
            new Vector3(0f, 2.42f, 0f), new Vector3(0.9f, 0.09f, 2.12f),
            new Color(0.85f, 0.80f, 0.70f), false);
        stripe.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        bool packTable = false;
#if UNITY_EDITOR
        packTable = DungeonAssetProps.TryPlaceTableAt(t, new Vector3(0f, 0f, 0.35f), 0f);
        DungeonAssetProps.TryPlacePotionAt(t, new Vector3(-0.6f, 0.85f, 0.35f), 0f, true);
        DungeonAssetProps.TryPlacePotionAt(t, new Vector3(0.1f, 0.85f, 0.5f), 0f, false);
        DungeonAssetProps.TryPlaceCrateAt(t, new Vector3(0.85f, 0f, -0.45f), 15f, true);
#endif
        if (!packTable)
            Part(t, PrimitiveType.Cube, "WorldStallCounter",
                new Vector3(0f, 0.45f, 0.35f), new Vector3(2.3f, 0.9f, 0.9f), Wood, true);
        // Bunte Ware auf der Theke (Obst/Gemüse als Farbkleckse).
        Color[] goods = { new Color(0.8f, 0.25f, 0.1f), new Color(0.9f, 0.6f, 0.1f),
            new Color(0.3f, 0.7f, 0.2f), new Color(0.85f, 0.8f, 0.3f) };
        for (int i = 0; i < 5; i++)
            Part(t, PrimitiveType.Sphere, "WorldStallGoods",
                new Vector3(-0.9f + i * 0.45f, 0.98f, 0.2f + (float)rng.NextDouble() * 0.3f),
                new Vector3(0.26f, 0.22f, 0.26f), goods[rng.Next(goods.Length)], false);
    }

    static void Bench(Transform parent, Vector3 pos, float rotY)
    {
        var bench = new GameObject("WorldBench");
        bench.transform.SetParent(parent, false);
        bench.transform.localPosition = pos;
        bench.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Transform t = bench.transform;
        Part(t, PrimitiveType.Cube, "WorldBenchSeat",
            new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.1f, 0.5f), Wood, false);
        Part(t, PrimitiveType.Cube, "WorldBenchBack",
            new Vector3(0f, 0.85f, -0.28f), new Vector3(1.8f, 0.5f, 0.08f), Wood, false);
        foreach (float sx in new[] { -0.75f, 0.75f })
            Part(t, PrimitiveType.Cube, "WorldBenchLeg",
                new Vector3(sx, 0.22f, 0f), new Vector3(0.12f, 0.44f, 0.44f), WoodDark, false);
    }

    static void Planter(Transform parent, Vector3 pos, System.Random rng)
    {
        Part(parent, PrimitiveType.Cube, "WorldPlanter",
            pos + new Vector3(0f, 0.22f, 0f), new Vector3(0.8f, 0.44f, 1.6f), WoodDark, false);
        Part(parent, PrimitiveType.Cube, "WorldPlanterGreen",
            pos + new Vector3(0f, 0.5f, 0f), new Vector3(0.7f, 0.18f, 1.5f),
            new Color(0.08f, 0.35f, 0.10f), false);
        Color[] flowers = { WarmGlow, new Color(1f, 0.55f, 0.2f), new Color(0.9f, 0.9f, 0.8f) };
        for (int i = 0; i < 6; i++)
            Part(parent, PrimitiveType.Sphere, "WorldPlanterFlower",
                pos + new Vector3((float)rng.NextDouble() * 0.5f - 0.25f, 0.66f,
                    (float)rng.NextDouble() * 1.3f - 0.65f),
                new Vector3(0.16f, 0.16f, 0.16f), flowers[rng.Next(flowers.Length)], false, true);
    }

    // Lagerfeuer-Platz südwestlich: Steinring, Holzstapel, Feuer
    // mit Flickerlicht, Sitzstämme, Fass und Kiste daneben.
    static void CampfirePlace(Transform parent, System.Random rng)
    {
        Vector3 c = new Vector3(16.5f, 0f, 6.5f);
        Part(parent, PrimitiveType.Cylinder, "WorldCampfireAsh",
            c + new Vector3(0f, 0.03f, 0f), new Vector3(3.2f, 0.06f, 3.2f),
            new Color(0.10f, 0.09f, 0.09f), false);
        for (int i = 0; i < 9; i++)
        {
            float ang = i * Mathf.PI * 2f / 9f;
            var stone = Part(parent, PrimitiveType.Sphere, "WorldCampfireStone",
                c + new Vector3(Mathf.Cos(ang) * 0.95f, 0.14f, Mathf.Sin(ang) * 0.95f),
                new Vector3(0.42f, 0.3f, 0.42f), StoneGrey, false);
            stone.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        }
        for (int i = 0; i < 4; i++)
        {
            var log = Part(parent, PrimitiveType.Cylinder, "WorldCampfireLog",
                c + new Vector3(0f, 0.16f, 0f), new Vector3(0.16f, 1.1f, 0.16f), WoodDark, false);
            log.transform.localRotation = Quaternion.Euler(80f, i * 45f, 0f);
        }
        Part(parent, PrimitiveType.Sphere, "WorldCampfireFlame",
            c + new Vector3(0f, 0.55f, 0f), new Vector3(0.65f, 1.0f, 0.65f),
            new Color(1f, 0.45f, 0.08f), false, true);
        Part(parent, PrimitiveType.Sphere, "WorldCampfireFlameCore",
            c + new Vector3(0f, 0.45f, 0f), new Vector3(0.38f, 0.65f, 0.38f),
            new Color(1f, 0.85f, 0.3f), false, true);
        DungeonLights.AddFlickerLight(parent, c + new Vector3(0f, 1.1f, 0f),
            new Color(1f, 0.55f, 0.15f), 10f, 3.2f); // Licht-Pass 26.12.: 1,8 -> 3,2
        // Sitzstämme rund ums Feuer.
        foreach (float angDeg in new[] { 20f, 140f, 260f })
        {
            float ang = angDeg * Mathf.Deg2Rad;
            Vector3 p = c + new Vector3(Mathf.Cos(ang) * 2.0f, 0f, Mathf.Sin(ang) * 2.0f);
            var seat = Part(parent, PrimitiveType.Cylinder, "WorldCampfireSeat",
                p + new Vector3(0f, 0.28f, 0f), new Vector3(0.45f, 1.7f, 0.45f), Wood, false);
            seat.transform.localRotation = Quaternion.Euler(0f, -angDeg, 90f);
        }
#if UNITY_EDITOR
        DungeonAssetProps.TryPlaceBarrelAt(parent, new Vector3(14.8f, 0f, 8.2f), 0f);
        DungeonAssetProps.TryPlaceCrateAt(parent, new Vector3(18.3f, 0f, 8.0f), 25f, false);
#endif
    }

    // Brunnen westlich vom Safe Room: Steinbecken mit animiertem
    // Wasser, Säule, Schale und Cyan-Glühkugel. Solider Körper –
    // der Pfadfinder routet drumherum.
    static void Fountain(Transform parent, Vector3 pos)
    {
        var basin = Part(parent, PrimitiveType.Cylinder, "WorldFountainBasin",
            pos + new Vector3(0f, 0.28f, 0f), new Vector3(3.4f, 0.56f, 3.4f), StoneGrey, true);
        var basinMat = DungeonCityVisuals.CreateTexturedMaterial("ground_dark", new Vector2(3f, 1f));
        if (basinMat != null) basin.GetComponent<Renderer>().material = basinMat;
        var water = Part(parent, PrimitiveType.Cylinder, "WorldFountainWater",
            pos + new Vector3(0f, 0.50f, 0f), new Vector3(2.9f, 0.06f, 2.9f),
            new Color(0.02f, 0.13f, 0.34f), false, true); // dunkles Blau statt Grün (Janis, 26.12.)
        var ws = water.AddComponent<WaterSurface>();
        ws.scrollX = 0.01f;
        ws.scrollY = 0.02f;
        ws.pulse = 0.01f;
        Part(parent, PrimitiveType.Cylinder, "WorldFountainPillar",
            pos + new Vector3(0f, 0.95f, 0f), new Vector3(0.44f, 1.3f, 0.44f), StoneGrey, false);
        Part(parent, PrimitiveType.Cylinder, "WorldFountainBowl",
            pos + new Vector3(0f, 1.65f, 0f), new Vector3(1.4f, 0.18f, 1.4f), StoneGrey, false);
        Part(parent, PrimitiveType.Sphere, "WorldFountainOrb",
            pos + new Vector3(0f, 1.95f, 0f), new Vector3(0.36f, 0.36f, 0.36f), ColdGlow, false, true);
        // Wasser-Effekt (20:10): Spritzer-Fontäne aus der Schale,
        // Schaum-Ring + wachsende Ripple-Ringe auf dem Becken.
        ReturnalBiome.BuildWaterSplash(parent,
            pos + new Vector3(0f, 1.78f, 0f),
            34f, 2.5f, 26f, new Color(0.65f, 0.90f, 1f));
        ReturnalBiome.BuildWaterSplash(parent,
            pos + new Vector3(0f, 0.58f, 0f),
            12f, 0.9f, 55f, new Color(0.65f, 0.90f, 1f));
        for (int i = 0; i < 3; i++)
        {
            var ring = Part(parent, PrimitiveType.Cylinder, "WorldFountainRipple",
                pos + new Vector3(0f, 0.545f, 0f),
                new Vector3(0.6f, 0.015f, 0.6f),
                new Color(0.10f, 0.40f, 0.52f), false, true);
            var ripple = ring.AddComponent<RippleRing>();
            ripple.phase = i / 3f;
            ripple.maxScale = 2.75f;
        }
    }

    // Park-Ecke im Nordwesten der Stadt: Bänke, Blumenbeet und
    // warme Laterne (Spiegel zur Ruinen-Ecke der Ost-Halle).
    static void ParkCorner(Transform parent, System.Random rng)
    {
        Vector3 c = new Vector3(17f, 0f, 46f);
        Part(parent, PrimitiveType.Cylinder, "WorldParkBed",
            c + new Vector3(0f, 0.04f, 0f), new Vector3(3.2f, 0.08f, 3.2f),
            new Color(0.05f, 0.20f, 0.06f), false);
        Color[] flowers = { WarmGlow, new Color(1f, 0.55f, 0.2f), new Color(0.9f, 0.9f, 0.8f),
            new Color(0.10f, 0.45f, 0.22f) };
        for (int i = 0; i < 14; i++)
        {
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = 0.4f + (float)rng.NextDouble() * 1.1f;
            Part(parent, PrimitiveType.Sphere, "WorldParkFlower",
                c + new Vector3(Mathf.Cos(ang) * r, 0.28f, Mathf.Sin(ang) * r),
                new Vector3(0.2f, 0.2f, 0.2f), flowers[rng.Next(flowers.Length)], false, true);
        }
        Bench(parent, new Vector3(14.6f, 0f, 46f), 90f);
        Bench(parent, new Vector3(19.4f, 0f, 46f), -90f);
        Lamp(parent, new Vector3(17f, 0f, 48.6f), WarmGlow);
    }

    // --- Ost-Halle: Wildnis ---

    // Friedhof im Südosten: Grabsteine, toter Baum, kaputter Zaun,
    // Leuchtpilze und kaltes Türkis-Licht.
    static void Graveyard(Transform parent, System.Random rng)
    {
        Vector3 c = new Vector3(45.5f, 0f, 6.5f);
        var graveGround = Part(parent, PrimitiveType.Cylinder, "WorldGraveyardGround",
            c + new Vector3(0f, 0.03f, 0f), new Vector3(6.4f, 0.06f, 6.4f),
            new Color(0.07f, 0.08f, 0.07f), false);
        // floor_blood vervielfaeltigt (21:25): dunkler Friedhofs-
        // boden statt flacher Farbe.
        Material bloodMat = DungeonCityVisuals.CreateTexturedMaterial(
            "floor_blood", new Vector2(2f, 2f));
        if (bloodMat != null)
        {
            if (bloodMat.HasProperty("_BaseColor")) bloodMat.SetColor("_BaseColor", new Color(0.45f, 0.42f, 0.45f));
            if (bloodMat.HasProperty("_Color")) bloodMat.SetColor("_Color", new Color(0.45f, 0.42f, 0.45f));
            graveGround.GetComponent<Renderer>().material = bloodMat;
        }
        Vector3[] stones =
        {
            new Vector3(44f, 0f, 5.2f), new Vector3(45.2f, 0f, 4.9f),
            new Vector3(46.4f, 0f, 5.3f), new Vector3(44.6f, 0f, 7.0f),
            new Vector3(45.8f, 0f, 6.8f), new Vector3(47.0f, 0f, 7.2f),
            new Vector3(45.2f, 0f, 8.3f),
        };
        for (int i = 0; i < stones.Length; i++)
            Gravestone(parent, stones[i], (float)rng.NextDouble() * 30f - 15f, i % 3 == 0, rng);
        DeadTree(parent, new Vector3(47.8f, 0f, 8.6f), rng);
        // Kaputter Zaun an der Südseite.
        for (int i = 0; i < 5; i++)
        {
            var post = Part(parent, PrimitiveType.Cube, "WorldGraveyardFence",
                new Vector3(43.5f + i * 1.0f, 0.35f, 4.2f),
                new Vector3(0.12f, 0.7f, 0.12f), WoodDark, false);
            post.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 16f - 8f, 0f, (float)rng.NextDouble() * 16f - 8f);
        }
        var rail = Part(parent, PrimitiveType.Cube, "WorldGraveyardFenceRail",
            new Vector3(44.5f, 0.55f, 4.2f), new Vector3(2.2f, 0.09f, 0.09f), WoodDark, false);
        rail.transform.localRotation = Quaternion.Euler(0f, 0f, 6f);
        for (int i = 0; i < 5; i++)
            GlowMushroom(parent, c + new Vector3(
                (float)rng.NextDouble() * 4f - 2f, 0f,
                (float)rng.NextDouble() * 4f - 2f), rng);
        DungeonLights.AddGlowLight(parent, c + new Vector3(0f, 1.6f, 0f),
            new Color(0.2f, 0.9f, 0.75f), 9f, 2.6f); // Licht-Pass 26.12.: 1,4 -> 2,6
    }

    static void Gravestone(Transform parent, Vector3 pos, float rotY, bool cross, System.Random rng)
    {
        var stone = new GameObject("WorldGravestone");
        stone.transform.SetParent(parent, false);
        stone.transform.localPosition = pos;
        stone.transform.localRotation = Quaternion.Euler(
            (float)rng.NextDouble() * 8f - 4f, rotY, (float)rng.NextDouble() * 8f - 4f);
        Transform t = stone.transform;
        Part(t, PrimitiveType.Cube, "WorldGravestoneSlab",
            new Vector3(0f, 0.45f, 0f), new Vector3(0.62f, 0.9f, 0.14f), StoneGrey, false);
        Part(t, PrimitiveType.Cylinder, "WorldGravestoneTop",
            new Vector3(0f, 0.9f, 0f), new Vector3(0.62f, 0.14f, 0.62f), StoneGrey, false);
        if (cross)
        {
            Part(t, PrimitiveType.Cube, "WorldGravestoneCrossV",
                new Vector3(0f, 1.25f, 0f), new Vector3(0.12f, 0.55f, 0.1f), StoneGrey, false);
            Part(t, PrimitiveType.Cube, "WorldGravestoneCrossH",
                new Vector3(0f, 1.32f, 0f), new Vector3(0.4f, 0.12f, 0.1f), StoneGrey, false);
        }
    }

    static void DeadTree(Transform parent, Vector3 pos, System.Random rng)
    {
        Color bark = new Color(0.16f, 0.13f, 0.11f);
        var trunk = Part(parent, PrimitiveType.Cylinder, "WorldDeadTreeTrunk",
            pos + new Vector3(0f, 1.6f, 0f), new Vector3(0.5f, 3.2f, 0.5f), bark, true);
        trunk.transform.localRotation = Quaternion.Euler(4f, 0f, 6f);
        for (int i = 0; i < 4; i++)
        {
            float ang = i * 90f + (float)rng.NextDouble() * 40f;
            var branch = Part(parent, PrimitiveType.Cylinder, "WorldDeadTreeBranch",
                pos + new Vector3(0f, 2.9f, 0f), new Vector3(0.16f, 1.8f, 0.16f), bark, false);
            branch.transform.localRotation = Quaternion.Euler(55f, ang, 0f);
            branch.transform.localPosition = pos + new Vector3(
                Mathf.Sin(ang * Mathf.Deg2Rad) * 0.7f, 3.3f,
                Mathf.Cos(ang * Mathf.Deg2Rad) * 0.7f);
        }
    }

    static void GlowMushroom(Transform parent, Vector3 pos, System.Random rng)
    {
        float s = 0.7f + (float)rng.NextDouble() * 0.7f;
        Part(parent, PrimitiveType.Cylinder, "WorldMushroomStem",
            pos + new Vector3(0f, 0.25f * s, 0f), new Vector3(0.18f * s, 0.5f * s, 0.18f * s),
            new Color(0.75f, 0.8f, 0.85f), false);
        Part(parent, PrimitiveType.Sphere, "WorldMushroomCap",
            pos + new Vector3(0f, 0.55f * s, 0f), new Vector3(0.55f * s, 0.3f * s, 0.55f * s),
            ColdGlow, false, true);
    }

    // Ruinen im Nordwesten der Ost-Halle: gebrochene Mauern,
    // umgestürzte Säule, Schutt und Kristall-Cluster mit Cyan-Licht
    // (Spiegel zur Park-Ecke der Stadt).
    static void Ruins(Transform parent, System.Random rng)
    {
        RuinWall(parent, new Vector3(15.8f, 0f, 44.8f), 15f, 4.5f, 1.8f);
        RuinWall(parent, new Vector3(18.6f, 0f, 47.6f), -30f, 3.2f, 1.2f);
        RuinWall(parent, new Vector3(19.2f, 0f, 44.6f), 70f, 1.6f, 2.4f);
        var pillar = Part(parent, PrimitiveType.Cylinder, "WorldRuinPillar",
            new Vector3(16.8f, 0.35f, 46.2f), new Vector3(0.7f, 3f, 0.7f), StoneGrey, true);
        pillar.transform.localRotation = Quaternion.Euler(0f, 40f, 90f);
        var pillarMat = DungeonCityVisuals.CreateTexturedMaterial("wall_metal", new Vector2(2f, 1f));
        if (pillarMat != null) pillar.GetComponent<Renderer>().material = pillarMat;
        for (int i = 0; i < 8; i++)
        {
            float s = 0.3f + (float)rng.NextDouble() * 0.6f;
            var rubble = Part(parent, PrimitiveType.Cube, "WorldRuinRubble",
                new Vector3(17f + (float)rng.NextDouble() * 4f - 2f, 0.15f * s,
                    46f + (float)rng.NextDouble() * 4f - 2f),
                new Vector3(s, s * 0.7f, s), StoneGrey, false);
            rubble.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, 0f);
        }
        for (int i = 0; i < 3; i++)
        {
            var crystal = Part(parent, PrimitiveType.Cube, "WorldRuinCrystal",
                new Vector3(17.8f + (float)rng.NextDouble() * 0.8f - 0.4f, 0.6f,
                    45.4f + (float)rng.NextDouble() * 0.8f - 0.4f),
                new Vector3(0.4f, 1.4f, 0.4f), ColdGlow, false, true);
            crystal.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 20f - 10f, (float)rng.NextDouble() * 90f,
                (float)rng.NextDouble() * 20f - 10f);
        }
        DungeonLights.AddGlowLight(parent, new Vector3(17f, 2f, 46f),
            new Color(0.08f, 0.38f, 0.50f), 10f, 2.8f); // Licht-Pass 26.12.: 1,5 -> 2,8
    }

    static void RuinWall(Transform parent, Vector3 pos, float rotY, float len, float height)
    {
        var wall = Part(parent, PrimitiveType.Cube, "WorldRuinWall",
            pos + new Vector3(0f, height * 0.5f, 0f), new Vector3(len, height, 0.45f),
            StoneGrey, true);
        wall.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        // Ruinen-Mauern abwechselnd mit Janis' Texturen statt
        // immer ground_dark: wall_facade / building_facade2 als
        // verwitterte alte Fassade, dunkel getoent.
        string[] ruinTex = { "ground_dark", "wall_facade", "building_facade", "building_facade2", "wall_metal" };
        string texName = ruinTex[Mathf.Abs((int)(pos.x * 3f + pos.z)) % ruinTex.Length];
        var mat = DungeonCityVisuals.CreateTexturedMaterial(texName,
            new Vector2(Mathf.Max(1f, len / 2f), 1f));
        if (mat != null && texName != "ground_dark")
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.42f, 0.40f, 0.42f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.42f, 0.40f, 0.42f));
        }
        if (mat != null) wall.GetComponent<Renderer>().material = mat;
    }

    // Kaputter Karren an der Hauptstraße (Wildnis): Ladefläche,
    // grosse Räder, Deichsel, Kisten drauf, Fass daneben.
    static void BrokenCart(Transform parent, Vector3 pos, float rotY, System.Random rng)
    {
        var cart = new GameObject("WorldBrokenCart");
        cart.transform.SetParent(parent, false);
        cart.transform.localPosition = pos;
        cart.transform.localRotation = Quaternion.Euler(0f, rotY, 5f);
        Transform t = cart.transform;
        Part(t, PrimitiveType.Cube, "WorldCartBed",
            new Vector3(0f, 0.75f, 0f), new Vector3(2.2f, 0.18f, 1.3f), Wood, true);
        foreach (float sz in new[] { -0.62f, 0.62f })
            Part(t, PrimitiveType.Cube, "WorldCartSide",
                new Vector3(0f, 1.0f, sz), new Vector3(2.2f, 0.4f, 0.08f), WoodDark, false);
        foreach (float sz in new[] { -0.72f, 0.72f })
        {
            var wheel = Part(t, PrimitiveType.Cylinder, "WorldCartWheel",
                new Vector3(-0.5f, 0.55f, sz), new Vector3(1.1f, 0.12f, 1.1f), WoodDark, false);
            wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        foreach (float sz in new[] { -0.4f, 0.4f })
        {
            var shaft = Part(t, PrimitiveType.Cylinder, "WorldCartShaft",
                new Vector3(1.7f, 0.45f, sz), new Vector3(0.09f, 1.6f, 0.09f), WoodDark, false);
            shaft.transform.localRotation = Quaternion.Euler(0f, 0f, 65f);
        }
        bool packCrate = false;
#if UNITY_EDITOR
        packCrate = DungeonAssetProps.TryPlaceCrateAt(t, new Vector3(-0.4f, 0.85f, 0f), 10f, true);
        DungeonAssetProps.TryPlaceBarrelAt(parent, new Vector3(37.6f, 0f, 28.2f), 0f);
#endif
        if (!packCrate)
            Part(t, PrimitiveType.Cube, "WorldCartCrate",
                new Vector3(-0.4f, 1.15f, 0f), new Vector3(0.7f, 0.6f, 0.7f), Wood, false);
        _ = rng;
    }

    static void ScrapPile(Transform parent, Vector3 pos, System.Random rng)
    {
        Color rust = new Color(0.4f, 0.2f, 0.1f);
        for (int i = 0; i < 3; i++)
        {
            var sheet = Part(parent, PrimitiveType.Cube, "WorldScrapSheet",
                pos + new Vector3((float)rng.NextDouble() * 1.4f - 0.7f, 0.10f + i * 0.09f,
                    (float)rng.NextDouble() * 1.4f - 0.7f),
                new Vector3(1.3f, 0.12f, 0.9f), rust, false);
            sheet.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 12f - 6f, (float)rng.NextDouble() * 180f, 0f);
        }
        Part(parent, PrimitiveType.Cylinder, "WorldScrapBarrel",
            pos + new Vector3(1.0f, 0.4f, 0.5f), new Vector3(0.6f, 0.8f, 0.6f),
            new Color(0.25f, 0.25f, 0.2f), false);
    }

    static void EndPlaza(Transform parent, Vector3 pos)
    {
        Part(parent, PrimitiveType.Cylinder, "WorldEndPlaza",
            pos + new Vector3(0f, 0.03f, 0f), new Vector3(4.4f, 0.06f, 4.4f),
            new Color(0.26f, 0.27f, 0.30f), false);
        // Runen-Ring entfernt (Janis, 26.12. 22:32: „runray").
        Lamp(parent, pos + new Vector3(-1.6f, 0f, 2.2f), ColdGlow);
        Lamp(parent, pos + new Vector3(-1.6f, 0f, -2.2f), ColdGlow);
    }

    // Code-Primitive wie ReturnalBiome.Part: lokale Position,
    // Collider nur wenn keepCollider, Material aus DungeonCityVisuals.
    static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, bool keepCollider, bool unlit = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (!keepCollider) DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
        var m = DungeonCityVisuals.CreateMaterial(color, unlit);
        if (m != null) go.GetComponent<Renderer>().material = m;
        return go;
    }
}
