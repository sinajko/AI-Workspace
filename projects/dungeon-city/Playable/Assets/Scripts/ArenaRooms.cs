using UnityEngine;

// Walls and rooms for the arena, Diablo-style: eine große offene
// Halle mit 6 Raum-Zonen (3 Spalten x 2 Reihen) als Spawn-/
// Wellen-Zonen – aber OHNE Trennwände (Janis, 26.12.): nur die
// vier Außenwände stehen. Enemies spawnen in einer Zone und
// wandern frei durch die Halle (Aggro erst bei Nähe, siehe
// EnemyAI). Torches mark the outer walls.
// Eine große Ebene (Janis, 26.12.): Die bisherige untere Ebene
// hängt als zweite Halle östlich daneben (y=0, kein Abstieg).
// Dafür kann die Ost- bzw. Westwand eine Durchgangs-Öffnung
// bekommen (openEast/openWest), damit beide Hallen nahtlos
// begehbar verbunden sind.
public static class ArenaRooms
{
    public struct Room
    {
        public bool valid;
        public Vector2 min; // x, z
        public Vector2 max; // x, z
        public Vector3 RandomPoint(float margin)
        {
            return new Vector3(
                Random.Range(min.x + margin, max.x - margin),
                0f,
                Random.Range(min.y + margin, max.y - margin));
        }
    }

    const float WallHeight = 3f;
    const float WallThick = 1f;

    // Durchgang zwischen West- und Ost-Halle (eine große Ebene):
    // Lücke in der gemeinsamen Wand, z von 24 bis 36 (12 m breit,
    // Arena z = -3..57). Der Verbinder-Steinweg läuft bei z=30
    // hindurch (siehe FloorController/LevelBuilderEditor).
    public const float PassageMinZ = 24f;
    public const float PassageMaxZ = 36f;
    // Durchgänge nach Norden (Map doppelt so groß, Janis 26.12.
    // 19:41): Die Map ist jetzt 2x2 Hallen (120x120 m statt
    // 120x60) – Südwest Stadt, Südost Crimson, Nordwest Stadt,
    // Nordost Crimson. Öffnung in Nord-/Südwand bei x 24..36.
    public const float PassageMinX = 24f;
    public const float PassageMaxX = 36f;

    public static Room[] Build(Transform parent, float minX, float minZ, float maxX, float maxZ,
        bool openEast = false, bool openWest = false,
        bool openNorth = false, bool openSouth = false)
    {
        // Outer walls. Wände auf Wunsch mit Durchgangs-Öffnung
        // (zwei Wandstücke statt einem), damit die Nachbar-Halle
        // nahtlos anschliesst (Ost/West und seit der doppelt so
        // großen Map auch Nord/Süd).
        if (openSouth)
        {
            Wall(parent, new Vector3((minX - WallThick + PassageMinX) * 0.5f, WallHeight * 0.5f, minZ - WallThick * 0.5f),
                new Vector3(PassageMinX - (minX - WallThick), WallHeight, WallThick));
            Wall(parent, new Vector3((PassageMaxX + maxX + WallThick) * 0.5f, WallHeight * 0.5f, minZ - WallThick * 0.5f),
                new Vector3((maxX + WallThick) - PassageMaxX, WallHeight, WallThick));
        }
        else
            Wall(parent, new Vector3((minX + maxX) * 0.5f, WallHeight * 0.5f, minZ - WallThick * 0.5f),
                new Vector3(maxX - minX + WallThick * 2f, WallHeight, WallThick));
        if (openNorth)
        {
            Wall(parent, new Vector3((minX - WallThick + PassageMinX) * 0.5f, WallHeight * 0.5f, maxZ + WallThick * 0.5f),
                new Vector3(PassageMinX - (minX - WallThick), WallHeight, WallThick));
            Wall(parent, new Vector3((PassageMaxX + maxX + WallThick) * 0.5f, WallHeight * 0.5f, maxZ + WallThick * 0.5f),
                new Vector3((maxX + WallThick) - PassageMaxX, WallHeight, WallThick));
            // Warmes Licht im Nord-Durchgang, wie am Ost-Tor.
            DungeonLights.AddFlickerLight(parent,
                new Vector3((PassageMinX + PassageMaxX) * 0.5f, 2.2f, maxZ),
                new Color(1f, 0.55f, 0.15f), 11f, 3.2f);
        }
        else
            Wall(parent, new Vector3((minX + maxX) * 0.5f, WallHeight * 0.5f, maxZ + WallThick * 0.5f),
                new Vector3(maxX - minX + WallThick * 2f, WallHeight, WallThick));
        if (openWest)
        {
            Wall(parent, new Vector3(minX - WallThick * 0.5f, WallHeight * 0.5f, (minZ - WallThick + PassageMinZ) * 0.5f),
                new Vector3(WallThick, WallHeight, PassageMinZ - (minZ - WallThick)));
            Wall(parent, new Vector3(minX - WallThick * 0.5f, WallHeight * 0.5f, (PassageMaxZ + maxZ + WallThick) * 0.5f),
                new Vector3(WallThick, WallHeight, (maxZ + WallThick) - PassageMaxZ));
        }
        else
            Wall(parent, new Vector3(minX - WallThick * 0.5f, WallHeight * 0.5f, (minZ + maxZ) * 0.5f),
                new Vector3(WallThick, WallHeight, maxZ - minZ + WallThick * 2f));
        if (openEast)
        {
            Wall(parent, new Vector3(maxX + WallThick * 0.5f, WallHeight * 0.5f, (minZ - WallThick + PassageMinZ) * 0.5f),
                new Vector3(WallThick, WallHeight, PassageMinZ - (minZ - WallThick)));
            Wall(parent, new Vector3(maxX + WallThick * 0.5f, WallHeight * 0.5f, (PassageMaxZ + maxZ + WallThick) * 0.5f),
                new Vector3(WallThick, WallHeight, (maxZ + WallThick) - PassageMaxZ));
            // Warmes Licht im Durchgang, damit man die Öffnung
            // von weitem sieht.
            DungeonLights.AddFlickerLight(parent,
                new Vector3(maxX, 2.2f, (PassageMinZ + PassageMaxZ) * 0.5f),
                new Color(1f, 0.55f, 0.15f), 11f, 3.2f); // Licht-Pass 26.12.: 1,8 -> 3,2
        }
        else
            Wall(parent, new Vector3(maxX + WallThick * 0.5f, WallHeight * 0.5f, (minZ + maxZ) * 0.5f),
                new Vector3(WallThick, WallHeight, maxZ - minZ + WallThick * 2f));

        // Keine Trennwände mehr (Janis, 26.12.): Nur noch die vier
        // Außenwände stehen – das Level ist eine große offene Halle
        // statt 6 abgetrennter Räume. Die 6 Raum-Zonen unten bleiben
        // als Spawn-/Wellen-Zonen bestehen, nur ohne Wände dazwischen.
        // Die alten Trennlinien (x = 1/3 und 2/3, z = 1/2) leben nur
        // noch als Wegpunkte des Steinweg-Rings weiter (siehe
        // BuildPaths) – dort stand früher je eine Wand mit Türen.
        float divX1 = minX + (maxX - minX) * 0.33f; // x = 17
        float divX2 = minX + (maxX - minX) * 0.67f; // x = 37
        float divZ = minZ + (maxZ - minZ) * 0.5f;   // z = 27

        // Fackeln an den Außenwänden (früher standen sie an den
        // Türen der Trennwände – die gibt es nicht mehr). Je 3 pro
        // Seite, 4 davon mit echtem Flickerlicht (eins pro Seite).
        // Positionen meiden die Fluss-Durchlässe in der Südwand
        // (Westfluss x≈13,5, Ostfluss x≈41) und den Fluss-Auslass
        // in der Nordwand (x≈9).
        Vector3[] torchSpots = new Vector3[]
        {
            // Südwand (z = minZ), Fackel zeigt nach +z.
            new Vector3(minX + 9f, 0f, minZ), new Vector3((minX + maxX) * 0.5f, 0f, minZ), new Vector3(maxX - 7f, 0f, minZ),
            // Nordwand (z = maxZ), Fackel zeigt nach -z.
            new Vector3(minX + 23f, 0f, maxZ), new Vector3(minX + 37f, 0f, maxZ), new Vector3(maxX - 7f, 0f, maxZ),
            // Westwand (x = minX), Fackel zeigt nach +x.
            new Vector3(minX, 0f, minZ + 18f), new Vector3(minX, 0f, minZ + 33f), new Vector3(minX, 0f, minZ + 48f),
            // Ostwand (x = maxX), Fackel zeigt nach -x.
            new Vector3(maxX, 0f, minZ + 18f), new Vector3(maxX, 0f, minZ + 33f), new Vector3(maxX, 0f, minZ + 48f),
        };
        Vector3[] torchNormals = new Vector3[]
        {
            Vector3.forward, Vector3.forward, Vector3.forward,
            Vector3.back, Vector3.back, Vector3.back,
            Vector3.right, Vector3.right, Vector3.right,
            Vector3.left, Vector3.left, Vector3.left,
        };
        for (int i = 0; i < torchSpots.Length; i++)
        {
            // An der gemeinsamen Wand (Durchgang zur anderen Halle)
            // keine Fackeln – sie würden doppelt stehen bzw. mitten
            // in der Öffnung schweben. Die Fackeln sitzen dann nur
            // an den echten Außenwänden des großen Levels.
            if (openWest && i >= 6 && i <= 8) continue;
            if (openEast && i >= 9) continue;
            if (openSouth && i <= 2) continue;
            if (openNorth && i >= 3 && i <= 5) continue;
            // Eins pro Seite mit Licht: Süd-Mitte, Nord-Mitte,
            // West-Mitte, Ost-Mitte.
            bool withLight = (i == 1) || (i == 4) || (i == 7) || (i == 10);
            Torch(parent, torchSpots[i], withLight, torchNormals[i]);
        }

        float inset = 1.5f;
        Room[] rooms = new Room[]
        {
            // Bottom row: west, middle, east.
            new Room { valid = true, min = new Vector2(minX + inset, minZ + inset), max = new Vector2(divX1 - inset, divZ - inset) },
            new Room { valid = true, min = new Vector2(divX1 + inset, minZ + inset), max = new Vector2(divX2 - inset, divZ - inset) },
            new Room { valid = true, min = new Vector2(divX2 + inset, minZ + inset), max = new Vector2(maxX - inset, divZ - inset) },
            // Top row: west, middle, east.
            new Room { valid = true, min = new Vector2(minX + inset, divZ + inset), max = new Vector2(divX1 - inset, maxZ - inset) },
            new Room { valid = true, min = new Vector2(divX1 + inset, divZ + inset), max = new Vector2(divX2 - inset, maxZ - inset) },
            new Room { valid = true, min = new Vector2(divX2 + inset, divZ + inset), max = new Vector2(maxX - inset, maxZ - inset) },
        };

        // Ring-Wegpunkte an den alten Trennlinien: früher standen
        // hier die Türen in den Trennwänden (zwei 6-m-Türen pro
        // Wand) – heute sind es nur noch Kurvenpunkte des Weges
        // auf offenem Boden. Die Werte bleiben, damit der Ring
        // dieselbe Route läuft wie bisher.
        const float doorW1a = 8f, doorW1b = 14f, doorW2a = 38f, doorW2b = 44f;
        const float doorE1a = 12f, doorE1b = 18f, doorE2a = 42f, doorE2b = 48f;
        const float doorS1a = 4f, doorS1b = 10f, doorS2a = 44f, doorS2b = 50f;

        BuildPaths(parent, rooms, divX1, divX2, divZ,
            doorW1a, doorW1b, doorW2a, doorW2b,
            doorE1a, doorE1b, doorE2a, doorE2b,
            doorS1a, doorS1b, doorS2a, doorS2b,
            minX, minZ, maxX, maxZ, openEast, openWest);
        return rooms;
    }

    static Vector3 RoomCenter(Room room)
    {
        return new Vector3((room.min.x + room.max.x) * 0.5f, 0f, (room.min.y + room.max.y) * 0.5f);
    }

    // Steinwege (DungeonPaths): ein Ring durch alle 6 Zonen –
    // Hauptroute, kein Raum isoliert, keine Sackgasse – plus
    // Abzweige zum Spawn, zum Safe Room und zum Level-2-Bogen.
    // Der Ring folgt dem Zonen-Graphen (R0–R1–R2–R5–R4–R3–R0);
    // die Wegpunkte an den alten Trennlinien (x = 17/37, z = 27)
    // sind heute nur noch Kurvenpunkte auf offenem Boden – dort
    // standen früher die Türen in den Trennwänden. Wo der Ring
    // einen Fluss kreuzt, baut ReturnalBiome eine Holzbrücke
    // (siehe dort) – der Weg selbst läuft geradeaus weiter, die
    // Brücke liegt darüber.
    // Die alten Teich-Umwege sind raus (keine Seen mehr), die
    // Wegpunkte sind nur noch sanfte Kurven durch die Räume.
    // Hauptweg (Janis, 26.12.: "Ein Weg, der von vorne bis hinten
    // durchgeht"): Eine breitere Hauptstraße (3,4 m statt 2,4 m)
    // läuft vom Spawn durch die Halle bis zum Durchgang bzw. ans
    // hintere Ende der Ost-Halle. Sie nutzt den Spawn-Abzweig und
    // das erste Ring-Segment in Hauptweg-Breite (keine doppelte
    // Strecke) und läuft dann als Avenue bei z=22,5 südlich am
    // Safe Room vorbei nach Osten – mit Markt-Abzweig zum Safe
    // Room (West-Halle). Ring und übrige Abzweige sind die
    // Nebenwege. Avenue-Route per Skript geprüft: Abstand zu
    // Türmen/Häusern/Lava/Sonderstellen überall > Hauptweg-Halbe,
    // Fluss-Kreuzungen fast rechtwinklig (Brücken wie beim Ring).
    static void BuildPaths(Transform parent, Room[] rooms,
        float divX1, float divX2, float divZ,
        float doorW1a, float doorW1b, float doorW2a, float doorW2b,
        float doorE1a, float doorE1b, float doorE2a, float doorE2b,
        float doorS1a, float doorS1b, float doorS2a, float doorS2b,
        float minX, float minZ, float maxX, float maxZ,
        bool openEast, bool openWest)
    {
        if (rooms == null || rooms.Length < 6) return;
        Vector3 c0 = RoomCenter(rooms[0]);
        Vector3 c1 = RoomCenter(rooms[1]);
        Vector3 c2 = RoomCenter(rooms[2]);
        Vector3 c3 = RoomCenter(rooms[3]);
        Vector3 c4 = RoomCenter(rooms[4]);
        Vector3 c5 = RoomCenter(rooms[5]);

        Vector3[] loop = new Vector3[]
        {
            c0,
            new Vector3(divX1, 0f, (doorW1a + doorW1b) * 0.5f), // ehem. Tür West 1 (heute offener Boden)
            new Vector3(c1.x, 0f, c1.z + 7f), // Raum 1: sanfte Kurve nach Norden
            new Vector3(divX2, 0f, (doorE1a + doorE1b) * 0.5f), // ehem. Tür Ost 1 (heute offener Boden)
            c2,
            new Vector3((doorS2a + doorS2b) * 0.5f, 0f, divZ), // ehem. Tür Süd 2 (heute offener Boden)
            new Vector3(c5.x - 7f, 0f, c5.z - 10f), // Raum 5: Kurve nach Südwesten
            new Vector3(divX2, 0f, (doorE2a + doorE2b) * 0.5f), // ehem. Tür Ost 2 (heute offener Boden)
            c4,
            new Vector3(divX1, 0f, (doorW2a + doorW2b) * 0.5f), // ehem. Tür West 2 (heute offener Boden)
            // Raum 3: Kurve nach Norden, dann runter zur Süd-Tür.
            new Vector3(c3.x + 5f, 0f, c3.z + 10f),
            new Vector3(c3.x - 3f, 0f, c3.z + 10f),
            new Vector3(c3.x - 3f, 0f, c3.z - 8f),
            new Vector3((doorS1a + doorS1b) * 0.5f, 0f, divZ), // ehem. Tür Süd 1 (heute offener Boden)
        };
        var segs = new System.Collections.Generic.List<DungeonPaths.Segment>();
        for (int i = 0; i < loop.Length; i++)
        {
            // Erstes Ring-Segment (c0 -> West-Türpunkt) ist Teil der
            // Hauptstraße – breiter gebaut statt doppelt gelegt.
            float w = i == 0 ? DungeonPaths.MainRoadWidth : DungeonPaths.PathWidth;
            segs.Add(new DungeonPaths.Segment(loop[i], loop[(i + 1) % loop.Length], w));
        }
        // Abzweige: Spawn (0,0), Safe Room (Arenamitte + 4 m nach
        // Süden, wie FloorController/LevelBuilderEditor), Level-2-Bogen.
        // Der Spawn-Abzweig ist der Anfang der Hauptstraße.
        segs.Add(new DungeonPaths.Segment(c0, new Vector3(1f, 0f, 1f), DungeonPaths.MainRoadWidth));
        segs.Add(new DungeonPaths.Segment(c4,
            new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f + 4f)));
        segs.Add(new DungeonPaths.Segment(c4, new Vector3(CaveLevel.Entrance.x, 0f, CaveLevel.Entrance.z)));

        // Hauptstraßen-Avenue. West-Halle (openEast oder Einzel-
        // Halle): ab dem West-Türpunkt (Ende des breiten Ring-
        // Segments) nach Nordosten auf die Avenue-Höhe z=22,5, dann
        // geradeaus nach Osten, über den Ostfluss (Brücke) bis zum
        // Verbinder-Anfang (47,27) am Durchgang. Ost-Halle
        // (openWest): ab dem Verbinder-Ende (7,27) auf die Avenue,
        // über beide Flüsse (Brücken) bis zum End-Platz (49,5,27,5)
        // vor Haus 2 an der Ostwand – das hintere Ende der Welt.
        Vector3[] avenue = openWest
            ? new Vector3[]
            {
                new Vector3((doorS1a + doorS1b) * 0.5f, 0f, divZ), // (7,27) Verbinder-Ende
                new Vector3(10f, 0f, 21.5f),
                new Vector3(20f, 0f, 22.5f),
                new Vector3(34f, 0f, 22.5f),
                new Vector3(44f, 0f, 24.5f),
                new Vector3((doorS2a + doorS2b) * 0.5f, 0f, divZ), // (47,27) Ring-Knoten
                new Vector3(49.5f, 0f, 27.5f), // End-Platz vor Haus 2
            }
            : new Vector3[]
            {
                new Vector3(divX1, 0f, (doorW1a + doorW1b) * 0.5f), // (16,8,11) Ring-Knoten
                new Vector3(20f, 0f, 22.5f),
                new Vector3(34f, 0f, 22.5f),
                new Vector3(44f, 0f, 24.5f),
                new Vector3((doorS2a + doorS2b) * 0.5f, 0f, divZ), // (47,27) Verbinder-Anfang
            };
        for (int i = 0; i < avenue.Length - 1; i++)
            segs.Add(new DungeonPaths.Segment(avenue[i], avenue[i + 1], DungeonPaths.MainRoadWidth));
        if (!openWest)
        {
            // Markt-Abzweig: von der Avenue zum Safe Room (nur
            // West-Halle – dort stehen Questgeber, Vendor, Wache).
            segs.Add(new DungeonPaths.Segment(
                new Vector3(27f, 0f, 22.5f), new Vector3(27f, 0f, 28.5f)));
        }
        DungeonPaths.EastHallPaths = openWest;
        DungeonPaths.BuildSegmentList(parent, segs);
    }

    // Glowing orange torch ember beside a door (Diablo vibe). With
    // withLight it also gets a real flickering point light.
    static void Torch(Transform parent, Vector3 pos, bool withLight = false, Vector3 wallNormal = default)
    {
#if UNITY_EDITOR
        // Echte Fackel aus den Packs, wenn importiert: erste Wahl die
        // EMBERHOLD-Wandfackel an der Wand (Flamme bei ca. 2,3 m),
        // zweite Wahl die Gridness-Standfackel auf dem Boden neben
        // der Tür. Das Flickerlicht sitzt an der Flamme.
        if (wallNormal == Vector3.zero) wallNormal = Vector3.right;
        if (DungeonAssetProps.TryPlaceTorch(parent, pos, wallNormal))
        {
            if (withLight)
                DungeonLights.AddFlickerLight(parent, pos + wallNormal * 0.7f + new Vector3(0, 2.2f, 0),
                    new Color(1f, 0.55f, 0.15f), 10f, 2.8f); // Licht-Pass 26.12.: 1,6 -> 2,8
            return;
        }
#endif
        var torch = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        torch.name = "Torch";
        DungeonCityVisuals.DestroyObject(torch.GetComponent<Collider>());
        torch.transform.SetParent(parent, false);
        torch.transform.position = pos + new Vector3(0, 2.2f, 0);
        torch.transform.localScale = new Vector3(0.35f, 0.5f, 0.35f);
        var mat = DungeonCityVisuals.CreateMaterial(new Color(1f, 0.55f, 0.1f), true);
        if (mat != null) torch.GetComponent<Renderer>().material = mat;
        if (withLight)
            DungeonLights.AddFlickerLight(parent, pos + new Vector3(0, 2.2f, 0),
                new Color(1f, 0.55f, 0.15f), 10f, 2.8f); // Licht-Pass 26.12.: 1,6 -> 2,8
    }

    // Stone wall: real cracked stone from Janis's texture sheet
    // (ground_dark, 11234.png GROUND panel), tiled every 3 m so the
    // slabs read as stones instead of one stretched grey face. Slight
    // height variation per segment plus irregular boulders along the
    // top edge, so the silhouette reads as a rock ridge (cave /
    // Returnal vibe) rather than a built wall.
    static void Wall(Transform parent, Vector3 center, Vector3 size)
    {
        float h = size.y * Random.Range(0.92f, 1.08f);
        Vector3 top = new Vector3(center.x, h, center.z);

        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "RockWall";
        wall.transform.SetParent(parent, false);
        wall.transform.position = new Vector3(center.x, h * 0.5f, center.z);
        wall.transform.localScale = new Vector3(size.x, h, size.z);
        bool alongX = size.x > size.z;
        float length = alongX ? size.x : size.z;
        // Mauern abwechselnd mit Janis' Texturen (21:25): meist
        // ground_dark-Fels, dazwischen wall_facade als alte
        // Stadtmauer und neon_veins als Alien-Adern-Akzent.
        int wallPick = Mathf.Abs((int)(center.x * 5f + center.z * 3f)) % 5;
        string wallTex = wallPick == 3 ? "wall_facade"
            : wallPick == 4 ? "neon_veins" : "ground_dark";
        var mat = DungeonCityVisuals.CreateTexturedMaterial(wallTex,
            alongX ? new Vector2(Mathf.Max(1f, length / 3f), 1f) : new Vector2(1f, Mathf.Max(1f, length / 3f)));
        if (mat != null && wallTex != "ground_dark")
        {
            Color tint = wallTex == "neon_veins"
                ? new Color(0.55f, 0.75f, 0.85f) : new Color(0.50f, 0.48f, 0.50f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
        }
        if (mat != null) wall.GetComponent<Renderer>().material = mat;

        // Rocky top ridge: irregular boulders along the long axis.
        // (alongX / length are already defined above for the tiling.)
        int chunks = Mathf.Max(1, Mathf.RoundToInt(length / 1.8f));
        for (int i = 0; i < chunks; i++)
        {
            float t = chunks == 1 ? 0f : (i / (float)(chunks - 1)) - 0.5f;
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rock.name = "RockTop";
            DungeonCityVisuals.DestroyObject(rock.GetComponent<Collider>());
            rock.transform.SetParent(parent, false);
            float cx = alongX ? center.x + t * (length - 1f) : center.x + Random.Range(-0.15f, 0.15f);
            float cz = alongX ? center.z + Random.Range(-0.15f, 0.15f) : center.z + t * (length - 1f);
            float rh = Random.Range(0.5f, 0.95f);
            rock.transform.position = new Vector3(cx, h + rh * 0.5f - 0.18f, cz);
            rock.transform.localScale = new Vector3(
                Random.Range(0.7f, 1.4f), rh, Random.Range(0.7f, 1.2f));
            rock.transform.localRotation = Quaternion.Euler(
                Random.Range(-10f, 10f), Random.Range(-30f, 30f), Random.Range(-10f, 10f));
            float rs = Random.Range(0.24f, 0.4f);
            var rm = DungeonCityVisuals.CreateMaterial(
                new Color(rs, rs * 0.92f, rs * 0.84f), false);
            if (rm != null) rock.GetComponent<Renderer>().material = rm;
        }
    }
}
