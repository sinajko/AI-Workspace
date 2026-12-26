using UnityEngine;

// Returnal-inspired alien overgrowth for the arena: echte Wiese
// (eingemalt in die eine Boden-Textur, siehe DungeonGroundTexture,
// plus 3D-Grasbüschel/Blumen/Halme hier), glowing mushrooms,
// alien trees, ruined houses and wrecked cars. Props are placed
// inside rooms (never on paths, never on the player spawn or the
// portal) and the solid ones keep their colliders, so the
// pathfinding grid (rebuilt after this runs) routes enemies
// around them. Keine flachen grünen Scheiben mehr – die sahen aus
// wie aufgemalte Kreise (Janis, 26.12.).
public static class ReturnalBiome
{
    // Keep this point clear of props (cave entrance).
    public static Vector3 keepClearPoint = new Vector3(28f, 0f, 47f);

    // Eine große Ebene (Janis, 26.12.): In der West-Halle steht das
    // Ost-Haus (54,26) direkt vor dem Durchgang zur Ost-Halle –
    // der Aufrufer setzt dieses Flag für die West-Halle, dann wird
    // das Haus dort weggelassen (in der Ost-Halle steht es an der
    // echten Ostwand). Vor jedem Build neu setzen.
    public static bool SkipEastHouse;

    // Schöne Welt (Janis, 26.12.): West- und Ost-Halle haben je
    // einen eigenen Charakter – West = bewohnte Stadt (warm, mehr
    // Wiese/Blumen), Ost = wilde Ruinen-Landschaft (kalt/neon,
    // mehr Kristalle, Pods und Leuchtpilze, dunkleres Moos). Der
    // Aufrufer setzt dieses Flag vor Build/BuildCity (Ost-Halle =
    // true). DungeonWorld baut die festen Deko-Gruppen dazu.
    public static bool EastHall;

    // Außenwände der Arena (aus den Raum-Zonen gerechnet, Zonen haben
    // 1,5 m Abstand zur Wand) – Bäume und Steine stehen nur hier, nicht
    // an den alten Trennlinien in der Hallenmitte. Wird bei jedem Build
    // neu gesetzt (siehe SetArenaBounds).
    static Vector2 ArenaMin = Vector2.zero;
    static Vector2 ArenaMax = Vector2.zero;

    // Feste Turm-Positionen aus BuildCity (5x5 m, ohne Drehung) und
    // feste Mid-Rises an der Südkante – damit die Platzierung von
    // Häusern/Autos prüfen kann, ob ein Fleck frei ist, ohne dass
    // die Gebäude schon stehen.
    public static readonly Vector3[] TowerSpots = BuildTowerSpots();
    static Vector3[] BuildTowerSpots()
    {
        var list = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < 6; i++) list.Add(new Vector3(6f + i * 9f, 0f, 51f));
        foreach (float z in new float[] { 8f, 17f, 36f, 45f })
        {
            list.Add(new Vector3(51f, 0f, z));
            list.Add(new Vector3(6f, 0f, z));
        }
        return list.ToArray();
    }
    static readonly Vector3[] SouthBlocks =
    {
        new Vector3(9f, 0f, 2f), new Vector3(18f, 0f, 2f),
        new Vector3(36f, 0f, 2f), new Vector3(45f, 0f, 2f),
    };

    // Schon vergebene Bauplätze in diesem Level (Häuser, Autos) –
    // damit sich nichts überschneidet. Wird bei jedem Build neu
    // gesetzt (siehe SetArenaBounds).
    struct PlacedPlot { public Vector3 pos; public float radius; }
    static readonly System.Collections.Generic.List<PlacedPlot> PlacedPlots =
        new System.Collections.Generic.List<PlacedPlot>();

    static void SetArenaBounds(ArenaRooms.Room[] rooms)
    {
        if (rooms == null || rooms.Length == 0) return;
        float minX = float.MaxValue, minZ = float.MaxValue;
        float maxX = float.MinValue, maxZ = float.MinValue;
        foreach (var room in rooms)
        {
            if (!room.valid) continue;
            minX = Mathf.Min(minX, room.min.x); minZ = Mathf.Min(minZ, room.min.y);
            maxX = Mathf.Max(maxX, room.max.x); maxZ = Mathf.Max(maxZ, room.max.y);
        }
        if (minX == float.MaxValue) return;
        ArenaMin = new Vector2(minX - 1.5f, minZ - 1.5f);
        ArenaMax = new Vector2(maxX + 1.5f, maxZ + 1.5f);
    }

    // Liegt dieser Punkt zu nah an einem Turm (Abstand < margin)?
    // Öffentlich, damit auch DungeonAssetProps (Lava-Felsen) die
    // Türme meiden kann.
    public static bool NearTower(Vector3 p, float margin)
    {
        foreach (var t in TowerSpots)
            if (Vector3.Distance(p, t) < margin) return true;
        return false;
    }

    // Ist dieser Fleck frei für ein Gebäude/Auto? halfX/halfZ sind
    // die halben Grundriss-Maße (an der Wand ausgerichtet, ohne
    // Zufalls-Drehung). Prüft: Arena-Grenzen, Wege, Flüsse (inkl.
    // Brücken – die liegen auf dem Fluss), Sonderstellen (Spawn,
    // Safe Room, Questgeber, Cyborg-Wache, Level-2-Bogen, Lava),
    // Türme, Süd-Blöcke und schon vergebene Plätze. Nichts wird
    // geloggt – der Aufrufer probiert einfach den nächsten
    // Kandidaten oder lässt das Gebäude weg.
    static bool IsPlotFree(Vector3 p, float halfX, float halfZ)
    {
        float halfDiag = Mathf.Sqrt(halfX * halfX + halfZ * halfZ);
        if (ArenaMax.x > ArenaMin.x)
        {
            if (p.x < ArenaMin.x + halfX || p.x > ArenaMax.x - halfX ||
                p.z < ArenaMin.y + halfZ || p.z > ArenaMax.y - halfZ) return false;
        }
        if (DungeonPaths.IsOnPath(p, halfDiag)) return false;
        if (IsInRiver(p, halfDiag)) return false;
        Vector3[] keepOut =
        {
            new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 3f),
            new Vector3(30f, 0f, 34f), new Vector3(24f, 0f, 30f),
            new Vector3(27f, 0f, 32f), keepClearPoint,
            // Lava-Tümpel (wie DungeonAssetProps.PlaceInfernoBossArea
            // – bei Änderung dort auch hier).
            new Vector3(37.5f, 0f, 52f), new Vector3(46.5f, 0f, 54f),
            new Vector3(52f, 0f, 12.5f), new Vector3(49f, 0f, 54f),
        };
        foreach (var k in keepOut)
            if (Vector3.Distance(p, k) < halfDiag + 3f) return false;
        if (NearTower(p, halfDiag + 2.6f)) return false;
        foreach (var b in SouthBlocks)
            if (Vector3.Distance(p, b) < halfDiag + 3f) return false;
        foreach (var plot in PlacedPlots)
            if (Vector3.Distance(p, plot.pos) < halfDiag + plot.radius + 1f) return false;
        return true;
    }
    static void ClaimPlot(Vector3 p, float halfX, float halfZ)
    {
        PlacedPlots.Add(new PlacedPlot
        {
            pos = p,
            radius = Mathf.Sqrt(halfX * halfX + halfZ * halfZ),
        });
    }

    public static void Build(Transform parent, ArenaRooms.Room[] rooms, int seed)
    {
        if (rooms == null || rooms.Length == 0) return;
        PlacedPlots.Clear();
        BladeVertsDark.Clear();
        BladeVertsLight.Clear();
        SetArenaBounds(rooms);
        var rng = new System.Random(seed);

        foreach (var room in rooms)
        {
            if (!room.valid) continue;
            // Wiesen-Gruppen (Pack-Gras + Blumen + Halm-Büschel auf
            // der eingemalten Wiese der Boden-Textur, keine
            // Scheiben) + glowing mushrooms + glowing bushes.
            // Zonen-Identität: West = Stadt-Wiese (mehr Wiesen),
            // Ost = Wildnis (mehr Leuchtpilze, Pods, Kristalle).
            int meadows = EastHall ? 14 : 20; // „alles voll mit Wiese" (Janis, 26.12.)
            int mushrooms = EastHall ? 16 : 8;
            int bushes = EastHall ? 13 : 10;
            int pods = EastHall ? 10 : 6;
            int crystals = EastHall ? 10 : 5;
            for (int i = 0; i < meadows; i++)
            {
                Vector3 p = RandomPointInRoom(room, rng, 2.5f);
                if (NearRiver(p)) continue;
                MeadowPatch(parent, p, rng);
            }
            for (int i = 0; i < mushrooms; i++)
                Mushroom(parent, RandomPointInRoom(room, rng, 2.5f), rng);
            for (int i = 0; i < bushes; i++)
                GlowBush(parent, RandomPointInRoom(room, rng, 2.5f), rng);
            // Bäume NUR an den Wänden, jetzt 6 pro Raum (vorher 2):
            // Die 7-m-Kronen der Pack-Bäume standen vorher mitten in
            // der Kampffläche und haben von der Top-Down-Kamera die
            // Gegner verdeckt – Janis sah nach dem Asset-Umbau keine
            // Gegner mehr, obwohl sie gespawnt sind. An der Wand
            // stören sie niemanden, auch nicht in grösserer Zahl.
            for (int i = 0; i < 6; i++)
            {
                // Kein Baum im Fluss: Die Bäume stehen an den
                // Außenwänden, aber ein Wandpunkt kann direkt am
                // Fluss liegen (z.B. Westwand, wo der Westfluss
                // die Südwand kreuzt) – dann fällt der Baum weg,
                // statt im Wasser zu stehen.
                // Kein Baum über Spawn/Sonderstellen (Janis,
                // 26.12.: Spawn steckte im Eckfels, Bäume
                // verschwanden unter Felsen): Wandpunkte nahe
                // Spawn (0,0)/(0,3) u. a. Sonderstellen werden
                // verworfen, bis zu 4 Versuche pro Baum. Die
                // Felsen selbst sitzen jetzt hinter der Wandlinie
                // (PlaceRockAt), Bäume stehen sichtbar davor.
                Vector3 tp = TreePointNearWall(room, rng);
                for (int retry = 0; retry < 4 && NearSpecial(tp); retry++)
                    tp = TreePointNearWall(room, rng);
                if (NearSpecial(tp)) continue;
                if (NearRiver(tp, 1.5f)) continue;
                if (DungeonPaths.IsOnPath(tp, 1.35f)) continue;
                Tree(parent, tp, rng);
            }
            // Alien pods + crystals (Returnal biome feel).
            for (int i = 0; i < pods; i++)
                AlienPod(parent, RandomPointInRoom(room, rng, 2.5f), rng);
            for (int i = 0; i < crystals; i++)
                Crystal(parent, RandomPointInRoom(room, rng, 2.5f), rng);
        }

        // Verstreutes 3D-Gras auf der eingemalten Wiese: echte
        // Pack-Grasbüschel (Editor) plus Code-Halm-Büschel (ein
        // kombiniertes Mesh pro Halle, siehe FlushGrassBlades).
        // Früher waren das 1000 flache grüne Scheiben + 500
        // Halm-Cluster aus Einzel-Primitiven – die Scheiben sahen
        // aus wie grüne Kreise (Janis, 26.12.), die Primitive
        // waren tausende GameObjects. Jetzt: keine Scheiben,
        // Halme als zwei Meshes, Pack-Gras als echte Pflanzen.
        for (int i = 0; i < (EastHall ? 170 : 240); i++)
        {
            Vector3 p = new Vector3(1f + (float)rng.NextDouble() * 55f, 0f,
                                    1f + (float)rng.NextDouble() * 55f);
            if (NearSpecial(p) || NearRiver(p) ||
                DungeonPaths.IsOnPath(p, 0.65f)) continue;
#if UNITY_EDITOR
            DungeonAssetProps.TryPlaceGrassClump(parent, p, rng,
                0.8f + (float)rng.NextDouble() * 0.5f);
#endif
        }
        for (int i = 0; i < (EastHall ? 650 : 900); i++)
        {
            Vector3 p = new Vector3(1f + (float)rng.NextDouble() * 55f, 0f,
                                    1f + (float)rng.NextDouble() * 55f);
            if (NearSpecial(p) || NearRiver(p) ||
                DungeonPaths.IsOnPath(p, 0.55f)) continue;
            GrassBlades(parent, p, rng);
        }
        FlushGrassBlades(parent);
        SunRays(parent, rng);
        // More glow: drifting fireflies + glowing cracks on the floor.
        Fireflies(parent, rng);
        GlowRunes(parent, rng);
        // Moos ist in die Boden-Textur eingemalt (Ost-Halle
        // dunkler) – keine flachen Moos-Scheiben mehr.
        // Stones on the ground: grey rocks and pebbles, mostly at the
        // edges and between the meadows. No colliders, so nothing is
        // blocked – spawns and walk paths stay free.
        Stones(parent, rooms, rng);
        // Echte Flüsse statt Seen (Janis, 26.12.): zwei schmale,
        // leicht geschwungene Wasserläufe mit Brücken, wo die Wege
        // sie kreuzen. Das Wasser blockiert das Laufen – nur über
        // die Brücken kommt man rüber. Siehe Water() unten.
        Water(parent, rng);
        // Scrap lying around: rusted metal pieces + barrels.
        // Ost-Halle mehr Schrott (Ruinen), West-Halle aufgeräumter.
        for (int i = 0; i < (EastHall ? 18 : 8); i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 53f, 0f, 2f + (float)rng.NextDouble() * 53f);
            if (NearSpecial(p) || NearRiver(p) || DungeonPaths.IsOnPath(p, 1.5f)) continue;
            Scrap(parent, p, rng);
        }

        // Häuser NUR an den Außenwänden (Janis, 26.12.: "die
        // Gebäude stehen mitten im Weg rum"). Früher standen sie
        // auf den Raummitten – eines davon genau auf dem Steinweg.
        // Feste Plätze, an der Wand ausgerichtet (keine Zufalls-
        // Drehung, sonst ragt eine Ecke durch die Außenwand oder
        // auf den Weg). IsPlotFree prüft Wege, Fluss, Türme,
        // Sonderstellen und schon vergebene Plätze.
        // Häuser wie echte Häuser (Janis, 26.12.): West-Halle =
        // bewohnte Häuser (Satteldach, Tür, warm leuchtende
        // Fenster, Schornstein, Laterne), Ost-Halle = kaputte
        // Gebäude (eingestürzt, schief, Trümmer, Bewuchs).
        TryPlaceHouse(parent, new Vector3(27f, 0f, 5f), 0f, rng, EastHall);
        // Ost-Haus nur, wenn hier kein Durchgang zur Ost-Halle ist
        // (eine große Ebene – siehe SkipEastHouse oben). Front
        // zeigt in die Halle (-90°: Tür/Fenster nach Westen zum
        // End-Platz, vorher zeigte die Tür in die Ostwand).
        if (!SkipEastHouse)
            TryPlaceHouse(parent, new Vector3(54f, 0f, 26f), -90f, rng, EastHall);

        // Spielplatz: raus aus dem Level. Er stand auf Raummitte 2
        // – genau auf dem Wegpunkt des Steinweg-Rings – und an den
        // Rändern ist kein freier Platz mehr (Türme überall). Wenn
        // Janis ihn will, passt er an (51,26) hin, sobald Haus 2
        // woanders steht – oder ein Turm weicht. Playground()
        // unten bleibt für später erhalten.

        // Wrack-Autos nur an den Rändern (geparkt an der Wand),
        // nie auf den Wegen: Zufallspunkte im Randstreifen, mit
        // IsPlotFree geprüft – passt keiner, fällt das Auto weg
        // (kein Fehler, nur eine Warnung).
        TryPlaceCar(parent, new Color(0.35f, 0.08f, 0.05f), rng, false);
        TryPlaceCar(parent, new Color(0.05f, 0.25f, 0.28f), rng, true);
        TryPlaceCar(parent, new Color(0.15f, 0.15f, 0.18f), rng, false);
    }

    // Underground city: many buildings, high-rises with lit floors and
    // neon signs (Stray vibe), plus dark underground mood (fog + dim sun).
    // High-rises stand only on the north/east/west edges, never on the
    // south edge: the camera looks from the south, and a tall tower there
    // would hide the player. Mid-rises stay under 6.5 m so they never
    // block the view either.
    public static void BuildCity(Transform parent, ArenaRooms.Room[] rooms, int seed, bool east = false)
    {
        SetArenaBounds(rooms);
        var rng = new System.Random(seed + 777);
        // Neon-Schilder pro Halle: West warm (Stadt: Orange/Grün),
        // Ost kalt (Wildnis/Ruinen: Cyan/Türkis).
        Color[] neons = east
            ? new[] { new Color(0.1f, 0.95f, 1f), new Color(0.2f, 0.9f, 0.7f), new Color(0.3f, 0.8f, 1f), new Color(0.3f, 1f, 0.45f) }
            : new[] { new Color(1f, 0.6f, 0.1f), new Color(0.3f, 1f, 0.45f), new Color(1f, 0.75f, 0.25f), new Color(0.6f, 1f, 0.3f) };
        // Full skyline ring around the edges: smaller high-rises (8-11 m)
        // on the north, east and west sides.
        // Kaputte Gebäude in der Ost-Halle (Janis, 26.12.): ein
        // paar Türme sind eingestürzt/schief, Fenster dunkel,
        // Trümmer am Fuß. West bleibt die bewohnte Stadt.
        for (int i = 0; i < 6; i++)
            Tower(parent, new Vector3(6f + i * 9f, 0f, 51f), 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)],
                east && (i == 1 || i == 4));
        foreach (float z in new float[] { 8f, 17f, 36f, 45f })
        {
            Tower(parent, new Vector3(51f, 0f, z), 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)],
                east && z == 36f);
            Tower(parent, new Vector3(6f, 0f, z), 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)],
                east && z == 17f);
        }
        // South edge: low houses only. The camera looks from the
        // south, so tall towers there would hide the player. Die
        // Süd-Blöcke sind jetzt echte kleine Häuser (Satteldach,
        // Tür, warme Fenster – Janis, 26.12.: „Häuser wie
        // richtige Häuser"), Front zur Halle (+z, keine Zufalls-
        // Drehung mehr). Ost-Halle: kaputt, bei x=36 liegt ein
        // Gebäude richtig umgekippt auf der Seite. West-Halle:
        // bewohnt, nur x=45 ist eine Ruine (vereinzelt kaputt).
        foreach (float x in new float[] { 9f, 18f, 36f, 45f })
        {
            if (east && x == 36f)
                ToppledHouse(parent, new Vector3(x, 0f, 2f), rng);
            else
                MidRise(parent, new Vector3(x, 0f, 2f), 4f + (float)rng.NextDouble() * 1.5f, rng,
                    east || x == 45f, 0f);
        }

        // KEINE Mid-Rises mehr mitten in den Räumen (Janis, 26.12.):
        // ein 4,5-m-Block an einem Zufallspunkt stand regelmäßig auf
        // dem Steinweg oder mitten in der Sichtachse. Gebäude stehen
        // nur noch an den Rändern – die 4 Süd-Blöcke oben reichen,
        // dazu die 14 Türme und die 2 Häuser aus Build().
        UndergroundMood(east);
    }

    static void Scrap(Transform parent, Vector3 pos, System.Random rng)
    {
        // Rusted metal sheet + a barrel.
        Color rust = new Color(0.4f, 0.2f, 0.1f);
        var sheet = Part(parent, PrimitiveType.Cube, "ScrapMetal", pos + new Vector3(0, 0.08f, 0),
            new Vector3(1.2f, 0.15f, 0.8f), rust, false);
        sheet.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 180f, (float)rng.NextDouble() * 12f - 6f);
        if (rng.NextDouble() < 0.6)
            Part(parent, PrimitiveType.Cylinder, "ScrapBarrel", pos + new Vector3(0.9f, 0.4f, 0.4f),
                new Vector3(0.6f, 0.8f, 0.6f), new Color(0.25f, 0.25f, 0.2f), false);
    }

    // Underground cave district: houses + crystals + mushrooms inside the
    // cave level. Positions are local to the cave root (center 0,0).
    public static void BuildCaveDistrict(Transform parent, System.Random rng)
    {
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = new Vector3(-13f + (float)rng.NextDouble() * 26f, 0f, -8f + (float)rng.NextDouble() * 16f);
            MidRise(parent, p, 4f + (float)rng.NextDouble() * 1.5f, rng);
        }
        Tower(parent, new Vector3(-13f, 0f, 8f), 8f, new Color(0.3f, 1f, 0.45f));
        Tower(parent, new Vector3(13f, 0f, -8f), 9f, new Color(0.1f, 0.95f, 1f));
        for (int i = 0; i < 6; i++)
            Crystal(parent, new Vector3(-14f + (float)rng.NextDouble() * 28f, 0f, -9f + (float)rng.NextDouble() * 18f), rng);
        for (int i = 0; i < 5; i++)
            Mushroom(parent, new Vector3(-14f + (float)rng.NextDouble() * 28f, 0f, -9f + (float)rng.NextDouble() * 18f), rng);
        for (int i = 0; i < 8; i++)
        {
            // Stalagmites: rock spikes on the cave floor.
            Vector3 p = new Vector3(-15f + (float)rng.NextDouble() * 30f, 0f, -10f + (float)rng.NextDouble() * 20f);
            float s = 0.8f + (float)rng.NextDouble() * 1.2f;
            Part(parent, PrimitiveType.Cylinder, "Stalagmite", p + new Vector3(0, 0.7f * s, 0),
                new Vector3(0.7f * s, 1.4f * s, 0.7f * s), new Color(0.2f, 0.2f, 0.22f), false);
        }
    }

    static bool NearSpecial(Vector3 p)
    {
        Vector3[] keepOut =
        {
            new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 3f),
            new Vector3(15f, 0f, 15f), new Vector3(33f, 0f, 33f), new Vector3(30f, 0f, 34f),
            new Vector3(24f, 0f, 30f),
            // Lava-Tümpel (wie DungeonAssetProps.PlaceInfernoBossArea
            // – bei Änderung dort auch hier): kein Gras im Feuer.
            new Vector3(37.5f, 0f, 52f), new Vector3(46.5f, 0f, 54f),
            new Vector3(52f, 0f, 12.5f),
            // Welt-Deko-Plätze (DungeonWorld): Marktplatz,
            // Lagerfeuer, Brunnen, Park/Ruinen, Friedhof, Karren –
            // kein Zufalls-Gras/Moos/Schrott in den Gruppen.
            new Vector3(27f, 0f, 25f), new Vector3(16.5f, 0f, 6.5f),
            new Vector3(21.5f, 0f, 34f), new Vector3(17f, 0f, 46f),
            new Vector3(45.5f, 0f, 6.5f), new Vector3(36f, 0f, 26.8f),
            keepClearPoint
        };
        foreach (var k in keepOut)
            if (Vector3.Distance(p, k) < 6f) return true;
        return false;
    }

    // Weathered Stray-style facades: grimy concrete, brown, brick, blue-grey.
    static readonly Color[] Facades =
    {
        new Color(0.32f, 0.3f, 0.28f), new Color(0.35f, 0.26f, 0.2f),
        new Color(0.4f, 0.22f, 0.16f), new Color(0.25f, 0.28f, 0.32f),
        new Color(0.3f, 0.3f, 0.25f)
    };

    // Turm/Hochhaus am Rand. Intakt (West): Fassade, Erdgeschoss
    // mit Tür + Vordach, warme Fenster, Dachkante mit Obergeschoss,
    // Klimaanlage, Wassertank, Antenne, Neon-Schild. Kaputt (Ost,
    // Janis 26.12.): niedriger abgebrochen, schiefes Obergeschoss,
    // dunkle Fenster, schiefes Neon-Schild, Brandflecken, Trümmer
    // und Leuchtpilze am Fuß – Returnal-Ruine statt Klotz.
    static void Tower(Transform parent, Vector3 pos, float height, Color neon, bool ruined = false)
    {
        var rng = new System.Random(pos.GetHashCode() + (int)(height * 100f));
        var t = new GameObject(ruined ? "RuinedTower" : "HighRise");
        t.transform.SetParent(parent, false);
        t.transform.position = pos;
        Transform tr = t.transform;
        float w = 5f, d = 5f;
        if (ruined) height *= 0.62f;
        Color facade = Facades[rng.Next(Facades.Length)];
        if (ruined) facade *= 0.55f;
        // Real facade texture from Janis's atlas instead of a flat colour.
        // Mit Tiling (2×3): Ohne Tiling wird eine einzige Fassaden-Kopie
        // über 8–11 m Wand gestreckt und das Haus sieht aus wie ein
        // kahler Klotz. Fehlt die Textur, bleibt die Fassadenfarbe.
        PartTexOrColor(tr, PrimitiveType.Cube, "TowerBase", new Vector3(0, height * 0.5f, 0), new Vector3(w, height, d), "wall_facade", new Vector2(2f, 3f), facade, true);
        // Darker ground floor + door + awning. Erdgeschoss mit
        // Metallwand-Textur statt Flachfarbe.
        PartTexOrColor(tr, PrimitiveType.Cube, "TowerGround", new Vector3(0, 0.6f, 0), new Vector3(w + 0.1f, 1.2f, d + 0.1f), "wall_metal", new Vector2(2f, 1f), facade * 0.6f, false);
        Part(tr, PrimitiveType.Cube, "TowerDoor", new Vector3(0.8f, 0.9f, -d * 0.5f - 0.08f), new Vector3(1f, 1.8f, 0.12f), new Color(0.05f, 0.05f, 0.06f), false);
        var awning = Part(tr, PrimitiveType.Cube, "TowerAwning", new Vector3(0.8f, 2f, -d * 0.5f - 0.4f), new Vector3(1.8f, 0.12f, 0.9f), new Color(0.5f, 0.1f, 0.1f), false);
        if (ruined) awning.transform.localRotation = Quaternion.Euler(18f, 0f, 9f);
        // Individual windows per floor, south + east faces, some lit.
        // Kaputt = fast alle dunkel/gebrochen.
        Windows(tr, w, d, height, rng, 2.8f, ruined, -1f); // Turm-Front = -z (zur Halle)
        if (!ruined)
        {
            // Dachkante (Parapet) + setback top floor + roof clutter.
            Part(tr, PrimitiveType.Cube, "TowerRoofEdge", new Vector3(0, height + 0.18f, 0), new Vector3(w + 0.35f, 0.36f, d + 0.35f), facade * 0.7f, false);
            PartTexOrColor(tr, PrimitiveType.Cube, "TowerTopFloor", new Vector3(0, height + 1f, 0), new Vector3(w * 0.7f, 2f, d * 0.7f), "wall_facade", new Vector2(2f, 1f), facade * 0.85f, false);
            Part(tr, PrimitiveType.Cube, "TowerAC", new Vector3(-1.4f, height + 0.4f, 1f), new Vector3(1f, 0.7f, 0.8f), new Color(0.45f, 0.45f, 0.42f), false);
            Part(tr, PrimitiveType.Cylinder, "TowerTank", new Vector3(1.3f, height + 0.8f, -1f), new Vector3(1f, 1.6f, 1f), new Color(0.3f, 0.28f, 0.25f), false);
            Part(tr, PrimitiveType.Cylinder, "TowerAntenna", new Vector3(0.5f, height + 1.8f, 1.2f), new Vector3(0.12f, 2.2f, 0.12f), new Color(0.1f, 0.1f, 0.12f), false);
        }
        else
        {
            // Abgebrochene Oberkante: schiefe Restwand + gekippte
            // Dachplatte, die halb herunterhängt.
            var stub = PartTexOrColor(tr, PrimitiveType.Cube, "TowerBrokenTop", new Vector3(-0.7f, height + 0.55f, 0.4f), new Vector3(w * 0.72f, 1.5f, d * 0.72f), "wall_facade", new Vector2(2f, 1f), facade * 0.8f, false);
            stub.transform.localRotation = Quaternion.Euler(3f, 0f, -5f);
            var slab = Part(tr, PrimitiveType.Cube, "TowerFallenRoof", new Vector3(1.6f, height - 0.4f, -1.2f), new Vector3(2.6f, 0.22f, 2.2f), new Color(0.12f, 0.11f, 0.12f), false);
            slab.transform.localRotation = Quaternion.Euler(24f, 12f, -16f);
            // Brandflecken an der Fassade (dunkle Platten).
            for (int i = 0; i < 3; i++)
                Part(tr, PrimitiveType.Cube, "TowerScorch",
                    new Vector3(-1.6f + i * 1.5f, 1.4f + i * 1.3f, -d * 0.5f - 0.04f),
                    new Vector3(1.1f, 1.7f, 0.06f), new Color(0.03f, 0.03f, 0.03f), false);
            RubblePile(tr, new Vector3(0f, 0f, -d * 0.5f - 1.1f), 2.6f, rng);
            GlowMushroomsAt(tr, new Vector3(-w * 0.5f - 0.5f, 0f, -1f), rng);
        }
        // Neon sign on the south face (facing the camera).
        var sign = Part(tr, PrimitiveType.Cube, "NeonSign", new Vector3(-1.6f, height * 0.55f, -d * 0.5f - 0.15f), new Vector3(0.9f, 2.4f, 0.15f), ruined ? neon * 0.25f : neon, false, !ruined);
        if (ruined) sign.transform.localRotation = Quaternion.Euler(0f, 0f, 11f);
    }

    // Kleines Haus an der Südkante (und in der Höhle). Intakt:
    // Satteldach, Tür mit Vordach + Laterne, warme Fenster mit
    // Rahmen, Fundament, Schornstein – wie ein richtiges Haus
    // (Janis, 26.12.), nicht wie ein Klotz. Kaputt: halbes Dach
    // eingestürzt, dunkle Fenster, schiefe Tür, Trümmer, Bewuchs.
    // rotY < 0 = Zufalls-Drehung (Höhle), sonst feste Front.
    static void MidRise(Transform parent, Vector3 pos, float height, System.Random rng,
        bool ruined = false, float rotY = -1f)
    {
        var b = new GameObject(ruined ? "RuinedBlockHouse" : "CityBlockHouse");
        b.transform.SetParent(parent, false);
        b.transform.position = pos;
        b.transform.rotation = Quaternion.Euler(0, rotY < 0f ? (float)rng.NextDouble() * 90f : rotY, 0);
        Transform tr = b.transform;
        float w = 4.5f, d = 4f;
        Color facade = Facades[rng.Next(Facades.Length)];
        if (ruined) facade *= 0.55f;
        // Fundament/Sockel aus Stein.
        PartTexOrColor(tr, PrimitiveType.Cube, "BlockFoundation", new Vector3(0, 0.22f, 0), new Vector3(w + 0.35f, 0.44f, d + 0.35f), "ground_dark", new Vector2(2f, 1f), new Color(0.22f, 0.21f, 0.20f), false);
        // Real facade texture from Janis's atlas instead of a flat colour.
        // Mit Tiling (2×2), sonst wird eine Fassaden-Kopie über die
        // ganze Wand gestreckt und das Haus sieht kahl aus.
        string blockTex = rng.NextDouble() < 0.5 ? "building_facade" : "building_facade2";
        PartTexOrColor(tr, PrimitiveType.Cube, "BlockBase", new Vector3(0, height * 0.5f, 0), new Vector3(w, height, d), blockTex, new Vector2(2f, 2f), facade, true);
        PartTexOrColor(tr, PrimitiveType.Cube, "BlockGround", new Vector3(0, 0.55f, 0), new Vector3(w + 0.08f, 1.1f, d + 0.08f), "wall_metal", new Vector2(2f, 1f), facade * 0.6f, false);
        // Tür an der Front (+z zur Halle) mit Rahmen, Stufe, Vordach
        // und Laterne daneben.
        HouseDoor(tr, new Vector3(-0.8f, 0f, d * 0.5f), ruined);
        Windows(tr, w, d, height, rng, 2.4f, ruined, 1f, 2.75f); // Haus-Front = +z, Fenster über dem Tür-Vordach
        if (!ruined)
        {
            // Satteldach mit Überstand + Firstbalken + Schornstein.
            Color roofColor = rng.NextDouble() < 0.5
                ? new Color(0.32f, 0.12f, 0.08f) : new Color(0.16f, 0.17f, 0.22f);
            RoofPrism(tr, "BlockRoof", new Vector3(0f, height, 0f), w + 0.7f, d + 0.7f, 1.35f, roofColor, false);
            Part(tr, PrimitiveType.Cube, "BlockRidge", new Vector3(0f, height + 1.38f, 0f), new Vector3(w + 0.8f, 0.14f, 0.3f), roofColor * 0.7f, false);
            Part(tr, PrimitiveType.Cube, "BlockChimney", new Vector3(1.3f, height + 1.15f, -0.5f), new Vector3(0.55f, 1.5f, 0.55f), new Color(0.35f, 0.22f, 0.16f), false);
            Part(tr, PrimitiveType.Cube, "BlockChimneyCap", new Vector3(1.3f, height + 1.95f, -0.5f), new Vector3(0.75f, 0.16f, 0.75f), new Color(0.22f, 0.21f, 0.20f), false);
        }
        else
        {
            // Eingestürztes Dach: eine Schräge hängt schief, die
            // andere liegt als Platte vor dem Haus, Balken ragen raus.
            var slope = Part(tr, PrimitiveType.Cube, "BlockBrokenRoof", new Vector3(-0.4f, height + 0.45f, -0.7f), new Vector3(w + 0.5f, 0.16f, 2.6f), new Color(0.14f, 0.10f, 0.09f), false);
            slope.transform.localRotation = Quaternion.Euler(-26f, 0f, 6f);
            var fallen = Part(tr, PrimitiveType.Cube, "BlockFallenRoof", new Vector3(0.9f, 0.55f, d * 0.5f + 1.15f), new Vector3(2.8f, 0.16f, 2.0f), new Color(0.14f, 0.10f, 0.09f), true);
            fallen.transform.localRotation = Quaternion.Euler(28f, -14f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var beam = Part(tr, PrimitiveType.Cylinder, "BlockBrokenBeam",
                    new Vector3(-1.4f + i * 1.3f, height + 0.35f, 0.5f),
                    new Vector3(0.14f, 1.7f, 0.14f), new Color(0.25f, 0.16f, 0.08f), false);
                beam.transform.localRotation = Quaternion.Euler(38f + i * 9f, 0f, -8f + i * 7f);
            }
            RubblePile(tr, new Vector3(-0.6f, 0f, d * 0.5f + 0.9f), 2.2f, rng);
            Vines(tr, new Vector3(w * 0.5f + 0.06f, 0f, 0.6f), height * 0.8f, rng);
            GlowMushroomsAt(tr, new Vector3(w * 0.5f + 0.55f, 0f, -1.2f), rng);
        }
        Color[] neons = { new Color(0.1f, 0.95f, 1f), new Color(0.3f, 1f, 0.45f), new Color(1f, 0.6f, 0.1f) };
        Color neon = neons[rng.Next(neons.Length)];
        // Neon-Schild an der Seitenwand zwischen den Fenstern.
        var sign = Part(tr, PrimitiveType.Cube, "NeonSign", new Vector3(w * 0.5f + 0.12f, height * 0.5f, 0f), new Vector3(0.12f, 1.8f, 0.8f), ruined ? neon * 0.25f : neon, false, !ruined);
        if (ruined) sign.transform.localRotation = Quaternion.Euler(-13f, 0f, 0f);
    }

    // Tür an einer Frontwand (lokal +z = aussen): Rahmen, Blatt
    // mit Griff, Stufe, schräges Vordach, Laterne daneben.
    // Kaputt: Blatt hängt schief, Laterne dunkel.
    static void HouseDoor(Transform tr, Vector3 basePos, bool ruined)
    {
        Color wood = new Color(0.30f, 0.18f, 0.09f);
        Color woodDark = new Color(0.20f, 0.12f, 0.06f);
        Part(tr, PrimitiveType.Cube, "HouseDoorFrame", basePos + new Vector3(0f, 1.05f, 0.05f), new Vector3(1.15f, 2.15f, 0.14f), woodDark, false);
        var leaf = Part(tr, PrimitiveType.Cube, "HouseDoorLeaf", basePos + new Vector3(0f, 1.0f, 0.13f), new Vector3(0.95f, 2.0f, 0.10f), ruined ? wood * 0.6f : wood, true);
        if (ruined) leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 7f);
        Part(tr, PrimitiveType.Sphere, "HouseDoorKnob", basePos + new Vector3(0.32f, 1.0f, 0.22f), new Vector3(0.11f, 0.11f, 0.11f), new Color(0.75f, 0.62f, 0.25f), false, !ruined);
        Part(tr, PrimitiveType.Cube, "HouseDoorStep", basePos + new Vector3(0f, 0.09f, 0.42f), new Vector3(1.4f, 0.18f, 0.7f), new Color(0.30f, 0.29f, 0.28f), false);
        var awning = Part(tr, PrimitiveType.Cube, "HouseDoorAwning", basePos + new Vector3(0f, 2.32f, 0.38f), new Vector3(1.7f, 0.10f, 0.95f), ruined ? new Color(0.25f, 0.08f, 0.06f) : new Color(0.45f, 0.12f, 0.09f), false);
        awning.transform.localRotation = Quaternion.Euler(ruined ? 30f : 16f, 0f, ruined ? 8f : 0f);
        // Laterne neben der Tür (emissiv, kein echtes Licht –
        // sonst zu viele Lichter; warm = bewohnt).
        Part(tr, PrimitiveType.Cube, "HouseLanternArm", basePos + new Vector3(0.85f, 2.25f, 0.18f), new Vector3(0.07f, 0.07f, 0.4f), woodDark, false);
        Part(tr, PrimitiveType.Sphere, "HouseLantern", basePos + new Vector3(0.85f, 2.05f, 0.38f), new Vector3(0.26f, 0.32f, 0.26f),
            ruined ? new Color(0.10f, 0.10f, 0.10f) : new Color(1f, 0.72f, 0.32f), false, !ruined);
    }

    // Satteldach als Prisma (First entlang x): zwei Schrägen +
    // Giebel-Dreiecke, damit das Haus von oben sofort als Haus
    // liest statt als Klotz mit Platte.
    static GameObject RoofPrism(Transform parent, string name, Vector3 pos,
        float w, float d, float h, Color color, bool keepCollider)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        float hw = w * 0.5f, hd = d * 0.5f;
        var verts = new[]
        {
            new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd),
            new Vector3(hw, 0f, hd), new Vector3(-hw, 0f, hd),
            new Vector3(-hw, h, 0f), new Vector3(hw, h, 0f),
        };
        var mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = verts;
        mesh.uv = new[]
        {
            new Vector2(0f, 0f), new Vector2(w, 0f), new Vector2(w, d),
            new Vector2(0f, d), new Vector2(0f, d * 0.5f), new Vector2(w, d * 0.5f),
        };
        mesh.triangles = new[]
        {
            0, 5, 1, 0, 4, 5,   // Rückschräge
            3, 2, 5, 3, 5, 4,   // Frontschräge
            0, 3, 4,            // Giebel links
            1, 5, 2,            // Giebel rechts
            0, 1, 2, 0, 2, 3,   // Unterseite
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        var mat = DungeonCityVisuals.CreateMaterial(color);
        if (mat != null)
        {
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            renderer.sharedMaterial = mat;
        }
        if (keepCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    // Trümmerhaufen: Steine + Balken, halb eingegraben wirkend,
    // aber nichts unter y=0. Kein Collider (kleine Stücke),
    // grosse Platten bekommen ihren eigenen.
    static void RubblePile(Transform parent, Vector3 center, float radius, System.Random rng)
    {
        Color stone = new Color(0.30f, 0.29f, 0.28f);
        Color dark = new Color(0.16f, 0.15f, 0.15f);
        for (int i = 0; i < 9; i++)
        {
            float s = 0.28f + (float)rng.NextDouble() * 0.55f;
            var chunk = Part(parent, PrimitiveType.Cube, "RubbleChunk",
                center + new Vector3((float)rng.NextDouble() * radius * 2f - radius,
                    s * 0.28f, (float)rng.NextDouble() * radius * 1.2f - radius * 0.6f),
                new Vector3(s, s * 0.65f, s * 0.85f),
                rng.NextDouble() < 0.5 ? stone : dark, false);
            chunk.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 36f - 18f, (float)rng.NextDouble() * 360f,
                (float)rng.NextDouble() * 36f - 18f);
        }
        for (int i = 0; i < 3; i++)
        {
            var beam = Part(parent, PrimitiveType.Cylinder, "RubbleBeam",
                center + new Vector3((float)rng.NextDouble() * radius - radius * 0.5f, 0.16f,
                    (float)rng.NextDouble() * radius * 0.8f - radius * 0.4f),
                new Vector3(0.15f, 1.5f, 0.15f), new Color(0.26f, 0.17f, 0.09f), false);
            beam.transform.localRotation = Quaternion.Euler(84f, (float)rng.NextDouble() * 180f, 0f);
        }
    }

    // Ranken an einer Ruinenwand: dunkelgrüne Stränge + Blätter,
    // dazu ein paar Leuchtpunkte (Returnal-Bewuchs).
    static void Vines(Transform parent, Vector3 basePos, float height, System.Random rng)
    {
        Color leaf = new Color(0.04f, 0.22f, 0.10f);
        for (int i = 0; i < 4; i++)
        {
            float zOff = (float)rng.NextDouble() * 2.4f - 1.2f;
            float h = height * (0.55f + (float)rng.NextDouble() * 0.45f);
            var vine = Part(parent, PrimitiveType.Cylinder, "RuinVine",
                basePos + new Vector3(0f, h * 0.5f, zOff),
                new Vector3(0.09f, h, 0.09f), leaf, false);
            vine.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 16f - 8f, 0f, (float)rng.NextDouble() * 16f - 8f);
            for (int j = 0; j < 3; j++)
                Part(parent, PrimitiveType.Sphere, "RuinVineLeaf",
                    basePos + new Vector3(0.12f, h * (0.35f + j * 0.28f), zOff + (float)rng.NextDouble() * 0.3f - 0.15f),
                    new Vector3(0.34f, 0.26f, 0.34f), leaf, false);
        }
    }

    static void GlowMushroomsAt(Transform parent, Vector3 pos, System.Random rng)
    {
        for (int i = 0; i < 4; i++)
            Mushroom(parent, pos + new Vector3(
                (float)rng.NextDouble() * 1.2f - 0.6f, 0f,
                (float)rng.NextDouble() * 1.2f - 0.6f), rng);
    }

    // Individual windows per floor: front face (+z, 3) + east face
    // (2). Each window is randomly lit warm amber, dark, or teal.
    // Kaputt: fast alle dunkel, manche mit Brettern vernagelt.
    static void Windows(Transform tr, float w, float d, float height, System.Random rng, float floorH, bool ruined = false, float frontSign = 1f, float startY = 2f)
    {
        for (float y = startY; y < height - 0.3f; y += floorH)
        {
            for (int i = -1; i <= 1; i++)
                Window(tr, new Vector3(i * 1.3f, y, frontSign * (d * 0.5f + 0.06f)), new Vector3(0.7f, 0.9f, 0.12f), rng, ruined);
            for (int i = 0; i < 2; i++)
                Window(tr, new Vector3(w * 0.5f + 0.06f, y, -d * 0.25f + i * d * 0.5f), new Vector3(0.12f, 0.9f, 0.7f), rng, ruined);
        }
    }

    static void Window(Transform tr, Vector3 pos, Vector3 scale, System.Random rng, bool ruined = false)
    {
        double r = rng.NextDouble();
        Color c;
        bool lit;
        if (ruined)
        {
            // Kaputt: dunkel/gebrochen, selten ein kaltes Glimmen.
            lit = r >= 0.92;
            c = lit ? new Color(0.1f, 0.7f, 0.75f) : new Color(0.03f, 0.03f, 0.04f);
        }
        else
        {
            c = r < 0.55 ? new Color(0.9f, 0.7f, 0.35f) : r < 0.85 ? new Color(0.05f, 0.05f, 0.07f) : new Color(0.1f, 0.9f, 0.9f);
            lit = r < 0.55 || r >= 0.85;
        }
        // Rahmen dahinter, Scheibe davor, Kreuz-Sprosse drüber –
        // liest sich als echtes Fenster statt als Farbklecks.
        bool front = scale.z < scale.x;
        Vector3 frameScale = front
            ? new Vector3(scale.x + 0.16f, scale.y + 0.16f, 0.08f)
            : new Vector3(0.08f, scale.y + 0.16f, scale.z + 0.16f);
        Vector3 framePos = front
            ? new Vector3(pos.x, pos.y, pos.z - 0.03f * Mathf.Sign(pos.z))
            : new Vector3(pos.x - 0.03f * Mathf.Sign(pos.x), pos.y, pos.z);
        Part(tr, PrimitiveType.Cube, "WindowFrame", framePos, frameScale, new Color(0.16f, 0.12f, 0.08f), false);
        Part(tr, PrimitiveType.Cube, "Window", pos, scale, c, false, lit);
        if (ruined && rng.NextDouble() < 0.45)
        {
            // Mit Brettern vernagelt.
            var plank = Part(tr, PrimitiveType.Cube, "WindowPlank", pos,
                front ? new Vector3(scale.x + 0.25f, 0.16f, 0.16f) : new Vector3(0.16f, 0.16f, scale.z + 0.25f),
                new Color(0.30f, 0.20f, 0.11f), false);
            plank.transform.localRotation = front
                ? Quaternion.Euler(0f, 0f, 14f) : Quaternion.Euler(14f, 0f, 0f);
        }
        else if (!ruined)
        {
            // Kreuz-Sprosse nur bei intakten Fenstern.
            Part(tr, PrimitiveType.Cube, "WindowBarV", pos,
                front ? new Vector3(0.07f, scale.y, 0.14f) : new Vector3(0.14f, scale.y, 0.07f),
                new Color(0.16f, 0.12f, 0.08f), false);
            Part(tr, PrimitiveType.Cube, "WindowBarH", pos,
                front ? new Vector3(scale.x, 0.07f, 0.14f) : new Vector3(0.14f, 0.07f, scale.z),
                new Color(0.16f, 0.12f, 0.08f), false);
        }
    }

    // Licht-Pass (Janis, 26.12.: „Nur das mit dem Licht müssen wir
    // noch machen" + Wunsch vom 25.12.: mehr Licht mit Sonne von
    // oben). Ziel: dunkle Returnal-Stimmung bleibt, aber alles gut
    // lesbar, kein Matsch. Werte alt -> neu:
    // - Nebel: Dichte 0,018 -> 0,011 (Exp²; bei 40 m Sichtweite
    //   bleiben ~82 % statt ~59 % Kontrast), Farbe etwas heller
    //   (0,02/0,02/0,05 -> 0,03/0,035/0,07), damit die Ferne in
    //   dunkles Blau ausläuft statt in Schwarz zu versinken.
    // - Ambient: flach (0,16/0,16/0,22) -> Trilight Himmel
    //   (0,24/0,26/0,34), Horizont (0,15/0,14/0,18), Boden
    //   (0,07/0,06/0,06) – Figuren/Props bekommen Modellierung
    //   statt flacher Aufhellung.
    // - Sonne: wird angelegt, falls sie in der Szene fehlt;
    //   schräg von oben (52°/-35°), warm-neutral, Intensität
    //   0,9 -> 1,15, weiche Schatten an (das einzige Schatten-
    //   Licht, Stärke 0,55 – Schatten lesen sich, ohne schwarz
    //   zu sein). Schatten-Distanz stellt URPNeonSetupPlus.
    //   TunePipeline (60 m, 2 Kaskaden).
    // - Overhead-Spots: waren mit Intensität 5 bei 16 m Höhe
    //   praktisch unsichtbar (URP-Punktlichter fallen mit 1/d²).
    //   Jetzt Höhe 20 m, Winkel 100°, Intensität 220 (~0,55 am
    //   Boden in der Hallenmitte), Reichweite 55 – ein echter
    //   Lichtpool pro Halle, warm West / kalt Ost wie bisher.
    static void UndergroundMood(bool east = false)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.025f, 0.04f, 0.08f);
        RenderSettings.fogDensity = 0.013f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        // Janis, 26.12.: „Sonne sieht komisch aus, einfach nur ein
        // Fleck auf dem Boden" – die Overhead-Spots malten eine
        // sichtbare Lichtscheibe mit harter Kante. Spots sind raus;
        // das Licht kommt jetzt gleichmäßig von Sonne + Ambient
        // (beide etwas angehoben, damit es gleich hell bleibt).
        RenderSettings.ambientSkyColor = new Color(0.30f, 0.32f, 0.42f);
        RenderSettings.ambientEquatorColor = new Color(0.19f, 0.18f, 0.22f);
        RenderSettings.ambientGroundColor = new Color(0.09f, 0.08f, 0.08f);
        RenderSettings.ambientIntensity = 1f;

        // Sonne von oben: vorhandene „Sun" aus der Szene nehmen
        // oder anlegen, damit es immer ein Hauptlicht gibt.
        var sun = GameObject.Find("Sun");
        if (sun == null) sun = new GameObject("Sun");
        var sunLight = sun.GetComponent<Light>();
        if (sunLight == null) sunLight = sun.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        sunLight.color = new Color(1f, 0.96f, 0.88f);
        sunLight.intensity = 1.35f;
        sunLight.shadows = LightShadows.Soft;
        sunLight.shadowStrength = 0.55f;
        sunLight.shadowBias = 0.05f;
        sunLight.shadowNormalBias = 0.6f;

        // Keine Overhead-Spots mehr (Janis, 26.12.: sichtbarer
        // Lichtfleck auf dem Boden). Alte Spots aus früheren
        // Levelbauten werden entfernt, damit der Fleck auch in
        // der bestehenden Szene verschwindet. Fackeln/Laternen
        // bleiben als Akzente, Schatten macht die Sonne.
        foreach (string spotName in new[] { "OverheadLight", "OverheadLightOst" })
        {
            var oldSpot = GameObject.Find(spotName);
            if (oldSpot != null) DungeonCityVisuals.DestroyObject(oldSpot);
        }
    }

    static Vector3 RoomCenter(ArenaRooms.Room room)
    {
        return new Vector3((room.min.x + room.max.x) * 0.5f, 0f, (room.min.y + room.max.y) * 0.5f);
    }

    static Vector3 RandomPointInRoom(ArenaRooms.Room room, System.Random rng, float margin)
    {
        for (int tries = 0; tries < 12; tries++)
        {
            float x = (float)(room.min.x + margin + rng.NextDouble() * (room.max.x - room.min.x - margin * 2f));
            float z = (float)(room.min.y + margin + rng.NextDouble() * (room.max.y - room.min.y - margin * 2f));
            var p = new Vector3(x, 0f, z);
            // Keep the player spawn (0,0) and the portal (0,3) clear.
            if (Vector3.Distance(p, Vector3.zero) < 4f) continue;
            if (Vector3.Distance(p, new Vector3(0f, 0f, 3f)) < 3f) continue;
            // Nicht auf den Steinwegen: Wiesen, Pilze, Büsche, Pods,
            // Kristalle und Autos bleiben neben dem Weg, damit die
            // Steinplatten sichtbar bleiben und nichts im Weg steht.
            // Auch nicht im Fluss: sonst stünde das Zeug im Wasser.
            if (DungeonPaths.IsOnPath(p, 1.15f)) continue;
            if (NearRiver(p, 1.2f)) continue;
            // Nicht in die Welt-Deko-Gruppen (Markt, Friedhof ...)
            // und nicht auf Spawn/Safe Room/Questgeber.
            if (NearSpecial(p)) continue;
            return p;
        }
        return RoomCenter(room);
    }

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

    // Same as Part, but with a real texture from Assets/Resources/DungeonCity.
    static GameObject PartTex(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, string textureName, bool keepCollider)
    {
        return PartTex(parent, type, name, pos, scale, textureName, keepCollider, Vector2.one);
    }

    // Wie PartTex, aber mit UV-Tiling: Die Fassade wiederholt sich
    // (z.B. 2×3), statt einmal über eine 8–11 m hohe Wand gestreckt
    // zu werden – sonst sieht das Haus aus wie ein kahler Klotz mit
    // einem riesigen verschwommenen Bild drauf.
    static GameObject PartTex(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, string textureName, bool keepCollider, Vector2 tiling)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (!keepCollider) DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
        var m = DungeonCityVisuals.CreateTexturedMaterial(textureName, tiling);
        if (m != null) go.GetComponent<Renderer>().material = m;
        return go;
    }

    // Wie PartTex, aber mit Farb-Fallback: Fehlt die Textur, nimmt
    // es die bisherige dunkle Farbe statt des weissen Materials, das
    // CreateTexturedMaterial bei fehlender Textur liefert (weisser
    // Klotz). Kein Fehler, kein Log-Spam über die Warnung hinaus.
    static GameObject PartTexOrColor(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, string textureName, Vector2 tiling, Color fallback, bool keepCollider)
    {
        if (DungeonCityVisuals.LoadTexture(textureName) == null)
            return Part(parent, type, name, pos, scale, fallback, keepCollider);
        return PartTex(parent, type, name, pos, scale, textureName, keepCollider, tiling);
    }

    // Eine Wiesen-Gruppe auf der eingemalten Wiese: echte
    // Pack-Grasbüschel, vereinzelt Blumen, dazu Code-Halm-
    // Büschel. Keine Boden-Scheibe mehr – der Wiesen-Boden kommt
    // aus der einen großen Boden-Textur (DungeonGroundTexture),
    // hier steht nur die 3D-Struktur, damit es von oben sofort
    // als Wiese liest.
    static void MeadowPatch(Transform parent, Vector3 pos, System.Random rng)
    {
        if (NearSpecial(pos) || NearRiver(pos) ||
            DungeonPaths.IsOnPath(pos, 1.5f)) return;
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = pos + new Vector3(
                (float)rng.NextDouble() * 2.4f - 1.2f, 0f,
                (float)rng.NextDouble() * 2.4f - 1.2f);
            if (NearRiver(p) || DungeonPaths.IsOnPath(p, 0.55f)) continue;
#if UNITY_EDITOR
            DungeonAssetProps.TryPlaceGrassClump(parent, p, rng,
                0.85f + (float)rng.NextDouble() * 0.45f);
#endif
        }
        bool flowerPlaced = false;
        double flowerChance = EastHall ? 0.30 : 0.65;
        if (rng.NextDouble() < flowerChance)
        {
#if UNITY_EDITOR
            flowerPlaced = DungeonAssetProps.TryPlaceFlowerMeadow(
                parent, pos, rng, 0.75f + (float)rng.NextDouble() * 0.35f);
#endif
        }
        if (!flowerPlaced && rng.NextDouble() < flowerChance)
        {
            // Code-Blumen als Fallback (kein Pack / Player-Build):
            // kleine gedeckte Blüten auf kurzen Stielen.
            Color[] petals =
            {
                new Color(0.78f, 0.75f, 0.58f), new Color(0.72f, 0.58f, 0.18f),
                new Color(0.45f, 0.58f, 0.78f), new Color(0.72f, 0.38f, 0.16f),
            };
            int flowers = 4 + rng.Next(4);
            for (int i = 0; i < flowers; i++)
            {
                Vector3 p = pos + new Vector3(
                    (float)rng.NextDouble() * 2f - 1f, 0f,
                    (float)rng.NextDouble() * 2f - 1f);
                if (NearRiver(p) || DungeonPaths.IsOnPath(p, 0.55f)) continue;
                Part(parent, PrimitiveType.Cylinder, "MeadowFlowerStem",
                    p + new Vector3(0f, 0.11f, 0f),
                    new Vector3(0.035f, 0.22f, 0.035f),
                    new Color(0.05f, 0.30f, 0.08f), false);
                Part(parent, PrimitiveType.Sphere, "MeadowFlower",
                    p + new Vector3(0f, 0.25f, 0f),
                    new Vector3(0.13f, 0.09f, 0.13f),
                    petals[rng.Next(petals.Length)], false);
            }
        }
        for (int i = 0; i < 9; i++)
        {
            Vector3 p = pos + new Vector3(
                (float)rng.NextDouble() * 2.6f - 1.3f, 0f,
                (float)rng.NextDouble() * 2.6f - 1.3f);
            if (NearRiver(p) || DungeonPaths.IsOnPath(p, 0.55f)) continue;
            GrassBlades(parent, p, rng);
        }
    }

    static void GlowBush(Transform parent, Vector3 pos, System.Random rng)
    {
        // Glowing alien bush: dark foliage blobs with glowing orbs
        // hanging in them (Returnal flora). No collider: walkable.
        float s = 0.8f + (float)rng.NextDouble() * 0.6f;
        Color leaf = new Color(0.02f, 0.16f, 0.10f);
        Part(parent, PrimitiveType.Sphere, "GlowBushLeaf", pos + new Vector3(0, 0.5f * s, 0),
            new Vector3(1.4f * s, 0.9f * s, 1.4f * s), leaf, false);
        Part(parent, PrimitiveType.Sphere, "GlowBushLeaf2", pos + new Vector3(0.5f * s, 0.8f * s, 0.3f * s),
            new Vector3(0.9f * s, 0.6f * s, 0.9f * s), new Color(0.03f, 0.22f, 0.14f), false);
        Part(parent, PrimitiveType.Sphere, "GlowBushLeaf3", pos + new Vector3(-0.5f * s, 0.75f * s, -0.3f * s),
            new Vector3(0.8f * s, 0.55f * s, 0.8f * s), leaf, false);
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(0.3f, 1f, 0.45f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 off = new Vector3((float)rng.NextDouble() * 1.2f - 0.6f,
                0.6f * s + (float)rng.NextDouble() * 0.5f * s,
                (float)rng.NextDouble() * 1.2f - 0.6f);
            Part(parent, PrimitiveType.Sphere, "GlowBushOrb", pos + off,
                new Vector3(0.22f, 0.22f, 0.22f), glow, false, true);
        }
    }

    static void Mushroom(Transform parent, Vector3 pos, System.Random rng)
    {
        float s = 0.7f + (float)rng.NextDouble() * 0.7f;
        Part(parent, PrimitiveType.Cylinder, "MushroomStem", pos + new Vector3(0, 0.25f * s, 0),
            new Vector3(0.18f * s, 0.5f * s, 0.18f * s), new Color(0.75f, 0.8f, 0.85f), false);
        Color glowColor = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(0.3f, 1f, 0.45f);
        Part(parent, PrimitiveType.Sphere, "MushroomCap", pos + new Vector3(0, 0.55f * s, 0),
            new Vector3(0.55f * s, 0.3f * s, 0.55f * s), glowColor, false, true);
    }

    static void AlienPod(Transform parent, Vector3 pos, System.Random rng)
    {
        // Glowing alien egg, half-buried in the ground.
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(0.3f, 1f, 0.45f);
        float s = 0.6f + (float)rng.NextDouble() * 0.5f;
        Part(parent, PrimitiveType.Sphere, "AlienPod", pos + new Vector3(0, 0.35f * s, 0),
            new Vector3(0.8f * s, 1f * s, 0.8f * s), glow, false, true);
    }

    static void Crystal(Transform parent, Vector3 pos, System.Random rng)
    {
        // Jagged glowing crystal shard sticking out of the ground.
        // Cyan oder grün – der lilafarbene Kristall ist raus.
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.2f, 0.9f, 0.9f) : new Color(0.25f, 0.95f, 0.45f);
        var c = Part(parent, PrimitiveType.Cube, "AlienCrystal", pos + new Vector3(0, 0.6f, 0),
            new Vector3(0.4f, 1.4f, 0.4f), glow, false, true);
        c.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 20f - 10f, (float)rng.NextDouble() * 90f, (float)rng.NextDouble() * 20f - 10f);
    }

    // Baumpunkt an einer AUSSENWAND (1,2 m Abstand), damit die
    // Krone nicht über der Kampffläche hängt und Gegner verdeckt.
    // Seit die Trennwände weg sind (Janis, 26.12.), gibt es keine
    // Innenwände mehr – ein Baum an einer Zonengrenze mitten in
    // der Halle wäre genau der alte Fehler (Baum mitten im Weg).
    // Darum: nur Kanten, die auf der Außenwand liegen (die Zonen
    // haben 1,5 m Abstand zur Wand, Toleranz 1,6 m). Ohne
    // gesetzte Bounds: alle Kanten wie bisher.
    // Nicht auf den Steinwegen: ein Stamm direkt am Weg würde den
    // Durchgang versperren. Bis zu 6 andere Wandpunkte versuchen.
    static Vector3 TreePointNearWall(ArenaRooms.Room room, System.Random rng)
    {
        float m = 1.2f;
        float w = Mathf.Max(0.01f, room.max.x - room.min.x - m * 2f);
        float d = Mathf.Max(0.01f, room.max.y - room.min.y - m * 2f);
        Vector3 last = new Vector3(room.min.x + m, 0f, room.min.y + m);
        var edges = new System.Collections.Generic.List<int>();
        if (ArenaMax.x <= ArenaMin.x)
        {
            edges.Add(0); edges.Add(1); edges.Add(2); edges.Add(3);
        }
        else
        {
            if (Mathf.Abs(room.min.x - ArenaMin.x) < 1.6f) edges.Add(0);
            if (Mathf.Abs(room.max.x - ArenaMax.x) < 1.6f) edges.Add(1);
            if (Mathf.Abs(room.min.y - ArenaMin.y) < 1.6f) edges.Add(2);
            if (Mathf.Abs(room.max.y - ArenaMax.y) < 1.6f) edges.Add(3);
            if (edges.Count == 0) { edges.Add(0); edges.Add(1); edges.Add(2); edges.Add(3); }
        }
        for (int tries = 0; tries < 6; tries++)
        {
            Vector3 p;
            switch (edges[rng.Next(edges.Count)])
            {
                case 0: p = new Vector3(room.min.x + m, 0f, room.min.y + m + (float)rng.NextDouble() * d); break;
                case 1: p = new Vector3(room.max.x - m, 0f, room.min.y + m + (float)rng.NextDouble() * d); break;
                case 2: p = new Vector3(room.min.x + m + (float)rng.NextDouble() * w, 0f, room.min.y + m); break;
                default: p = new Vector3(room.min.x + m + (float)rng.NextDouble() * w, 0f, room.max.y - m); break;
            }
            last = p;
            if (!DungeonPaths.IsOnPath(p, 1.5f)) return p;
        }
        return last;
    }

    static void Tree(Transform parent, Vector3 pos, System.Random rng)
    {
#if UNITY_EDITOR
        // Echter Baum aus Idyllic Fantasy Nature, wenn importiert –
        // sonst der Code-Baum wie bisher.
        if (DungeonAssetProps.TryPlaceTree(parent, pos, rng)) return;
#endif
        // 60% fir (Tanne), 40% jungle tree - real trees, not blobs.
        if (rng.NextDouble() < 0.6) FirTree(parent, pos, rng);
        else JungleTree(parent, pos, rng);
    }

    static void FirTree(Transform parent, Vector3 pos, System.Random rng)
    {
        float h = 4.5f + (float)rng.NextDouble() * 2f;
        // Thin bark trunk.
        Part(parent, PrimitiveType.Cylinder, "FirTrunk", pos + new Vector3(0, h * 0.25f, 0),
            new Vector3(0.3f, h * 0.5f, 0.3f), new Color(0.12f, 0.08f, 0.05f), true);
        // Pine silhouette: 4 tiers, wide at the bottom, sharp at the top.
        Color dark = new Color(0.01f, 0.16f, 0.05f);
        Color mid = new Color(0.02f, 0.22f, 0.07f);
        float[] tierW = { 3.2f, 2.5f, 1.8f, 1.1f };
        float[] tierH = { 1.2f, 1.1f, 1.0f, 0.9f };
        for (int i = 0; i < 4; i++)
        {
            float y = h * 0.35f + i * 0.9f;
            Part(parent, PrimitiveType.Sphere, "FirTier" + i, pos + new Vector3(0, y, 0),
                new Vector3(tierW[i], tierH[i], tierW[i]), i % 2 == 0 ? dark : mid, false);
        }
        Part(parent, PrimitiveType.Sphere, "FirTip", pos + new Vector3(0, h * 0.35f + 3.9f, 0),
            new Vector3(0.5f, 0.8f, 0.5f), dark, false);
        // A glowing orb in the branches (Returnal).
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(0.3f, 1f, 0.45f);
        Part(parent, PrimitiveType.Sphere, "FirGlow", pos + new Vector3(0.8f, h * 0.5f, 0.4f),
            new Vector3(0.35f, 0.35f, 0.35f), glow, false, true);
    }

    static void JungleTree(Transform parent, Vector3 pos, System.Random rng)
    {
        float h = 6f + (float)rng.NextDouble() * 2f;
        // Tall trunk, slightly leaning, with 2 side branches at the top.
        var trunk = Part(parent, PrimitiveType.Cylinder, "JungleTrunk", pos + new Vector3(0, h * 0.5f, 0),
            new Vector3(0.5f, h, 0.5f), new Color(0.14f, 0.09f, 0.05f), true);
        trunk.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 4f - 2f, 0, (float)rng.NextDouble() * 4f - 2f);
        for (int i = 0; i < 2; i++)
        {
            float a = (float)rng.NextDouble() * 360f;
            var br = Part(parent, PrimitiveType.Cylinder, "JungleBranch",
                pos + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 1.2f, h * 0.85f, Mathf.Sin(a * Mathf.Deg2Rad) * 1.2f),
                new Vector3(0.25f, 2.2f, 0.25f), new Color(0.12f, 0.08f, 0.05f), false);
            br.transform.localRotation = Quaternion.Euler(40f, a, 0);
        }
        // Big jungle canopy: large dark-green blobs.
        Color leaf = new Color(0.02f, 0.25f, 0.08f);
        Color leaf2 = new Color(0.03f, 0.32f, 0.1f);
        Part(parent, PrimitiveType.Sphere, "JungleCanopy1", pos + new Vector3(0, h + 0.5f, 0),
            new Vector3(4.2f, 1.6f, 4.2f), leaf, false);
        Part(parent, PrimitiveType.Sphere, "JungleCanopy2", pos + new Vector3(1.4f, h + 1.2f, 0.6f),
            new Vector3(2.8f, 1.3f, 2.8f), leaf2, false);
        Part(parent, PrimitiveType.Sphere, "JungleCanopy3", pos + new Vector3(-1.3f, h + 1.1f, -0.7f),
            new Vector3(2.6f, 1.2f, 2.6f), leaf2, false);
        // Vines hanging from the canopy edge.
        for (int i = 0; i < 5; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = 1.6f + (float)rng.NextDouble() * 0.6f;
            float vh = 1.5f + (float)rng.NextDouble() * 1.2f;
            Part(parent, PrimitiveType.Cylinder, "JungleVine",
                pos + new Vector3(Mathf.Cos(a) * r, h + 0.4f - vh * 0.5f, Mathf.Sin(a) * r),
                new Vector3(0.06f, vh, 0.06f), new Color(0.05f, 0.3f, 0.1f), false);
        }
        // Glowing orbs in the canopy.
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(0.3f, 1f, 0.45f);
        Part(parent, PrimitiveType.Sphere, "JungleGlow1", pos + new Vector3(1.2f, h + 0.8f, 0.5f),
            new Vector3(0.35f, 0.35f, 0.35f), glow, false, true);
        Part(parent, PrimitiveType.Sphere, "JungleGlow2", pos + new Vector3(-1.1f, h + 1.2f, -0.6f),
            new Vector3(0.3f, 0.3f, 0.3f), glow, false, true);
    }

    // Code-Grashalme: früher 10-12 Einzel-Zylinder plus
    // Leucht-Kugeln pro Büschel (tausende GameObjects, von oben
    // grüne Pflöcke mit Punkten). Jetzt sammelt jeder Büschel
    // nur Dreiecke in zwei Listen (dunkel/hell), FlushGrassBlades
    // macht daraus zwei Meshes pro Halle. Halme sind spitz
    // zulaufend, geneigt, 0,28-0,52 m hoch, doppelseitig –
    // von oben liest das als Gras-Struktur auf der Wiese.
    static readonly System.Collections.Generic.List<Vector3> BladeVertsDark =
        new System.Collections.Generic.List<Vector3>();
    static readonly System.Collections.Generic.List<Vector3> BladeVertsLight =
        new System.Collections.Generic.List<Vector3>();

    static void GrassBlades(Transform parent, Vector3 pos, System.Random rng)
    {
        int blades = 18 + rng.Next(8);
        for (int i = 0; i < blades; i++)
        {
            Vector3 basePos = pos + new Vector3(
                (float)rng.NextDouble() * 0.85f - 0.425f, 0f,
                (float)rng.NextDouble() * 0.85f - 0.425f);
            float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 facing = new Vector3(-side.z, 0f, side.x);
            float width = 0.055f + (float)rng.NextDouble() * 0.06f;
            float height = 0.32f + (float)rng.NextDouble() * 0.28f;
            float lean = 0.08f + (float)rng.NextDouble() * 0.20f;
            Vector3 left = basePos - side * width;
            Vector3 right = basePos + side * width;
            Vector3 tip = basePos + facing * lean + new Vector3(0f, height, 0f);
            var list = rng.NextDouble() < 0.55 ? BladeVertsDark : BladeVertsLight;
            list.Add(left);
            list.Add(right);
            list.Add(tip);
        }
    }

    static void FlushGrassBlades(Transform parent)
    {
        FlushBladeMesh(parent, BladeVertsDark, "MeadowGrassBladesDark",
            EastHall ? new Color(0.035f, 0.20f, 0.075f)
                     : new Color(0.050f, 0.27f, 0.065f));
        FlushBladeMesh(parent, BladeVertsLight, "MeadowGrassBladesLight",
            EastHall ? new Color(0.065f, 0.30f, 0.125f)
                     : new Color(0.115f, 0.40f, 0.090f));
        BladeVertsDark.Clear();
        BladeVertsLight.Clear();
    }

    static void FlushBladeMesh(Transform parent,
        System.Collections.Generic.List<Vector3> verts, string name, Color color)
    {
        if (verts.Count < 3) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var mesh = new Mesh();
        mesh.name = name;
        // Dichte Wiese: mehr als 65.535 Verts pro Mesh möglich.
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        var tris = new int[verts.Count];
        var normals = new Vector3[verts.Count];
        for (int i = 0; i < verts.Count; i++)
        {
            tris[i] = i;
            normals[i] = Vector3.up; // gleichmäßig beleuchtet wie der Boden
        }
        mesh.triangles = tris;
        mesh.normals = normals;
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        var mat = DungeonCityVisuals.CreateMaterial(color);
        if (mat != null)
        {
            mat.name = name;
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
            renderer.sharedMaterial = mat;
        }
        renderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;
    }

    // Flüsse statt Seen (Janis, 26.12.2026: "Das Wasser sollen
    // keine Seen sein, sondern kleine Flüsse, wo auch Brücken
    // drüber gehen"): zwei schmale, leicht geschwungene Wasserläufe
    // durch die Arena – Westfluss durch die Zonen 0 und 3, Ostfluss
    // durch die Zonen 2 und 5. Das Wasser ist animiert wie bisher
    // (WaterSurface scrollt die Riffel-Textur in Flussrichtung),
    // aber man kann NICHT mehr durchwaten: Unsichtbare Sperr-Boxen
    // (RiverBlocker, 0,5 m hoch) blockieren Spieler und Gegner –
    // der Pfadfinder-Grid sieht sie als Hindernis und routet um.
    // Nur über die Brücken kommt man rüber (siehe BuildBridge).
    // Die Flüsse laufen von der Süd- bis zur Nordmauer (Westfluss)
    // bzw. enden in einer runden Quelle (Ostfluss, Becken bei
    // (43,45) – da ist die Lava-Ecke, der Fluss läuft nicht in
    // die Lava, und der Turm (42,51) steht 1,8 m vom Becken-Rand).
    // Sie meiden bewusst: die Wege (Brücken nur dort, wo der Weg
    // den Fluss kreuzt), Spawn (0,0), Safe Room (30,34), Questgeber
    // (24,30), Level-2-Bogen (28,47), Lava-Tümpel und die
    // Boss-Arena. Seit die Trennwände weg sind (Janis, 26.12.),
    // fließt das Wasser frei über die offene Halle – kein
    // Durchlass unter einer Mauer mehr nötig.
    public const float RiverWidth = 2.4f;
    public const float RiverBedWidth = 3.0f;
    public const float RiverBridgeWidth = 2.6f;

    struct RiverDef
    {
        public Vector3[] points;
        public bool hasBasin;
        public Vector3 basinCenter;
        public float basinRadius;
    }

    static readonly RiverDef[] Rivers =
    {
        new RiverDef
        {
            points = new Vector3[]
            {
                new Vector3(13.5f, 0f, -3.5f), new Vector3(12.5f, 0f, 14f),
                new Vector3(14f, 0f, 26f), new Vector3(13.5f, 0f, 40f),
                new Vector3(9f, 0f, 57.5f),
            },
            hasBasin = false, basinCenter = Vector3.zero, basinRadius = 0f,
        },
        new RiverDef
        {
            points = new Vector3[]
            {
                new Vector3(41f, 0f, -3.5f), new Vector3(41f, 0f, 14f),
                new Vector3(40f, 0f, 27f), new Vector3(45f, 0f, 40f),
                new Vector3(43f, 0f, 45f),
            },
            hasBasin = true, basinCenter = new Vector3(43f, 0f, 45f), basinRadius = 2f,
        },
    };

    // Liegt dieser Punkt im Fluss (2D, Flussbett-Breite)? margin
    // gibt zusätzlich Platz (Bäume/Props brauchen mehr Abstand als
    // Gras). Öffentlich, damit auch DungeonAssetProps (Pack-Props),
    // die Lava-Prüfung und die Spawns den Fluss meiden.
    public static bool IsInRiver(Vector3 p, float margin = 0f)
    {
        float half = RiverBedWidth * 0.5f + margin;
        Vector2 q = new Vector2(p.x, p.z);
        foreach (var river in Rivers)
        {
            for (int i = 0; i < river.points.Length - 1; i++)
            {
                Vector2 a = new Vector2(river.points[i].x, river.points[i].z);
                Vector2 b = new Vector2(river.points[i + 1].x, river.points[i + 1].z);
                Vector2 ab = b - a;
                float len2 = ab.sqrMagnitude;
                float t = len2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / len2) : 0f;
                if ((q - (a + ab * t)).sqrMagnitude < half * half) return true;
            }
            if (river.hasBasin)
            {
                Vector2 c = new Vector2(river.basinCenter.x, river.basinCenter.z);
                float rr = river.basinRadius + margin;
                if ((q - c).sqrMagnitude < rr * rr) return true;
            }
        }
        return false;
    }

    static bool NearRiver(Vector3 p, float margin = 0f) { return IsInRiver(p, margin); }

    // Flusslinien für die Ufer-Deko (DungeonWorld): Punkte je Fluss
    // in lokalen Hallen-Koordinaten, plus Quell-Becken des Ostflusses.
    public static Vector3[][] RiverPolylines()
    {
        var lines = new Vector3[Rivers.Length][];
        for (int i = 0; i < Rivers.Length; i++) lines[i] = Rivers[i].points;
        return lines;
    }
    public static readonly Vector3 BasinCenter = new Vector3(43f, 0f, 45f);
    public const float BasinRadius = 2f;

    struct RiverCrossing
    {
        public Vector3 point;
        public Vector3 pathDir;
        public float angleSin;
        // Breite des kreuzenden Weges – Hauptweg-Brücken (3,4 m
        // Weg) bekommen ein breiteres Deck als Nebenweg-Brücken.
        public float width;
    }

    static void Water(Transform parent, System.Random rng)
    {
        // Brücken-Kreuzungen zuerst berechnen – sie bestimmen, wo
        // die Fluss-Sperren Lücken lassen (sonst wäre die Brücke zu).
        var crossings = FindCrossings();
        foreach (var river in Rivers)
        {
            for (int i = 0; i < river.points.Length - 1; i++)
                BuildRiverSegment(parent, river.points[i], river.points[i + 1], crossings, rng);
            if (river.hasBasin) BuildBasin(parent, river.basinCenter, river.basinRadius, rng);
        }
        foreach (var c in crossings) BuildBridge(parent, c);
    }

    // Ein Flussabschnitt: dunkles Bett (etwas breiter als das
    // Wasser), animierte Wasseroberfläche, Glitzerpunkte, die mit
    // der Strömung treiben, und unsichtbare Sperr-Boxen mit Lücken
    // an den Brücken.
    static void BuildRiverSegment(Transform parent, Vector3 a, Vector3 b,
        System.Collections.Generic.List<RiverCrossing> crossings, System.Random rng)
    {
        Vector3 dir = b - a; dir.y = 0f;
        float len = dir.magnitude;
        if (len < 0.1f) return;
        dir /= len;
        Vector3 mid = (a + b) * 0.5f;
        float angleY = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, angleY, 0f);

        var bed = GameObject.CreatePrimitive(PrimitiveType.Plane);
        bed.name = "RiverBed";
        DungeonCityVisuals.DestroyObject(bed.GetComponent<Collider>());
        bed.transform.SetParent(parent, false);
        bed.transform.localPosition = mid + new Vector3(0f, 0.045f, 0f);
        bed.transform.localRotation = rot;
        bed.transform.localScale = new Vector3(RiverBedWidth / 10f, 1f, (len + 0.4f) / 10f);
        var bedMat = DungeonCityVisuals.CreateMaterial(new Color(0.02f, 0.08f, 0.16f));
        if (bedMat != null) bed.GetComponent<Renderer>().material = bedMat;

        // Wasseroberfläche: Plane mit der Riffel-Textur. WaterSurface
        // scrollt sie in Flussrichtung (v-Achse = lokale Z-Achse,
        // die liegt entlang des Flusses). URP-tauglich, keine neuen
        // Assets, kein Collider (die Sperre ist die Box unten).
        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "RiverWater";
        DungeonCityVisuals.DestroyObject(water.GetComponent<Collider>());
        water.transform.SetParent(parent, false);
        water.transform.localPosition = mid + new Vector3(0f, 0.07f, 0f);
        water.transform.localRotation = rot;
        water.transform.localScale = new Vector3(RiverWidth / 10f, 1f, len / 10f);
        var waterMat = WaterMaterial();
        if (waterMat != null) water.GetComponent<Renderer>().material = waterMat;
        var ws = water.AddComponent<WaterSurface>();
        ws.scrollX = 0.005f; ws.scrollY = 0.06f; ws.pulse = 0.005f;

        Vector3 perp = new Vector3(dir.z, 0f, -dir.x);
        for (int s = 0; s < 2; s++)
        {
            float off = (float)rng.NextDouble() * len * 0.5f;
            float lat = (float)rng.NextDouble() * 1.2f - 0.6f;
            Vector3 start = a + dir * off + perp * lat;
            start.y = 0.1f;
            var sp = Part(parent, PrimitiveType.Cylinder, "RiverSparkle",
                start, new Vector3(0.3f, 0.02f, 0.3f),
                new Color(0.4f, 0.7f, 0.9f), false, true);
            var drift = sp.AddComponent<RiverSparkle>();
            drift.start = start;
            drift.dir = dir;
            drift.length = len - off;
            drift.speed = 0.5f + (float)rng.NextDouble() * 0.4f;
            drift.phase = (float)rng.NextDouble() * 4f;
        }

        BuildRiverBlockers(parent, a, b, crossings);
    }

    // Runde Quelle, wo der Ostfluss endet (statt weiter in die
    // Lava-Ecke zu laufen): dunkle Tiefe + Wasseroberfläche mit
    // kreisenden Glitzerpunkten wie beim alten Teich, nur klein.
    static void BuildBasin(Transform parent, Vector3 center, float r, System.Random rng)
    {
        Part(parent, PrimitiveType.Cylinder, "RiverBasin",
            center + new Vector3(0f, 0.04f, 0f), new Vector3(r * 2.6f, 0.06f, r * 2.6f),
            new Color(0.02f, 0.10f, 0.20f), false);
        var water = Part(parent, PrimitiveType.Cylinder, "RiverWater",
            center + new Vector3(0f, 0.07f, 0f), new Vector3(r * 2.2f, 0.04f, r * 2.2f),
            Color.white, false);
        var waterMat = WaterMaterial();
        if (waterMat != null) water.GetComponent<Renderer>().material = waterMat;
        var ws = water.AddComponent<WaterSurface>();
        ws.scrollX = 0.01f; ws.scrollY = 0.01f; ws.pulse = 0.005f;
        for (int s = 0; s < 4; s++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float rr = r * (0.3f + (float)rng.NextDouble() * 0.5f);
            var sp = Part(parent, PrimitiveType.Cylinder, "BasinSparkle",
                center + new Vector3(Mathf.Cos(a) * rr, 0.1f, Mathf.Sin(a) * rr),
                new Vector3(0.3f, 0.02f, 0.3f),
                new Color(0.4f, 0.7f, 0.9f), false, true);
            var drift = sp.AddComponent<WaterSparkle>();
            drift.center = center;
            drift.radius = rr;
            drift.angle = a;
            drift.speed = 0.1f + (float)rng.NextDouble() * 0.15f;
            drift.height = 0.1f;
        }
        // Unsichtbare Sperre: Das Becken ist Wasser, kein Durchwaten.
        BlockerBox(parent, center, 0f, new Vector3(r * 2.2f, 0.5f, r * 2.2f));
    }

    // Unsichtbare Sperr-Boxen entlang eines Flussabschnitts: 0,5 m
    // hoch (der Grid-Check bei 0,8 m mit Radius 0,4 sieht sie, die
    // Brücken-Deck-Oberkante bei 0,3 m sieht er nicht) – Spieler
    // (CharacterController) und Gegner (Grid) bleiben draussen.
    // An jeder Brücke bleibt eine Lücke (Brückenbreite / sin(Winkel)
    // + Rand), sonst wäre die Brücke zu.
    static void BuildRiverBlockers(Transform parent, Vector3 a, Vector3 b,
        System.Collections.Generic.List<RiverCrossing> crossings)
    {
        Vector3 dir = b - a; dir.y = 0f;
        float len = dir.magnitude;
        if (len < 0.1f) return;
        dir /= len;
        float angleY = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

        var gaps = new System.Collections.Generic.List<Vector2>();
        foreach (var c in crossings)
        {
            Vector3 rel = c.point - a; rel.y = 0f;
            float t = Vector3.Dot(rel, dir);
            if (t < -1f || t > len + 1f) continue;
            Vector3 closest = a + dir * Mathf.Clamp(t, 0f, len);
            if (Vector3.Distance(
                    new Vector3(c.point.x, 0f, c.point.z),
                    new Vector3(closest.x, 0f, closest.z)) > 1.5f) continue;
            // Lücke so breit wie das Brücken-Deck (Hauptweg-Brücken
            // sind breiter) + 0,4 m Luft, sonst steht die Sperr-Box
            // als unsichtbare Wand auf dem Deck-Rand.
            float deckW = Mathf.Max(RiverBridgeWidth, c.width + 0.4f);
            float half = (deckW * 0.5f + 0.4f) / Mathf.Max(0.35f, c.angleSin);
            gaps.Add(new Vector2(Mathf.Max(0f, t - half), Mathf.Min(len, t + half)));
        }
        gaps.Sort((x, y) => x.x.CompareTo(y.x));
        float cursor = 0f;
        foreach (var g in gaps)
        {
            if (g.x > cursor + 0.2f)
                BlockerBox(parent, a + dir * ((cursor + g.x) * 0.5f), angleY,
                    new Vector3(RiverWidth, 0.5f, g.x - cursor));
            cursor = Mathf.Max(cursor, g.y);
        }
        if (len - cursor > 0.2f)
            BlockerBox(parent, a + dir * ((cursor + len) * 0.5f), angleY,
                new Vector3(RiverWidth, 0.5f, len - cursor));
    }

    // Eine unsichtbare Sperr-Box (nur Collider, kein Renderer).
    static void BlockerBox(Transform parent, Vector3 center, float angleY, Vector3 size)
    {
        var go = new GameObject("RiverBlocker");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center + new Vector3(0f, 0.25f, 0f);
        go.transform.localRotation = Quaternion.Euler(0f, angleY, 0f);
        var col = go.AddComponent<BoxCollider>();
        col.size = size;
    }

    // Wo kreuzt ein Steinweg einen Fluss? Jede Kreuzung bekommt
    // eine Brücke. Doppelte Treffer am selben Punkt (Polyline-Knick)
    // werden zusammengefasst.
    static System.Collections.Generic.List<RiverCrossing> FindCrossings()
    {
        var result = new System.Collections.Generic.List<RiverCrossing>();
        if (DungeonPaths.Segments.Count == 0) return result;
        foreach (var seg in DungeonPaths.Segments)
        {
            Vector3 pdir = seg.b - seg.a; pdir.y = 0f;
            float plen = pdir.magnitude;
            if (plen < 0.1f) continue;
            pdir /= plen;
            foreach (var river in Rivers)
            {
                for (int i = 0; i < river.points.Length - 1; i++)
                {
                    Vector3 a = river.points[i], b = river.points[i + 1];
                    Vector3 rdir = b - a; rdir.y = 0f;
                    float rlen = rdir.magnitude;
                    if (rlen < 0.1f) continue;
                    rdir /= rlen;
                    Vector3 hit;
                    if (!SegmentsCross2D(seg.a, seg.b, a, b, out hit)) continue;
                    float sin = Mathf.Abs(pdir.x * rdir.z - pdir.z * rdir.x);
                    bool dup = false;
                    foreach (var c in result)
                        if (Vector3.Distance(
                                new Vector3(c.point.x, 0f, c.point.z),
                                new Vector3(hit.x, 0f, hit.z)) < 3f) { dup = true; break; }
                    if (dup) continue;
                    result.Add(new RiverCrossing { point = hit, pathDir = pdir, angleSin = sin, width = seg.width });
                }
            }
        }
        return result;
    }

    // 2D-Schnitt zweier Strecken (x/z). Gibt den Schnittpunkt zurück.
    static bool SegmentsCross2D(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out Vector3 hit)
    {
        hit = Vector3.zero;
        float d1x = b.x - a.x, d1z = b.z - a.z;
        float d2x = d.x - c.x, d2z = d.z - c.z;
        float denom = d1x * d2z - d1z * d2x;
        if (Mathf.Abs(denom) < 1e-6f) return false;
        float t = ((c.x - a.x) * d2z - (c.z - a.z) * d2x) / denom;
        float u = ((c.x - a.x) * d1z - (c.z - a.z) * d1x) / denom;
        if (t < 0f || t > 1f || u < 0f || u > 1f) return false;
        hit = new Vector3(a.x + d1x * t, 0f, a.z + d1z * t);
        return true;
    }

    // Holzbrücke über den Fluss, wo ein Weg ihn kreuzt. Im Code
    // gebaut – in den Packs gibt es kein Brücken-Prefab (Suche auf
    // Janis' PC, 26.12.: "Bridge" 0 Treffer; "Plank" nur Tür- und
    // Bankbretter von EMBERHOLD, keine Brückenbretter). Deck 2,6 m
    // breit, 5,6 m lang, Oberkante 0,30 m; Rampen an beiden Enden
    // (9,5° – der CharacterController schafft 45°); Planken und
    // Geländer sind reine Deko ohne Collider. Deck und Rampen haben
    // Collider (begehbar), der Grid sieht sie nicht als Hindernis
    // (Oberkante 0,3 m < 0,4 m Check-Unterkante). Alles unter einem
    // "RiverBridge"-Objekt, damit Janis es in der Szene anfassen kann.
    static void BuildBridge(Transform parent, RiverCrossing c)
    {
        var root = new GameObject("RiverBridge");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = c.point;
        float angleY = Mathf.Atan2(c.pathDir.x, c.pathDir.z) * Mathf.Rad2Deg;
        root.transform.localRotation = Quaternion.Euler(0f, angleY, 0f);
        Transform t = root.transform;

        Color wood = new Color(0.42f, 0.28f, 0.13f);
        Color woodDark = new Color(0.30f, 0.19f, 0.09f);
        // Deck-Breite folgt dem Weg: Nebenweg 2,6 m wie bisher,
        // Hauptstraße 3,8 m (Weg 3,4 m + Rand).
        float deckW = Mathf.Max(RiverBridgeWidth, c.width + 0.4f);
        Part(t, PrimitiveType.Cube, "BridgeDeck",
            new Vector3(0f, 0.23f, 0f), new Vector3(deckW, 0.14f, 5.6f), wood, true);
        // Planken quer über das Deck (7 Stück, abwechselnd hell/dunkel).
        for (int i = 0; i < 7; i++)
            Part(t, PrimitiveType.Cube, "BridgePlank",
                new Vector3(0f, 0.315f, (i - 3) * 0.8f), new Vector3(deckW, 0.03f, 0.68f),
                i % 2 == 0 ? wood : woodDark, false);
        // Rampen: vom Deck (0,30 m) runter auf den Boden. Neigung
        // 9,5° (0,30 m auf 1,8 m). +Z-Rampe kippt mit +9,5° um die
        // lokale X-Achse (ihr +Z-Ende geht runter), -Z-Rampe mit -9,5°.
        var rampUp = Part(t, PrimitiveType.Cube, "BridgeRamp",
            new Vector3(0f, 0.15f, 3.7f), new Vector3(deckW, 0.12f, 2.1f), woodDark, true);
        rampUp.transform.localRotation = Quaternion.Euler(9.5f, 0f, 0f);
        var rampDown = Part(t, PrimitiveType.Cube, "BridgeRamp",
            new Vector3(0f, 0.15f, -3.7f), new Vector3(deckW, 0.12f, 2.1f), woodDark, true);
        rampDown.transform.localRotation = Quaternion.Euler(-9.5f, 0f, 0f);
        // Geländer: Pfosten + obere Leiste an beiden Seiten, Deko.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 5; i++)
                Part(t, PrimitiveType.Cube, "BridgeRailPost",
                    new Vector3(side * (deckW * 0.5f - 0.08f), 0.72f, -2.4f + i * 1.2f),
                    new Vector3(0.09f, 0.85f, 0.09f), woodDark, false);
            Part(t, PrimitiveType.Cube, "BridgeRail",
                new Vector3(side * (deckW * 0.5f - 0.08f), 1.12f, 0f), new Vector3(0.09f, 0.09f, 5.6f), woodDark, false);
        }
    }

    // Prozedurale Wasser-Textur (Ringe + Flecken, einmal erzeugt, dann
    // wiederverwendet): tiefes Blau mit helleren Riffel-Ringen, so dass
    // das Scrollen im WaterSurface sichtbar ist.
    static Texture2D waterTexture;
    static Texture2D WaterTexture()
    {
        if (waterTexture != null) return waterTexture;
        int s = 256;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var trng = new System.Random(777);
        float[] blobAng = new float[5];
        float[] blobRad = new float[5];
        for (int i = 0; i < 5; i++)
        {
            blobAng[i] = (float)trng.NextDouble() * Mathf.PI * 2f;
            blobRad[i] = 0.25f + (float)trng.NextDouble() * 0.55f;
        }
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x / (float)(s - 1) * 2f - 1f;
                float dy = y / (float)(s - 1) * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 1f) r = 1f;
                float rings = 0.5f + 0.5f * Mathf.Sin(r * 26f);
                float ang = Mathf.Atan2(dy, dx);
                float blobs = 0f;
                for (int i = 0; i < 5; i++)
                {
                    float da = Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, blobAng[i] * Mathf.Rad2Deg)) / 180f;
                    blobs += Mathf.Max(0f, 1f - da * 4f) * Mathf.Max(0f, 1f - Mathf.Abs(r - blobRad[i]) * 6f);
                }
                float b = 0.35f + 0.4f * rings + 0.3f * Mathf.Min(1f, blobs);
                float edge = 0.55f + 0.45f * (1f - Mathf.SmoothStep(0.8f, 1f, r));
                // Janis, 26.12.: Wasser sah grün aus. Jetzt tiefes
                // Blau, Grün-Kanal stark runter, Ringe als Cyan-
                // Glanz statt Türkis-Sumpf.
                tex.SetPixel(x, y, new Color(
                    (0.015f + 0.035f * b) * edge,
                    (0.09f + 0.11f * b) * edge,
                    (0.30f + 0.32f * b) * edge));
            }
        tex.Apply();
        waterTexture = tex;
        return tex;
    }

    // URP-Lit-Material mit der Wasser-Textur. Fehlt etwas (kein
    // Shader), gibt es null zurück – dann bleibt die weisse Scheibe
    // aus Part() stehen, aber das Spiel läuft weiter.
    static Material WaterMaterial()
    {
        var mat = DungeonCityVisuals.CreateMaterial(Color.white);
        if (mat == null) return null;
        var tex = WaterTexture();
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        // Glanz/Reflexion behalten (Janis, 26.12.): glatte
        // Oberfläche, leichtes Cyan-Eigenleuchten gegen Matsch.
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.88f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.15f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.0f, 0.05f, 0.10f));
        }
        return mat;
    }

    // Steine auf dem Boden: graue Felsen/Kiesel, vor allem an den
    // Rändern (wie die Bäume) und verstreut zwischen den Wiesen.
    // Kein Collider – sie blockieren weder Spieler noch Gegner noch
    // Spawns. Spawn- und Sonderstellen bleiben frei.
    static void Stones(Transform parent, ArenaRooms.Room[] rooms, System.Random rng)
    {
        foreach (var room in rooms)
        {
            if (!room.valid) continue;
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = TreePointNearWall(room, rng);
                if (NearRiver(p) || DungeonPaths.IsOnPath(p, 1.0f)) continue;
                Stone(parent, p, rng);
            }
        }
        for (int i = 0; i < 50; i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 52f, 0f, 2f + (float)rng.NextDouble() * 52f);
            if (NearSpecial(p) || NearRiver(p) || DungeonPaths.IsOnPath(p, 0.95f)) continue;
            Stone(parent, p, rng);
        }
    }

    static void Stone(Transform parent, Vector3 pos, System.Random rng)
    {
        float s = 0.3f + (float)rng.NextDouble() * 0.9f;
        float g = 0.22f + (float)rng.NextDouble() * 0.2f;
        var stone = Part(parent, PrimitiveType.Sphere, "GroundStone",
            pos + new Vector3(0, 0.12f * s, 0),
            new Vector3(s, s * 0.55f, s * (0.8f + (float)rng.NextDouble() * 0.4f)),
            new Color(g, g * 0.95f, g * 0.9f), false);
        stone.transform.localRotation = Quaternion.Euler(
            (float)rng.NextDouble() * 20f - 10f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 20f - 10f);
        // Groessere Steine fest (Janis: nicht durch Felsen
        // laufen), kleine Kiesel bleiben begehbar.
        if (s > 0.62f)
        {
            var blocker = new GameObject("GroundStoneCollider");
            blocker.transform.SetParent(parent, false);
            blocker.transform.localPosition = pos + new Vector3(0f, s * 0.28f, 0f);
            var box = blocker.AddComponent<BoxCollider>();
            box.size = new Vector3(s * 0.92f, s * 0.56f, s * 0.92f);
        }
    }

    static void Fireflies(Transform parent, System.Random rng)
    {
        // Drifting glow motes in the air, so the whole arena shimmers.
        for (int i = 0; i < 70; i++)
        {
            Vector3 p = new Vector3(1f + (float)rng.NextDouble() * 54f,
                1f + (float)rng.NextDouble() * 2.5f,
                1f + (float)rng.NextDouble() * 54f);
            double roll = rng.NextDouble();
            // West warm (Bernstein/Grün, Stadt), Ost kalt (Cyan/
            // Türkis, Wildnis) – kein Pink/Lila mehr.
            Color glow = EastHall
                ? (roll < 0.5 ? new Color(0.1f, 0.95f, 1f) : new Color(0.2f, 0.9f, 0.7f))
                : (roll < 0.5 ? new Color(0.3f, 1f, 0.45f) : new Color(1f, 0.85f, 0.4f));
            var mote = Part(parent, PrimitiveType.Sphere, "Firefly",
                p, new Vector3(0.12f, 0.12f, 0.12f), glow, false, true);
            var drift = mote.AddComponent<FireflyDrift>();
            drift.phase = (float)rng.NextDouble() * 6.28f;
            drift.speed = 0.3f + (float)rng.NextDouble() * 0.5f;
        }
    }

    static void GlowRunes(Transform parent, System.Random rng)
    {
        // Glowing cracks on the floor: thin neon strips, cyan or pink.
        for (int i = 0; i < 20; i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 52f, 0f,
                2f + (float)rng.NextDouble() * 52f);
            if (NearSpecial(p) || NearRiver(p) || DungeonPaths.IsOnPath(p, 1.4f)) continue;
            // West warmes Bernstein/Grün, Ost kaltes Cyan – kein
            // Pink/Lila mehr.
            Color glow = EastHall
                ? (rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(0.2f, 0.9f, 0.7f))
                : (rng.NextDouble() < 0.5f ? new Color(0.3f, 1f, 0.45f) : new Color(1f, 0.7f, 0.3f));
            float len = 2f + (float)rng.NextDouble() * 1.5f;
            var rune = Part(parent, PrimitiveType.Cube, "GlowRune",
                p + new Vector3(0, 0.04f, 0), new Vector3(len, 0.05f, 0.16f), glow, false, true);
            rune.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 180f, 0);
        }
    }

    // Soft vertical gradient texture (bright centre fading to
    // transparent edges, fading out top and bottom), generated once.
    // A SpriteRenderer draws it with real transparency, which the
    // runtime-built URP Unlit material never did in this project
    // (same bug as the black enemy billboards before the SpriteRenderer
    // fix), so the sun shafts are sprites now, not transparent cubes.
    static Texture2D sunRayTexture;
    static Texture2D SunRayTexture()
    {
        if (sunRayTexture != null) return sunRayTexture;
        int w = 64, h = 256;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float across = 1f - Mathf.Abs(x / (float)(w - 1) * 2f - 1f);
                float along = Mathf.Sin(y / (float)(h - 1) * Mathf.PI);
                float a = across * across * along * 0.85f;
                tex.SetPixel(x, y, new Color(1f, 0.9f, 0.6f, a));
            }
        tex.Apply();
        sunRayTexture = tex;
        return tex;
    }

    static void SunRays(Transform parent, System.Random rng)
    {
        // Sun shafts falling into the underground meadow (Returnal mood):
        // wide soft light beams + floating dust motes inside them.
        // 12 shafts now, brighter than before.
        var tex = SunRayTexture();
        for (int i = 0; i < 12; i++)
        {
            Vector3 p = new Vector3(6f + (float)rng.NextDouble() * 44f, 0f, 6f + (float)rng.NextDouble() * 44f);
            var beam = new GameObject("SunRay");
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = p + new Vector3(0, 7f, 0);
            beam.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 180f, 22f);
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), tex.height / 14f);
            var sr = beam.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(1f, 0.9f, 0.6f, 0.55f);
            sr.sortingOrder = 5;
            beam.AddComponent<FaceCameraY>();
            for (int m = 0; m < 5; m++)
            {
                Part(beam.transform, PrimitiveType.Sphere, "DustMote",
                    new Vector3((float)rng.NextDouble() * 1.6f - 0.8f, (float)rng.NextDouble() * 12f - 6f, (float)rng.NextDouble() * 0.4f - 0.2f),
                    new Vector3(0.09f, 0.09f, 0.09f), new Color(1f, 0.9f, 0.6f), false, true);
            }
        }
    }

    // Haus an einem festen Randplatz, Drehung an der Wand
    // ausgerichtet (7 m Seite entlang der Wand, Front +z lokal
    // zeigt in die Halle). Passt der Platz nicht (Wege/Fluss/
    // Türme), wird das Haus weggelassen statt mitten in die
    // Halle zu rutschen – lieber ein Haus weniger als eins im Weg.
    static void TryPlaceHouse(Transform parent, Vector3 center, float rotY, System.Random rng, bool ruined)
    {
        float halfX = Mathf.Abs(rotY) == 90f ? 2.5f : 3.5f;
        float halfZ = Mathf.Abs(rotY) == 90f ? 3.5f : 2.5f;
        if (!IsPlotFree(center, halfX, halfZ))
        {
            Debug.LogWarning("Dungeon City: Hausplatz " + center + " ist nicht frei – Haus weggelassen.");
            return;
        }
        House(parent, center, rng, rotY, ruined);
        ClaimPlot(center, halfX, halfZ);
    }

    // Wrack-Auto an den Rand: Zufallspunkt im Randstreifen
    // (West/Ost/Süd/Nord), bis zu 40 Versuche – passt keiner,
    // fällt das Auto weg (kein Fehler, nur eine Warnung).
    static void TryPlaceCar(Transform parent, Color bodyColor, System.Random rng, bool tilted)
    {
        for (int tries = 0; tries < 40; tries++)
        {
            Vector3 p;
            switch (rng.Next(4))
            {
                case 0: p = new Vector3(1f + (float)rng.NextDouble() * 4f, 0f, 2f + (float)rng.NextDouble() * 53f); break;
                case 1: p = new Vector3(52f + (float)rng.NextDouble() * 4f, 0f, 2f + (float)rng.NextDouble() * 53f); break;
                case 2: p = new Vector3(2f + (float)rng.NextDouble() * 53f, 0f, 1f + (float)rng.NextDouble() * 4f); break;
                default: p = new Vector3(2f + (float)rng.NextDouble() * 53f, 0f, 52f + (float)rng.NextDouble() * 4f); break;
            }
            if (!IsPlotFree(p, 2.5f, 2.5f)) continue;
            Car(parent, p, bodyColor, rng, tilted);
            ClaimPlot(p, 2.5f, 2.5f);
            return;
        }
        Debug.LogWarning("Dungeon City: Kein freier Randplatz für ein Wrack-Auto gefunden – Auto weggelassen.");
    }

    // Haus wie ein echtes Haus (Janis, 26.12.): 7×5 m, Wände mit
    // Janis' Gebäude-Fassade, Fundament, Satteldach mit Überstand
    // und First, Tür mit Vordach + Laterne, warme Fenster mit
    // Rahmen/Sprossen/Fensterläden, Schornstein, Fachwerk-Balken.
    // Kaputt (Ost-Halle): Frontwand halb eingestürzt, halbes Dach
    // weg + Platte daneben, dunkle/vernagelte Fenster, schiefe
    // Tür, Brandflecken, Trümmer, Ranken + Leuchtpilze.
    // Front ist lokal +z. Collider an Wänden/Tür/Dach – der
    // Pfadfinder routet drumherum, Türen sind Deko (nicht offen).
    static void House(Transform parent, Vector3 center, System.Random rng, float rotY, bool ruined)
    {
        var house = new GameObject(ruined ? "RuinedHouse" : "RealHouse");
        house.transform.SetParent(parent, false);
        house.transform.position = center;
        house.transform.rotation = Quaternion.Euler(0, rotY, 0);
        Transform t = house.transform;

        float w = 7f, d = 5f, h = 2.9f, th = 0.4f;
        Color facade = Facades[rng.Next(Facades.Length)];
        if (ruined) facade *= 0.5f;
        Color woodDark = new Color(0.20f, 0.12f, 0.06f);

        // Fundament/Sockel.
        PartTexOrColor(t, PrimitiveType.Cube, "HouseFoundation", new Vector3(0, 0.22f, 0), new Vector3(w + 0.4f, 0.44f, d + 0.4f), "ground_dark", new Vector2(3f, 1f), new Color(0.22f, 0.21f, 0.20f), false);
        // Wände mit Fassade (Tiling, sonst gestreckt/kahl).
        // Rück- und Seitenwände voll, Front mit Türöffnung in der
        // Mitte (Türblatt füllt sie, siehe HouseDoor).
        PartTexOrColor(t, PrimitiveType.Cube, "HouseWallBack", new Vector3(0, h * 0.5f, -d * 0.5f), new Vector3(w, h, th), "building_facade", new Vector2(2f, 1f), facade, true);
        float sideH = ruined ? h * 0.82f : h;
        PartTexOrColor(t, PrimitiveType.Cube, "HouseWallLeft", new Vector3(-w * 0.5f, sideH * 0.5f, 0), new Vector3(th, sideH, d), "building_facade", new Vector2(2f, 1f), facade, true);
        PartTexOrColor(t, PrimitiveType.Cube, "HouseWallRight", new Vector3(w * 0.5f, h * 0.5f, 0), new Vector3(th, h, d), "building_facade", new Vector2(2f, 1f), facade, true);
        if (!ruined)
        {
            PartTexOrColor(t, PrimitiveType.Cube, "HouseWallFrontL", new Vector3(-2.25f, h * 0.5f, d * 0.5f), new Vector3(2.5f, h, th), "building_facade", new Vector2(1f, 1f), facade, true);
            PartTexOrColor(t, PrimitiveType.Cube, "HouseWallFrontR", new Vector3(2.25f, h * 0.5f, d * 0.5f), new Vector3(2.5f, h, th), "building_facade", new Vector2(1f, 1f), facade, true);
            // Sturz über der Tür.
            PartTexOrColor(t, PrimitiveType.Cube, "HouseWallFrontTop", new Vector3(0, h - 0.3f, d * 0.5f), new Vector3(2f, 0.6f, th), "building_facade", new Vector2(1f, 1f), facade, true);
        }
        else
        {
            // Eingestürzte Front: links nur noch Stumpf, rechts
            // schief stehend, Mitte offen/dunkel.
            PartTexOrColor(t, PrimitiveType.Cube, "HouseWallFrontL", new Vector3(-2.25f, 0.65f, d * 0.5f), new Vector3(2.5f, 1.3f, th), "building_facade", new Vector2(1f, 1f), facade, true);
            var frontR = PartTexOrColor(t, PrimitiveType.Cube, "HouseWallFrontR", new Vector3(2.25f, h * 0.42f, d * 0.5f), new Vector3(2.5f, h * 0.84f, th), "building_facade", new Vector2(1f, 1f), facade, true);
            frontR.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            Part(t, PrimitiveType.Cube, "HouseDarkOpening", new Vector3(0, 1.1f, d * 0.5f - 0.35f), new Vector3(1.9f, 2.2f, 0.15f), new Color(0.02f, 0.02f, 0.03f), true);
            // Brandflecken + Risse an der Front.
            for (int i = 0; i < 3; i++)
                Part(t, PrimitiveType.Cube, "HouseScorch",
                    new Vector3(-2.4f + i * 2.2f, 1.5f + (i % 2) * 0.7f, d * 0.5f + 0.23f),
                    new Vector3(1.2f, 1.6f, 0.06f), new Color(0.03f, 0.03f, 0.03f), false);
            var crack = Part(t, PrimitiveType.Cube, "HouseCrack", new Vector3(2.9f, 1.6f, d * 0.5f + 0.23f), new Vector3(0.09f, 2.2f, 0.06f), new Color(0.02f, 0.02f, 0.02f), false);
            crack.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
        }
        // Fachwerk-Eckbalken + Querbalken unter der Traufe.
        foreach (float sx in new[] { -w * 0.5f, w * 0.5f })
            foreach (float sz in new[] { -d * 0.5f, d * 0.5f })
                Part(t, PrimitiveType.Cube, "HouseCornerBeam", new Vector3(sx, h * 0.5f, sz), new Vector3(0.34f, h, 0.34f), woodDark, false);
        Part(t, PrimitiveType.Cube, "HouseEaveBeam", new Vector3(0, h - 0.12f, d * 0.5f + 0.1f), new Vector3(w + 0.2f, 0.24f, 0.18f), woodDark, false);

        // Tür + Fenster an der Front, Fenster an den Seiten.
        HouseDoor(t, new Vector3(0f, 0f, d * 0.5f + 0.1f), ruined);
        HouseWindow(t, new Vector3(-2.25f, 1.75f, d * 0.5f + 0.24f), true, rng, ruined);
        HouseWindow(t, new Vector3(2.25f, 1.75f, d * 0.5f + 0.24f), true, rng, ruined);
        HouseWindow(t, new Vector3(-w * 0.5f - 0.24f, 1.75f, 0f), false, rng, ruined);
        HouseWindow(t, new Vector3(w * 0.5f + 0.24f, 1.75f, 0f), false, rng, ruined);
        HouseWindow(t, new Vector3(-1.6f, 1.75f, -d * 0.5f - 0.24f), true, rng, ruined);

        if (!ruined)
        {
            // Satteldach mit Überstand, Firstbalken, Schornstein.
            Color roofColor = rng.NextDouble() < 0.5
                ? new Color(0.34f, 0.13f, 0.09f) : new Color(0.17f, 0.18f, 0.24f);
            RoofPrism(t, "HouseRoof", new Vector3(0f, h, 0f), w + 0.9f, d + 0.9f, 1.7f, roofColor, true);
            Part(t, PrimitiveType.Cube, "HouseRidge", new Vector3(0f, h + 1.73f, 0f), new Vector3(w + 1.0f, 0.16f, 0.34f), roofColor * 0.7f, false);
            Part(t, PrimitiveType.Cube, "HouseChimney", new Vector3(2.1f, h + 1.35f, -0.6f), new Vector3(0.6f, 1.7f, 0.6f), new Color(0.36f, 0.23f, 0.17f), false);
            Part(t, PrimitiveType.Cube, "HouseChimneyCap", new Vector3(2.1f, h + 2.25f, -0.6f), new Vector3(0.82f, 0.18f, 0.82f), new Color(0.22f, 0.21f, 0.20f), false);
            // Giebel-Fenster (warm) an beiden Enden.
            Part(t, PrimitiveType.Cube, "HouseGableWindow", new Vector3(-w * 0.5f - 0.52f, h + 0.75f, 0f), new Vector3(0.12f, 0.65f, 0.55f), new Color(0.95f, 0.72f, 0.35f), false, true);
            Part(t, PrimitiveType.Cube, "HouseGableWindow", new Vector3(w * 0.5f + 0.52f, h + 0.75f, 0f), new Vector3(0.12f, 0.65f, 0.55f), new Color(0.95f, 0.72f, 0.35f), false, true);
            // Blumenkästen unter den Frontfenstern.
            foreach (float wx in new[] { -2.25f, 2.25f })
            {
                Part(t, PrimitiveType.Cube, "HouseFlowerBox", new Vector3(wx, 1.08f, d * 0.5f + 0.38f), new Vector3(1.15f, 0.24f, 0.3f), woodDark, false);
                for (int i = 0; i < 4; i++)
                    Part(t, PrimitiveType.Sphere, "HouseFlower", new Vector3(wx - 0.42f + i * 0.28f, 1.3f, d * 0.5f + 0.38f), new Vector3(0.18f, 0.16f, 0.18f),
                        i % 2 == 0 ? new Color(0.85f, 0.35f, 0.25f) : new Color(0.95f, 0.75f, 0.3f), false, true);
            }
        }
        else
        {
            // Halbes Dach: Rückschräge hängt schief, Frontschräge
            // liegt als Platte vor dem Haus, Sparren ragen raus.
            var slope = Part(t, PrimitiveType.Cube, "HouseBrokenRoof", new Vector3(0.3f, h + 0.55f, -1.15f), new Vector3(w + 0.6f, 0.18f, 3.1f), new Color(0.15f, 0.10f, 0.09f), true);
            slope.transform.localRotation = Quaternion.Euler(24f, 0f, -5f);
            var fallen = Part(t, PrimitiveType.Cube, "HouseFallenRoof", new Vector3(1.8f, 0.7f, d * 0.5f + 1.5f), new Vector3(3.4f, 0.18f, 2.4f), new Color(0.15f, 0.10f, 0.09f), true);
            fallen.transform.localRotation = Quaternion.Euler(30f, 16f, 0f);
            for (int i = 0; i < 4; i++)
            {
                var rafter = Part(t, PrimitiveType.Cylinder, "HouseRafter",
                    new Vector3(-2.6f + i * 1.7f, h + 0.4f, 0.7f),
                    new Vector3(0.15f, 2.0f, 0.15f), new Color(0.26f, 0.17f, 0.09f), false);
                rafter.transform.localRotation = Quaternion.Euler(42f + i * 6f, 0f, -6f + i * 4f);
            }
            // Schornstein-Rest, schief.
            var chimney = Part(t, PrimitiveType.Cube, "HouseBrokenChimney", new Vector3(2.1f, h + 0.55f, -0.6f), new Vector3(0.6f, 1.1f, 0.6f), new Color(0.28f, 0.18f, 0.14f), false);
            chimney.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            RubblePile(t, new Vector3(0.6f, 0f, d * 0.5f + 1.3f), 2.4f, rng);
            RubblePile(t, new Vector3(-2.6f, 0f, d * 0.5f + 0.7f), 1.4f, rng);
            Vines(t, new Vector3(w * 0.5f + 0.26f, 0f, -0.8f), h * 0.9f, rng);
            GlowMushroomsAt(t, new Vector3(-w * 0.5f - 0.6f, 0f, 1.4f), rng);
        }
    }

    // Fenster mit Rahmen, Sprosse, Fensterbank und Läden.
    // front=true: Wand in xy-Ebene (Front/Rück), sonst Seitenwand.
    // Kaputt: dunkel, teils vernagelt, Läden schief/weg.
    static void HouseWindow(Transform t, Vector3 pos, bool front, System.Random rng, bool ruined)
    {
        Color frame = new Color(0.18f, 0.13f, 0.09f);
        bool lit = !ruined && rng.NextDouble() < 0.8;
        Color glass = ruined ? new Color(0.03f, 0.03f, 0.04f)
            : lit ? new Color(0.95f, 0.72f, 0.35f) : new Color(0.06f, 0.08f, 0.11f);
        Vector3 frameScale = front ? new Vector3(1.06f, 1.26f, 0.14f) : new Vector3(0.14f, 1.26f, 1.06f);
        Vector3 glassScale = front ? new Vector3(0.88f, 1.08f, 0.16f) : new Vector3(0.16f, 1.08f, 0.88f);
        Part(t, PrimitiveType.Cube, "HouseWindowFrame", pos, frameScale, frame, false);
        Part(t, PrimitiveType.Cube, "HouseWindowGlass", pos, glassScale, glass, false, lit);
        if (!ruined)
        {
            Part(t, PrimitiveType.Cube, "HouseWindowBarV", pos,
                front ? new Vector3(0.08f, 1.08f, 0.18f) : new Vector3(0.18f, 1.08f, 0.08f), frame, false);
            Part(t, PrimitiveType.Cube, "HouseWindowBarH", pos,
                front ? new Vector3(0.88f, 0.08f, 0.18f) : new Vector3(0.18f, 0.08f, 0.88f), frame, false);
            // Fensterläden links/rechts.
            Color shutter = new Color(0.10f, 0.28f, 0.20f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 sp = front
                    ? pos + new Vector3(side * 0.78f, 0f, -0.02f)
                    : pos + new Vector3(-0.02f, 0f, side * 0.78f);
                Part(t, PrimitiveType.Cube, "HouseShutter", sp,
                    front ? new Vector3(0.42f, 1.2f, 0.08f) : new Vector3(0.08f, 1.2f, 0.42f), shutter, false);
            }
        }
        else if (rng.NextDouble() < 0.6)
        {
            var plank = Part(t, PrimitiveType.Cube, "HouseWindowPlank", pos,
                front ? new Vector3(1.25f, 0.18f, 0.2f) : new Vector3(0.2f, 0.18f, 1.25f),
                new Color(0.30f, 0.20f, 0.11f), false);
            plank.transform.localRotation = front
                ? Quaternion.Euler(0f, 0f, -16f) : Quaternion.Euler(-16f, 0f, 0f);
        }
        // Fensterbank.
        Vector3 sillPos = pos + new Vector3(0f, -0.7f, 0f);
        Part(t, PrimitiveType.Cube, "HouseWindowSill", sillPos,
            front ? new Vector3(1.25f, 0.12f, 0.3f) : new Vector3(0.3f, 0.12f, 1.25f),
            new Color(0.32f, 0.31f, 0.30f), false);
    }

    // Umgekipptes Gebäude (Janis, 26.12.: „kaputte Gebäude, die
    // auch umgekippt sind"): ein ganzes Haus liegt auf der Front,
    // Dach zeigt zur Halle, Rückwand oben, Tür/Fenster seitlich
    // verdreht, Trümmer + Ranken + Leuchtpilze drumherum. Steht
    // an der Südkante der Ost-Halle (x=36) statt eines Süd-Blocks.
    // Die innere Gruppe wird um die Längsachse (x) gekippt und so
    // angehoben, dass nichts unter y=0 rutscht (tiefster Punkt =
    // Frontwand-Fuss, siehe Rechnung im Code).
    static void ToppledHouse(Transform parent, Vector3 center, System.Random rng)
    {
        var root = new GameObject("ToppledHouse");
        root.transform.SetParent(parent, false);
        root.transform.position = center;
        Transform t = root.transform;

        float w = 6f, d = 5f, h = 2.9f, th = 0.4f;
        float tilt = 76f;
        // Anhebung: rotierte Ecken (y in [0, h+1.7], z in [-d/2, d/2])
        // um x: y' = y*cos - z*sin. Minimum bei y=0, z=+d/2.
        float lift = (d * 0.5f) * Mathf.Sin(tilt * Mathf.Deg2Rad) + 0.05f;
        var body = new GameObject("ToppledBody");
        body.transform.SetParent(t, false);
        body.transform.localPosition = new Vector3(0f, lift, 0f);
        body.transform.localRotation = Quaternion.Euler(tilt, 0f, 4f);
        Transform b = body.transform;

        Color facade = Facades[rng.Next(Facades.Length)] * 0.55f;
        Color woodDark = new Color(0.20f, 0.12f, 0.06f);
        PartTexOrColor(b, PrimitiveType.Cube, "ToppledFoundation", new Vector3(0, 0.22f, 0), new Vector3(w + 0.4f, 0.44f, d + 0.4f), "ground_dark", new Vector2(3f, 1f), new Color(0.22f, 0.21f, 0.20f), true);
        PartTexOrColor(b, PrimitiveType.Cube, "ToppledWallBack", new Vector3(0, h * 0.5f, -d * 0.5f), new Vector3(w, h, th), "building_facade", new Vector2(2f, 1f), facade, true);
        PartTexOrColor(b, PrimitiveType.Cube, "ToppledWallLeft", new Vector3(-w * 0.5f, h * 0.5f, 0), new Vector3(th, h, d), "building_facade", new Vector2(2f, 1f), facade, true);
        PartTexOrColor(b, PrimitiveType.Cube, "ToppledWallRight", new Vector3(w * 0.5f, h * 0.42f, 0), new Vector3(th, h * 0.84f, d), "building_facade", new Vector2(2f, 1f), facade, true);
        PartTexOrColor(b, PrimitiveType.Cube, "ToppledWallFrontL", new Vector3(-1.9f, h * 0.5f, d * 0.5f), new Vector3(2.2f, h, th), "building_facade", new Vector2(1f, 1f), facade, true);
        PartTexOrColor(b, PrimitiveType.Cube, "ToppledWallFrontR", new Vector3(1.9f, h * 0.5f, d * 0.5f), new Vector3(2.2f, h, th), "building_facade", new Vector2(1f, 1f), facade, true);
        foreach (float sx in new[] { -w * 0.5f, w * 0.5f })
            foreach (float sz in new[] { -d * 0.5f, d * 0.5f })
                Part(b, PrimitiveType.Cube, "ToppledCornerBeam", new Vector3(sx, h * 0.5f, sz), new Vector3(0.34f, h, 0.34f), woodDark, false);
        HouseDoor(b, new Vector3(0f, 0f, d * 0.5f + 0.1f), true);
        HouseWindow(b, new Vector3(-1.9f, 1.75f, d * 0.5f + 0.24f), true, rng, true);
        HouseWindow(b, new Vector3(1.9f, 1.75f, d * 0.5f + 0.24f), true, rng, true);
        HouseWindow(b, new Vector3(-1.5f, 1.75f, -d * 0.5f - 0.24f), true, rng, true);
        // Dach bleibt drauf (zeigt jetzt zur Halle), eine Ecke
        // abgebrochen: Platte + Sparren daneben.
        Color roofColor = new Color(0.20f, 0.10f, 0.08f);
        RoofPrism(b, "ToppledRoof", new Vector3(0f, h, 0f), w + 0.9f, d + 0.9f, 1.7f, roofColor, true);
        Part(b, PrimitiveType.Cube, "ToppledRidge", new Vector3(0f, h + 1.73f, 0f), new Vector3(w + 1.0f, 0.16f, 0.34f), roofColor * 0.7f, false);
        var chimney = Part(b, PrimitiveType.Cube, "ToppledChimney", new Vector3(1.8f, h + 1.0f, -0.6f), new Vector3(0.6f, 1.4f, 0.6f), new Color(0.30f, 0.20f, 0.15f), false);
        chimney.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);

        // Trümmer-Spur vor dem umgekippten Haus (Hallen-Seite, +z)
        // + Ranken/Pilze an den Seiten. Positionen in Welt-lokal
        // (nicht gekippt), Fussabdruck ca. x ±3, z -0,5..+4,8.
        RubblePile(t, new Vector3(0.4f, 0f, 4.6f), 2.6f, rng);
        RubblePile(t, new Vector3(-2.8f, 0f, 3.4f), 1.5f, rng);
        var slab = Part(t, PrimitiveType.Cube, "ToppledSlab", new Vector3(2.9f, 0.65f, 4.2f), new Vector3(2.6f, 0.18f, 1.9f), new Color(0.16f, 0.11f, 0.09f), true);
        slab.transform.localRotation = Quaternion.Euler(32f, -18f, 0f);
        Vines(t, new Vector3(w * 0.5f + 0.3f, 0f, 1.6f), 2.2f, rng);
        GlowMushroomsAt(t, new Vector3(-w * 0.5f - 0.5f, 0f, 2.6f), rng);
        GlowMushroomsAt(t, new Vector3(1.8f, 0f, 5.6f), rng);
    }

    static void Playground(Transform parent, Vector3 center, System.Random rng)
    {
        var pg = new GameObject("BrokenPlayground");
        pg.transform.SetParent(parent, false);
        pg.transform.position = center;
        pg.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 90f, 0);
        Transform t = pg.transform;
        Color rust = new Color(0.4f, 0.16f, 0.1f);

        // Swing frame: 2 posts + top bar + 2 hanging seats.
        Part(t, PrimitiveType.Cylinder, "SwingPostL", new Vector3(-2f, 1.25f, 0), new Vector3(0.25f, 2.5f, 0.25f), rust, true);
        Part(t, PrimitiveType.Cylinder, "SwingPostR", new Vector3(2f, 1.25f, 0), new Vector3(0.25f, 2.5f, 0.25f), rust, true);
        var bar = Part(t, PrimitiveType.Cylinder, "SwingBar", new Vector3(0, 2.5f, 0), new Vector3(0.22f, 4.4f, 0.22f), rust, false);
        bar.transform.localRotation = Quaternion.Euler(0, 0, 90f);
        Part(t, PrimitiveType.Cube, "SwingSeat1", new Vector3(-1f, 1f, 0), new Vector3(0.7f, 0.08f, 0.4f), new Color(0.1f, 0.95f, 1f), false, true);
        Part(t, PrimitiveType.Cube, "SwingSeat2", new Vector3(1f, 0.7f, 0.3f), new Vector3(0.7f, 0.08f, 0.4f), new Color(0.3f, 1f, 0.45f), false, true);

        // Broken slide: slanted slab + small ladder.
        var slide = Part(t, PrimitiveType.Cube, "Slide", new Vector3(4.5f, 1.1f, 1.5f), new Vector3(0.9f, 0.15f, 3.4f), new Color(0.5f, 0.2f, 0.08f), true);
        slide.transform.localRotation = Quaternion.Euler(28f, 0, 0);
        Part(t, PrimitiveType.Cube, "SlideLadder", new Vector3(4.5f, 0.9f, 3.4f), new Vector3(0.8f, 1.8f, 0.15f), rust, false);
    }

    static void Car(Transform parent, Vector3 pos, Color bodyColor, System.Random rng, bool tilted)
    {
        var car = new GameObject("WreckedCar");
        car.transform.SetParent(parent, false);
        car.transform.position = pos;
        car.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, tilted ? 14f : 0f);
        Transform t = car.transform;

        // Body + cabin + 4 wheels. The body keeps its collider (obstacle).
        Part(t, PrimitiveType.Cube, "CarBody", new Vector3(0, 0.55f, 0), new Vector3(4.2f, 0.9f, 1.9f), bodyColor, true);
        Part(t, PrimitiveType.Cube, "CarCabin", new Vector3(-0.3f, 1.3f, 0), new Vector3(2.2f, 0.75f, 1.7f), new Color(0.05f, 0.06f, 0.08f), false);
        Part(t, PrimitiveType.Cube, "CarLight", new Vector3(2.12f, 0.7f, 0), new Vector3(0.08f, 0.25f, 1.4f), new Color(0.9f, 0.15f, 0.1f), false, true);
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? -1.4f : 1.4f;
            float z = (i % 2 == 0) ? -0.95f : 0.95f;
            var wheel = Part(t, PrimitiveType.Cylinder, "CarWheel", new Vector3(x, 0.4f, z), new Vector3(0.8f, 0.3f, 0.8f), new Color(0.03f, 0.03f, 0.03f), false);
            wheel.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        }
    }
}

// Keeps a flat effect (sun shaft) facing the camera, yaw only, so it
// reads as a light volume from every angle.
public class FaceCameraY : MonoBehaviour
{
    void LateUpdate()
    {
        if (Camera.main == null) return;
        Vector3 toCam = Camera.main.transform.position - transform.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up)
            * Quaternion.Euler(0f, 0f, 22f);
    }
}

// Slow drifting glow mote (firefly): bobs and wanders around its
// starting point, never leaves the arena.
public class FireflyDrift : MonoBehaviour
{
    public float phase;
    public float speed = 0.5f;
    private Vector3 basePos;
    void Start() { basePos = transform.position; }
    void Update()
    {
        float t = Time.time * speed + phase;
        transform.position = basePos + new Vector3(
            Mathf.Sin(t * 0.7f) * 0.6f,
            Mathf.Sin(t * 1.1f) * 0.35f,
            Mathf.Cos(t * 0.9f) * 0.6f);
    }
}

// Animierte Wasseroberfläche (Fluss): Die Riffel-Textur scrollt
// langsam über die Scheibe, die Scheibe pulsiert und schwankt
// leicht – das Wasser lebt, statt eine flache Scheibe zu sein.
// Läuft über den Renderer, also kein Sprite (Sprites aus
// Sprite.Create gehen beim Speichern der Szene verloren).
// Wie FireflyDrift/FaceCameraY hängt FloorController das Skript
// zur Laufzeit wieder an, falls die Referenz stale wird.
public class WaterSurface : MonoBehaviour
{
    public float scrollX = 0.02f;
    public float scrollY = 0.013f;
    public float pulse = 0.02f;
    public float pulseSpeed = 0.5f;
    public float bob = 0.012f;
    Material mat;
    Vector3 baseScale;
    float baseY;
    float t;
    void Start()
    {
        var r = GetComponent<Renderer>();
        if (r != null) mat = r.material;
        baseScale = transform.localScale;
        baseY = transform.localPosition.y;
    }
    void Update()
    {
        t += Time.deltaTime;
        if (mat != null)
            mat.mainTextureOffset += new Vector2(scrollX, scrollY) * Time.deltaTime;
        float s = 1f + Mathf.Sin(t * pulseSpeed * 6.28f) * pulse;
        transform.localScale = baseScale * s;
        transform.localPosition = new Vector3(transform.localPosition.x,
            baseY + Mathf.Sin(t * pulseSpeed * 6.28f + 1f) * bob,
            transform.localPosition.z);
    }
}

// Glitzerpunkt auf dem Wasser: kreist langsam um die Beckenmitte,
// wie eine wandernde Lichtreflexion. center/radius/height sind
// lokale Koordinaten im Level-Root (wie bei Water() gesetzt).
public class WaterSparkle : MonoBehaviour
{
    public Vector3 center;
    public float radius = 1f;
    public float angle;
    public float speed = 0.15f;
    public float height = 0.1f;
    void Update()
    {
        angle += speed * Time.deltaTime;
        transform.localPosition = center + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
    }
}

// Glitzerpunkt auf dem Fluss: treibt mit der Strömung flussabwärts
// und springt am Segmentende wieder zum Anfang. start/dir/length
// sind lokale Koordinaten im Level-Root (wie bei Water() gesetzt).
// Wie WaterSparkle hängt FloorController das Skript zur Laufzeit
// wieder an, falls die Referenz stale wird.
public class RiverSparkle : MonoBehaviour
{
    public Vector3 start;
    public Vector3 dir = Vector3.forward;
    public float length = 10f;
    public float speed = 0.7f;
    public float phase;
    void Update()
    {
        if (length <= 0.01f) return;
        float d = (Time.time * speed + phase) % length;
        transform.localPosition = start + dir * d;
    }
}
