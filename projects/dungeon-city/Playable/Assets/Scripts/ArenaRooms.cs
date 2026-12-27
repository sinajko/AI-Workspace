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
    public const float PassageMinZ = 40f; // skaliert 160x200
    public const float PassageMaxZ = 60f;
    // Durchgänge nach Norden (Map doppelt so groß, Janis 26.12.
    // 19:41): Die Map ist jetzt 2x2 Hallen (120x120 m statt
    // 120x60) – Südwest Stadt, Südost Crimson, Nordwest Stadt,
    // Nordost Crimson. Öffnung in Nord-/Südwand bei x 24..36.
    public const float PassageMinX = 32f; // skaliert 160x200
    public const float PassageMaxX = 48f;

    public static Room[] Build(Transform parent, float minX, float minZ, float maxX, float maxZ,
        bool openEast = false, bool openWest = false,
        bool openNorth = false, bool openSouth = false)
    {
        // Outer walls, mit Oeffnungen an den Toren UND wo
        // Janis' Zeichnungs-Wege die Hallen-Naht kreuzen
        // (26.12. 23:45). Hallen-Offset aus den open-Flags:
        // openWest = Ost-Halle, openSouth = Nord-Halle.
        float offX = openWest ? 80f : 0f;
        float offZ = openSouth ? 100f : 0f;
        // Suedwand (z=minZ): Tor x 24..36 lokal, wenn offen.
        WallRun(parent, true, minZ - WallThick * 0.5f, minX - WallThick, maxX + WallThick,
            openSouth ? Gaps(offX, offZ, false, PassageMinX, PassageMaxX) : null);
        // Nordwand (z=maxZ).
        WallRun(parent, true, maxZ + WallThick * 0.5f, minX - WallThick, maxX + WallThick,
            openNorth ? Gaps(offX, offZ, false, PassageMinX, PassageMaxX) : null);
        if (openNorth && LevelPhase.Walls)
            DungeonLights.AddFlickerLight(parent,
                new Vector3((PassageMinX + PassageMaxX) * 0.5f, 2.2f, maxZ),
                new Color(1f, 0.55f, 0.15f), 11f, 3.2f);
        // Westwand (x=minX): Tor z 24..36 lokal, wenn offen.
        WallRun(parent, false, minX - WallThick * 0.5f, minZ - WallThick, maxZ + WallThick,
            openWest ? Gaps(offX, offZ, true, PassageMinZ, PassageMaxZ) : null);
        // Ostwand (x=maxX).
        WallRun(parent, false, maxX + WallThick * 0.5f, minZ - WallThick, maxZ + WallThick,
            openEast ? Gaps(offX, offZ, true, PassageMinZ, PassageMaxZ) : null);
        if (openEast && LevelPhase.Walls)
            DungeonLights.AddFlickerLight(parent,
                new Vector3(maxX, 2.2f, (PassageMinZ + PassageMaxZ) * 0.5f),
                new Color(1f, 0.55f, 0.15f), 11f, 3.2f);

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
        for (int i = 0; LevelPhase.Walls && i < torchSpots.Length; i++)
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
            minX, minZ, maxX, maxZ, openEast, openWest, openNorth, openSouth);
        return rooms;
    }

    static Vector3 RoomCenter(Room room)
    {
        return new Vector3((room.min.x + room.max.x) * 0.5f, 0f, (room.min.y + room.max.y) * 0.5f);
    }

    // Wege: EXAKT Janis' Zeichnung (26.12. 23:45), als
    // Welt-Polylinien in DungeonPaths.DrawingLines, je
    // Halle geclippt. Keine Achsen, keine Verbinder.
    static void BuildPaths(Transform parent, Room[] rooms,
        float divX1, float divX2, float divZ,
        float doorW1a, float doorW1b, float doorW2a, float doorW2b,
        float doorE1a, float doorE1b, float doorE2a, float doorE2b,
        float doorS1a, float doorS1b, float doorS2a, float doorS2b,
        float minX, float minZ, float maxX, float maxZ,
        bool openEast, bool openWest, bool openNorth, bool openSouth)
    {
        if (rooms == null || rooms.Length < 6) return;
        float offX = openWest ? 80f : 0f;
        float offZ = openSouth ? 100f : 0f;
        DungeonPaths.EastHallPaths = openWest;
        DungeonPaths.BuildDrawingPathsForHall(parent, offX, offZ);
    }

    // Oeffnungen in einer Naht-Wand: Tor (gateMin..gateMax
    // lokal) plus jede Zeichnungs-Kreuzung dieser Naht in
    // dieser Hallen-Haelfte, je +-3,2 m, lokal umgerechnet.
    static System.Collections.Generic.List<float[]> Gaps(
        float offX, float offZ, bool seamX, float gateMin, float gateMax)
    {
        var gaps = new System.Collections.Generic.List<float[]>();
        gaps.Add(new[] { gateMin, gateMax });
        float lo = seamX ? offZ - 5f : offX - 4f;
        float hi = seamX ? offZ + 95f : offX + 76f;
        foreach (float at in DungeonPaths.DrawingSeamCrossings(seamX, lo, hi))
        {
            float local = at - (seamX ? offZ : offX);
            gaps.Add(new[] { local - 3.2f, local + 3.2f });
        }
        return gaps;
    }

    // Wandlauf mit Oeffnungen: horizontal=true Wand entlang
    // x bei festem z, sonst entlang z bei festem x.
    static void WallRun(Transform parent, bool horizontal, float fixedCoord,
        float from, float to, System.Collections.Generic.List<float[]> gaps)
    {
        var cuts = new System.Collections.Generic.List<float[]>();
        if (gaps != null)
            foreach (var g in gaps)
                cuts.Add(new[] { Mathf.Max(from, g[0]), Mathf.Min(to, g[1]) });
        cuts.Sort((a, b) => a[0].CompareTo(b[0]));
        float cur = from;
        foreach (var c in cuts)
        {
            if (c[0] > cur) WallPiece(parent, horizontal, fixedCoord, cur, c[0]);
            cur = Mathf.Max(cur, c[1]);
        }
        if (cur < to) WallPiece(parent, horizontal, fixedCoord, cur, to);
    }

    static void WallPiece(Transform parent, bool horizontal, float fixedCoord, float a, float b)
    {
        if (b - a < 0.05f) return;
        float mid = (a + b) * 0.5f, len = b - a;
        if (horizontal)
            Wall(parent, new Vector3(mid, WallHeight * 0.5f, fixedCoord),
                new Vector3(len, WallHeight, WallThick));
        else
            Wall(parent, new Vector3(fixedCoord, WallHeight * 0.5f, mid),
                new Vector3(WallThick, WallHeight, len));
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
    // Rock-Wall entfernt (Janis, 26.12. 22:32: „entferne
    // runray, rock wall"). Keine sichtbare Felsmauer mehr -
    // nur unsichtbarer Grenz-Collider, damit man nicht aus der
    // Map laeuft. Tor-Oeffnungen bleiben wie gebaut frei,
    // Haeuser/Architektur am Rand geben die sichtbare Grenze.
    static void Wall(Transform parent, Vector3 center, Vector3 size)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "BoundaryCollider";
        wall.transform.SetParent(parent, false);
        wall.transform.position = center;
        wall.transform.localScale = size;
        wall.GetComponent<Renderer>().enabled = false;
        // Collider bleibt (Primitive) = unsichtbare Grenze.
    }
}
