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
    // Leveldesign 20:10: Süd-Häuser sind größer (5,6 m breit) –
    // die Fluss-nahen rücken von den Ufern weg (9->8,3, 45->45,7),
    // sonst stünde eine Hausecke im Flussbett.
    static readonly Vector3[] SouthBlocks =
    {
        new Vector3(8.3f, 0f, 2f), new Vector3(18f, 0f, 2f),
        new Vector3(36f, 0f, 2f), new Vector3(45.7f, 0f, 2f),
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
            // Biom 1 einheitlich (Janis, 26.12. 22:14): alle
            // vier Hallen dieselbe ueberwucherte Ruinen-Sprache,
            // gleiche Dichten - Ost nur etwas dunkler/waermer,
            // kein Stilbruch mehr zwischen den Hallen.
            int meadows = 18;
            int mushrooms = 12;
            int bushes = 12;
            int pods = 8;
            int crystals = 7;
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
        for (int i = 0; i < 210; i++)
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
        for (int i = 0; i < 800; i++)
        {
            Vector3 p = new Vector3(1f + (float)rng.NextDouble() * 55f, 0f,
                                    1f + (float)rng.NextDouble() * 55f);
            if (NearSpecial(p) || NearRiver(p) ||
                DungeonPaths.IsOnPath(p, 0.55f)) continue;
            GrassBlades(parent, p, rng);
        }
        FlushGrassBlades(parent);
        // SunRays entfernt (Janis, 26.12. 22:32: „runray").
        // More glow: drifting fireflies + glowing cracks on the floor.
        Fireflies(parent, rng);
        // GlowRunes entfernt (Janis, 26.12. 22:32: „runray").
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
        for (int i = 0; i < 12; i++)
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
            TryPlaceHouse(parent, new Vector3(53.8f, 0f, 26f), -90f, rng, EastHall);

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

        // Returnal-Leveldesign (Janis, 26.12. 18:11: „schau dir
        // Returnal an und bau unser Level schön"): Alien-
        // Landmarken wie in den überwucherten Ruinen – dunkle
        // Stein-Monolithen mit Kreis-Löchern und Glyphen,
        // Torbogen über der Hauptstraße, Statuen-Fragment,
        // schwebende Kristalle, Sporen in der Luft. Nur
        // Inspiration, keine Original-Assets/Namen.
        // Deko-Huegel/Plateau (BuildHills) sind raus: Das
        // Terrain selbst ist jetzt uneben (DungeonHeight,
        // Janis 26.12. 23:00) – Kugeln auf Huegeln waeren
        // doppelt und wuerden im Gelaende versinken.
        BuildAlienLandmarks(parent, rng);
        BuildOvergrowth(parent, rng);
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
        // Trailer-Look (20:10): Pink + Cyan als Neon-Akzente wie in
        // den Video-Bildern, West dazu warmes Stadt-Orange.
        // Biom 1 einheitlich: Bernstein + tiefes Teal ueberall,
        // Ost nur Reihenfolge getauscht (kein Pink/Magenta).
        Color[] neons = east
            ? new[] { new Color(0.06f, 0.44f, 0.48f), new Color(1f, 0.62f, 0.20f), new Color(0.08f, 0.48f, 0.38f), new Color(1f, 0.75f, 0.30f) }
            : new[] { new Color(1f, 0.62f, 0.16f), new Color(0.06f, 0.44f, 0.48f), new Color(1f, 0.75f, 0.25f), new Color(0.08f, 0.48f, 0.38f) };
        // Full skyline ring around the edges: smaller high-rises (8-11 m)
        // on the north, east and west sides.
        // Kaputte Gebäude in der Ost-Halle (Janis, 26.12.): ein
        // paar Türme sind eingestürzt/schief, Fenster dunkel,
        // Trümmer am Fuß. West bleibt die bewohnte Stadt.
        // Echte Gebaeude-Modelle (Quaternius CC0, Janis 21:32):
        // jeder zweite Turm-Platz bekommt ein echtes Modell
        // (Bell_Tower/Mill/Inn/...), Front zur Hallenmitte.
        // Fehlen die Assets, bleibt der Code-Turm.
        // ALLE Haus-Plaetze Asset-first (Janis, 26.12. 22:28:
        // „alle häuser bearbeiten und mit den astets ersetzen").
        // Code-Turm/Code-Haus nur noch unsichtbarer Fallback,
        // wenn gar kein Modell laedt (TryPlaceAny probiert alle).
        int extIdx = east ? 3 : 0;
        // Nord-Reihe: alle 6 Plaetze echte Modelle, gross.
        for (int i = 0; i < 6; i++)
        {
            var tp = new Vector3(6f + i * 9f, 0f, 51f);
            bool ruinedT = east && (i == 1 || i == 4);
            float hgt = 8.5f + (i % 3) * 0.9f;
            if (!DungeonExternalBuildings.TryPlaceAny(parent,
                    DungeonExternalBuildings.TowerHouses, extIdx++,
                    tp, 180f, hgt, 8.2f, ruinedT, rng))
                Tower(parent, tp, 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)], ruinedT);
        }
        // Ost-/West-Seiten: alle 8 Plaetze echte Modelle.
        foreach (float z in new float[] { 8f, 17f, 36f, 45f })
        {
            bool ruinedE = east && z == 36f;
            if (!DungeonExternalBuildings.TryPlaceAny(parent,
                    DungeonExternalBuildings.TowerHouses, extIdx++,
                    new Vector3(51f, 0f, z), -90f, 8.6f, 8f, ruinedE, rng))
                Tower(parent, new Vector3(51f, 0f, z), 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)], ruinedE);
            bool ruinedW = east && z == 17f;
            if (!DungeonExternalBuildings.TryPlaceAny(parent,
                    DungeonExternalBuildings.TowerHouses, extIdx++,
                    new Vector3(6f, 0f, z), 90f, 8.6f, 8f, ruinedW, rng))
                Tower(parent, new Vector3(6f, 0f, z), 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)], ruinedW);
        }
        // Süd-Reihe: alle 4 Plaetze echte Modelle. Ost x=36
        // umgekippt als Asset (statt Code-ToppledHouse).
        int southIdx = east ? 2 : 0;
        foreach (float x in new float[] { 8.3f, 18f, 36f, 45.7f })
        {
            bool toppled = east && x == 36f;
            if (!DungeonExternalBuildings.TryPlaceAny(parent,
                    DungeonExternalBuildings.SouthHouses, southIdx++,
                    new Vector3(x, 0f, 2f), 0f, toppled ? 5.6f : 6.6f,
                    7.6f, east || x > 45f, rng, toppled))
            {
                if (toppled) ToppledHouse(parent, new Vector3(x, 0f, 2f), rng);
                else MidRise(parent, new Vector3(x, 0f, 2f), 4f + (float)rng.NextDouble() * 1.5f, rng,
                    east || x > 45f, 0f);
            }
        }

        // Hauptstrasse als Blickfang (Janis, 26.12. 22:28):
        // Asset-Haeuser dicht + gross beidseitig an der Avenue
        // (z=22,5), Front zur Strasse, Blickachse zum Tor/
        // Endplatz frei (nichts auf der Fahrspur).
        BuildMainRoadHouses(parent, east, rng);
        Debug.Log("Dungeon City: Asset-Haeuser gesamt " +
            DungeonExternalBuildings.PlacedCount +
            ", Code-Fallbacks " + DungeonExternalBuildings.FallbackCount +
            " (0 = keine Code-Box sichtbar).");

        UndergroundMood(east);
    }

    // Haeuserzeile an der Hauptstrasse (Avenue z=22,5, x 20..44):
    // Suedseite Front nach Norden (rotY 0), Nordseite Front nach
    // Sueden (rotY 180). Zentren z=16,2 / 28,8, Grundflaeche max
    // 7 m -> Frontkante ~0,8 m vor dem Strassenrand, Fahrspur und
    // Blickachse frei. Plaetze gegen Wege/Fluss/Sonderstellen
    // (Markt 27,25 / Safe Room 24,30 / Brunnen 21,5,34 / Karren
    // Ost 36,26,8) ausgespart; IsOnPath/IsInRiver pruefen jeden
    // Platz zusaetzlich an Mitte + Ecken.
    static void BuildMainRoadHouses(Transform parent, bool east,
        System.Random rng)
    {
        // (x, nordseite?) - West: Markt/Safe-Room-Luecke Nord bei
        // x 22..30, Ost: Karren-Luecke Nord bei x=36.
        // Suedreihe x=22/28,5/35 (Ostfluss bei x~41 bleibt frei,
        // Bruecke + Tor-Blickachse offen), Nordseite Markt-/
        // Karren-Luecken ausgespart.
        var spots = east
            ? new[] { (22f, false, 6.2f), (28.5f, false, 6.2f),
                      (35f, false, 6.2f), (22f, true, 7f), (41f, true, 5.6f) }
            : new[] { (22f, false, 6.2f), (28.5f, false, 6.2f),
                      (35f, false, 6.2f), (36f, true, 7f), (41f, true, 5.6f) };
        int idx = east ? 5 : 1;
        foreach (var (x, northSide, foot) in spots)
        {
            // Zentren etwas zurueckgesetzt: Frontkante hinter den
            // Lichterketten-Masten (z=19,4/25,6), Laternen passen
            // zwischen Haus und Strassenrand.
            var pos = new Vector3(x, 0f, east ? (northSide ? 18.9f : 5.1f) : (northSide ? 34.4f : 20.6f)); // West an Janis Suedwest-Kurve z~27,5, Ost an seiner Bodenlinie z~12 (Zeichnung 23:45)
            bool free = true;
            float hc = foot * 0.5f - 0.3f;
            foreach (float dx in new[] { -hc, 0f, hc })
                foreach (float dz in new[] { -hc, 0f, hc })
                {
                    var q = pos + new Vector3(dx, 0f, dz);
                    if (DungeonPaths.IsOnPath(q, 0.4f) ||
                        IsInRiver(q, 0.4f)) free = false;
                }
            if (!free) continue;
            bool ruined = east && (x == 28.5f || (northSide && x == 41f));
            DungeonExternalBuildings.TryPlaceAny(parent,
                DungeonExternalBuildings.AllHouses, idx++,
                pos, northSide ? 180f : 0f,
                7.4f + (idx % 3) * 0.7f, foot, ruined, rng);
            // Kein Code-Fallback hier: lieber Luecke als Box.
        }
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
            if (!DungeonExternalBuildings.TryPlaceAny(parent,
                    DungeonExternalBuildings.AllHouses, i, p,
                    (float)rng.NextDouble() * 360f, 5.6f, 6f, true, rng))
                MidRise(parent, p, 4f + (float)rng.NextDouble() * 1.5f, rng);
        }
        if (!DungeonExternalBuildings.TryPlaceAny(parent,
                DungeonExternalBuildings.TowerHouses, 0,
                new Vector3(-13f, 0f, 8f), 90f, 8f, 7f, true, rng))
            Tower(parent, new Vector3(-13f, 0f, 8f), 8f, new Color(0.10f, 0.45f, 0.22f));
        if (!DungeonExternalBuildings.TryPlaceAny(parent,
                DungeonExternalBuildings.TowerHouses, 2,
                new Vector3(13f, 0f, -8f), -90f, 9f, 7f, true, rng))
            Tower(parent, new Vector3(13f, 0f, -8f), 9f, new Color(0.05f, 0.42f, 0.52f));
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

    // Hausdesign-Pass (Janis, 26.12. 17:02 Uhr): ein gemeinsamer
    // Stil fuer Code-Haeuser, Tuerme und Ruinen, passend zu den
    // Veridian-Haeusern (heller Stein / Holzverkleidung / Holz-
    // schindeln, warme Fenster). Die alten Atlas-Texturen
    // (building_facade/wall_facade) sind ganze Ladenfront-Blaetter
    // mit Schrift und Neon – als Wand gekachelt sah das falsch aus.
    // Stattdessen prozedurale Oberflaechen aus dem Code (Putz,
    // Stein, Holz, Schindeln, Ziegel), gecacht und getoent. Keine
    // neuen Dateien, keine pinken Materialien (URP Lit), Ruinen
    // nutzen dieselben Oberflaechen nur dunkler/angebrannt.
    enum SurfaceKind { Plaster, Stone, Wood, Shingle, Brick }

    struct HouseStyle
    {
        public SurfaceKind facadeKind;
        public Color facade;
        public Color trim;
        public Color shutter;
        public Color door;
        public Color roof;
        public Color sign;
    }

    static HouseStyle StyleFor(int variant, bool ruined)
    {
        HouseStyle st;
        switch (((variant % 6) + 6) % 6)
        {
            case 0:
                st = new HouseStyle { facadeKind = SurfaceKind.Stone,
                    facade = new Color(0.62f, 0.58f, 0.50f),
                    trim = new Color(0.78f, 0.72f, 0.60f),
                    shutter = new Color(0.10f, 0.30f, 0.22f),
                    door = new Color(0.16f, 0.34f, 0.26f),
                    roof = new Color(0.36f, 0.22f, 0.13f),
                    sign = new Color(1f, 0.62f, 0.16f) };
                break;
            case 1:
                st = new HouseStyle { facadeKind = SurfaceKind.Wood,
                    facade = new Color(0.52f, 0.36f, 0.22f),
                    trim = new Color(0.80f, 0.70f, 0.54f),
                    shutter = new Color(0.42f, 0.14f, 0.12f),
                    door = new Color(0.48f, 0.16f, 0.12f),
                    roof = new Color(0.30f, 0.19f, 0.12f),
                    sign = new Color(0.10f, 0.52f, 0.46f) };
                break;
            case 2:
                st = new HouseStyle { facadeKind = SurfaceKind.Plaster,
                    facade = new Color(0.68f, 0.58f, 0.42f),
                    trim = new Color(0.84f, 0.78f, 0.64f),
                    shutter = new Color(0.12f, 0.32f, 0.36f),
                    door = new Color(0.14f, 0.30f, 0.38f),
                    roof = new Color(0.50f, 0.23f, 0.14f),
                    sign = new Color(1f, 0.72f, 0.24f) };
                break;
            case 3:
                st = new HouseStyle { facadeKind = SurfaceKind.Plaster,
                    facade = new Color(0.46f, 0.54f, 0.42f),
                    trim = new Color(0.76f, 0.74f, 0.60f),
                    shutter = new Color(0.24f, 0.20f, 0.10f),
                    door = new Color(0.34f, 0.22f, 0.12f),
                    roof = new Color(0.34f, 0.21f, 0.13f),
                    sign = new Color(0.10f, 0.52f, 0.46f) };
                break;
            case 4:
                st = new HouseStyle { facadeKind = SurfaceKind.Brick,
                    facade = new Color(0.56f, 0.32f, 0.23f),
                    trim = new Color(0.78f, 0.70f, 0.58f),
                    shutter = new Color(0.10f, 0.26f, 0.20f),
                    door = new Color(0.12f, 0.28f, 0.22f),
                    roof = new Color(0.24f, 0.26f, 0.32f),
                    sign = new Color(1f, 0.58f, 0.18f) };
                break;
            default:
                st = new HouseStyle { facadeKind = SurfaceKind.Plaster,
                    facade = new Color(0.42f, 0.50f, 0.58f),
                    trim = new Color(0.78f, 0.76f, 0.66f),
                    shutter = new Color(0.46f, 0.20f, 0.16f),
                    door = new Color(0.42f, 0.18f, 0.14f),
                    roof = new Color(0.38f, 0.23f, 0.14f),
                    sign = new Color(0.08f, 0.42f, 0.52f) };
                break;
        }
        // Trailer-Look (Janis, 26.12. 21:30 Uhr): Nachtstadt wie
        // im Video – dunkle Stein-/Fachwerkhaeuser, dunkle
        // Schieferdaecher, keine hellen Pastellfassaden.
        st.facade = Darken(st.facade, 0.30f); // Biom 1: dunkler Stein
        st.trim = Darken(st.trim, 0.36f);
        st.roof = new Color(0.045f, 0.085f, 0.070f); // moosiger Schiefer
        if (ruined)
        {
            st.facade = Darken(st.facade, 0.48f);
            st.trim = Darken(st.trim, 0.45f);
            st.shutter = Darken(st.shutter, 0.45f);
            st.door = Darken(st.door, 0.45f);
            st.roof = Darken(st.roof, 0.42f);
            st.sign = Darken(st.sign, 0.30f);
        }
        return st;
    }

    static Color Darken(Color c, float f)
    {
        return new Color(c.r * f, c.g * f, c.b * f, c.a);
    }

    static readonly System.Collections.Generic.Dictionary<string, Material> HouseMaterials =
        new System.Collections.Generic.Dictionary<string, Material>();
    static readonly System.Collections.Generic.Dictionary<SurfaceKind, Texture2D> SurfaceTextures =
        new System.Collections.Generic.Dictionary<SurfaceKind, Texture2D>();

    static float SurfaceNoise(int x, int y, int seed)
    {
        int n = x * 374761393 + y * 668265263 + seed * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 1023) / 1023f;
    }

    // Kachelbare Graustufen-Struktur (wird mit der Stilfarbe
    // multipliziert): Putzrauschen, Steinbloecke, Holzbohlen,
    // Schindelreihen, Ziegel. 256 px reichen, Mipmaps an.
    static Texture2D SurfaceTexture(SurfaceKind kind)
    {
        Texture2D tex;
        if (SurfaceTextures.TryGetValue(kind, out tex) && tex != null) return tex;
        const int size = 256;
        tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "DungeonHouseSurface_" + kind;
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float v;
                float noise = SurfaceNoise(x, y, (int)kind + 3);
                float coarse = SurfaceNoise(x / 8, y / 8, (int)kind + 11);
                switch (kind)
                {
                    case SurfaceKind.Stone:
                    {
                        int row = y / 42;
                        int col = (x + (row % 2) * 32) / 64;
                        bool mortar = y % 42 < 3 || (x + (row % 2) * 32) % 64 < 3;
                        float block = SurfaceNoise(col, row, 21);
                        v = mortar ? 0.42f : 0.78f + block * 0.20f + noise * 0.08f;
                        break;
                    }
                    case SurfaceKind.Wood:
                    {
                        int plank = x / 36;
                        float grain = 0.5f + 0.5f * Mathf.Sin((x + coarse * 14f) * 0.55f);
                        v = x % 36 < 3 ? 0.40f
                            : 0.74f + SurfaceNoise(plank, 4, 31) * 0.16f + grain * 0.10f;
                        break;
                    }
                    case SurfaceKind.Shingle:
                    {
                        int row = y / 32;
                        int col = (x + (row % 2) * 21) / 42;
                        bool edge = y % 32 < 5 || (x + (row % 2) * 21) % 42 < 3;
                        float tile = SurfaceNoise(col, row, 41);
                        v = edge ? 0.38f : 0.72f + tile * 0.24f + noise * 0.06f;
                        break;
                    }
                    case SurfaceKind.Brick:
                    {
                        int row = y / 24;
                        int col = (x + (row % 2) * 32) / 64;
                        bool mortar = y % 24 < 3 || (x + (row % 2) * 32) % 64 < 3;
                        v = mortar ? 0.48f
                            : 0.76f + SurfaceNoise(col, row, 51) * 0.20f + noise * 0.06f;
                        break;
                    }
                    default: // Plaster
                        v = 0.84f + coarse * 0.12f + noise * 0.05f;
                        if (y % 64 < 2) v *= 0.92f;
                        break;
                }
                v = Mathf.Clamp01(v);
                pixels[y * size + x] = new Color(v, v, v, 1f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        SurfaceTextures[kind] = tex;
        return tex;
    }

    // ===== EINE Textur fuer alle Haeuser (Janis, 2026-12-26) =====
    // Wie beim Boden: statt vieler Einzel-Texturen/Materialien pro
    // Wand/Dach/Fenster gibt es EINEN prozedural gemalten Atlas
    // (1024x1024, 4x4 Regionen a 256 px): Putz, Stein, Holz,
    // Schindeln, Ziegel, warmes/dunkles/Teal-Fenster, Tuer, Rahmen,
    // Fundament, Fensterladen. Jedes Haus-Teil zeigt per UV-Remap
    // auf seine Region; die Stilfarbe toent dieselbe Textur
    // (Material-Varianten teilen sich die eine Textur). Fenster
    // leuchten warm: Emission-Map ist derselbe Atlas, nur die
    // Fenster-Region wird abgetastet. Ruinen nutzen dieselbe
    // Textur, nur dunkler getoent + dunkle Fenster-Region.
    enum HouseRegion
    {
        Plaster, Stone, Wood, Shingle, Brick,
        WindowWarm, WindowDark, WindowTeal,
        Door, Trim, Foundation, Shutter,
    }

    static Texture2D HouseAtlasTex;

    static Texture2D HouseAtlas()
    {
        if (HouseAtlasTex != null) return HouseAtlasTex;
        const int size = 1024, cell = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "DungeonHouseAtlas_OneTexture";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color(0.5f, 0.5f, 0.5f, 1f);

        // Regionen 0-4: die bisherigen Oberflaechen-Strukturen
        // (Graustufen, werden mit der Stilfarbe multipliziert).
        var kinds = new[]
        {
            SurfaceKind.Plaster, SurfaceKind.Stone, SurfaceKind.Wood,
            SurfaceKind.Shingle, SurfaceKind.Brick,
        };
        for (int r = 0; r < kinds.Length; r++)
        {
            Color[] src = SurfaceTexture(kinds[r]).GetPixels();
            int ox = (r % 4) * cell, oy = (r / 4) * cell;
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                    pixels[(oy + y) * size + ox + x] = src[y * cell + x];
        }

        // Fenster-Regionen: Rahmen, Kreuz, Glas (warm/dunkel/teal).
        PaintWindowRegion(pixels, size, cell, (int)HouseRegion.WindowWarm,
            new Color(1.0f, 0.72f, 0.34f), new Color(0.85f, 0.45f, 0.16f));
        PaintWindowRegion(pixels, size, cell, (int)HouseRegion.WindowDark,
            new Color(0.10f, 0.13f, 0.18f), new Color(0.04f, 0.05f, 0.08f));
        PaintWindowRegion(pixels, size, cell, (int)HouseRegion.WindowTeal,
            new Color(0.20f, 0.85f, 0.85f), new Color(0.06f, 0.45f, 0.50f));

        // Tuer: Holzbohlen, zwei Fuellungen, Griff.
        {
            int r = (int)HouseRegion.Door;
            int ox = (r % 4) * cell, oy = (r / 4) * cell;
            Color[] wood = SurfaceTexture(SurfaceKind.Wood).GetPixels();
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    float v = wood[y * cell + x].r;
                    Color c = new Color(v, v, v, 1f);
                    bool panel = (x > 34 && x < 222) &&
                        ((y > 140 && y < 228) || (y > 28 && y < 112));
                    bool panelEdge = panel && (x < 44 || x > 212 ||
                        (y > 140 && y < 150) || (y > 218 && y < 228) ||
                        (y > 28 && y < 38) || (y > 102 && y < 112));
                    if (panelEdge) c = new Color(0.30f, 0.30f, 0.30f, 1f);
                    else if (panel) c = new Color(v * 0.82f, v * 0.82f, v * 0.82f, 1f);
                    float dx = x - 214f, dy = y - 126f;
                    if (dx * dx + dy * dy < 90f)
                        c = new Color(0.95f, 0.78f, 0.38f, 1f);
                    pixels[(oy + y) * size + ox + x] = c;
                }
        }

        // Rahmen/Balken: helles Holz. Fundament: dunkler Stein.
        // Fensterladen: waagerechte Lamellen.
        PaintDerivedRegion(pixels, size, cell, (int)HouseRegion.Trim,
            SurfaceKind.Wood, 1.05f);
        PaintDerivedRegion(pixels, size, cell, (int)HouseRegion.Foundation,
            SurfaceKind.Stone, 0.62f);
        {
            int r = (int)HouseRegion.Shutter;
            int ox = (r % 4) * cell, oy = (r / 4) * cell;
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    float v = y % 28 < 5 ? 0.34f
                        : 0.72f + SurfaceNoise(x / 6, y / 6, 61) * 0.18f;
                    if (x < 14 || x > 242) v *= 0.55f;
                    pixels[(oy + y) * size + ox + x] = new Color(v, v, v, 1f);
                }
        }

        tex.SetPixels(pixels);
        tex.Apply(true);
        HouseAtlasTex = tex;
        return tex;
    }

    static void PaintWindowRegion(Color[] pixels, int size, int cell,
        int region, Color glassTop, Color glassBottom)
    {
        int ox = (region % 4) * cell, oy = (region / 4) * cell;
        for (int y = 0; y < cell; y++)
            for (int x = 0; x < cell; x++)
            {
                Color c;
                bool frame = x < 22 || x > 234 || y < 22 || y > 234;
                bool cross = Mathf.Abs(x - 128) < 9 || Mathf.Abs(y - 128) < 9;
                if (frame || cross)
                {
                    float v = 0.78f + SurfaceNoise(x / 5, y / 5, 71) * 0.10f;
                    c = new Color(v, v * 0.94f, v * 0.82f, 1f);
                }
                else
                {
                    float t = y / (float)cell;
                    c = Color.Lerp(glassBottom, glassTop, t);
                    float sheen = SurfaceNoise(x / 9, y / 9, 73) * 0.08f;
                    c = new Color(
                        Mathf.Clamp01(c.r + sheen),
                        Mathf.Clamp01(c.g + sheen),
                        Mathf.Clamp01(c.b + sheen), 1f);
                }
                pixels[(oy + y) * size + ox + x] = c;
            }
    }

    static void PaintDerivedRegion(Color[] pixels, int size, int cell,
        int region, SurfaceKind kind, float mul)
    {
        int ox = (region % 4) * cell, oy = (region / 4) * cell;
        Color[] src = SurfaceTexture(kind).GetPixels();
        for (int y = 0; y < cell; y++)
            for (int x = 0; x < cell; x++)
            {
                float v = Mathf.Clamp01(src[y * cell + x].r * mul);
                pixels[(oy + y) * size + ox + x] = new Color(v, v, v, 1f);
            }
    }

    // Material auf der einen Haus-Textur. tint toent die
    // Graustufen-Regionen; glow = Emission aus demselben Atlas
    // (Fenster/Schild), dafuer tint weiss lassen.
    static Material HouseAtlasMaterial(Color tint, bool glow)
    {
        string key = "atlas|" +
            Mathf.RoundToInt(tint.r * 255f) + "," +
            Mathf.RoundToInt(tint.g * 255f) + "," +
            Mathf.RoundToInt(tint.b * 255f) + "|" + (glow ? "glow" : "plain");
        Material mat;
        if (HouseMaterials.TryGetValue(key, out mat) && mat != null) return mat;
        mat = DungeonCityVisuals.CreateMaterial(tint, glow);
        if (mat == null) return null;
        mat.name = "DungeonHouseOneTexture_" + key;
        Texture2D tex = HouseAtlas();
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        mat.mainTextureScale = Vector2.one;
        mat.mainTextureOffset = Vector2.zero;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        if (glow)
        {
            if (mat.HasProperty("_EmissionMap"))
                mat.SetTexture("_EmissionMap", tex);
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", new Color(1.15f, 1.15f, 1.15f));
            mat.EnableKeyword("_EMISSION");
        }
        HouseMaterials[key] = mat;
        return mat;
    }

    // UVs eines Primitivs auf eine Atlas-Region legen. tiling
    // wiederholt die Struktur INNERHALB der Region (fract),
    // kleiner Rand gegen Farbbluten aus Nachbarregionen.
    static void RemapUvToRegion(GameObject go, HouseRegion region, Vector2 tiling)
    {
        var filter = go.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return;
        Mesh mesh = Object.Instantiate(filter.sharedMesh);
        Vector2[] uv = mesh.uv;
        float cellU = 0.25f;
        float ox = (int)region % 4 * cellU;
        float oy = (int)region / 4 * cellU;
        float inset = 0.004f;
        for (int i = 0; i < uv.Length; i++)
        {
            float fx = uv[i].x * Mathf.Max(0.05f, tiling.x);
            float fy = uv[i].y * Mathf.Max(0.05f, tiling.y);
            fx -= Mathf.Floor(fx);
            fy -= Mathf.Floor(fy);
            uv[i] = new Vector2(
                ox + inset + fx * (cellU - inset * 2f),
                oy + inset + fy * (cellU - inset * 2f));
        }
        mesh.uv = uv;
        filter.sharedMesh = mesh;
    }

    static Material SurfaceMaterial(SurfaceKind kind, Color tint, Vector2 tiling)
    {
        // Eine Textur fuer alles: nur noch Toenung, kein eigenes
        // Textur-/Tiling-Material mehr pro Oberflaeche.
        return HouseAtlasMaterial(tint, false);
    }

    static GameObject PartAtlas(Transform parent, PrimitiveType type, string name,
        Vector3 pos, Vector3 scale, HouseRegion region, Color tint,
        bool keepCollider, Vector2 tiling, bool glow = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (!keepCollider) DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
        RemapUvToRegion(go, region, tiling);
        Material mat = HouseAtlasMaterial(tint, glow);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject PartSurface(Transform parent, PrimitiveType type, string name,
        Vector3 pos, Vector3 scale, SurfaceKind kind, Color tint, bool keepCollider,
        Vector2 tiling)
    {
        // SurfaceKind-Reihenfolge = erste fuenf Atlas-Regionen.
        return PartAtlas(parent, type, name, pos, scale,
            (HouseRegion)(int)kind, tint, keepCollider, tiling);
    }

    // Hausnummer als kleines Holzschild mit Messing-Zahl.
    static void HouseNumber(Transform parent, Vector3 pos, float rotY, int number, bool ruined)
    {
        if (number <= 0) return;
        var root = new GameObject("HouseNumber");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;
        root.transform.localRotation = Quaternion.Euler(0f, rotY, ruined ? 9f : 0f);
        Part(root.transform, PrimitiveType.Cube, "HouseNumberPlaque",
            Vector3.zero, new Vector3(0.42f, 0.34f, 0.06f),
            ruined ? new Color(0.12f, 0.09f, 0.06f) : new Color(0.22f, 0.14f, 0.08f), false);
        var textGo = new GameObject("HouseNumberText");
        textGo.transform.SetParent(root.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 0f, 0.045f);
        var text = textGo.AddComponent<TextMesh>();
        text.text = number.ToString();
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 64;
        text.characterSize = 0.035f;
        text.color = ruined ? new Color(0.35f, 0.30f, 0.18f)
                            : new Color(0.95f, 0.78f, 0.38f);
    }

    // Sanfter Schornsteinrauch (bewohnte Haeuser): wenige Partikel,
    // kein echtes Licht, keine Kollision.
    static void ChimneySmoke(Transform parent, Vector3 pos)
    {
        try
        {
            var go = new GameObject("ChimneySmoke");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.8f;
            main.startSpeed = 0.35f;
            main.startSize = 0.42f;
            main.maxParticles = 26;
            main.startColor = new Color(0.72f, 0.74f, 0.78f, 0.30f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.16f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0.16f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.55f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.05f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.9f)));
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.72f, 0.74f, 0.78f), 0f),
                    new GradientColorKey(new Color(0.60f, 0.63f, 0.68f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.30f, 0.18f),
                    new GradientAlphaKey(0f, 1f),
                });
            color.color = new ParticleSystem.MinMaxGradient(gradient);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Material mat = DungeonCityVisuals.CreateMaterial(
                new Color(0.72f, 0.74f, 0.78f, 0.30f), true);
            if (mat != null)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_SrcBlend"))
                    mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend"))
                    mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = 3050;
                renderer.sharedMaterial = mat;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
        }
        catch { }
    }

    // Zaunsegment mit Pfosten, zwei Latten und unsichtbarem
    // Blocker in Zaunhoehe (Spieler/Auto/Pfadfinder kommen nicht
    // durch, das Gartentor bleibt die Luecke). Segmente auf Wegen
    // oder im Fluss werden komplett weggelassen. Kaputt = Stummel
    // und schiefe Latten ohne unsichtbare Blockade.
    static void FenceSegment(Transform parent, Vector3 a, Vector3 b,
        bool ruined, System.Random rng)
    {
        Vector3 delta = b - a;
        delta.y = 0f;
        float len = delta.magnitude;
        if (len < 0.45f) return;
        int samples = Mathf.Max(2, Mathf.CeilToInt(len / 0.45f));
        for (int i = 0; i <= samples; i++)
        {
            Vector3 world = parent.TransformPoint(a + delta * (i / (float)samples));
            if (DungeonPaths.IsOnPath(world, 0.32f) || IsInRiver(world, 0.25f)) return;
        }
        Vector3 dir = delta / len;
        float rotY = -Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg;
        Color wood = ruined ? new Color(0.24f, 0.16f, 0.10f)
                            : new Color(0.42f, 0.29f, 0.17f);
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.05f) + 1);
        for (int i = 0; i < posts; i++)
        {
            if (ruined && i > 0 && i < posts - 1 && rng.NextDouble() < 0.35) continue;
            Vector3 p = a + delta * (i / (float)(posts - 1));
            float h = ruined ? 0.45f + (float)rng.NextDouble() * 0.35f : 0.82f;
            var post = PartSurface(parent, PrimitiveType.Cube, "GardenFencePost",
                p + new Vector3(0f, h * 0.5f, 0f), new Vector3(0.12f, h, 0.12f),
                SurfaceKind.Wood, wood, false, new Vector2(0.4f, 1f));
            if (ruined)
                post.transform.localRotation = Quaternion.Euler(
                    (float)rng.NextDouble() * 14f - 7f, rotY,
                    (float)rng.NextDouble() * 14f - 7f);
            else
                Part(parent, PrimitiveType.Cube, "GardenFenceCap",
                    p + new Vector3(0f, h + 0.045f, 0f),
                    new Vector3(0.18f, 0.09f, 0.18f),
                    new Color(0.30f, 0.20f, 0.12f), false);
        }
        foreach (float railY in new[] { 0.38f, 0.68f })
        {
            if (ruined && railY > 0.5f && rng.NextDouble() < 0.45) continue;
            var rail = PartSurface(parent, PrimitiveType.Cube, "GardenFenceRail",
                (a + b) * 0.5f + new Vector3(0f, railY, 0f),
                new Vector3(len, 0.09f, 0.07f),
                SurfaceKind.Wood, wood, false, new Vector2(len * 0.7f, 0.25f));
            rail.transform.localRotation = Quaternion.Euler(
                ruined ? (float)rng.NextDouble() * 8f - 4f : 0f, rotY,
                ruined ? (float)rng.NextDouble() * 10f - 5f : 0f);
        }
        if (!ruined)
        {
            var blocker = new GameObject("GardenFenceBlocker");
            blocker.transform.SetParent(parent, false);
            blocker.transform.localPosition = (a + b) * 0.5f + new Vector3(0f, 0.48f, 0f);
            blocker.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            var box = blocker.AddComponent<BoxCollider>();
            box.size = new Vector3(len, 0.95f, 0.16f);
        }
    }

    // Kleiner Vorgarten vor einer Hausfront: Zaun mit Torluecke,
    // Trittsteine zur Tuer, Blumenbeete, Laterne am Tor. center ist
    // die Mitte der Frontkante, front zeigt vom Haus weg. Laeuft in
    // Haus-lokalen Koordinaten (Code-Haeuser) oder Hallen-lokal
    // (Veridian, siehe DungeonAssetProps). Nichts auf Wegen/Fluss:
    // FenceSegment prueft jedes Segment, Beete/Steine liegen im
    // Garten und werden einzeln geprueft.
    public static void BuildFrontGarden(Transform parent, Vector3 center, Vector3 front,
        float halfWidth, float depth, float gateOffset, bool ruined, int number,
        System.Random rng)
    {
        front.y = 0f;
        if (front.sqrMagnitude < 0.01f) front = Vector3.forward;
        front.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, front);
        Vector3 frontLine = center + front * depth;
        Vector3 gate = frontLine + right * gateOffset;
        FenceSegment(parent, frontLine - right * halfWidth,
            gate - right * 0.95f, ruined, rng);
        FenceSegment(parent, gate + right * 0.95f,
            frontLine + right * halfWidth, ruined, rng);
        FenceSegment(parent, center - right * halfWidth,
            frontLine - right * halfWidth, ruined, rng);
        FenceSegment(parent, center + right * halfWidth,
            frontLine + right * halfWidth, ruined, rng);

        // Torpfosten + Laterne (emissiv, kein echtes Licht).
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 p = gate + right * (1.00f * side);
            Vector3 world = parent.TransformPoint(p);
            if (DungeonPaths.IsOnPath(world, 0.30f) || IsInRiver(world, 0.25f)) continue;
            PartSurface(parent, PrimitiveType.Cube, "GardenGatePost",
                p + new Vector3(0f, 0.52f, 0f), new Vector3(0.16f, 1.04f, 0.16f),
                SurfaceKind.Wood,
                ruined ? new Color(0.24f, 0.16f, 0.10f) : new Color(0.36f, 0.24f, 0.14f),
                true, new Vector2(0.4f, 1.2f));
            if (side > 0f)
            {
                Part(parent, PrimitiveType.Sphere, "GardenGateLantern",
                    p + new Vector3(0f, 1.18f, 0f), new Vector3(0.24f, 0.30f, 0.24f),
                    ruined ? new Color(0.10f, 0.10f, 0.10f)
                           : new Color(1f, 0.72f, 0.32f), false, !ruined);
                Part(parent, PrimitiveType.Cylinder, "GardenGateLanternCap",
                    p + new Vector3(0f, 1.38f, 0f), new Vector3(0.34f, 0.10f, 0.34f),
                    new Color(0.16f, 0.12f, 0.08f), false);
            }
        }
        if (number > 0)
        {
            Vector3 p = gate - right * 1.00f + front * 0.12f + new Vector3(0f, 0.78f, 0f);
            float rotY = Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg;
            HouseNumber(parent, p, rotY, number, ruined);
        }

        // Trittsteine vom Tor zur Tuer.
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = gate - front * (0.35f + i * (depth - 0.55f) / 2.4f)
                + right * (i % 2 == 0 ? -0.10f : 0.10f);
            Vector3 world = parent.TransformPoint(p);
            if (DungeonPaths.IsOnPath(world, 0.25f) || IsInRiver(world, 0.2f)) continue;
            var stone = PartSurface(parent, PrimitiveType.Cylinder, "GardenSteppingStone",
                p + new Vector3(0f, 0.035f, 0f), new Vector3(0.62f, 0.07f, 0.48f),
                SurfaceKind.Stone, new Color(0.52f, 0.50f, 0.46f), false,
                new Vector2(1f, 1f));
            stone.transform.localRotation = Quaternion.Euler(0f,
                Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg, 0f);
        }

        // Blumenbeete in den Gartenecken (Ruine: nur Bewuchs).
        Color[] petals =
        {
            new Color(0.82f, 0.38f, 0.28f), new Color(0.92f, 0.72f, 0.30f),
            new Color(0.78f, 0.74f, 0.60f), new Color(0.55f, 0.62f, 0.85f),
        };
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 bed = center + right * (side * (halfWidth - 0.85f))
                + front * (depth - 0.55f);
            Vector3 world = parent.TransformPoint(bed);
            if (DungeonPaths.IsOnPath(world, 0.55f) || IsInRiver(world, 0.4f)) continue;
            var soil = Part(parent, PrimitiveType.Cube, "GardenFlowerBed",
                bed + new Vector3(0f, 0.09f, 0f), new Vector3(1.35f, 0.18f, 0.72f),
                ruined ? new Color(0.10f, 0.09f, 0.07f) : new Color(0.20f, 0.13f, 0.08f),
                false);
            soil.transform.localRotation = Quaternion.Euler(0f,
                Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg, 0f);
            for (int i = 0; i < (ruined ? 3 : 7); i++)
            {
                Vector3 p = bed + right * ((float)rng.NextDouble() * 1.1f - 0.55f)
                    + front * ((float)rng.NextDouble() * 0.45f - 0.22f);
                Part(parent, PrimitiveType.Sphere, "GardenFlower",
                    p + new Vector3(0f, 0.30f, 0f),
                    new Vector3(0.20f, 0.18f, 0.20f),
                    ruined ? new Color(0.05f, 0.22f, 0.12f)
                           : petals[rng.Next(petals.Length)], false, !ruined);
            }
            if (ruined) GlowMushroomsAt(parent, bed, rng);
        }
    }

    // Dachgaube auf der Frontschraege: Waende, kleines Satteldach,
    // warmes Fenster. pos ist die Mitte der Gaubenfront.
    static void Dormer(Transform parent, Vector3 pos, HouseStyle style, bool ruined)
    {
        PartSurface(parent, PrimitiveType.Cube, "HouseDormer",
            pos + new Vector3(0f, 0.42f, -0.42f), new Vector3(1.05f, 0.95f, 0.95f),
            style.facadeKind, style.facade, false, new Vector2(1f, 1f));
        var roof = RoofPrism(parent, "HouseDormerRoof",
            pos + new Vector3(0f, 0.90f, -0.42f), 1.35f, 1.25f, 0.55f,
            style.roof, false, Darken(style.facade, 0.85f));
        roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        Part(parent, PrimitiveType.Cube, "HouseDormerWindowFrame",
            pos + new Vector3(0f, 0.45f, 0.08f), new Vector3(0.66f, 0.72f, 0.10f),
            style.trim, false);
        Part(parent, PrimitiveType.Cube, "HouseDormerWindow",
            pos + new Vector3(0f, 0.45f, 0.14f), new Vector3(0.50f, 0.56f, 0.08f),
            ruined ? new Color(0.03f, 0.03f, 0.04f) : new Color(0.95f, 0.72f, 0.35f),
            false, !ruined);
    }

    // Regenrinnen an beiden Traufen + Fallrohre an den Ecken.
    static void Gutters(Transform parent, float w, float d, float y, bool ruined)
    {
        Color metal = ruined ? new Color(0.14f, 0.13f, 0.12f)
                             : new Color(0.28f, 0.27f, 0.26f);
        foreach (float side in new[] { -1f, 1f })
        {
            var gutter = Part(parent, PrimitiveType.Cylinder, "HouseGutter",
                new Vector3(0f, y, side * (d * 0.5f + 0.42f)),
                new Vector3(0.13f, w + 0.75f, 0.13f), metal, false);
            gutter.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            foreach (float end in new[] { -1f, 1f })
            {
                if (ruined && end > 0f && side > 0f) continue;
                Part(parent, PrimitiveType.Cylinder, "HouseDownspout",
                    new Vector3(end * (w * 0.5f - 0.18f), y * 0.5f,
                        side * (d * 0.5f + 0.34f)),
                    new Vector3(0.10f, y, 0.10f), metal, false);
            }
        }
    }

    // Turm/Hochhaus am Rand. Hausdesign-Pass: gleiche Stilfamilie
    // wie die Haeuser (Putz/Stein/Holz, Schindel-Dachkante, warme
    // Fenster, Tuer mit Vordach/Laterne/Hausnummer, Pflanzkaesten),
    // Front zeigt in die Halle (Nord = Sueden, West = Osten,
    // Ost = Westen). Kaputt (Ost): abgebrochen, schiefes
    // Obergeschoss, dunkle Fenster, Brandflecken, Trümmer,
    // Ranken und Leuchtpilze – gleiche Bauart, nur zerstört.
    static void Tower(Transform parent, Vector3 pos, float height, Color neon, bool ruined = false)
    {
        var rng = new System.Random(pos.GetHashCode() + (int)(height * 100f));
        int variant = Mathf.Abs((int)(pos.x * 2f + pos.z)) % 6;
        HouseStyle style = StyleFor(variant, ruined);
        var t = new GameObject(ruined ? "RuinedTower" : "HighRise");
        t.transform.SetParent(parent, false);
        t.transform.position = pos;
        float rotY = pos.z < 48f ? (pos.x < 20f ? -90f : pos.x > 40f ? 90f : 0f) : 0f;
        t.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        Transform tr = t.transform;
        // Häuser größer + dichter (Janis, 20:10): Grundfläche
        // 5,0 -> 5,6 m (Lücke zwischen Türmen 4,0 -> 3,4 m, enge
        // Gassen statt leerer Fläche), Höhe x1,28 (10-14 m,
        // 3-4 Stockwerke lesbar). Türen/Fenster bleiben im
        // Spieler-Maßstab (Tür 1,96 m, Fenster ab 2,8 m).
        float w = 5.6f, d = 5.6f;
        height *= 1.28f;
        if (ruined) height *= 0.62f;
        // Fassade in Haus-Stil statt Atlas-Blatt mit Schrift.
        PartSurface(tr, PrimitiveType.Cube, "TowerBase",
            new Vector3(0, height * 0.5f, 0), new Vector3(w, height, d),
            style.facadeKind, style.facade, true,
            new Vector2(2.2f, Mathf.Max(1.5f, height * 0.42f)));
        // Steinsockel + Erdgeschoss-Band + Eckleisten.
        PartSurface(tr, PrimitiveType.Cube, "TowerGround",
            new Vector3(0, 0.55f, 0), new Vector3(w + 0.16f, 1.1f, d + 0.16f),
            SurfaceKind.Stone, Darken(style.facade, 0.72f), false,
            new Vector2(2.4f, 0.7f));
        foreach (float sx in new[] { -1f, 1f })
            Part(tr, PrimitiveType.Cube, "TowerCornerTrim",
                new Vector3(sx * w * 0.5f, height * 0.5f, -d * 0.5f),
                new Vector3(0.24f, height, 0.24f), style.trim, false);
        Part(tr, PrimitiveType.Cube, "TowerFloorBand",
            new Vector3(0, Mathf.Min(3.1f, height - 0.4f), -d * 0.5f - 0.05f),
            new Vector3(w + 0.12f, 0.20f, 0.14f), style.trim, false);
        // Tuer an der Front (-z lokal): Rahmen, Blatt mit Paneelen,
        // Stufe, Vordach mit Stuetzen, Laterne, Hausnummer.
        Part(tr, PrimitiveType.Cube, "TowerDoorFrame",
            new Vector3(0.8f, 1.02f, -d * 0.5f - 0.06f),
            new Vector3(1.18f, 2.10f, 0.14f), style.trim, false);
        var door = PartSurface(tr, PrimitiveType.Cube, "TowerDoor",
            new Vector3(0.8f, 0.98f, -d * 0.5f - 0.14f),
            new Vector3(0.98f, 1.96f, 0.10f),
            SurfaceKind.Wood, style.door, true, new Vector2(0.8f, 1.6f));
        RemapUvToRegion(door, HouseRegion.Door, new Vector2(1f, 1f));
        if (ruined) door.transform.localRotation = Quaternion.Euler(0f, 0f, 6f);
        Part(tr, PrimitiveType.Sphere, "TowerDoorKnob",
            new Vector3(0.48f, 0.98f, -d * 0.5f - 0.24f),
            new Vector3(0.11f, 0.11f, 0.11f),
            new Color(0.75f, 0.62f, 0.25f), false, !ruined);
        PartSurface(tr, PrimitiveType.Cube, "TowerDoorStep",
            new Vector3(0.8f, 0.09f, -d * 0.5f - 0.48f),
            new Vector3(1.45f, 0.18f, 0.78f),
            SurfaceKind.Stone, new Color(0.52f, 0.50f, 0.46f), false,
            new Vector2(1.2f, 0.5f));
        var awning = PartSurface(tr, PrimitiveType.Cube, "TowerAwning",
            new Vector3(0.8f, 2.28f, -d * 0.5f - 0.48f),
            new Vector3(1.85f, 0.10f, 1.0f),
            SurfaceKind.Shingle, style.roof, false, new Vector2(1.6f, 0.8f));
        awning.transform.localRotation = Quaternion.Euler(ruined ? -24f : -16f, 0f, ruined ? 9f : 0f);
        foreach (float sx in new[] { -0.78f, 0.78f })
            Part(tr, PrimitiveType.Cylinder, "TowerAwningPost",
                new Vector3(0.8f + sx, 1.02f, -d * 0.5f - 0.86f),
                new Vector3(0.09f, 2.04f, 0.09f),
                new Color(0.24f, 0.16f, 0.10f), false);
        Part(tr, PrimitiveType.Sphere, "TowerLantern",
            new Vector3(1.72f, 2.02f, -d * 0.5f - 0.34f),
            new Vector3(0.26f, 0.32f, 0.26f),
            ruined ? new Color(0.10f, 0.10f, 0.10f) : new Color(1f, 0.72f, 0.32f),
            false, !ruined);
        HouseNumber(tr, new Vector3(-0.05f, 1.72f, -d * 0.5f - 0.16f),
            180f, 1 + Mathf.Abs((int)(pos.x * 3f + pos.z)) % 24, ruined);
        // Pflanzkaesten vor der Front (Ruine: nur Bewuchs).
        foreach (float px in new[] { -1.65f, 1.95f })
        {
            PartSurface(tr, PrimitiveType.Cube, "TowerPlanter",
                new Vector3(px, 0.24f, -d * 0.5f - 0.48f),
                new Vector3(1.15f, 0.48f, 0.62f),
                SurfaceKind.Wood, Darken(style.door, 0.8f), true,
                new Vector2(1f, 0.5f));
            for (int i = 0; i < 4; i++)
                Part(tr, PrimitiveType.Sphere, "TowerPlanterFlower",
                    new Vector3(px - 0.42f + i * 0.28f, 0.58f, -d * 0.5f - 0.48f),
                    new Vector3(0.20f, 0.18f, 0.20f),
                    ruined ? new Color(0.05f, 0.22f, 0.12f)
                        : i % 2 == 0 ? new Color(0.82f, 0.38f, 0.28f)
                                     : new Color(0.92f, 0.72f, 0.30f),
                    false, !ruined);
        }
        Windows(tr, w, d, height, rng, 2.8f, ruined, -1f);
        if (!ruined)
        {
            // Schindel-Dachkante + Obergeschoss + Dachdetails.
            PartSurface(tr, PrimitiveType.Cube, "TowerRoofEdge",
                new Vector3(0, height + 0.18f, 0),
                new Vector3(w + 0.42f, 0.36f, d + 0.42f),
                SurfaceKind.Shingle, style.roof, false, new Vector2(3f, 3f));
            PartSurface(tr, PrimitiveType.Cube, "TowerTopFloor",
                new Vector3(0, height + 1f, 0),
                new Vector3(w * 0.7f, 2f, d * 0.7f),
                style.facadeKind, Darken(style.facade, 0.92f), false,
                new Vector2(1.8f, 1f));
            PartSurface(tr, PrimitiveType.Cube, "TowerTopRoof",
                new Vector3(0, height + 2.08f, 0),
                new Vector3(w * 0.78f, 0.18f, d * 0.78f),
                SurfaceKind.Shingle, style.roof, false, new Vector2(2.4f, 2.4f));
            Part(tr, PrimitiveType.Cube, "TowerAC", new Vector3(-1.4f, height + 0.55f, 1f), new Vector3(1f, 0.7f, 0.8f), new Color(0.45f, 0.45f, 0.42f), false);
            Part(tr, PrimitiveType.Cylinder, "TowerTank", new Vector3(1.3f, height + 0.95f, -1f), new Vector3(1f, 1.6f, 1f), new Color(0.38f, 0.30f, 0.24f), false);
            Part(tr, PrimitiveType.Cylinder, "TowerAntenna", new Vector3(0.5f, height + 2.7f, 1.2f), new Vector3(0.12f, 2.2f, 0.12f), new Color(0.1f, 0.1f, 0.12f), false);
            Part(tr, PrimitiveType.Sphere, "TowerAntennaLight",
                new Vector3(0.5f, height + 3.85f, 1.2f),
                new Vector3(0.18f, 0.18f, 0.18f), neon, false, true);
        }
        else
        {
            var stub = PartSurface(tr, PrimitiveType.Cube, "TowerBrokenTop",
                new Vector3(-0.7f, height + 0.55f, 0.4f),
                new Vector3(w * 0.72f, 1.5f, d * 0.72f),
                style.facadeKind, Darken(style.facade, 0.85f), false,
                new Vector2(1.8f, 0.8f));
            stub.transform.localRotation = Quaternion.Euler(3f, 0f, -5f);
            var slab = PartSurface(tr, PrimitiveType.Cube, "TowerFallenRoof",
                new Vector3(1.6f, height - 0.4f, -1.2f),
                new Vector3(2.6f, 0.22f, 2.2f),
                SurfaceKind.Shingle, style.roof, false, new Vector2(2f, 1.6f));
            slab.transform.localRotation = Quaternion.Euler(24f, 12f, -16f);
            for (int i = 0; i < 3; i++)
                Part(tr, PrimitiveType.Cube, "TowerScorch",
                    new Vector3(-1.6f + i * 1.5f, 1.4f + i * 1.3f, -d * 0.5f - 0.04f),
                    new Vector3(1.1f, 1.7f, 0.06f), new Color(0.03f, 0.03f, 0.03f), false);
            var crack = Part(tr, PrimitiveType.Cube, "TowerCrack",
                new Vector3(1.9f, height * 0.55f, -d * 0.5f - 0.05f),
                new Vector3(0.09f, height * 0.65f, 0.06f),
                new Color(0.02f, 0.02f, 0.02f), false);
            crack.transform.localRotation = Quaternion.Euler(0f, 0f, 13f);
            RubblePile(tr, new Vector3(0f, 0f, -d * 0.5f - 1.25f), 2.4f, rng);
            Vines(tr, new Vector3(w * 0.5f + 0.06f, 0f, -1f), height * 0.75f, rng);
            GlowMushroomsAt(tr, new Vector3(-w * 0.5f - 0.5f, 0f, -1f), rng);
        }
        // Neon-Schild mit Holzrahmen an der Front (Returnal-Akzent,
        // aber Teil des Hausstils statt Fremdkoerper).
        var signRoot = new GameObject("TowerSign");
        signRoot.transform.SetParent(tr, false);
        signRoot.transform.localPosition = new Vector3(-1.65f, height * 0.58f, -d * 0.5f - 0.16f);
        if (ruined) signRoot.transform.localRotation = Quaternion.Euler(0f, 0f, 11f);
        Part(signRoot.transform, PrimitiveType.Cube, "NeonSignFrame",
            Vector3.zero, new Vector3(1.02f, 2.05f, 0.10f),
            new Color(0.16f, 0.11f, 0.07f), false);
        var neonPanel = Part(signRoot.transform, PrimitiveType.Cube, "NeonSign",
            new Vector3(0f, 0f, -0.07f), new Vector3(0.82f, 1.82f, 0.08f),
            ruined ? Darken(neon, 0.25f) : neon, false, !ruined);
        // Neon flackert dezent wie im Trailer (nur Emission,
        // kein echtes Licht – Performance).
        if (!ruined) neonPanel.AddComponent<NeonFlicker>();
        for (int i = 0; i < 3; i++)
            Part(signRoot.transform, PrimitiveType.Cube, "NeonSignBar",
                new Vector3(0f, 0.55f - i * 0.55f, -0.13f),
                new Vector3(0.52f - i * 0.10f, 0.10f, 0.05f),
                ruined ? new Color(0.08f, 0.08f, 0.08f) : new Color(1f, 0.92f, 0.72f),
                false, !ruined);
        HousePolish(tr, w, d, height, -1f, ruined, neon);
    }

    // Kleines Haus an der Südkante (und in der Höhle).
    // Hausdesign-Pass: Stilfamilie wie Veridian (Stein/Holz/Putz,
    // Schindeldach mit Gaube und Rinnen, Fensterlaeden +
    // Blumenkaesten, Tuer mit Hausnummer, Vorgarten mit Zaun).
    // Kaputt: gleiche Bauart, nur eingestuerzt/angebrannt, kaputter
    // Zaun, Trümmer, Ranken, Leuchtpilze.
    // rotY < 0 = Zufalls-Drehung (Höhle, kein Garten), sonst feste Front.
    static void MidRise(Transform parent, Vector3 pos, float height, System.Random rng,
        bool ruined = false, float rotY = -1f)
    {
        var b = new GameObject(ruined ? "RuinedBlockHouse" : "CityBlockHouse");
        b.transform.SetParent(parent, false);
        b.transform.position = pos;
        b.transform.rotation = Quaternion.Euler(0, rotY < 0f ? (float)rng.NextDouble() * 90f : rotY, 0);
        Transform tr = b.transform;
        // Häuser größer + dichter (Janis, 20:10): Straßen-Häuser
        // 4,5x4,0 -> 5,6x4,9 m, Höhe x1,5 (6,0-8,3 m = 2-3
        // Stockwerke). Süd-Reihe liest sich als geschlossene
        // Häuserzeile mit engen Gassen. Tür bleibt 2,0 m,
        // Fensterreihen bei 2,4 / 5,15 / 7,9 m. Höhle (rotY<0)
        // behält das alte Maß, dort ist kein Platz für mehr.
        bool streetHouse = rotY >= 0f;
        float w = streetHouse ? 5.6f : 4.5f;
        float d = streetHouse ? 4.9f : 4f;
        if (streetHouse) height *= 1.5f;
        int variant = Mathf.Abs((int)(pos.x / 3f + pos.z)) % 6;
        HouseStyle style = StyleFor(variant, ruined);
        int number = pos.x < 12f ? 3 : pos.x < 24f ? 5 : pos.x < 40f ? 8 : 11;
        PartSurface(tr, PrimitiveType.Cube, "BlockFoundation",
            new Vector3(0, 0.22f, 0), new Vector3(w + 0.38f, 0.44f, d + 0.38f),
            SurfaceKind.Stone, new Color(0.50f, 0.48f, 0.44f), false,
            new Vector2(2.4f, 0.5f));
        PartSurface(tr, PrimitiveType.Cube, "BlockBase",
            new Vector3(0, height * 0.5f, 0), new Vector3(w, height, d),
            style.facadeKind, style.facade, true,
            new Vector2(2f, Mathf.Max(1.4f, height * 0.45f)));
        PartSurface(tr, PrimitiveType.Cube, "BlockGround",
            new Vector3(0, 0.55f, 0), new Vector3(w + 0.10f, 1.1f, d + 0.10f),
            SurfaceKind.Stone, Darken(style.facade, 0.74f), false,
            new Vector2(2.2f, 0.7f));
        foreach (float sx in new[] { -1f, 1f })
            Part(tr, PrimitiveType.Cube, "BlockCornerTrim",
                new Vector3(sx * w * 0.5f, height * 0.5f, d * 0.5f),
                new Vector3(0.22f, height, 0.22f), style.trim, false);
        Part(tr, PrimitiveType.Cube, "BlockEaveBeam",
            new Vector3(0, height - 0.12f, d * 0.5f + 0.08f),
            new Vector3(w + 0.18f, 0.22f, 0.16f),
            new Color(0.24f, 0.16f, 0.10f), false);
        HouseDoor(tr, new Vector3(-0.8f, 0f, d * 0.5f), ruined, style, number);
        Windows(tr, w, d, height, rng, 2.4f, ruined, 1f, 2.75f, true, style.shutter);
        if (!ruined)
        {
            RoofPrism(tr, "BlockRoof", new Vector3(0f, height, 0f),
                w + 0.85f, d + 0.85f, 1.78f, style.roof, false,
                Darken(style.facade, 0.88f));
            Part(tr, PrimitiveType.Cube, "BlockRidge",
                new Vector3(0f, height + 1.81f, 0f),
                new Vector3(w + 0.85f, 0.15f, 0.32f), Darken(style.roof, 0.72f), false);
            Gutters(tr, w, d, height - 0.04f, false);
            if (height > 4.35f)
                Dormer(tr, new Vector3(0.85f, height + 0.18f, d * 0.30f), style, false);
            PartSurface(tr, PrimitiveType.Cube, "BlockChimney",
                new Vector3(1.3f, height + 1.45f, -0.5f),
                new Vector3(0.55f, 1.7f, 0.55f),
                SurfaceKind.Brick, new Color(0.58f, 0.34f, 0.25f), false,
                new Vector2(0.8f, 1.4f));
            Part(tr, PrimitiveType.Cube, "BlockChimneyCap",
                new Vector3(1.3f, height + 2.35f, -0.5f),
                new Vector3(0.75f, 0.16f, 0.75f), new Color(0.30f, 0.29f, 0.28f), false);
            ChimneySmoke(tr, new Vector3(1.3f, height + 2.48f, -0.5f));
        }
        else
        {
            var slope = PartSurface(tr, PrimitiveType.Cube, "BlockBrokenRoof",
                new Vector3(-0.4f, height + 0.45f, -0.7f),
                new Vector3(w + 0.5f, 0.16f, 2.6f),
                SurfaceKind.Shingle, style.roof, false, new Vector2(2.6f, 1.4f));
            slope.transform.localRotation = Quaternion.Euler(-26f, 0f, 6f);
            var fallen = PartSurface(tr, PrimitiveType.Cube, "BlockFallenRoof",
                new Vector3(0.9f, 0.55f, d * 0.5f + 1.15f),
                new Vector3(2.8f, 0.16f, 2.0f),
                SurfaceKind.Shingle, style.roof, true, new Vector2(1.8f, 1.2f));
            fallen.transform.localRotation = Quaternion.Euler(28f, -14f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var beam = Part(tr, PrimitiveType.Cylinder, "BlockBrokenBeam",
                    new Vector3(-1.4f + i * 1.3f, height + 0.35f, 0.5f),
                    new Vector3(0.14f, 1.7f, 0.14f), new Color(0.25f, 0.16f, 0.08f), false);
                beam.transform.localRotation = Quaternion.Euler(38f + i * 9f, 0f, -8f + i * 7f);
            }
            for (int i = 0; i < 2; i++)
                Part(tr, PrimitiveType.Cube, "BlockScorch",
                    new Vector3(-1.2f + i * 2.3f, 1.5f + i * 0.8f, d * 0.5f + 0.05f),
                    new Vector3(1.15f, 1.55f, 0.06f), new Color(0.03f, 0.03f, 0.03f), false);
            var chimney = PartSurface(tr, PrimitiveType.Cube, "BlockBrokenChimney",
                new Vector3(1.3f, height + 0.55f, -0.5f),
                new Vector3(0.55f, 1.1f, 0.55f),
                SurfaceKind.Brick, new Color(0.34f, 0.20f, 0.15f), false,
                new Vector2(0.8f, 1f));
            chimney.transform.localRotation = Quaternion.Euler(0f, 0f, 7f);
            RubblePile(tr, new Vector3(-0.6f, 0f, d * 0.5f + 0.95f), 2.0f, rng);
            Vines(tr, new Vector3(w * 0.5f + 0.06f, 0f, 0.6f), height * 0.8f, rng);
            GlowMushroomsAt(tr, new Vector3(w * 0.5f + 0.55f, 0f, -1.2f), rng);
        }
        // Haengeschild an der Front: Holztafel + warmes Neon-Zeichen.
        var signRoot = new GameObject("HouseSign");
        signRoot.transform.SetParent(tr, false);
        signRoot.transform.localPosition = new Vector3(1.95f, 2.75f, d * 0.5f + 0.42f);
        // Hängeschild schaukelt im Wind (Animationen, 20:10).
        if (!ruined)
        {
            var sway = signRoot.AddComponent<WindSway>();
            sway.amplitude = 3.2f;
            sway.phase = pos.x * 1.7f + pos.z;
        }
        if (ruined) signRoot.transform.localRotation = Quaternion.Euler(0f, 0f, -13f);
        Part(signRoot.transform, PrimitiveType.Cylinder, "HouseSignBracket",
            new Vector3(0f, 0.48f, -0.22f), new Vector3(0.07f, 0.55f, 0.07f),
            new Color(0.16f, 0.12f, 0.08f), false)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        PartSurface(signRoot.transform, PrimitiveType.Cube, "HouseSignBoard",
            Vector3.zero, new Vector3(0.78f, 0.78f, 0.09f),
            SurfaceKind.Wood, Darken(style.door, 0.85f), false,
            new Vector2(0.8f, 0.8f));
        var signGlow = Part(signRoot.transform, PrimitiveType.Cube, "HouseSignGlow",
            new Vector3(0f, 0.08f, 0.07f), new Vector3(0.46f, 0.12f, 0.05f),
            style.sign, false, !ruined);
        if (!ruined) signGlow.AddComponent<NeonFlicker>();
        Part(signRoot.transform, PrimitiveType.Cube, "HouseSignGlow",
            new Vector3(0f, -0.18f, 0.07f), new Vector3(0.30f, 0.10f, 0.05f),
            style.sign, false, !ruined);
        // Vorgarten nur an der festen Suedfront (nicht in der Hoehle).
        if (rotY == 0f)
            BuildFrontGarden(tr, new Vector3(0f, 0f, d * 0.5f + 0.22f),
                Vector3.forward, w * 0.5f + 0.30f, 1.75f, -0.8f,
                ruined, 0, rng);
        HousePolish(tr, w, d, height, 1f, ruined, style.sign);
    }

    // Tür an einer Frontwand (lokal +z = aussen): Rahmen, Blatt
    // mit Paneelen und Griff, Stufe, Fussmatte, schräges
    // Schindel-Vordach, Laterne und Hausnummer daneben.
    // Kaputt: Blatt hängt schief, Laterne dunkel.
    static void HouseDoor(Transform tr, Vector3 basePos, bool ruined,
        HouseStyle style, int number = 0)
    {
        Color woodDark = new Color(0.24f, 0.16f, 0.10f);
        Part(tr, PrimitiveType.Cube, "HouseDoorFrame",
            basePos + new Vector3(0f, 1.05f, 0.05f),
            new Vector3(1.18f, 2.16f, 0.14f), style.trim, false);
        var leaf = PartSurface(tr, PrimitiveType.Cube, "HouseDoorLeaf",
            basePos + new Vector3(0f, 1.0f, 0.14f),
            new Vector3(0.96f, 2.0f, 0.10f),
            SurfaceKind.Wood, style.door, true, new Vector2(0.8f, 1.7f));
        RemapUvToRegion(leaf, HouseRegion.Door, new Vector2(1f, 1f));
        if (ruined) leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 7f);
        foreach (float py in new[] { 0.55f, 1.42f })
            Part(tr, PrimitiveType.Cube, "HouseDoorPanel",
                basePos + new Vector3(0f, py, 0.21f),
                new Vector3(0.62f, 0.62f, 0.05f), Darken(style.door, 0.78f), false);
        Part(tr, PrimitiveType.Cube, "HouseDoorMailSlot",
            basePos + new Vector3(0f, 0.92f, 0.22f),
            new Vector3(0.42f, 0.09f, 0.05f),
            new Color(0.75f, 0.62f, 0.25f), false, !ruined);
        Part(tr, PrimitiveType.Sphere, "HouseDoorKnob",
            basePos + new Vector3(0.34f, 1.0f, 0.24f),
            new Vector3(0.11f, 0.11f, 0.11f),
            new Color(0.75f, 0.62f, 0.25f), false, !ruined);
        PartSurface(tr, PrimitiveType.Cube, "HouseDoorStep",
            basePos + new Vector3(0f, 0.09f, 0.46f),
            new Vector3(1.45f, 0.18f, 0.78f),
            SurfaceKind.Stone, new Color(0.52f, 0.50f, 0.46f), false,
            new Vector2(1.2f, 0.5f));
        Part(tr, PrimitiveType.Cube, "HouseDoorMat",
            basePos + new Vector3(0f, 0.205f, 0.48f),
            new Vector3(0.95f, 0.035f, 0.55f),
            ruined ? new Color(0.12f, 0.10f, 0.08f) : new Color(0.38f, 0.24f, 0.14f),
            false);
        var awning = PartSurface(tr, PrimitiveType.Cube, "HouseDoorAwning",
            basePos + new Vector3(0f, 2.34f, 0.42f),
            new Vector3(1.75f, 0.10f, 1.0f),
            SurfaceKind.Shingle, style.roof, false, new Vector2(1.5f, 0.8f));
        awning.transform.localRotation = Quaternion.Euler(ruined ? 30f : 16f, 0f, ruined ? 8f : 0f);
        foreach (float sx in new[] { -0.76f, 0.76f })
            Part(tr, PrimitiveType.Cylinder, "HouseAwningPost",
                basePos + new Vector3(sx, 1.05f, 0.78f),
                new Vector3(0.08f, 2.1f, 0.08f), woodDark, false);
        Part(tr, PrimitiveType.Cube, "HouseLanternArm",
            basePos + new Vector3(0.88f, 2.25f, 0.20f),
            new Vector3(0.07f, 0.07f, 0.44f), woodDark, false);
        Part(tr, PrimitiveType.Cube, "HouseLanternCage",
            basePos + new Vector3(0.88f, 2.04f, 0.42f),
            new Vector3(0.30f, 0.38f, 0.30f),
            new Color(0.14f, 0.11f, 0.08f), false);
        Part(tr, PrimitiveType.Sphere, "HouseLantern",
            basePos + new Vector3(0.88f, 2.04f, 0.42f),
            new Vector3(0.22f, 0.28f, 0.22f),
            ruined ? new Color(0.10f, 0.10f, 0.10f) : new Color(1f, 0.72f, 0.32f),
            false, !ruined);
        HouseNumber(tr, basePos + new Vector3(-0.88f, 1.78f, 0.16f),
            0f, number, ruined);
    }

    // Satteldach als Prisma (First entlang x): Schindel-Schraegen
    // plus Holz-Giebel als zweites Submesh, damit das Haus von
    // oben und von unten sofort als Haus liest.
    static Vector2 AtlasUv(HouseRegion region, float fx, float fy)
    {
        float cellU = 0.25f, inset = 0.004f;
        fx -= Mathf.Floor(fx);
        fy -= Mathf.Floor(fy);
        return new Vector2(
            (int)region % 4 * cellU + inset + fx * (cellU - inset * 2f),
            (int)region / 4 * cellU + inset + fy * (cellU - inset * 2f));
    }

    static GameObject RoofPrism(Transform parent, string name, Vector3 pos,
        float w, float d, float h, Color color, bool keepCollider)
    {
        return RoofPrism(parent, name, pos, w, d, h, color, keepCollider,
            Darken(color, 0.85f));
    }

    static GameObject RoofPrism(Transform parent, string name, Vector3 pos,
        float w, float d, float h, Color color, bool keepCollider, Color gableColor)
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
            // Giebel/Unterseite mit eigenen Verts (Holz-Region).
            new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd),
            new Vector3(hw, 0f, hd), new Vector3(-hw, 0f, hd),
            new Vector3(-hw, h, 0f), new Vector3(hw, h, 0f),
        };
        var mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = verts;
        // UVs direkt in den einen Haus-Atlas: Schraegen zeigen auf
        // die Schindel-Region (3), Giebel auf Holz (2). Wiederholung
        // ueber fract-artige Skalierung innerhalb der Region.
        mesh.uv = new[]
        {
            AtlasUv(HouseRegion.Shingle, 0f, 0f),
            AtlasUv(HouseRegion.Shingle, w * 0.55f, 0f),
            AtlasUv(HouseRegion.Shingle, w * 0.55f, d * 0.55f),
            AtlasUv(HouseRegion.Shingle, 0f, d * 0.55f),
            AtlasUv(HouseRegion.Shingle, 0f, d * 0.28f),
            AtlasUv(HouseRegion.Shingle, w * 0.55f, d * 0.28f),
            AtlasUv(HouseRegion.Wood, 0f, 0f),
            AtlasUv(HouseRegion.Wood, w * 0.4f, 0f),
            AtlasUv(HouseRegion.Wood, w * 0.4f, d * 0.4f),
            AtlasUv(HouseRegion.Wood, 0f, d * 0.4f),
            AtlasUv(HouseRegion.Wood, 0f, d * 0.2f),
            AtlasUv(HouseRegion.Wood, w * 0.4f, d * 0.2f),
        };
        mesh.subMeshCount = 2;
        mesh.SetTriangles(new[]
        {
            0, 5, 1, 0, 4, 5,   // Rückschräge
            3, 2, 5, 3, 5, 4,   // Frontschräge
        }, 0);
        mesh.SetTriangles(new[]
        {
            6, 9, 10,           // Giebel links
            7, 11, 8,           // Giebel rechts
            6, 7, 8, 6, 8, 9,   // Unterseite
        }, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        // Beide Dach-Materialien teilen sich die eine Haus-Textur,
        // nur die Toenung unterscheidet Schindeln und Giebel.
        Material shingle = HouseAtlasMaterial(color, false);
        Material gable = HouseAtlasMaterial(gableColor, false);
        if (shingle != null && gable != null)
            renderer.sharedMaterials = new[] { shingle, gable };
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

    // Fenster pro Etage: Front + Ostseite. Warm bernstein =
    // bewohnt, selten kuehles Teal als Returnal-Akzent. Kaputt:
    // fast alle dunkel/gebrochen. houseStyle = Fensterlaeden,
    // Blumenkasten und Fensterbank wie bei den Veridian-Haeusern.
    static void Windows(Transform tr, float w, float d, float height, System.Random rng,
        float floorH, bool ruined = false, float frontSign = 1f, float startY = 2f,
        bool houseStyle = false, Color shutter = default)
    {
        for (float y = startY; y < height - 0.3f; y += floorH)
        {
            for (int i = -1; i <= 1; i++)
                Window(tr, new Vector3(i * 1.3f, y, frontSign * (d * 0.5f + 0.06f)),
                    new Vector3(0.7f, 0.9f, 0.12f), rng, ruined, houseStyle, shutter);
            for (int i = 0; i < 2; i++)
                Window(tr, new Vector3(w * 0.5f + 0.06f, y, -d * 0.25f + i * d * 0.5f),
                    new Vector3(0.12f, 0.9f, 0.7f), rng, ruined, false, shutter);
        }
    }

    static void Window(Transform tr, Vector3 pos, Vector3 scale, System.Random rng,
        bool ruined = false, bool houseStyle = false, Color shutter = default)
    {
        double r = rng.NextDouble();
        Color c;
        bool lit;
        if (ruined)
        {
            lit = r >= 0.94;
            c = lit ? new Color(0.08f, 0.42f, 0.46f) : new Color(0.03f, 0.03f, 0.04f);
        }
        else
        {
            c = r < 0.68 ? new Color(0.95f, 0.72f, 0.35f)
                : r < 0.90 ? new Color(0.08f, 0.10f, 0.14f)
                           : new Color(0.10f, 0.46f, 0.48f);
            lit = r < 0.68 || r >= 0.90;
        }
        bool front = scale.z < scale.x;
        Vector3 frameScale = front
            ? new Vector3(scale.x + 0.18f, scale.y + 0.18f, 0.09f)
            : new Vector3(0.09f, scale.y + 0.18f, scale.z + 0.18f);
        Vector3 framePos = front
            ? new Vector3(pos.x, pos.y, pos.z - 0.03f * Mathf.Sign(pos.z))
            : new Vector3(pos.x - 0.03f * Mathf.Sign(pos.x), pos.y, pos.z);
        PartAtlas(tr, PrimitiveType.Cube, "WindowFrame", framePos, frameScale,
            HouseRegion.Trim, new Color(0.72f, 0.66f, 0.54f), false,
            new Vector2(1f, 1f));
        // Glas aus derselben einen Textur: warm/dunkel/teal-Region,
        // leuchtend ueber Emission desselben Atlas.
        HouseRegion glass = !lit ? HouseRegion.WindowDark
            : (c.b > 0.6f && c.r < 0.4f) ? HouseRegion.WindowTeal
            : HouseRegion.WindowWarm;
        PartAtlas(tr, PrimitiveType.Cube, "Window", pos, scale,
            glass, Color.white, false, new Vector2(1f, 1f), lit);
        // Fensterbank immer, Laeden/Blumen nur im Haus-Stil.
        Vector3 sillPos = pos + new Vector3(0f, -scale.y * 0.5f - 0.10f, 0f);
        PartAtlas(tr, PrimitiveType.Cube, "WindowSill", sillPos,
            front ? new Vector3(scale.x + 0.30f, 0.11f, 0.30f)
                  : new Vector3(0.30f, 0.11f, scale.z + 0.30f),
            HouseRegion.Foundation, new Color(0.85f, 0.82f, 0.76f), false,
            new Vector2(1f, 0.4f));
        if (houseStyle && front)
        {
            Color shutterColor = shutter.a > 0.01f
                ? shutter : new Color(0.10f, 0.30f, 0.22f);
            foreach (float side in new[] { -1f, 1f })
            {
                if (ruined && side > 0f && rng.NextDouble() < 0.5) continue;
                var panel = PartSurface(tr, PrimitiveType.Cube, "WindowShutter",
                    pos + new Vector3(side * (scale.x * 0.5f + 0.24f), 0f,
                        -0.02f * Mathf.Sign(pos.z)),
                    new Vector3(0.34f, scale.y + 0.08f, 0.07f),
                    SurfaceKind.Wood, shutterColor, false, new Vector2(1f, 1f));
                RemapUvToRegion(panel, HouseRegion.Shutter, new Vector2(1f, 1f));
                if (ruined)
                    panel.transform.localRotation = Quaternion.Euler(0f, 0f, side * 10f);
            }
            if (!ruined)
            {
                PartSurface(tr, PrimitiveType.Cube, "WindowFlowerBox",
                    pos + new Vector3(0f, -scale.y * 0.5f - 0.24f,
                        0.16f * Mathf.Sign(pos.z)),
                    new Vector3(scale.x + 0.22f, 0.20f, 0.28f),
                    SurfaceKind.Wood, new Color(0.34f, 0.22f, 0.13f), false,
                    new Vector2(0.9f, 0.3f));
                for (int i = 0; i < 3; i++)
                    Part(tr, PrimitiveType.Sphere, "WindowFlower",
                        pos + new Vector3(-0.28f + i * 0.28f,
                            -scale.y * 0.5f - 0.08f, 0.16f * Mathf.Sign(pos.z)),
                        new Vector3(0.17f, 0.15f, 0.17f),
                        i % 2 == 0 ? new Color(0.82f, 0.38f, 0.28f)
                                   : new Color(0.92f, 0.72f, 0.30f), false, true);
            }
        }
        if (ruined && rng.NextDouble() < 0.45)
        {
            var plank = Part(tr, PrimitiveType.Cube, "WindowPlank", pos,
                front ? new Vector3(scale.x + 0.25f, 0.16f, 0.16f)
                      : new Vector3(0.16f, 0.16f, scale.z + 0.25f),
                new Color(0.30f, 0.20f, 0.11f), false);
            plank.transform.localRotation = front
                ? Quaternion.Euler(0f, 0f, 14f) : Quaternion.Euler(14f, 0f, 0f);
        }
        else if (!ruined)
        {
            Part(tr, PrimitiveType.Cube, "WindowBarV", pos,
                front ? new Vector3(0.07f, scale.y, 0.14f)
                      : new Vector3(0.14f, scale.y, 0.07f),
                new Color(0.30f, 0.22f, 0.14f), false);
            Part(tr, PrimitiveType.Cube, "WindowBarH", pos,
                front ? new Vector3(scale.x, 0.07f, 0.14f)
                      : new Vector3(0.14f, 0.07f, scale.z),
                new Color(0.30f, 0.22f, 0.14f), false);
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
        // Returnal-Biome (Janis, 26.12.): West = überwucherte
        // Ruinen (dunkles Grün/Blau, Regen-Nebel, warmes
        // Stadtlicht als Kontrast), Ost = rote Wüste-Anklang
        // (rötlicher Nebel, dunklere Ruinen, Magenta-Glühen).
        // Nebel/Ambient sind global – BiomeMoodZone blendet
        // am Tor (x = 57) sanft zwischen beiden Stimmungen um,
        // je nachdem, wo der Spieler steht. Hier nur Startwert.
        RenderSettings.fog = BiomeMoodZone.FogEnabled;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = BiomeMoodZone.WestFog;
        RenderSettings.fogDensity = BiomeMoodZone.WestDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        if (GameObject.Find("BiomeMoodZone") == null)
        {
            var mood = new GameObject("BiomeMoodZone");
            mood.AddComponent<BiomeMoodZone>();
        }
        // Janis, 26.12.: „Sonne sieht komisch aus, einfach nur ein
        // Fleck auf dem Boden" – die Overhead-Spots malten eine
        // sichtbare Lichtscheibe mit harter Kante. Spots sind raus;
        // das Licht kommt jetzt gleichmäßig von Sonne + Ambient
        // (beide etwas angehoben, damit es gleich hell bleibt).
        RenderSettings.ambientSkyColor = BiomeMoodZone.WestSky;
        RenderSettings.ambientEquatorColor = new Color(0.075f, 0.085f, 0.105f);
        RenderSettings.ambientGroundColor = new Color(0.030f, 0.035f, 0.042f);
        // Ohne Nebel (FogEnabled=false) wirkt die Ferne heller:
        // Ambient leicht runter, damit es nicht grell/flach wird.
        RenderSettings.ambientIntensity = BiomeMoodZone.FogEnabled ? 0.85f : 0.78f;

        // Sonne von oben: vorhandene „Sun" aus der Szene nehmen
        // oder anlegen, damit es immer ein Hauptlicht gibt.
        var sun = GameObject.Find("Sun");
        if (sun == null) sun = new GameObject("Sun");
        var sunLight = sun.GetComponent<Light>();
        if (sunLight == null) sunLight = sun.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        sunLight.color = BiomeMoodZone.WestSun;
        sunLight.intensity = BiomeMoodZone.FogEnabled ? 0.95f : 0.88f;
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


    // Terrain nicht gleich eben (Janis, 26.12. 21:29): Huegel
    // und Senken als Deko an Raendern/Ecken plus ein begehbarer
    // Huegel mit Rampe pro Halle. Wege/Hauptstrasse/Tore/Fluesse
    // bleiben eben und frei (IsOnPath/NearRiver-Pruefung), kein
    // echtes Unity-Terrain im Spielfeld, weil Bewegung, Pfad-
    // finder, Spawns und Bruecken auf y=0 ausgelegt sind –
    // Hoehe kommt aus festen Meshes mit Collidern, um die der
    // Pfadfinder herumroutet.
    static void BuildHills(Transform parent, System.Random rng)
    {
        Vector3[] spots =
        {
            new Vector3(6f, 0f, 46f), new Vector3(50f, 0f, 48f),
            new Vector3(8f, 0f, 10f), new Vector3(48f, 0f, 38f),
            new Vector3(14f, 0f, 52f), new Vector3(52f, 0f, 14f),
        };
        Material hillMat = DungeonCityVisuals.CreateTexturedMaterial(
            "ground_dark", new Vector2(3f, 3f));
        if (hillMat != null)
        {
            Color tint = EastHall ? new Color(0.62f, 0.45f, 0.38f)
                                  : new Color(0.42f, 0.62f, 0.40f);
            if (hillMat.HasProperty("_BaseColor")) hillMat.SetColor("_BaseColor", tint);
            if (hillMat.HasProperty("_Color")) hillMat.SetColor("_Color", tint);
        }
        int placed = 0;
        foreach (var spot in spots)
        {
            if (placed >= 4) break;
            Vector3 p = spot + new Vector3((float)rng.NextDouble() * 3f - 1.5f, 0f,
                                           (float)rng.NextDouble() * 3f - 1.5f);
            if (DungeonPaths.IsOnPath(p, 4.2f) || NearRiver(p, 3.5f) ||
                NearSpecial(p) || NearTower(p, 4f)) continue;
            float rx = 5.5f + (float)rng.NextDouble() * 3.5f;
            float rz = 4.5f + (float)rng.NextDouble() * 3f;
            float h = 1.1f + (float)rng.NextDouble() * 1.1f;
            var hill = Part(parent, PrimitiveType.Sphere, "TerrainHill",
                p + new Vector3(0f, -h * 0.35f, 0f),
                new Vector3(rx, h * 2f, rz),
                EastHall ? new Color(0.30f, 0.20f, 0.15f)
                         : new Color(0.10f, 0.26f, 0.12f), true);
            if (hillMat != null) hill.GetComponent<Renderer>().material = hillMat;
            hill.transform.localRotation = Quaternion.Euler(0f,
                (float)rng.NextDouble() * 360f, 0f);
            // Gras/Pilze/Felsen auf dem Huegel.
            for (int i = 0; i < 4; i++)
            {
                float ang = (float)rng.NextDouble() * 6.28f;
                float rad = (float)rng.NextDouble() * 0.45f;
                Vector3 top = p + new Vector3(Mathf.Cos(ang) * rx * rad,
                    h * (1f - rad * rad) * 0.92f, Mathf.Sin(ang) * rz * rad);
                if (i % 2 == 0) Mushroom(parent, top, rng);
                else Part(parent, PrimitiveType.Sphere, "HillRock", top,
                    new Vector3(0.5f, 0.35f, 0.45f),
                    new Color(0.32f, 0.31f, 0.30f), false);
            }
            placed++;
        }
        // Begehbarer Huegel mit Rampe (Plateau 0,9 m, Rampe zur
        // Hallenmitte, Collider fest – Spieler/Auto kommen hoch,
        // Pfadfinder routet um die Seiten).
        Vector3[] plateauSpots =
        {
            new Vector3(12f, 0f, 38f), new Vector3(44f, 0f, 44f),
            new Vector3(40f, 0f, 10f),
        };
        foreach (var spot in plateauSpots)
        {
            if (DungeonPaths.IsOnPath(spot, 4.5f) || NearRiver(spot, 3.5f) ||
                NearSpecial(spot) || NearTower(spot, 4f)) continue;
            var plateau = Part(parent, PrimitiveType.Cylinder, "TerrainPlateau",
                spot + new Vector3(0f, 0.45f, 0f), new Vector3(6.4f, 0.9f, 6.4f),
                EastHall ? new Color(0.34f, 0.23f, 0.17f)
                         : new Color(0.13f, 0.30f, 0.14f), true);
            if (hillMat != null) plateau.GetComponent<Renderer>().material = hillMat;
            Vector3 toCenter = (new Vector3(27f, 0f, 27f) - spot).normalized;
            Vector3 rampPos = spot + toCenter * 4.6f + new Vector3(0f, 0.42f, 0f);
            var ramp = Part(parent, PrimitiveType.Cube, "TerrainRamp", rampPos,
                new Vector3(2.6f, 0.18f, 4.4f),
                new Color(0.36f, 0.30f, 0.24f), true);
            ramp.transform.rotation = Quaternion.LookRotation(toCenter)
                * Quaternion.Euler(-13f, 0f, 0f);
            Mushroom(parent, spot + new Vector3(1.6f, 0.9f, 1.2f), rng);
            Crystal(parent, spot + new Vector3(-1.8f, 0.9f, -1f), rng);
            break;
        }
    }

    static void GlowBush(Transform parent, Vector3 pos, System.Random rng)
    {
        // Glow-Busch komplett neu (Janis, 26.12. 21:29: "glow
        // bush sieht auch immernoch kacke aus"): keine leuchten-
        // den Kugeln/Klumpen mehr. Echter Pack-Busch mit kleinen
        // Beeren-Punkten und Leuchtpilzen am Fuss; ohne Pack
        // (Player-Build) unregelmaessiges dunkles Blatt-Cluster
        // aus vielen kleinen flachen Teilen + Zweigen.
        if (DungeonPaths.IsOnPath(pos, 0.7f) || NearRiver(pos, 0.7f)) return;
        float s = 0.85f + (float)rng.NextDouble() * 0.5f;
        Color berry = EastHall ? new Color(0.20f, 0.55f, 0.48f)
                               : new Color(0.16f, 0.58f, 0.34f);
        bool pack = DungeonAssetProps.TryPlacePackBush(parent, pos,
            (int)(pos.x * 13f + pos.z * 7f));
        if (!pack)
        {
            // Zweige vom Boden in die Krone.
            for (int i = 0; i < 5; i++)
            {
                float ang = i * 1.26f + (float)rng.NextDouble() * 0.6f;
                var twig = Part(parent, PrimitiveType.Cylinder, "BushTwig",
                    pos + new Vector3(Mathf.Cos(ang) * 0.28f * s, 0.32f * s,
                                      Mathf.Sin(ang) * 0.28f * s),
                    new Vector3(0.05f, 0.65f * s, 0.05f),
                    new Color(0.16f, 0.11f, 0.07f), false);
                twig.transform.localRotation = Quaternion.Euler(
                    Mathf.Sin(ang) * 24f, 0f, -Mathf.Cos(ang) * 24f);
            }
            // Blatt-Cluster: viele kleine, flache, versetzte Teile
            // in dunklen Gruen-Toenen statt 3 grosser Kugeln.
            for (int i = 0; i < 14; i++)
            {
                float ang = (float)rng.NextDouble() * 6.28f;
                float rad = (float)rng.NextDouble() * 0.55f * s;
                float y = (0.35f + (float)rng.NextDouble() * 0.55f) * s;
                float ls = (0.34f + (float)rng.NextDouble() * 0.30f) * s;
                Color leaf = Color.Lerp(new Color(0.015f, 0.10f, 0.05f),
                    new Color(0.05f, 0.24f, 0.10f), (float)rng.NextDouble());
                var leafPart = Part(parent, PrimitiveType.Sphere, "BushLeaf",
                    pos + new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad),
                    new Vector3(ls, ls * 0.55f, ls), leaf, false);
                leafPart.transform.localRotation = Quaternion.Euler(
                    (float)rng.NextDouble() * 40f - 20f,
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 40f - 20f);
            }
        }
        // Dezente Beeren-Punkte statt Glow-Orbs.
        for (int i = 0; i < 9; i++)
        {
            float ang = (float)rng.NextDouble() * 6.28f;
            float rad = (0.35f + (float)rng.NextDouble() * 0.45f) * s;
            Part(parent, PrimitiveType.Sphere, "BushBerry",
                pos + new Vector3(Mathf.Cos(ang) * rad,
                    (0.45f + (float)rng.NextDouble() * 0.55f) * s,
                    Mathf.Sin(ang) * rad),
                new Vector3(0.055f, 0.055f, 0.055f), berry, false, true);
        }
        // Leuchtpilze am Fuss.
        for (int i = 0; i < 3; i++)
        {
            float ang = i * 2.1f + (float)rng.NextDouble();
            Mushroom(parent, pos + new Vector3(Mathf.Cos(ang) * 0.75f * s, 0f,
                Mathf.Sin(ang) * 0.75f * s), rng);
        }
    }

    static void Mushroom(Transform parent, Vector3 pos, System.Random rng)
    {
        float s = 0.7f + (float)rng.NextDouble() * 0.7f;
        Part(parent, PrimitiveType.Cylinder, "MushroomStem", pos + new Vector3(0, 0.25f * s, 0),
            new Vector3(0.18f * s, 0.5f * s, 0.18f * s), new Color(0.75f, 0.8f, 0.85f), false);
        Color glowColor = rng.NextDouble() < 0.5f ? new Color(0.05f, 0.42f, 0.52f) : new Color(0.10f, 0.45f, 0.22f);
        Part(parent, PrimitiveType.Sphere, "MushroomCap", pos + new Vector3(0, 0.55f * s, 0),
            new Vector3(0.55f * s, 0.3f * s, 0.55f * s), glowColor, false, true);
    }

    static void AlienPod(Transform parent, Vector3 pos, System.Random rng)
    {
        // Glowing alien egg, half-buried in the ground.
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.05f, 0.42f, 0.52f) : new Color(0.10f, 0.45f, 0.22f);
        float s = 0.6f + (float)rng.NextDouble() * 0.5f;
        Part(parent, PrimitiveType.Sphere, "AlienPod", pos + new Vector3(0, 0.35f * s, 0),
            new Vector3(0.8f * s, 1f * s, 0.8f * s), glow, false, true);
    }

    static void Crystal(Transform parent, Vector3 pos, System.Random rng)
    {
        // Jagged glowing crystal shard sticking out of the ground.
        // Cyan oder grün – der lilafarbene Kristall ist raus.
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.08f, 0.50f, 0.52f) : new Color(0.12f, 0.52f, 0.28f);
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
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.05f, 0.42f, 0.52f) : new Color(0.10f, 0.45f, 0.22f);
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
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.05f, 0.42f, 0.52f) : new Color(0.10f, 0.45f, 0.22f);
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

        // Schaum an beiden Ufern (Wasser-Effekt, Janis 20:10):
        // schmale, halbtransparente Streifen mit Streak-Textur,
        // die schneller scrollen als das Wasser – liest sich als
        // Strömung, die an den Ufern bricht. Kein Collider,
        // Brücken bleiben frei (Schaum liegt unter dem Deck).
        Vector3 perp = new Vector3(dir.z, 0f, -dir.x);
        foreach (float side in new[] { -1f, 1f })
        {
            var foam = GameObject.CreatePrimitive(PrimitiveType.Plane);
            foam.name = "RiverFoam";
            DungeonCityVisuals.DestroyObject(foam.GetComponent<Collider>());
            foam.transform.SetParent(parent, false);
            foam.transform.localPosition = mid
                + perp * (side * (RiverWidth * 0.5f - 0.16f))
                + new Vector3(0f, 0.088f, 0f);
            foam.transform.localRotation = rot;
            foam.transform.localScale = new Vector3(0.34f / 10f, 1f, len / 10f);
            var foamMat = FoamMaterial();
            if (foamMat != null)
            {
                foamMat.mainTextureScale = new Vector2(1f, len * 0.55f);
                foam.GetComponent<Renderer>().material = foamMat;
            }
            var fws = foam.AddComponent<WaterSurface>();
            fws.scrollX = 0f; fws.scrollY = 0.16f; fws.pulse = 0f; fws.bob = 0.004f;
        }
        for (int s = 0; s < 4; s++)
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
            drift.speed = 0.7f + (float)rng.NextDouble() * 0.6f;
            drift.phase = (float)rng.NextDouble() * 4f;
        }

        // Moos an den Flussufern (Janis, 27.12. 00:11): flache
        // Flecken leicht zum Wasser geneigt, nie auf Wegen.
        for (int i = 0; i < 3; i++)
        {
            float t01 = 0.15f + (float)rng.NextDouble() * 0.7f;
            float side = rng.Next(2) == 0 ? -1f : 1f;
            Vector3 bank = a + dir * (len * t01)
                + perp * (side * (RiverWidth * 0.5f + 0.55f));
            bank.y = 0.10f;
            if (!DungeonPaths.IsOnPath(bank, 0.4f))
                DungeonMoss.Patch(parent, bank,
                    (Vector3.up - perp * side * 0.45f).normalized,
                    1.8f + (float)rng.NextDouble() * 1.4f,
                    1.3f + (float)rng.NextDouble() * 1.0f, rng);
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
        // Schaum-Ring + Spritzer an der Quelle (Wasser-Effekt):
        // Das Wasser „sprudelt" aus dem Becken statt still zu stehen.
        var foamRing = Part(parent, PrimitiveType.Cylinder, "BasinFoam",
            center + new Vector3(0f, 0.095f, 0f),
            new Vector3(r * 2.05f, 0.02f, r * 2.05f), Color.white, false);
        var foamMat = FoamMaterial();
        if (foamMat != null)
        {
            foamMat.mainTextureScale = new Vector2(3f, 3f);
            foamRing.GetComponent<Renderer>().material = foamMat;
        }
        var frs = foamRing.AddComponent<WaterSurface>();
        frs.scrollX = 0.03f; frs.scrollY = 0.03f; frs.pulse = 0.02f;
        BuildWaterSplash(parent, center + new Vector3(0f, 0.12f, 0f),
            16f, 1.7f, 32f, new Color(0.65f, 0.90f, 1f));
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
        // Schaum + Spritzer an den Brückenpfeilern (Wasser-Effekt,
        // 20:10): Die Strömung bricht sichtbar an der Brücke.
        // Schaum-Scheibe unter dem Deck + kleine Spritzer beidseits,
        // kein Collider, Deck/Rampen unverändert.
        var foam = Part(t, PrimitiveType.Cylinder, "BridgeFoam",
            new Vector3(0f, 0.09f, 0f),
            new Vector3(deckW + 1.1f, 0.02f, 3.1f), Color.white, false);
        var foamMat = FoamMaterial();
        if (foamMat != null)
        {
            foamMat.mainTextureScale = new Vector2(2.5f, 2.5f);
            foam.GetComponent<Renderer>().material = foamMat;
        }
        var fws = foam.AddComponent<WaterSurface>();
        fws.scrollX = 0.02f; fws.scrollY = 0.05f; fws.pulse = 0.01f;
        foreach (float side in new[] { -1f, 1f })
            BuildWaterSplash(t,
                new Vector3(side * (deckW * 0.5f + 0.25f), 0.10f, 0f),
                7f, 1.15f, 40f, new Color(0.65f, 0.90f, 1f));
    }

    // Spritzer-Partikel (Quelle/Brücke/Brunnen): kleine cyan-weisse
    // Tropfen, Schwerkraft zieht sie zurück ins Wasser. Wenige
    // Partikel pro Emitter, kein Licht, kein Collider – mobile-ok.
    // Fehlt der Partikel-Shader, passiert still gar nichts.
    public static void BuildWaterSplash(Transform parent, Vector3 pos,
        float rate, float speed, float angle, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) return;
        var go = new GameObject("WaterSplash");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = 0.65f;
        main.startSpeed = speed;
        main.startSize = 0.055f;
        main.startColor = color;
        main.gravityModifier = 1.15f;
        main.maxParticles = 90;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = angle;
        shape.radius = 0.22f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(color, 0f),
                    new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        renderer.material = mat;
        renderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    // Material auf transparent schalten (URP Lit/Unlit + Standard):
    // Alpha-Blending, kein Depth-Write, Queue nach dem Opaque.
    static void MakeTransparent(Material mat, int queue)
    {
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", 5f);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", 10f);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = queue;
    }

    // Schaum-Textur: helle Streaks/Flecken mit Alpha, kachelbar.
    static Texture2D foamTexture;
    static Texture2D FoamTexture()
    {
        if (foamTexture != null) return foamTexture;
        int s = 128;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        var trng = new System.Random(4242);
        float[] px = new float[26], py = new float[26], pr = new float[26];
        for (int i = 0; i < 26; i++)
        {
            px[i] = (float)trng.NextDouble();
            py[i] = (float)trng.NextDouble();
            pr[i] = 0.05f + (float)trng.NextDouble() * 0.13f;
        }
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)s, v = y / (float)s;
                float a = 0f;
                for (int i = 0; i < 26; i++)
                {
                    float dx = Mathf.Abs(u - px[i]); dx = Mathf.Min(dx, 1f - dx);
                    float dy = Mathf.Abs(v - py[i]); dy = Mathf.Min(dy, 1f - dy);
                    float dist = Mathf.Sqrt(dx * dx * 3.2f + dy * dy);
                    a = Mathf.Max(a, 1f - dist / pr[i]);
                }
                a = Mathf.Clamp01(a);
                tex.SetPixel(x, y, new Color(0.82f, 0.95f, 1f, a * 0.75f));
            }
        tex.Apply(true);
        foamTexture = tex;
        return tex;
    }

    static Material FoamMaterial()
    {
        var mat = DungeonCityVisuals.CreateMaterial(Color.white, true);
        if (mat == null) return null;
        var tex = FoamTexture();
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        MakeTransparent(mat, 3002);
        return mat;
    }

    // Prozedurale Normal-Map fürs Wasser: Wellen aus Sinus-Ringen,
    // scrollt in WaterSurface gegen die Farb-Textur – dadurch
    // bricht das Licht wie auf echter Strömung (Glanz/Reflexion).
    static Texture2D waterNormalTexture;
    static Texture2D WaterNormalTexture()
    {
        if (waterNormalTexture != null) return waterNormalTexture;
        int s = 128;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)s * Mathf.PI * 2f;
                float v = y / (float)s * Mathf.PI * 2f;
                float nx = Mathf.Sin(u * 3f + Mathf.Sin(v * 2f) * 1.6f) * 0.42f;
                float ny = Mathf.Cos(v * 4f + Mathf.Sin(u * 2f) * 1.6f) * 0.42f;
                var n = new Vector3(nx, ny, 1f).normalized;
                tex.SetPixel(x, y, new Color(
                    n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f,
                    n.z * 0.5f + 0.5f, 1f));
            }
        tex.Apply(true);
        waterNormalTexture = tex;
        return tex;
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
        // Wasser-Effekt (Janis, 20:10): halbtransparent (Bett
        // schimmert durch), Normal-Map für brechendes Licht,
        // hoher Glanz für Reflexion, Cyan-Eigenleuchten wie
        // bisher (tiefblau, nicht grün).
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.86f));
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", new Color(1f, 1f, 1f, 0.86f));
        if (mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", WaterNormalTexture());
            mat.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
            if (mat.HasProperty("_BumpScale"))
                mat.SetFloat("_BumpScale", 0.7f);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.94f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.0f, 0.06f, 0.12f));
        }
        MakeTransparent(mat, 3000);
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
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = TreePointNearWall(room, rng);
                if (NearRiver(p) || DungeonPaths.IsOnPath(p, 1.0f)) continue;
                Stone(parent, p, rng);
            }
        }
        for (int i = 0; i < 26; i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 52f, 0f, 2f + (float)rng.NextDouble() * 52f);
            if (NearSpecial(p) || NearRiver(p) || DungeonPaths.IsOnPath(p, 0.95f)) continue;
            Stone(parent, p, rng);
        }
    }

    static void Stone(Transform parent, Vector3 pos, System.Random rng)
    {
        float s = 0.25f + (float)rng.NextDouble() * 0.6f; // kleiner (20:10: Felsen zu nah am Level)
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

    // ---- Returnal-Leveldesign (Janis, 26.12. 18:11) ----
    // Was von Returnal übernommen ist (nur Inspiration):
    // - Overgrown Ruins: dunkle, regenfeuchte Alien-Ruinen,
    //   brutalistische Steinplatten mit Kreis-Löchern
    //   (Trypophobie-Motiv der Entwickler), Statuen, Säulen,
    //   alles von leuchtender Flora überwuchert.
    // - Crimson Wastes: rote Wüste, erodierte Ruinen, roter
    //   Nebel/Sand, trockene Pflanzen – bei uns die Ost-Halle.
    // - Biolumineszenz: Magenta/Cyan-Glühen in dunkler Welt,
    //   Sporen/Partikel in der Luft, dichter Nebel, Licht-
    //   strahlen, Landmarken als Sichtachsen-Ziele.
    // West leuchtet teal/cyan (Stadt-Kontrast warm), Ost
    // magenta/rot (Wüste). Keine Original-Assets oder -Namen.
    // Biom-1-Palette (Overgrown Ruins): dunkles Gruen/Blau,
    // Stein fast schwarz-gruen, Glow tiefes Teal. Ost dieselbe
    // Sprache, nur einen Hauch waermer - kein Magenta/Hellblau.
    static Color AlienGlow()
    {
        return EastHall ? new Color(0.16f, 0.52f, 0.46f)
                        : new Color(0.06f, 0.50f, 0.52f);
    }
    static Color AlienStone()
    {
        return EastHall ? new Color(0.12f, 0.13f, 0.11f)
                        : new Color(0.10f, 0.14f, 0.13f);
    }


    // ---- Biom 1 einheitlich (Janis, 26.12. 22:14) ----
    // Overgrown Ruins als Vorbild: ueberwucherte brutalistische
    // Ruinenwaende mit Kreis-Loechern in JEDER Halle, Moos ueber
    // allem, dicker Boden-Nebel (wie die manuell gesetzten
    // Nebel-Volumen in Biom 1), dosierte biolumineszente Flora.
    // Nur Inspiration, keine Original-Assets/Namen.
    static void BuildOvergrowth(Transform parent, System.Random rng)
    {
        var root = new GameObject(EastHall ? "Overgrowth_Ost" : "Overgrowth_West");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;

        // Ruinenwand-Fragmente: gleiche Stein-Sprache wie die
        // Monolithen, verteilt in der Halle statt nur am Rand.
        var candidates = new[]
        {
            new Vector3(15f, 0f, 32f), new Vector3(42f, 0f, 14f),
            new Vector3(14f, 0f, 12f), new Vector3(44f, 0f, 42f),
            new Vector3(24f, 0f, 48f), new Vector3(48f, 0f, 30f),
            new Vector3(10f, 0f, 44f), new Vector3(34f, 0f, 8f),
            new Vector3(20f, 0f, 20f), new Vector3(38f, 0f, 50f),
            new Vector3(8f, 0f, 28f),  new Vector3(50f, 0f, 48f),
        };
        int placed = 0;
        foreach (var spot in candidates)
        {
            if (placed >= 10) break;
            if (!LandmarkSpotFree(spot, 2.6f)) continue;
            if (!IsPlotFree(spot, 2.4f, 1.0f)) continue;
            float rotY = Mathf.Atan2(28f - spot.x, 28f - spot.z) * Mathf.Rad2Deg
                         + (float)rng.NextDouble() * 40f - 20f;
            RuinWallFragment(t, spot, rotY, rng);
            ClaimPlot(spot, 2.4f, 1.0f);
            placed++;
        }

        // Boden-Nebel-Baenke: flache, halbtransparente Schwaden
        // ueber Wiese und Flussufern (kein Collider, Wege bleiben
        // lesbar - Alpha niedrig, Hoehe unter Knie).
        // Nebel richtig (Janis, 26.12. 22:22: "nebel ist kacke,
        // der ist ja nur gruen"): keine gruenen Klumpen mehr.
        // Neutrales Grau-Blau, drei flache Schichten pro Bank mit
        // sinkendem Alpha (weiche Kanten statt harter Kugel),
        // langsames Driften, Wege bleiben lesbar.
        for (int i = 0; BiomeMoodZone.FogEnabled && i < 22; i++)
        {
            Vector3 p = new Vector3(3f + (float)rng.NextDouble() * 51f, 0f,
                                    3f + (float)rng.NextDouble() * 51f);
            if (NearSpecial(p)) continue;
            float w = 10f + (float)rng.NextDouble() * 8f;
            float rot = (float)rng.NextDouble() * 360f;
            for (int layer = 0; layer < 3; layer++)
            {
                Material fogMat = FogBankMaterial(layer);
                if (fogMat == null) break;
                float shrink = 1f - layer * 0.22f;
                var bank = Part(t, PrimitiveType.Sphere, "GroundFogBank",
                    p + new Vector3(0f, 0.32f + layer * 0.30f, 0f),
                    new Vector3(w * shrink, 0.85f - layer * 0.18f,
                                (3.2f + (float)rng.NextDouble() * 2.5f) * shrink),
                    Color.white, false, true);
                var rend = bank.GetComponent<Renderer>();
                rend.material = fogMat;
                rend.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                bank.transform.localRotation = Quaternion.Euler(0f, rot, 0f);
                var drift = bank.AddComponent<GroundFogDrift>();
                drift.phase = (float)rng.NextDouble() * 6.28f;
                drift.speed = 0.05f + (float)rng.NextDouble() * 0.05f;
            }
        }

        // Moos-Huegelchen entfernt (Janis, 27.12. 00:10:
        // "entferne diese gruenen runden kreise") - die
        // flachen gruenen Kugeln sahen aus wie Kreise.
        // Leuchtpilze bleiben, ohne Huegel darunter.
        for (int i = 0; i < 27; i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 53f, 0f,
                                    2f + (float)rng.NextDouble() * 53f);
            if (NearSpecial(p) || NearRiver(p, 0.6f) ||
                DungeonPaths.IsOnPath(p, 0.9f)) continue;
            Mushroom(t, p, rng);
        }
        // Kleine Teal-Glow-Spitzen im Gras (dosiert).
        for (int i = 0; i < 48; i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 53f, 0f,
                                    2f + (float)rng.NextDouble() * 53f);
            if (NearSpecial(p) || NearRiver(p, 0.5f) ||
                DungeonPaths.IsOnPath(p, 0.6f)) continue;
            Part(t, PrimitiveType.Sphere, "GlowFloraTip",
                p + new Vector3(0f, 0.22f, 0f),
                new Vector3(0.13f, 0.20f, 0.13f), AlienGlow(), false, true);
        }

        // Wasserfaelle an der Nord-Klippe (Selbst-Audit gegen
        // Trailer stadt.webp, 26.12. 22:51: im Trailer fallen
        // Wasserfaelle von den Klippen, im Spiel fehlten sie).
        // Zwei schmale Baender abseits der Tor-Schneise
        // (21..39), halbtransparent, Textur scrollt abwaerts,
        // Schaum-Scheibe am Fuss. Kein Collider.
        foreach (float wx in new[] { 11f, 47f })
        {
            var fall = Part(t, PrimitiveType.Cube, "CliffWaterfall",
                new Vector3(wx, 3.4f, 56.8f),
                new Vector3(1.5f, 6.8f, 0.18f),
                new Color(0.35f, 0.65f, 0.80f), false, true);
            var wmat = WaterMaterial();
            if (wmat != null) fall.GetComponent<Renderer>().material = wmat;
            var ws = fall.AddComponent<WaterSurface>();
            ws.scrollX = 0f; ws.scrollY = -0.55f;
            ws.pulse = 0f; ws.bob = 0f;
            var foam = Part(t, PrimitiveType.Cylinder, "WaterfallFoam",
                new Vector3(wx, 0.07f, 55.9f),
                new Vector3(2.6f, 0.10f, 1.8f),
                new Color(0.75f, 0.90f, 0.95f), false, true);
            var fmat = FoamMaterial();
            if (fmat != null) foam.GetComponent<Renderer>().material = fmat;
        }
    }

    // Gebrochene Ruinenwand: dunkle Steinplatte mit Kreis-
    // Loechern, Moos-Kappe, Ranken, Trümmer - dieselbe Sprache
    // wie Monolithen/Torbogen, in allen vier Hallen.
    static void RuinWallFragment(Transform parent, Vector3 pos, float rotY,
        System.Random rng)
    {
        var g = new GameObject("RuinWallFragment");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Transform t = g.transform;
        Color stone = AlienStone();
        Color glow = AlienGlow();
        float w = 6.5f + (float)rng.NextDouble() * 2.5f;
        float h = 4.2f + (float)rng.NextDouble() * 2.4f;

        Part(t, PrimitiveType.Cube, "RuinWallBase", new Vector3(0f, 0.25f, 0f),
            new Vector3(w + 0.5f, 0.5f, 1.3f), stone, true);
        var wall = Part(t, PrimitiveType.Cube, "RuinWall",
            new Vector3(0f, h * 0.5f + 0.4f, 0f),
            new Vector3(w, h, 0.7f), stone, true);
        wall.transform.localRotation = Quaternion.Euler(
            (float)rng.NextDouble() * 2f - 1f, 0f,
            (float)rng.NextDouble() * 2f - 1f);
        // Abgebrochene Oberkante: versetzter Steinblock daneben.
        var broken = Part(t, PrimitiveType.Cube, "RuinWallBroken",
            new Vector3(w * 0.32f, h + 0.55f, 0f),
            new Vector3(w * 0.4f, 0.7f, 0.65f), stone, false);
        broken.transform.localRotation = Quaternion.Euler(0f, 0f, -7f);
        // Echtes Moos (Janis, 27.12. 00:11): Flecken an Front,
        // Rueckseite und Oberkante der Ruinenwand statt der
        // gruenen Kugel-Kappe. Plus Alien-Farn am Fuss
        // (Returnal Biom 1).
        for (int i = 0; i < 3; i++)
            DungeonMoss.Patch(t,
                new Vector3((float)rng.NextDouble() * w * 0.8f - w * 0.4f,
                    0.7f + (float)rng.NextDouble() * h * 0.65f, 0.36f),
                Vector3.forward,
                2.2f + (float)rng.NextDouble() * 1.6f,
                1.6f + (float)rng.NextDouble() * 1.4f, rng);
        for (int i = 0; i < 2; i++)
            DungeonMoss.Patch(t,
                new Vector3((float)rng.NextDouble() * w * 0.8f - w * 0.4f,
                    0.7f + (float)rng.NextDouble() * h * 0.6f, -0.36f),
                Vector3.back,
                2.0f + (float)rng.NextDouble() * 1.5f,
                1.5f + (float)rng.NextDouble() * 1.2f, rng);
        DungeonMoss.Patch(t,
            new Vector3(-w * 0.15f, h + 0.42f, 0f), Vector3.up,
            w * 0.6f, 1.1f, rng);
        DungeonMoss.FernCluster(t,
            new Vector3(w * 0.42f, 0f, 0.85f), 1.15f, rng);
        Vines(t, new Vector3(w * 0.5f + 0.05f, 0f, 0.1f), h * 0.9f, rng);
        Vines(t, new Vector3(-w * 0.5f - 0.05f, 0f, -0.1f), h * 0.7f, rng);
        // Zwei Kreis-Loecher in der Front (+z), Teal-Ring.
        foreach (float fx in new[] { -0.26f, 0.22f })
        {
            float y = h * (fx < 0f ? 0.68f : 0.45f) + 0.4f;
            float r = fx < 0f ? 0.52f : 0.38f;
            var ring = Part(t, PrimitiveType.Cylinder, "RuinWallRing",
                new Vector3(w * fx, y, 0.37f),
                new Vector3(r * 2f, 0.09f, r * 2f), glow, false, true);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var hole = Part(t, PrimitiveType.Cylinder, "RuinWallHole",
                new Vector3(w * fx, y, 0.40f),
                new Vector3(r * 1.45f, 0.09f, r * 1.45f),
                new Color(0.01f, 0.02f, 0.02f), false, true);
            hole.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        GlowMushroomsAt(t, new Vector3(-w * 0.35f, 0f, 0.9f), rng);
        RubblePile(t, new Vector3(w * 0.3f, 0f, 1.0f), 0.9f, rng);
    }

    static readonly Material[] fogBankMats = new Material[3];
    static Material FogBankMaterial(int layer)
    {
        if (fogBankMats[layer] != null) return fogBankMats[layer];
        // Neutrales dunkles Grau-Blau wie echter Nebel im
        // Schatten - Gruen bleibt in Moos/Pflanzen, nicht in
        // der Luft. Alpha sinkt je Schicht (weich statt Klumpen).
        float alpha = layer == 0 ? 0.13f : layer == 1 ? 0.09f : 0.06f;
        Color c = new Color(0.42f, 0.48f, 0.56f, alpha);
        var m = DungeonCityVisuals.CreateMaterial(c, true);
        if (m == null) return null;
        // URP Unlit transparent schalten (Built-in-Fallback inklusive).
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
        fogBankMats[layer] = m;
        return m;
    }

    static bool LandmarkSpotFree(Vector3 p, float margin)
    {
        if (p.x < 1.2f || p.x > 55.8f || p.z < 1.2f || p.z > 55.8f) return false;
        if (DungeonPaths.IsOnPath(p, margin)) return false;
        if (IsInRiver(p, margin * 0.7f)) return false;
        if (NearSpecial(p)) return false;
        if (NearTower(p, margin + 2.2f)) return false;
        return true;
    }

    static void BuildAlienLandmarks(Transform parent, System.Random rng)
    {
        var root = new GameObject(EastHall ? "AlienLandmarks_Ost" : "AlienLandmarks_West");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;

        // Monolithen an Ecken/Rändern als Landmarken: von Spawn,
        // Hauptstraße und Tor aus sichtbar (Sichtachsen), aber
        // nie auf Wegen/Flüssen/Sonderstellen. Front zeigt in
        // die Halle (rotY = Blickrichtung der Kreis-Löcher).
        var spots = new[]
        {
            new Vector3(3.4f, 0f, 54.2f),   // Nordwest-Ecke
            new Vector3(53.6f, 0f, 54.2f),  // Nordost-Ecke
            new Vector3(53.6f, 0f, 3.4f),   // Südost-Ecke
            new Vector3(3.4f, 0f, 21f),     // Westrand, Blick aufs Tor
            // Nord-/Südrand NICHT am Tor (Janis, 26.12. 20:05:
            // kein Zugang zur Nordwand): Monolithen standen bei
            // x=20 (Nord, direkt am Tor-Rand) und x=36 (Süd,
            // mitten im Süd-Durchgang der Nord-Hallen). Jetzt
            // westlich daneben, Tor-Schneise 21..39 bleibt frei.
            new Vector3(13.5f, 0f, 54.4f),  // Nordrand, neben dem Tor
            new Vector3(13.5f, 0f, 3.4f),   // Südrand, neben dem Tor
        };
        foreach (var s in spots)
        {
            if (!LandmarkSpotFree(s, 2.0f)) continue;
            float rotY = Mathf.Atan2(28f - s.x, 28f - s.z) * Mathf.Rad2Deg;
            float h = 10f + (float)rng.NextDouble() * 4f;
            AlienMonolith(t, s, rotY, h, rng);
        }

        // Torbogen über der Hauptstraße (Avenue z = 22,5): zwei
        // Alien-Säulen neben dem Weg, Balken mit Kreis-Loch
        // darüber, Ranken und Glühkugeln hängen herunter.
        // Durchfahrt bleibt komplett frei (Auto + Gegner).
        AlienArch(t, EastHall ? 30f : 23f, rng);
        AlienArch(t, EastHall ? 46f : 9f, rng); // Biom-1-Vista nahe Spawn

        // Statuen-Fragment: gebrochene Säule mit Kopf, halb im
        // Boden versunken, ein leuchtendes Auge.
        var statueSpot = EastHall ? new Vector3(49f, 0f, 40f)
                                  : new Vector3(9f, 0f, 40f);
        if (LandmarkSpotFree(statueSpot, 2.2f))
            AlienStatueFragment(t, statueSpot, rng);

        // Zerstörte Hightech: schiefer Antennenmast mit Kabeln
        // und leuchtender Spitze (Wrack-Element wie in Returnal).
        var mastSpot = EastHall ? new Vector3(48f, 0f, 20f)
                                : new Vector3(24f, 0f, 8f);
        if (LandmarkSpotFree(mastSpot, 1.8f))
            AlienMast(t, mastSpot, rng);

        // Schwebende Kristall-Splitter über der Halle (langsam
        // driftend, kein Collider) + Sporen-Wolken in der Luft.
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = new Vector3(4f + (float)rng.NextDouble() * 49f,
                3.2f + (float)rng.NextDouble() * 3.2f,
                4f + (float)rng.NextDouble() * 49f);
            var shard = Part(t, PrimitiveType.Cube, "FloatingShard", p,
                new Vector3(0.35f, 1.5f, 0.35f), AlienGlow(), false, true);
            shard.transform.localRotation = Quaternion.Euler(
                (float)rng.NextDouble() * 50f - 25f,
                (float)rng.NextDouble() * 180f,
                (float)rng.NextDouble() * 50f - 25f);
            var drift = shard.AddComponent<FireflyDrift>();
            drift.phase = (float)rng.NextDouble() * 6.28f;
            drift.speed = 0.12f + (float)rng.NextDouble() * 0.12f;
        }
        for (int c = 0; c < 4; c++)
        {
            Vector3 center = new Vector3(6f + (float)rng.NextDouble() * 45f,
                1.2f + (float)rng.NextDouble() * 1.6f,
                6f + (float)rng.NextDouble() * 45f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = center + new Vector3(
                    (float)rng.NextDouble() * 3f - 1.5f,
                    (float)rng.NextDouble() * 1.2f - 0.6f,
                    (float)rng.NextDouble() * 3f - 1.5f);
                var spore = Part(t, PrimitiveType.Sphere, "Spore", p,
                    new Vector3(0.09f, 0.09f, 0.09f), AlienGlow(), false, true);
                var drift = spore.AddComponent<FireflyDrift>();
                drift.phase = (float)rng.NextDouble() * 6.28f;
                drift.speed = 0.25f + (float)rng.NextDouble() * 0.3f;
            }
        }

        // Glyphen-Steine an den Rändern: kleine Steinplatten mit
        // leuchtenden Schrift-Zeilen (eigenes Muster, keine
        // Original-Glyphen), wie Wegweiser einer toten Kultur.
        for (int i = 0; i < 14; i++)
        {
            float edge = (float)rng.NextDouble();
            Vector3 p = edge < 0.5f
                ? new Vector3(2.2f + (float)rng.NextDouble() * 52f, 0f,
                      rng.NextDouble() < 0.5f ? 2.2f : 54.8f)
                : new Vector3(rng.NextDouble() < 0.5f ? 2.2f : 54.8f, 0f,
                      2.2f + (float)rng.NextDouble() * 52f);
            if (!LandmarkSpotFree(p, 1.1f)) continue;
            float rotY = Mathf.Atan2(28f - p.x, 28f - p.z) * Mathf.Rad2Deg;
            GlyphStone(t, p, rotY, rng);
        }
    }

    // Dunkle Steinplatte mit Kreis-Löchern und Glyphen-Spalte,
    // von Ranken und Leuchtpilzen überwuchert. Collider an der
    // Platte (fest, Pfadfinder routet drumherum).
    static void AlienMonolith(Transform parent, Vector3 pos, float rotY,
        float height, System.Random rng)
    {
        var g = new GameObject("AlienMonolith");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Transform t = g.transform;
        Color stone = AlienStone();
        Color glow = AlienGlow();

        // Sockel + Platte (leicht schief = uralt).
        Part(t, PrimitiveType.Cube, "MonolithBase", new Vector3(0f, 0.3f, 0f),
            new Vector3(2.6f, 0.6f, 1.6f), stone, true);
        var slab = Part(t, PrimitiveType.Cube, "MonolithSlab",
            new Vector3(0f, height * 0.5f + 0.4f, 0f),
            new Vector3(1.9f, height, 0.85f), stone, true);
        slab.transform.localRotation = Quaternion.Euler(
            (float)rng.NextDouble() * 3f - 1.5f, 0f,
            (float)rng.NextDouble() * 3f - 1.5f);
        // Abgebrochene Ecke oben: dunkler Keil daneben am Boden.
        var chunk = Part(t, PrimitiveType.Cube, "MonolithChunk",
            new Vector3(1.5f, 0.45f, 0.7f), new Vector3(1.1f, 0.9f, 0.8f), stone, true);
        chunk.transform.localRotation = Quaternion.Euler(12f, 35f, 8f);

        // Kreis-Löcher in der Front (+z): leuchtender Ring,
        // schwarzes Loch darin – das Returnal-Motiv.
        float[] ringY = { 0.78f, 0.58f, 0.40f };
        float[] ringR = { 0.62f, 0.46f, 0.34f };
        for (int i = 0; i < ringY.Length; i++)
        {
            float y = height * ringY[i] + 0.4f;
            var ring = Part(t, PrimitiveType.Cylinder, "MonolithRing",
                new Vector3(0f, y, 0.44f),
                new Vector3(ringR[i] * 2f, 0.10f, ringR[i] * 2f), glow, false, true);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var hole = Part(t, PrimitiveType.Cylinder, "MonolithHole",
                new Vector3(0f, y, 0.47f),
                new Vector3(ringR[i] * 1.45f, 0.10f, ringR[i] * 1.45f),
                new Color(0.01f, 0.01f, 0.02f), false, true);
            hole.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // Glyphen-Spalte links an der Front: kurze leuchtende
        // Striche in unregelmäßigen Zeilen.
        for (int row = 0; row < 7; row++)
        {
            float y = 1.3f + row * (height - 2.2f) / 7f;
            int strokes = 1 + rng.Next(3);
            for (int sIdx = 0; sIdx < strokes; sIdx++)
            {
                Part(t, PrimitiveType.Cube, "MonolithGlyph",
                    new Vector3(-0.68f + sIdx * 0.24f, y, 0.45f),
                    new Vector3(0.16f, 0.07f, 0.05f), glow, false, true);
            }
        }

        // Überwucherung: Ranken an der Seite, Leuchtpilze und
        // Trümmer am Fuß.
        Vines(t, new Vector3(0.95f, 0f, 0.2f), height * 0.8f, rng);
        GlowMushroomsAt(t, new Vector3(-1.1f, 0f, 0.9f), rng);
        RubblePile(t, new Vector3(0.6f, 0f, 1.1f), 0.9f, rng);
    }

    // Torbogen über der Hauptstraße: Säulen stehen neben dem
    // Weg (z = 22,5 ± 3,5), Balken in 6,2 m Höhe darüber.
    static void AlienArch(Transform parent, float centerX, System.Random rng)
    {
        Vector3 a = new Vector3(centerX, 0f, 8.5f);
        Vector3 b = new Vector3(centerX, 0f, 15.5f);
        if (!LandmarkSpotFree(a, 1.0f) || !LandmarkSpotFree(b, 1.0f)) return;
        var g = new GameObject("AlienArch");
        g.transform.SetParent(parent, false);
        Transform t = g.transform;
        Color stone = AlienStone();
        Color glow = AlienGlow();

        foreach (var p in new[] { a, b })
        {
            Part(t, PrimitiveType.Cube, "ArchPillarBase", p + new Vector3(0f, 0.3f, 0f),
                new Vector3(1.7f, 0.6f, 1.7f), stone, true);
            Part(t, PrimitiveType.Cube, "ArchPillar", p + new Vector3(0f, 3.4f, 0f),
                new Vector3(1.15f, 6.2f, 1.15f), stone, true);
            // Glyphen am Säulenfuß, zur Straße hin.
            float face = p.z < 12f ? 0.60f : -0.60f;
            for (int row = 0; row < 4; row++)
                Part(t, PrimitiveType.Cube, "ArchGlyph",
                    p + new Vector3(0f, 1.1f + row * 0.55f, face),
                    new Vector3(0.5f, 0.09f, 0.05f), glow, false, true);
            Vines(t, p + new Vector3(0.6f, 0f, 0f), 4.5f, rng);
            GlowMushroomsAt(t, p + new Vector3(-0.9f, 0f, 0.6f), rng);
        }
        // Balken mit großem Kreis-Loch in der Mitte.
        Part(t, PrimitiveType.Cube, "ArchBeam", new Vector3(centerX, 6.7f, 12f),
            new Vector3(1.2f, 1.1f, 9.2f), stone, false);
        foreach (float side in new[] { -0.62f, 0.62f })
        {
            var ring = Part(t, PrimitiveType.Cylinder, "ArchRing",
                new Vector3(centerX + side, 6.7f, 12f),
                new Vector3(1.7f, 0.10f, 1.7f), glow, false, true);
            ring.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var hole = Part(t, PrimitiveType.Cylinder, "ArchHole",
                new Vector3(centerX + side * 1.04f, 6.7f, 12f),
                new Vector3(1.25f, 0.10f, 1.25f),
                new Color(0.01f, 0.01f, 0.02f), false, true);
            hole.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        // Ranken + Glühkugeln hängen vom Balken (über dem Weg,
        // hoch genug für Auto und Kamera).
        for (int i = 0; i < 6; i++)
        {
            float z = 9.1f + i * 1.15f;
            float len = 0.8f + (float)rng.NextDouble() * 1.1f;
            Part(t, PrimitiveType.Cylinder, "ArchVine",
                new Vector3(centerX + (float)rng.NextDouble() * 0.6f - 0.3f,
                    6.15f - len * 0.5f, z),
                new Vector3(0.07f, len, 0.07f), new Color(0.04f, 0.22f, 0.10f), false);
            Part(t, PrimitiveType.Sphere, "ArchGlowOrb",
                new Vector3(centerX, 6.05f - len, z),
                new Vector3(0.20f, 0.20f, 0.20f), glow, false, true);
        }
    }

    // Gebrochene Statue: Säulenstumpf, gefallener Kopf mit
    // leuchtendem Auge, Trümmer und Pilze darum.
    static void AlienStatueFragment(Transform parent, Vector3 pos, System.Random rng)
    {
        var g = new GameObject("AlienStatueFragment");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0f,
            (float)rng.NextDouble() * 360f, 0f);
        Transform t = g.transform;
        Color stone = AlienStone();
        Color glow = AlienGlow();

        Part(t, PrimitiveType.Cylinder, "StatueBase", new Vector3(0f, 0.25f, 0f),
            new Vector3(2.4f, 0.5f, 2.4f), stone, true);
        var stump = Part(t, PrimitiveType.Cylinder, "StatueStump",
            new Vector3(0f, 1.9f, 0f), new Vector3(1.15f, 3.4f, 1.15f), stone, true);
        stump.transform.localRotation = Quaternion.Euler(4f, 0f, -5f);
        // Torso-Rest schief auf dem Stumpf.
        var torso = Part(t, PrimitiveType.Cube, "StatueTorso",
            new Vector3(0.15f, 4.1f, 0f), new Vector3(1.5f, 1.6f, 0.95f), stone, false);
        torso.transform.localRotation = Quaternion.Euler(0f, 18f, 9f);
        // Gefallener Kopf daneben, Auge leuchtet noch.
        var head = Part(t, PrimitiveType.Sphere, "StatueHead",
            new Vector3(1.9f, 0.62f, 0.8f), new Vector3(1.25f, 1.45f, 1.25f), stone, true);
        head.transform.localRotation = Quaternion.Euler(70f, 30f, 0f);
        Part(t, PrimitiveType.Sphere, "StatueEye",
            new Vector3(2.25f, 1.05f, 1.25f), new Vector3(0.30f, 0.16f, 0.30f),
            glow, false, true);
        Vines(t, new Vector3(-0.7f, 0f, 0.4f), 3.2f, rng);
        GlowMushroomsAt(t, new Vector3(-1.3f, 0f, 1f), rng);
        RubblePile(t, new Vector3(1.2f, 0f, -0.9f), 1.1f, rng);
    }

    // Schiefer Hightech-Mast (Wrack): Antenne, Kabel zum Boden,
    // leuchtende Spitze, Schrott am Fuß.
    static void AlienMast(Transform parent, Vector3 pos, System.Random rng)
    {
        var g = new GameObject("AlienMast");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0f,
            (float)rng.NextDouble() * 360f, 0f);
        Transform t = g.transform;
        Color metal = new Color(0.13f, 0.14f, 0.16f);
        Color glow = AlienGlow();

        var pole = Part(t, PrimitiveType.Cylinder, "MastPole",
            new Vector3(0f, 3.6f, 0f), new Vector3(0.22f, 7.4f, 0.22f), metal, true);
        pole.transform.localRotation = Quaternion.Euler(6f, 0f, -8f);
        Part(t, PrimitiveType.Cube, "MastBox", new Vector3(0.4f, 0.55f, 0.2f),
            new Vector3(1.1f, 1.1f, 0.8f), metal, true);
        Part(t, PrimitiveType.Sphere, "MastTip", new Vector3(-0.95f, 7.15f, 0.75f),
            new Vector3(0.34f, 0.34f, 0.34f), glow, false, true);
        // Kabel: dünne, schräg gespannte Zylinder zum Boden.
        for (int i = 0; i < 3; i++)
        {
            float ang = i * 2.1f + 0.5f;
            Vector3 foot = new Vector3(Mathf.Cos(ang) * 2.6f, 0.05f, Mathf.Sin(ang) * 2.6f);
            Vector3 top = new Vector3(-0.5f, 6.4f, 0.4f);
            Vector3 mid = (foot + top) * 0.5f;
            var cable = Part(t, PrimitiveType.Cylinder, "MastCable", mid,
                new Vector3(0.05f, Vector3.Distance(foot, top), 0.05f),
                new Color(0.05f, 0.05f, 0.06f), false);
            cable.transform.localRotation = Quaternion.FromToRotation(
                Vector3.up, (top - foot).normalized);
        }
        GlowMushroomsAt(t, new Vector3(1f, 0f, -0.8f), rng);
        RubblePile(t, new Vector3(-1f, 0f, 0.8f), 0.8f, rng);
    }

    // Kleine Glyphen-Platte am Rand.
    static void GlyphStone(Transform parent, Vector3 pos, float rotY, System.Random rng)
    {
        var g = new GameObject("GlyphStone");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Transform t = g.transform;
        float h = 1.4f + (float)rng.NextDouble() * 0.9f;
        var slab = Part(t, PrimitiveType.Cube, "GlyphSlab",
            new Vector3(0f, h * 0.5f, 0f), new Vector3(0.95f, h, 0.35f),
            AlienStone(), true);
        slab.transform.localRotation = Quaternion.Euler(
            (float)rng.NextDouble() * 6f - 3f, 0f, (float)rng.NextDouble() * 6f - 3f);
        Color glow = AlienGlow();
        for (int row = 0; row < 4; row++)
        {
            int strokes = 1 + rng.Next(3);
            for (int sIdx = 0; sIdx < strokes; sIdx++)
                Part(t, PrimitiveType.Cube, "GlyphStroke",
                    new Vector3(-0.26f + sIdx * 0.26f, h - 0.35f - row * 0.34f, 0.20f),
                    new Vector3(0.18f, 0.08f, 0.05f), glow, false, true);
        }
        if (rng.NextDouble() < 0.6f)
            GlowMushroomsAt(t, new Vector3(0.6f, 0f, 0.4f), rng);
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
                ? (roll < 0.5 ? new Color(0.05f, 0.42f, 0.52f) : new Color(0.06f, 0.42f, 0.36f))
                : (roll < 0.5 ? new Color(0.10f, 0.45f, 0.22f) : new Color(1f, 0.85f, 0.4f));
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
                ? (rng.NextDouble() < 0.5f ? new Color(0.05f, 0.42f, 0.52f) : new Color(0.06f, 0.42f, 0.36f))
                : (rng.NextDouble() < 0.5f ? new Color(0.10f, 0.45f, 0.22f) : new Color(1f, 0.7f, 0.3f));
            float len = 2f + (float)rng.NextDouble() * 1.5f;
            var rune = Part(parent, PrimitiveType.Cube, "GlowRune",
                p + new Vector3(0, 0.04f, 0), new Vector3(len, 0.05f, 0.16f), glow, false, true);
            rune.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 180f, 0);
        }
    }

    // SunRays/Sonnenstrahlen komplett entfernt (Janis, 26.12.
    // 22:32/22:33) – Funktion und Textur gelöscht, damit keine
    // Strahlen mehr gebaut werden können.

    // Haus an einem festen Randplatz, Drehung an der Wand
    // ausgerichtet (7 m Seite entlang der Wand, Front +z lokal
    // zeigt in die Halle). Passt der Platz nicht (Wege/Fluss/
    // Türme), wird das Haus weggelassen statt mitten in die
    // Halle zu rutschen – lieber ein Haus weniger als eins im Weg.
    // Rechteck-Prüfung für das große Haus: Die alte Kreis-Prüfung
    // (IsPlotFree, Radius = halbe Diagonale) würde das vergrößerte
    // Haus (7,6x6,2 m) am Hauptstraßen-Ende und am Nord-Verbinder
    // verwerfen, obwohl der Grundriss selbst frei ist. Hier zählt
    // der echte Grundriss: Umriss-Punkte gegen Wege/Fluss,
    // Rechteck-Überlappung gegen Türme/Süd-Häuser.
    static bool IsHousePlotFree(Vector3 c, float halfX, float halfZ)
    {
        if (ArenaMax.x > ArenaMin.x)
        {
            if (c.x - halfX < ArenaMin.x || c.x + halfX > ArenaMax.x ||
                c.z - halfZ < ArenaMin.y || c.z + halfZ > ArenaMax.y)
                return false;
        }
        for (int i = 0; i <= 10; i++)
        {
            float tx = c.x - halfX + 2f * halfX * i / 10f;
            float tz = c.z - halfZ + 2f * halfZ * i / 10f;
            Vector3[] edge =
            {
                new Vector3(tx, 0f, c.z - halfZ),
                new Vector3(tx, 0f, c.z + halfZ),
                new Vector3(c.x - halfX, 0f, tz),
                new Vector3(c.x + halfX, 0f, tz),
            };
            foreach (var q in edge)
            {
                // -0,25: Hauskante darf am Straßen-Ende (End-Platz)
                // knapp an der Avenue stehen, wie bisher der
                // Vorgarten – die Fahrspur bleibt frei.
                if (DungeonPaths.IsOnPath(q, -0.25f)) return false;
                if (IsInRiver(q, 0.1f)) return false;
            }
        }
        foreach (var t in TowerSpots)
            if (Mathf.Abs(c.x - t.x) < halfX + 2.85f &&
                Mathf.Abs(c.z - t.z) < halfZ + 2.85f) return false;
        foreach (var b in SouthBlocks)
            if (Mathf.Abs(c.x - b.x) < halfX + 2.85f &&
                Mathf.Abs(c.z - b.z) < halfZ + 2.50f) return false;
        Vector3[] keepOut =
        {
            new Vector3(0f, 0f, 0f), new Vector3(30f, 0f, 34f),
            new Vector3(24f, 0f, 30f), keepClearPoint,
            new Vector3(37.5f, 0f, 52f), new Vector3(46.5f, 0f, 54f),
            new Vector3(52f, 0f, 12.5f),
        };
        foreach (var k in keepOut)
            if (Mathf.Abs(c.x - k.x) < halfX + 1.5f &&
                Mathf.Abs(c.z - k.z) < halfZ + 1.5f) return false;
        return true;
    }

    static void TryPlaceHouse(Transform parent, Vector3 center, float rotY, System.Random rng, bool ruined)
    {
        float halfX = Mathf.Abs(rotY) == 90f ? 3.1f : 3.8f;
        float halfZ = Mathf.Abs(rotY) == 90f ? 3.8f : 3.1f;
        if (!IsHousePlotFree(center, halfX, halfZ))
        {
            Debug.LogWarning("Dungeon City: Hausplatz " + center + " ist nicht frei – Haus weggelassen.");
            return;
        }
        // Grosses Haus als Asset-Modell (22:28), Code-Haus nur
        // Fallback ohne Assets.
        if (!DungeonExternalBuildings.TryPlaceAny(parent,
                DungeonExternalBuildings.AllHouses,
                ruined ? 4 : 2, center, rotY, 7.6f, 8.4f, ruined, rng))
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

    // Grosses Haus (7x5 m) im gemeinsamen Stil: Stein/Holz/Putz,
    // Schindeldach mit Gaube, Rinnen, Ziegel-Schornstein mit
    // Rauch, Tuer mit Hausnummer, Fenster mit Laeden und
    // Blumenkaesten, Vorgarten mit Zaun und Tor. Kaputt (Ost):
    // gleiche Bauart, Front eingestuerzt, Dachplatte daneben,
    // Brandflecken/Risse, kaputter Zaun, Trümmer/Ranken/Pilze.
    // Front ist lokal +z. Collider an Wänden/Tür/Dach/Zaun –
    // der Pfadfinder routet drumherum, Türen sind Deko.
    static void House(Transform parent, Vector3 center, System.Random rng, float rotY, bool ruined)
    {
        var house = new GameObject(ruined ? "RuinedHouse" : "RealHouse");
        house.transform.SetParent(parent, false);
        house.transform.position = center;
        house.transform.rotation = Quaternion.Euler(0, rotY, 0);
        Transform t = house.transform;

        // Häuser größer (Janis, 20:10): 7x5x2,9 -> 7,6x6,2x5,6 m,
// zwei Stockwerke mit Fensterreihen bei 1,85 und 4,35 m.
// Breite bewusst nur 7,6: Der Nord-Verbinder (x=21,85 in den
// Nord-Hallen) läuft westlich am Süd-Haus vorbei – breiter
// würde die Route zuschieben. Tür bleibt 2,0 m.
        float w = 7.6f, d = 6.2f, h = 5.6f, th = 0.4f;
        int variant = center.x > 40f ? 0 : 2;
        HouseStyle style = StyleFor(variant, ruined);
        int number = center.x > 40f ? 13 : 7;
        Color woodDark = new Color(0.24f, 0.16f, 0.10f);

        PartSurface(t, PrimitiveType.Cube, "HouseFoundation",
            new Vector3(0, 0.22f, 0), new Vector3(w + 0.42f, 0.44f, d + 0.42f),
            SurfaceKind.Stone, new Color(0.52f, 0.50f, 0.46f), false,
            new Vector2(3f, 0.5f));
        PartSurface(t, PrimitiveType.Cube, "HouseWallBack",
            new Vector3(0, h * 0.5f, -d * 0.5f), new Vector3(w, h, th),
            style.facadeKind, style.facade, true, new Vector2(2.6f, 1.3f));
        float sideH = ruined ? h * 0.82f : h;
        PartSurface(t, PrimitiveType.Cube, "HouseWallLeft",
            new Vector3(-w * 0.5f, sideH * 0.5f, 0), new Vector3(th, sideH, d),
            style.facadeKind, style.facade, true, new Vector2(1.8f, 1.3f));
        PartSurface(t, PrimitiveType.Cube, "HouseWallRight",
            new Vector3(w * 0.5f, h * 0.5f, 0), new Vector3(th, h, d),
            style.facadeKind, style.facade, true, new Vector2(1.8f, 1.3f));
        if (!ruined)
        {
            PartSurface(t, PrimitiveType.Cube, "HouseWallFrontL",
                new Vector3(-2.4f, h * 0.5f, d * 0.5f), new Vector3(2.8f, h, th),
                style.facadeKind, style.facade, true, new Vector2(1.2f, 2.4f));
            PartSurface(t, PrimitiveType.Cube, "HouseWallFrontR",
                new Vector3(2.4f, h * 0.5f, d * 0.5f), new Vector3(2.8f, h, th),
                style.facadeKind, style.facade, true, new Vector2(1.2f, 2.4f));
            // Wand über der Tür bis zum Dach (zweites Stockwerk).
            PartSurface(t, PrimitiveType.Cube, "HouseWallFrontTop",
                new Vector3(0, (2.35f + h) * 0.5f, d * 0.5f),
                new Vector3(2f, h - 2.35f, th),
                style.facadeKind, style.facade, true, new Vector2(1f, 1.4f));
        }
        else
        {
            PartSurface(t, PrimitiveType.Cube, "HouseWallFrontL",
                new Vector3(-2.4f, 0.8f, d * 0.5f), new Vector3(2.8f, 1.6f, th),
                style.facadeKind, style.facade, true, new Vector2(1.2f, 0.8f));
            var frontR = PartSurface(t, PrimitiveType.Cube, "HouseWallFrontR",
                new Vector3(2.4f, h * 0.42f, d * 0.5f),
                new Vector3(2.8f, h * 0.84f, th),
                style.facadeKind, style.facade, true, new Vector2(1.1f, 1.1f));
            frontR.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            Part(t, PrimitiveType.Cube, "HouseDarkOpening",
                new Vector3(0, 1.1f, d * 0.5f - 0.35f),
                new Vector3(1.9f, 2.2f, 0.15f), new Color(0.02f, 0.02f, 0.03f), true);
            for (int i = 0; i < 3; i++)
                Part(t, PrimitiveType.Cube, "HouseScorch",
                    new Vector3(-2.8f + i * 2.6f, 2.1f + (i % 2) * 1.1f, d * 0.5f + 0.23f),
                    new Vector3(1.2f, 1.6f, 0.06f), new Color(0.03f, 0.03f, 0.03f), false);
            var crack = Part(t, PrimitiveType.Cube, "HouseCrack",
                new Vector3(3.3f, 2.6f, d * 0.5f + 0.23f),
                new Vector3(0.09f, 3.6f, 0.06f), new Color(0.02f, 0.02f, 0.02f), false);
            crack.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
        }
        // Fachwerk-Ecken + Traufbalken + Sockelband.
        foreach (float sx in new[] { -w * 0.5f, w * 0.5f })
            foreach (float sz in new[] { -d * 0.5f, d * 0.5f })
                PartSurface(t, PrimitiveType.Cube, "HouseCornerBeam",
                    new Vector3(sx, h * 0.5f, sz), new Vector3(0.34f, h, 0.34f),
                    SurfaceKind.Wood, woodDark, false, new Vector2(0.4f, 1.6f));
        Part(t, PrimitiveType.Cube, "HouseEaveBeam",
            new Vector3(0, h - 0.12f, d * 0.5f + 0.10f),
            new Vector3(w + 0.2f, 0.24f, 0.18f), woodDark, false);
        Part(t, PrimitiveType.Cube, "HouseBaseBand",
            new Vector3(0, 0.52f, d * 0.5f + 0.08f),
            new Vector3(w + 0.16f, 0.18f, 0.14f), style.trim, false);

        // Geschoss-Band zwischen den Stockwerken (Front + Seiten).
        Part(t, PrimitiveType.Cube, "HouseFloorBand",
            new Vector3(0, 3.05f, d * 0.5f + 0.08f),
            new Vector3(w + 0.16f, 0.20f, 0.14f), style.trim, false);
        foreach (float sx in new[] { -1f, 1f })
            Part(t, PrimitiveType.Cube, "HouseFloorBandSide",
                new Vector3(sx * (w * 0.5f + 0.08f), 3.05f, 0f),
                new Vector3(0.14f, 0.20f, d + 0.16f), style.trim, false);
        HouseDoor(t, new Vector3(0f, 0f, d * 0.5f + 0.1f), ruined, style, number);
        // Zwei Fensterreihen (Erdgeschoss + Obergeschoss), warm.
        foreach (float wy in new[] { 1.85f, 4.35f })
        {
            HouseWindow(t, new Vector3(-2.4f, wy, d * 0.5f + 0.24f), true, rng, ruined, style);
            HouseWindow(t, new Vector3(2.4f, wy, d * 0.5f + 0.24f), true, rng, ruined, style);
            if (wy > 3f) // Mitte unten ist die Tür
                HouseWindow(t, new Vector3(0f, wy, d * 0.5f + 0.24f), true, rng, ruined, style);
            foreach (float sz in new[] { -1.7f, 1.7f })
            {
                HouseWindow(t, new Vector3(-w * 0.5f - 0.24f, wy, sz), false, rng, ruined, style);
                HouseWindow(t, new Vector3(w * 0.5f + 0.24f, wy, sz), false, rng, ruined, style);
            }
            HouseWindow(t, new Vector3(-2.0f, wy, -d * 0.5f - 0.24f), true, rng, ruined, style);
            HouseWindow(t, new Vector3(2.0f, wy, -d * 0.5f - 0.24f), true, rng, ruined, style);
        }

        if (!ruined)
        {
            RoofPrism(t, "HouseRoof", new Vector3(0f, h, 0f),
                w + 1.05f, d + 1.05f, 2.10f, style.roof, true,
                Darken(style.facade, 0.88f));
            Part(t, PrimitiveType.Cube, "HouseRidge",
                new Vector3(0f, h + 2.13f, 0f),
                new Vector3(w + 1.05f, 0.16f, 0.34f), Darken(style.roof, 0.72f), false);
            Gutters(t, w, d, h - 0.04f, false);
            Dormer(t, new Vector3(-2.0f, h + 0.30f, d * 0.30f), style, false);
            PartSurface(t, PrimitiveType.Cube, "HouseChimney",
                new Vector3(2.7f, h + 1.60f, -0.6f),
                new Vector3(0.62f, 1.7f, 0.62f),
                SurfaceKind.Brick, new Color(0.60f, 0.35f, 0.26f), false,
                new Vector2(0.9f, 1.6f));
            Part(t, PrimitiveType.Cube, "HouseChimneyCap",
                new Vector3(2.7f, h + 2.55f, -0.6f),
                new Vector3(0.84f, 0.18f, 0.84f), new Color(0.30f, 0.29f, 0.28f), false);
            ChimneySmoke(t, new Vector3(2.7f, h + 2.70f, -0.6f));
            foreach (float gx in new[] { -1f, 1f })
            {
                Part(t, PrimitiveType.Cube, "HouseGableWindowFrame",
                    new Vector3(gx * (w * 0.5f + 0.55f), h + 0.95f, 0f),
                    new Vector3(0.12f, 0.78f, 0.68f), style.trim, false);
                Part(t, PrimitiveType.Cube, "HouseGableWindow",
                    new Vector3(gx * (w * 0.5f + 0.61f), h + 0.95f, 0f),
                    new Vector3(0.10f, 0.62f, 0.52f),
                    new Color(0.95f, 0.72f, 0.35f), false, true);
            }
        }
        else
        {
            var slope = PartSurface(t, PrimitiveType.Cube, "HouseBrokenRoof",
                new Vector3(0.3f, h + 0.55f, -1.15f),
                new Vector3(w + 0.6f, 0.18f, 3.1f),
                SurfaceKind.Shingle, style.roof, true, new Vector2(3.2f, 1.6f));
            slope.transform.localRotation = Quaternion.Euler(24f, 0f, -5f);
            var fallen = PartSurface(t, PrimitiveType.Cube, "HouseFallenRoof",
                new Vector3(1.8f, 0.7f, d * 0.5f + 1.5f),
                new Vector3(3.4f, 0.18f, 2.4f),
                SurfaceKind.Shingle, style.roof, true, new Vector2(2f, 1.4f));
            fallen.transform.localRotation = Quaternion.Euler(30f, 16f, 0f);
            for (int i = 0; i < 4; i++)
            {
                var rafter = Part(t, PrimitiveType.Cylinder, "HouseRafter",
                    new Vector3(-2.6f + i * 1.7f, h + 0.4f, 0.7f),
                    new Vector3(0.15f, 2.0f, 0.15f), new Color(0.26f, 0.17f, 0.09f), false);
                rafter.transform.localRotation = Quaternion.Euler(42f + i * 6f, 0f, -6f + i * 4f);
            }
            var chimney = PartSurface(t, PrimitiveType.Cube, "HouseBrokenChimney",
                new Vector3(2.1f, h + 0.55f, -0.6f),
                new Vector3(0.62f, 1.1f, 0.62f),
                SurfaceKind.Brick, new Color(0.34f, 0.20f, 0.15f), false,
                new Vector2(0.9f, 1f));
            chimney.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            // Aschehaufen + Trümmer + Bewuchs.
            Part(t, PrimitiveType.Sphere, "HouseAshPile",
                new Vector3(-0.8f, 0.10f, d * 0.5f + 1.15f),
                new Vector3(1.5f, 0.28f, 1.1f), new Color(0.16f, 0.15f, 0.14f), false);
            RubblePile(t, new Vector3(0.6f, 0f, d * 0.5f + 1.35f), 2.2f, rng);
            RubblePile(t, new Vector3(-2.6f, 0f, d * 0.5f + 0.75f), 1.3f, rng);
            Vines(t, new Vector3(w * 0.5f + 0.26f, 0f, -0.8f), h * 0.9f, rng);
            GlowMushroomsAt(t, new Vector3(-w * 0.5f - 0.6f, 0f, 1.4f), rng);
        }
        BuildFrontGarden(t, new Vector3(0f, 0f, d * 0.5f + 0.28f),
            Vector3.forward, w * 0.5f + 0.35f, ruined ? 1.55f : 1.95f,
            0f, ruined, 0, rng);
        HousePolish(t, w, d, h, 1f, ruined, style.sign);
    }


    // Alle Häuser geiler (Janis, 26.12. 21:23): gemeinsamer
    // Finish-Pass für Türme, Blockhäuser und große Häuser in
    // allen 4 Hallen – Neon-Traufkante an der Front (Trailer-
    // Akzent, flackert dezent), zwei Türlaternen, Steinplatten
    // vom Gartentor zur Tür, Moos-Sockel und Hängekörbe mit
    // Blumen. Ruinen: Neon dunkel/kaputt, kein Licht, Platten
    // verrutscht. frontSign: +1 Front lokal +z, -1 Front -z.
    // Eine Haus-Textur bleibt, keine neuen echten Lichter,
    // keine Collider (Platten flach, Laternen an der Wand).
    static void HousePolish(Transform t, float w, float d, float h,
        float frontSign, bool ruined, Color neon)
    {
        float fz = frontSign * (d * 0.5f + 0.16f);
        // Neon-Traufkante über der Front.
        var trim = Part(t, PrimitiveType.Cube, "HouseNeonTrim",
            new Vector3(0f, h - 0.28f, fz),
            new Vector3(w + 0.10f, 0.09f, 0.09f),
            ruined ? Darken(neon, 0.22f) : neon, false, !ruined);
        if (!ruined) trim.AddComponent<NeonFlicker>();
        // Türlaternen links/rechts der Tür (nur Glow, kein Licht).
        foreach (float sx in new[] { -1.05f, 1.05f })
        {
            Part(t, PrimitiveType.Cube, "HouseLanternArm",
                new Vector3(sx, 2.42f, frontSign * (d * 0.5f + 0.22f)),
                new Vector3(0.07f, 0.07f, 0.44f),
                new Color(0.14f, 0.11f, 0.08f), false);
            Part(t, PrimitiveType.Sphere, "HouseDoorLantern",
                new Vector3(sx, 2.22f, frontSign * (d * 0.5f + 0.42f)),
                new Vector3(0.24f, 0.30f, 0.24f),
                ruined ? new Color(0.09f, 0.09f, 0.09f)
                       : new Color(1f, 0.72f, 0.32f), false, !ruined);
        }
        // Steinplatten vom Tor zur Tür (flach, begehbar).
        for (int i = 0; i < 3; i++)
        {
            var slab = PartSurface(t, PrimitiveType.Cube, "HouseStepSlab",
                new Vector3(ruined ? (i - 1) * 0.22f : 0f, 0.045f,
                    frontSign * (d * 0.5f + 0.85f + i * 0.78f)),
                new Vector3(1.15f, 0.09f, 0.62f),
                SurfaceKind.Stone, new Color(0.55f, 0.53f, 0.48f),
                false, new Vector2(1f, 0.6f));
            if (ruined)
                slab.transform.localRotation = Quaternion.Euler(0f, (i - 1) * 14f, 0f);
            Material cobble = DungeonAssetProps.CobbleMaterial(i * 5 + 2,
                new Vector2(1f, 0.6f), new Color(0.85f, 0.82f, 0.78f));
            if (cobble != null) slab.GetComponent<Renderer>().material = cobble;
        }
        // Trailer-Pass: Stein-Erdgeschoss, Fachwerk oben,
        // Balkon, haengende Neon-Laterne, Ranken – wie stadt.webp.
        Color timber = new Color(0.16f, 0.11f, 0.07f);
        PartSurface(t, PrimitiveType.Cube, "HouseStoneBase",
            new Vector3(0f, 0.62f, frontSign * (d * 0.5f + 0.04f)),
            new Vector3(w + 0.08f, 1.24f, 0.10f),
            SurfaceKind.Stone, ruined ? new Color(0.20f, 0.19f, 0.18f)
                                      : new Color(0.34f, 0.32f, 0.30f),
            false, new Vector2(w * 0.5f, 0.7f));
        float beamY0 = Mathf.Max(2.9f, h * 0.52f);
        foreach (float bx in new[] { -w * 0.5f + 0.18f, 0f, w * 0.5f - 0.18f })
            Part(t, PrimitiveType.Cube, "HouseTimberV",
                new Vector3(bx, (beamY0 + h) * 0.5f, fz),
                new Vector3(0.20f, h - beamY0, 0.10f), timber, false);
        foreach (float by in new[] { beamY0, h - 0.55f })
            Part(t, PrimitiveType.Cube, "HouseTimberH",
                new Vector3(0f, by, fz),
                new Vector3(w, 0.20f, 0.10f), timber, false);
        foreach (float sx in new[] { -1f, 1f })
        {
            var diag = Part(t, PrimitiveType.Cube, "HouseTimberDiag",
                new Vector3(sx * w * 0.25f, (beamY0 + h - 0.55f) * 0.5f, fz),
                new Vector3(0.16f, Mathf.Max(0.8f, h - beamY0 - 0.4f), 0.09f),
                timber, false);
            diag.transform.localRotation = Quaternion.Euler(0f, 0f, sx * 32f);
        }
        if (!ruined && h > 4.6f)
        {
            float balcY = beamY0 + 0.15f;
            Part(t, PrimitiveType.Cube, "HouseBalcony",
                new Vector3(0f, balcY, frontSign * (d * 0.5f + 0.45f)),
                new Vector3(2.6f, 0.14f, 0.9f), timber, false);
            for (int i = 0; i < 7; i++)
                Part(t, PrimitiveType.Cube, "HouseBalconyPost",
                    new Vector3(-1.2f + i * 0.4f, balcY + 0.38f,
                        frontSign * (d * 0.5f + 0.86f)),
                    new Vector3(0.07f, 0.72f, 0.07f), timber, false);
            Part(t, PrimitiveType.Cube, "HouseBalconyRail",
                new Vector3(0f, balcY + 0.76f, frontSign * (d * 0.5f + 0.86f)),
                new Vector3(2.6f, 0.09f, 0.09f), timber, false);
            Part(t, PrimitiveType.Cube, "HouseBalconyFlowers",
                new Vector3(0f, balcY + 0.90f, frontSign * (d * 0.5f + 0.86f)),
                new Vector3(2.3f, 0.20f, 0.24f),
                new Color(0.10f, 0.32f, 0.16f), false, true);
        }
        // Haengende Neon-Laterne wie im Trailer (Pink/Cyan).
        float lx = w * 0.5f - 0.55f;
        Part(t, PrimitiveType.Cube, "HouseHangArm",
            new Vector3(lx, h - 0.85f, frontSign * (d * 0.5f + 0.42f)),
            new Vector3(0.08f, 0.08f, 0.85f), timber, false);
        var hang = Part(t, PrimitiveType.Cube, "HouseHangLantern",
            new Vector3(lx, h - 1.35f, frontSign * (d * 0.5f + 0.80f)),
            new Vector3(0.34f, 0.52f, 0.34f),
            ruined ? new Color(0.08f, 0.08f, 0.08f) : neon, false, !ruined);
        if (!ruined) hang.AddComponent<NeonFlicker>();
        // Ranken an den Front-Ecken.
        foreach (float sx in new[] { -1f, 1f })
            for (int i = 0; i < 4; i++)
                Part(t, PrimitiveType.Sphere, "HouseVine",
                    new Vector3(sx * (w * 0.5f - 0.22f - i * 0.10f),
                        h - 0.9f - i * (h * 0.16f),
                        frontSign * (d * 0.5f + 0.14f)),
                    new Vector3(0.55f, 0.42f, 0.22f),
                    new Color(0.06f, 0.22f, 0.10f), false);
        // Moos-Sockel an der Front (Returnal-Bewuchs).
        Part(t, PrimitiveType.Cube, "HouseMossBase",
            new Vector3(0f, 0.16f, frontSign * (d * 0.5f + 0.05f)),
            new Vector3(w + 0.06f, 0.32f, 0.10f),
            ruined ? new Color(0.04f, 0.16f, 0.09f)
                   : new Color(0.07f, 0.24f, 0.12f), false);
        // Hängekörbe mit Blumen an den Front-Ecken.
        if (!ruined)
            foreach (float sx in new[] { -1f, 1f })
            {
                Part(t, PrimitiveType.Sphere, "HouseHangingBasket",
                    new Vector3(sx * (w * 0.5f - 0.35f), 2.85f,
                        frontSign * (d * 0.5f + 0.34f)),
                    new Vector3(0.42f, 0.34f, 0.42f),
                    new Color(0.10f, 0.30f, 0.14f), false);
                Part(t, PrimitiveType.Sphere, "HouseBasketFlower",
                    new Vector3(sx * (w * 0.5f - 0.35f), 3.02f,
                        frontSign * (d * 0.5f + 0.34f)),
                    new Vector3(0.30f, 0.18f, 0.30f),
                    sx < 0f ? new Color(0.85f, 0.40f, 0.30f)
                            : new Color(0.95f, 0.75f, 0.32f), false, true);
            }
    }

    // Fenster mit Rahmen, Sprosse, Fensterbank, Laeden und
    // Blumenkasten. front=true: Wand in xy-Ebene, sonst Seitenwand.
    // Kaputt: dunkel, teils vernagelt, ein Laden haengt schief.
    static void HouseWindow(Transform t, Vector3 pos, bool front, System.Random rng,
        bool ruined, HouseStyle style)
    {
        bool lit = !ruined && rng.NextDouble() < 0.82;
        Color glass = ruined ? new Color(0.03f, 0.03f, 0.04f)
            : lit ? new Color(0.95f, 0.72f, 0.35f) : new Color(0.08f, 0.11f, 0.16f);
        Vector3 frameScale = front ? new Vector3(1.08f, 1.28f, 0.14f)
                                   : new Vector3(0.14f, 1.28f, 1.08f);
        Vector3 glassScale = front ? new Vector3(0.88f, 1.08f, 0.16f)
                                   : new Vector3(0.16f, 1.08f, 0.88f);
        Part(t, PrimitiveType.Cube, "HouseWindowFrame", pos, frameScale, style.trim, false);
        Part(t, PrimitiveType.Cube, "HouseWindowGlass", pos, glassScale, glass, false, lit);
        if (!ruined)
        {
            Part(t, PrimitiveType.Cube, "HouseWindowBarV", pos,
                front ? new Vector3(0.08f, 1.08f, 0.18f) : new Vector3(0.18f, 1.08f, 0.08f),
                new Color(0.30f, 0.22f, 0.14f), false);
            Part(t, PrimitiveType.Cube, "HouseWindowBarH", pos,
                front ? new Vector3(0.88f, 0.08f, 0.18f) : new Vector3(0.18f, 0.08f, 0.88f),
                new Color(0.30f, 0.22f, 0.14f), false);
        }
        foreach (float side in new[] { -1f, 1f })
        {
            if (ruined && side > 0f && rng.NextDouble() < 0.45) continue;
            Vector3 sp = front
                ? pos + new Vector3(side * 0.80f, 0f, -0.02f * Mathf.Sign(pos.z))
                : pos + new Vector3(-0.02f * Mathf.Sign(pos.x), 0f, side * 0.80f);
            var shutter = PartSurface(t, PrimitiveType.Cube, "HouseShutter", sp,
                front ? new Vector3(0.42f, 1.22f, 0.08f)
                      : new Vector3(0.08f, 1.22f, 0.42f),
                SurfaceKind.Wood, style.shutter, false, new Vector2(0.45f, 1.1f));
            if (ruined)
                shutter.transform.localRotation = front
                    ? Quaternion.Euler(0f, 0f, side * 11f)
                    : Quaternion.Euler(side * 11f, 0f, 0f);
        }
        if (ruined && rng.NextDouble() < 0.6)
        {
            var plank = Part(t, PrimitiveType.Cube, "HouseWindowPlank", pos,
                front ? new Vector3(1.25f, 0.18f, 0.20f)
                      : new Vector3(0.20f, 0.18f, 1.25f),
                new Color(0.30f, 0.20f, 0.11f), false);
            plank.transform.localRotation = front
                ? Quaternion.Euler(0f, 0f, -16f) : Quaternion.Euler(-16f, 0f, 0f);
        }
        Vector3 sillPos = pos + new Vector3(0f, -0.72f, 0f);
        Part(t, PrimitiveType.Cube, "HouseWindowSill", sillPos,
            front ? new Vector3(1.28f, 0.12f, 0.32f)
                  : new Vector3(0.32f, 0.12f, 1.28f),
            new Color(0.58f, 0.55f, 0.50f), false);
        if (!ruined && front && pos.z > 0f)
        {
            PartSurface(t, PrimitiveType.Cube, "HouseFlowerBox",
                pos + new Vector3(0f, -0.88f, 0.18f),
                new Vector3(1.15f, 0.24f, 0.30f),
                SurfaceKind.Wood, new Color(0.34f, 0.22f, 0.13f), false,
                new Vector2(1f, 0.3f));
            for (int i = 0; i < 4; i++)
                Part(t, PrimitiveType.Sphere, "HouseFlower",
                    pos + new Vector3(-0.42f + i * 0.28f, -0.68f, 0.18f),
                    new Vector3(0.18f, 0.16f, 0.18f),
                    i % 2 == 0 ? new Color(0.82f, 0.38f, 0.28f)
                               : new Color(0.92f, 0.72f, 0.30f), false, true);
        }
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

        float w = 7f, d = 5.6f, h = 4.2f, th = 0.4f; // größer (20:10), wie die anderen Häuser
        float tilt = 76f;
        // Anhebung: rotierte Ecken (y in [0, h+1.7], z in [-d/2, d/2])
        // um x: y' = y*cos - z*sin. Minimum bei y=0, z=+d/2.
        float lift = (d * 0.5f) * Mathf.Sin(tilt * Mathf.Deg2Rad) + 0.05f;
        var body = new GameObject("ToppledBody");
        body.transform.SetParent(t, false);
        body.transform.localPosition = new Vector3(0f, lift, 0f);
        body.transform.localRotation = Quaternion.Euler(tilt, 0f, 4f);
        Transform b = body.transform;

        HouseStyle style = StyleFor(4, true);
        Color woodDark = new Color(0.20f, 0.12f, 0.06f);
        PartSurface(b, PrimitiveType.Cube, "ToppledFoundation", new Vector3(0, 0.22f, 0), new Vector3(w + 0.4f, 0.44f, d + 0.4f), SurfaceKind.Stone, new Color(0.42f, 0.40f, 0.38f), true, new Vector2(2.6f, 0.5f));
        PartSurface(b, PrimitiveType.Cube, "ToppledWallBack", new Vector3(0, h * 0.5f, -d * 0.5f), new Vector3(w, h, th), style.facadeKind, style.facade, true, new Vector2(2.4f, 1.3f));
        PartSurface(b, PrimitiveType.Cube, "ToppledWallLeft", new Vector3(-w * 0.5f, h * 0.5f, 0), new Vector3(th, h, d), style.facadeKind, style.facade, true, new Vector2(1.8f, 1.3f));
        PartSurface(b, PrimitiveType.Cube, "ToppledWallRight", new Vector3(w * 0.5f, h * 0.42f, 0), new Vector3(th, h * 0.84f, d), style.facadeKind, style.facade, true, new Vector2(1.8f, 1.1f));
        PartSurface(b, PrimitiveType.Cube, "ToppledWallFrontL", new Vector3(-2.2f, h * 0.5f, d * 0.5f), new Vector3(2.6f, h, th), style.facadeKind, style.facade, true, new Vector2(1f, 1.3f));
        PartSurface(b, PrimitiveType.Cube, "ToppledWallFrontR", new Vector3(2.2f, h * 0.5f, d * 0.5f), new Vector3(2.6f, h, th), style.facadeKind, style.facade, true, new Vector2(1f, 1.3f));
        foreach (float sx in new[] { -w * 0.5f, w * 0.5f })
            foreach (float sz in new[] { -d * 0.5f, d * 0.5f })
                Part(b, PrimitiveType.Cube, "ToppledCornerBeam", new Vector3(sx, h * 0.5f, sz), new Vector3(0.34f, h, 0.34f), woodDark, false);
        HouseDoor(b, new Vector3(0f, 0f, d * 0.5f + 0.1f), true, style, 9);
        HouseWindow(b, new Vector3(-2.2f, 1.85f, d * 0.5f + 0.24f), true, rng, true, style);
        HouseWindow(b, new Vector3(2.2f, 1.85f, d * 0.5f + 0.24f), true, rng, true, style);
        HouseWindow(b, new Vector3(-1.8f, 1.85f, -d * 0.5f - 0.24f), true, rng, true, style);
        // Dach bleibt drauf (zeigt jetzt zur Halle), eine Ecke
        // abgebrochen: Platte + Sparren daneben.
        Color roofColor = style.roof;
        RoofPrism(b, "ToppledRoof", new Vector3(0f, h, 0f), w + 0.9f, d + 0.9f, 1.7f, roofColor, true, Darken(style.facade, 0.9f));
        Part(b, PrimitiveType.Cube, "ToppledRidge", new Vector3(0f, h + 1.73f, 0f), new Vector3(w + 1.0f, 0.16f, 0.34f), roofColor * 0.7f, false);
        var chimney = PartSurface(b, PrimitiveType.Cube, "ToppledChimney", new Vector3(1.8f, h + 1.0f, -0.6f), new Vector3(0.6f, 1.4f, 0.6f), SurfaceKind.Brick, new Color(0.36f, 0.21f, 0.16f), false, new Vector2(0.9f, 1.3f));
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
        // Brandspur + kaputter Vorgarten-Zaun (gleiche Bauart wie
        // West, nur zerstoert; ohne unsichtbare Blockade).
        Part(t, PrimitiveType.Sphere, "ToppledAshPile",
            new Vector3(-1.4f, 0.10f, 5.1f), new Vector3(1.6f, 0.28f, 1.1f),
            new Color(0.15f, 0.14f, 0.13f), false);
        BuildFrontGarden(t, new Vector3(0f, 0f, 5.35f), Vector3.forward,
            3.15f, 1.55f, 0f, true, 0, rng);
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
        Part(t, PrimitiveType.Cube, "SwingSeat1", new Vector3(-1f, 1f, 0), new Vector3(0.7f, 0.08f, 0.4f), new Color(0.05f, 0.42f, 0.52f), false, true);
        Part(t, PrimitiveType.Cube, "SwingSeat2", new Vector3(1f, 0.7f, 0.3f), new Vector3(0.7f, 0.08f, 0.4f), new Color(0.10f, 0.45f, 0.22f), false, true);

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
    Color baseEmission;
    bool hasEmission;
    void Start()
    {
        var r = GetComponent<Renderer>();
        if (r != null) mat = r.material;
        baseScale = transform.localScale;
        baseY = transform.localPosition.y;
        if (mat != null && mat.HasProperty("_EmissionColor"))
        {
            baseEmission = mat.GetColor("_EmissionColor");
            hasEmission = baseEmission.maxColorComponent > 0.001f;
        }
    }
    void Update()
    {
        t += Time.deltaTime;
        if (mat != null)
        {
            mat.mainTextureOffset += new Vector2(scrollX, scrollY) * Time.deltaTime;
            // Normalen gegenläufig scrollen (Wasser-Effekt 20:10):
            // Zwei Bewegungen übereinander = Strömung statt
            // fahrender Tapete. Emission schimmert leicht.
            if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") != null)
                mat.SetTextureOffset("_BumpMap",
                    mat.GetTextureOffset("_BumpMap")
                    + new Vector2(-scrollX * 0.7f, scrollY * 0.55f) * Time.deltaTime);
            if (hasEmission)
                mat.SetColor("_EmissionColor",
                    baseEmission * (1f + Mathf.Sin(t * 1.7f) * 0.25f));
        }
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

// Biom-Stimmung wie in Returnal: West-Halle = überwucherte
// Ruinen (dunkles Grün/Blau, Regen-Nebel), Ost-Halle = rote
// Wüste (rötlicher Nebel, warmes rotes Licht). Blendet am Tor
// (Welt-x = 57, gemeinsame Wand) sanft um, je nachdem, wo der
// Spieler steht. Ego-Modus behält seinen dünneren Nebel.
public class BiomeMoodZone : MonoBehaviour
{
    // Nebel-Schalter (Janis, 26.12. 22:27: "mach den nebel
    // erst mal weg, wir muessen das lvl design angehen").
    // false = kein Fog, keine Boden-Nebel-Baenke, klare Sicht
    // auf die ganze 120x120-Map, damit man das Level-Design
    // beurteilen kann. Zum Wiedereinschalten nur hier true
    // setzen - alle Fog-Werte unten bleiben erhalten.
    public const bool FogEnabled = false;

    // Nebel richtig (Janis, 26.12. 22:22): vorher dunkelgruen
    // (0,012/0,045/0,038) bei Dichte 0,020 = gruene Suppe,
    // Stadt kaum lesbar. Jetzt neutrales dunkles Blau-Grau,
    // Dichte 0,0115 (Exp2: 30 m ~89 % Kontrast, 60 m ~62 %,
    // 100 m ~27 % - Stadt klar, Ferne weich weg). Gruen nur
    // noch in Moos/Pflanzen, nicht in Luft/Licht.
    public static readonly Color WestFog = new Color(0.030f, 0.042f, 0.056f);
    public static readonly Color EastFog = new Color(0.038f, 0.044f, 0.054f);
    public const float WestDensity = 0.0115f;
    public const float EastDensity = 0.0110f;
    public static readonly Color WestSky = new Color(0.11f, 0.14f, 0.18f);
    public static readonly Color EastSky = new Color(0.13f, 0.14f, 0.17f);
    public static readonly Color WestSun = new Color(0.80f, 0.87f, 0.96f);
    public static readonly Color EastSun = new Color(0.90f, 0.87f, 0.80f);

    Transform player;
    Light sun;
    float blend; // 0 = West, 1 = Ost

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        var s = GameObject.Find("Sun");
        if (s != null) sun = s.GetComponent<Light>();
        blend = player != null && player.position.x > 57f ? 1f : 0f;
        Apply();
    }

    void Update()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            else return;
        }
        float target = Mathf.Clamp01((player.position.x - 52f) / 10f);
        if (Mathf.Abs(target - blend) < 0.001f) return;
        blend = Mathf.MoveTowards(blend, target, Time.deltaTime * 0.35f);
        Apply();
    }

    void Apply()
    {
        RenderSettings.fog = FogEnabled;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(WestFog, EastFog, blend);
        float density = Mathf.Lerp(WestDensity, EastDensity, blend);
        if (FirstPersonMode.IsActive) density = Mathf.Min(density, 0.0075f);
        RenderSettings.fogDensity = density;
        RenderSettings.ambientSkyColor = Color.Lerp(WestSky, EastSky, blend);
        RenderSettings.ambientEquatorColor = Color.Lerp(
            new Color(0.075f, 0.085f, 0.105f), new Color(0.085f, 0.085f, 0.100f), blend);
        RenderSettings.ambientGroundColor = Color.Lerp(
            new Color(0.030f, 0.035f, 0.042f), new Color(0.036f, 0.036f, 0.040f), blend);
        if (sun != null)
        {
            sun.color = Color.Lerp(WestSun, EastSun, blend);
            sun.intensity = FogEnabled ? Mathf.Lerp(0.95f, 0.90f, blend) : Mathf.Lerp(0.88f, 0.84f, blend);
        }
    }
}

// Boden-Nebel driftet langsam seitlich hin und her (Sinus,
// wenige Dezimeter), damit die Schwaden leben statt als
// starre Klumpen zu haengen. Kein Collider, kein Gameplay.
public class GroundFogDrift : MonoBehaviour
{
    public float phase;
    public float speed = 0.07f;
    Vector3 start;
    void Start() { start = transform.localPosition; }
    void Update()
    {
        float d = Mathf.Sin(Time.time * speed * 6.28f + phase) * 0.8f;
        transform.localPosition = start + new Vector3(d, 0f, d * 0.4f);
    }
}
