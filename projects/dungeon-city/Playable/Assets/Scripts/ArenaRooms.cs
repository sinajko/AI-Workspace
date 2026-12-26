using UnityEngine;

// Walls and rooms for the arena, Diablo-style: a real dungeon with 6
// rooms (3 columns x 2 rows) connected by wide doors - two 6 m doors in
// every shared wall, so there is always more than one way through and
// nothing feels crossed or blocked. Enemies spawn and wander inside one
// room each (see EnemyAI), but they only charge the player once he comes
// close (proximity aggro). Torches mark the doors.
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
    const float DoorHalf = 3f; // door gap is 6 m wide

    public static Room[] Build(Transform parent, float minX, float minZ, float maxX, float maxZ)
    {
        // Outer walls
        Wall(parent, new Vector3((minX + maxX) * 0.5f, WallHeight * 0.5f, minZ - WallThick * 0.5f),
            new Vector3(maxX - minX + WallThick * 2f, WallHeight, WallThick));
        Wall(parent, new Vector3((minX + maxX) * 0.5f, WallHeight * 0.5f, maxZ + WallThick * 0.5f),
            new Vector3(maxX - minX + WallThick * 2f, WallHeight, WallThick));
        Wall(parent, new Vector3(minX - WallThick * 0.5f, WallHeight * 0.5f, (minZ + maxZ) * 0.5f),
            new Vector3(WallThick, WallHeight, maxZ - minZ + WallThick * 2f));
        Wall(parent, new Vector3(maxX + WallThick * 0.5f, WallHeight * 0.5f, (minZ + maxZ) * 0.5f),
            new Vector3(WallThick, WallHeight, maxZ - minZ + WallThick * 2f));

        // Dungeon grid: 2 vertical dividers (3 columns) + 1 horizontal
        // divider (2 rows) = 6 rooms. Every shared wall has TWO wide doors.
        float divX1 = minX + (maxX - minX) * 0.33f; // x = 17
        float divX2 = minX + (maxX - minX) * 0.67f; // x = 37
        float divZ = minZ + (maxZ - minZ) * 0.5f;   // z = 27

        // Türen: zwei 6-m-Türen pro Trennwand. Die Bereiche stehen hier
        // einmal als Konstanten, damit Wände und Wege dieselben Türen
        // benutzen – sonst läuft der Weg gegen eine Wand.
        const float doorW1a = 8f, doorW1b = 14f, doorW2a = 38f, doorW2b = 44f;
        const float doorE1a = 12f, doorE1b = 18f, doorE2a = 42f, doorE2b = 48f;
        const float doorS1a = 4f, doorS1b = 10f, doorS2a = 44f, doorS2b = 50f;

        // Vertical divider at x = divX1, doors at z = 8..14 and z = 38..44.
        WallWithDoorsV(parent, divX1, minZ, maxZ, doorW1a, doorW1b, doorW2a, doorW2b);
        // Vertical divider at x = divX2, doors at z = 12..18 and z = 42..48.
        WallWithDoorsV(parent, divX2, minZ, maxZ, doorE1a, doorE1b, doorE2a, doorE2b);
        // Horizontal divider at z = divZ, doors at x = 4..10 and x = 44..50.
        WallWithDoorsH(parent, divZ, minX, maxX, doorS1a, doorS1b, doorS2a, doorS2b);

        // Torches beside every door. Four of them (spread across the
        // arena) also get a real flickering point light; the rest stay
        // emissive only, so the light count stays low for URP forward.
        foreach (Vector3 torch in new Vector3[]
        {
            new Vector3(divX1, 0, 8f), new Vector3(divX1, 0, 14f),
            new Vector3(divX1, 0, 38f), new Vector3(divX1, 0, 44f),
            new Vector3(divX2, 0, 12f), new Vector3(divX2, 0, 18f),
            new Vector3(divX2, 0, 42f), new Vector3(divX2, 0, 48f),
            new Vector3(4f, 0, divZ), new Vector3(10f, 0, divZ),
            new Vector3(44f, 0, divZ), new Vector3(50f, 0, divZ),
        })
        {
            bool withLight = (torch.x == divX1 && torch.z == 8f)
                || (torch.x == divX1 && torch.z == 44f)
                || (torch.x == divX2 && torch.z == 18f)
                || (torch.x == divX2 && torch.z == 42f);
            // Türen in der horizontalen Trennwand (z = divZ): Fackel
            // zeigt nach +z; Türen in den vertikalen Trennwänden
            // (x = divX1/divX2): nach +x in den Raum.
            Vector3 normal = torch.z == divZ ? Vector3.forward : Vector3.right;
            Torch(parent, torch, withLight, normal);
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

        BuildPaths(parent, rooms, divX1, divX2, divZ,
            doorW1a, doorW1b, doorW2a, doorW2b,
            doorE1a, doorE1b, doorE2a, doorE2b,
            doorS1a, doorS1b, doorS2a, doorS2b,
            minX, minZ, maxX, maxZ);
        return rooms;
    }

    static Vector3 RoomCenter(Room room)
    {
        return new Vector3((room.min.x + room.max.x) * 0.5f, 0f, (room.min.y + room.max.y) * 0.5f);
    }

    // Steinwege (DungeonPaths): ein Ring durch alle 6 Räume – jede
    // Tür wird benutzt, kein Raum ist isoliert, keine Sackgasse –
    // plus Abzweige zum Spawn, zum Safe Room und zum Level-2-Bogen.
    // Der Ring folgt dem Raum-Graphen (R0–R1–R2–R5–R4–R3–R0); jede
    // Trennwand hat nur die zwei Türen oben, also gibt es genau
    // diesen einen Ring. Umwege um die Teiche: Der Teich in Raum 1
    // liegt genau auf der Raummitte (27,12) r4, der in Raum 5 fast
    // auf der Mitte (44,44) r6, der in Raum 3 versperrt den direkten
    // Weg zur West-Tür (12,40) r4,5 – die Wege laufen dort aussen
    // herum. An den Türen selbst (West 2, Ost 2) streift der Weg den
    // Teichrand: Die Teichscheiben liegen höher (y = 0,07–0,11), der
    // Weg taucht kurz darunter durch (Furt), kein Z-Fighting.
    static void BuildPaths(Transform parent, Room[] rooms,
        float divX1, float divX2, float divZ,
        float doorW1a, float doorW1b, float doorW2a, float doorW2b,
        float doorE1a, float doorE1b, float doorE2a, float doorE2b,
        float doorS1a, float doorS1b, float doorS2a, float doorS2b,
        float minX, float minZ, float maxX, float maxZ)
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
            new Vector3(divX1, 0f, (doorW1a + doorW1b) * 0.5f), // Tür West 1
            new Vector3(c1.x, 0f, c1.z + 7f), // Raum 1: nördlich am Teich (27,12) vorbei
            new Vector3(divX2, 0f, (doorE1a + doorE1b) * 0.5f), // Tür Ost 1
            c2,
            new Vector3((doorS2a + doorS2b) * 0.5f, 0f, divZ), // Tür Süd 2
            new Vector3(c5.x - 7f, 0f, c5.z - 10f), // Raum 5: südwestlich am Teich (44,44) vorbei
            new Vector3(divX2, 0f, (doorE2a + doorE2b) * 0.5f), // Tür Ost 2
            c4,
            new Vector3(divX1, 0f, (doorW2a + doorW2b) * 0.5f), // Tür West 2
            // Raum 3: nördlich um den Teich (12,40) herum, dann runter.
            new Vector3(c3.x + 5f, 0f, c3.z + 10f),
            new Vector3(c3.x - 3f, 0f, c3.z + 10f),
            new Vector3(c3.x - 3f, 0f, c3.z - 8f),
            new Vector3((doorS1a + doorS1b) * 0.5f, 0f, divZ), // Tür Süd 1
        };
        // Abzweige: Spawn (0,0), Safe Room (Arenamitte + 4 m nach
        // Süden, wie FloorController/LevelBuilderEditor), Level-2-Bogen.
        Vector3[] spurSpawn = { c0, new Vector3(1f, 0f, 1f) };
        Vector3[] spurSafe = { c4, new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f + 4f) };
        Vector3[] spurArch = { c4, new Vector3(CaveLevel.Entrance.x, 0f, CaveLevel.Entrance.z) };
        DungeonPaths.BuildPaths(parent, loop, spurSpawn, spurSafe, spurArch);
    }

    // Vertical wall (along z) with two door gaps.
    static void WallWithDoorsV(Transform parent, float x, float z0, float z1,
        float d1a, float d1b, float d2a, float d2b)
    {
        Wall(parent, new Vector3(x, WallHeight * 0.5f, (z0 + d1a) * 0.5f),
            new Vector3(WallThick, WallHeight, d1a - z0));
        Wall(parent, new Vector3(x, WallHeight * 0.5f, (d1b + d2a) * 0.5f),
            new Vector3(WallThick, WallHeight, d2a - d1b));
        Wall(parent, new Vector3(x, WallHeight * 0.5f, (d2b + z1) * 0.5f),
            new Vector3(WallThick, WallHeight, z1 - d2b));
    }

    // Horizontal wall (along x) with two door gaps.
    static void WallWithDoorsH(Transform parent, float z, float x0, float x1,
        float d1a, float d1b, float d2a, float d2b)
    {
        Wall(parent, new Vector3((x0 + d1a) * 0.5f, WallHeight * 0.5f, z),
            new Vector3(d1a - x0, WallHeight, WallThick));
        Wall(parent, new Vector3((d1b + d2a) * 0.5f, WallHeight * 0.5f, z),
            new Vector3(d2a - d1b, WallHeight, WallThick));
        Wall(parent, new Vector3((d2b + x1) * 0.5f, WallHeight * 0.5f, z),
            new Vector3(x1 - d2b, WallHeight, WallThick));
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
                    new Color(1f, 0.55f, 0.15f), 9f, 1.6f);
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
                new Color(1f, 0.55f, 0.15f), 9f, 1.6f);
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
        var mat = DungeonCityVisuals.CreateTexturedMaterial("ground_dark",
            alongX ? new Vector2(Mathf.Max(1f, length / 3f), 1f) : new Vector2(1f, Mathf.Max(1f, length / 3f)));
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
