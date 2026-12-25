using UnityEngine;

// Returnal-inspired alien overgrowth for the arena: dark meadow patches
// with glowing mushrooms, alien trees, ruined houses, a broken playground
// and wrecked cars. Props are placed inside rooms (never on doors, never
// on the player spawn or the portal) and the solid ones keep their
// colliders, so the pathfinding grid (rebuilt after this runs) routes
// enemies around them. All built from primitives, no new assets.
public static class ReturnalBiome
{
    // Keep this point clear of props (cave entrance).
    public static Vector3 keepClearPoint = new Vector3(28f, 0f, 47f);

    public static void Build(Transform parent, ArenaRooms.Room[] rooms, int seed)
    {
        if (rooms == null || rooms.Length == 0) return;
        var rng = new System.Random(seed);

        foreach (var room in rooms)
        {
            if (!room.valid) continue;
            // Meadow patches (real grass, no flat green circles) +
            // glowing mushrooms + glowing bushes — much more of everything,
            // so the whole arena is full of grass.
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = RandomPointInRoom(room, rng, 2.5f);
                if (NearPond(p)) continue;
                MeadowPatch(parent, p, rng);
            }
            for (int i = 0; i < 8; i++)
                Mushroom(parent, RandomPointInRoom(room, rng, 2.5f), rng);
            for (int i = 0; i < 8; i++)
                GlowBush(parent, RandomPointInRoom(room, rng, 2.5f), rng);
            // Bäume an den Wänden, nur 2 pro Raum: Die 7-m-Kronen der
            // Pack-Bäume standen vorher mitten in der Kampffläche und
            // haben von der Top-Down-Kamera die Gegner verdeckt – Janis
            // sah nach dem Asset-Umbau keine Gegner mehr, obwohl sie
            // gespawnt sind. An der Wand stören sie niemanden.
            for (int i = 0; i < 2; i++)
                Tree(parent, TreePointNearWall(room, rng), rng);
            // Alien pods + crystals (Returnal biome feel).
            for (int i = 0; i < 5; i++)
                AlienPod(parent, RandomPointInRoom(room, rng, 2.5f), rng);
            for (int i = 0; i < 4; i++)
                Crystal(parent, RandomPointInRoom(room, rng, 2.5f), rng);
        }

        // The whole floor is covered in meadow: grass tufts everywhere,
        // much more than before — the stone floor barely shows any more.
        for (int i = 0; i < 600; i++)
        {
            Vector3 p = new Vector3(1f + (float)rng.NextDouble() * 55f, 0f, 1f + (float)rng.NextDouble() * 55f);
            if (NearSpecial(p) || NearPond(p)) continue;
            GrassTuft(parent, p, rng);
        }
        // Real grass blades with glowing tips + sun shafts over the meadow.
        for (int i = 0; i < 300; i++)
        {
            Vector3 p = new Vector3(1f + (float)rng.NextDouble() * 55f, 0f, 1f + (float)rng.NextDouble() * 55f);
            if (NearSpecial(p) || NearPond(p)) continue;
            GrassBlades(parent, p, rng);
        }
        SunRays(parent, rng);
        // More glow: drifting fireflies + glowing cracks on the floor.
        Fireflies(parent, rng);
        GlowRunes(parent, rng);
        // Mossy ground like the key art: dark green patches between
        // the grass, so the floor is not bare stone anywhere.
        MossPatches(parent, rng);
        // Shallow ponds to wade through.
        Water(parent, rng);
        // Scrap lying around: rusted metal pieces + barrels.
        for (int i = 0; i < 12; i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 53f, 0f, 2f + (float)rng.NextDouble() * 53f);
            if (NearSpecial(p)) continue;
            Scrap(parent, p, rng);
        }

        // Ruined houses (rooms B and D)
        if (rooms.Length > 1) House(parent, RoomCenter(rooms[1]), rng);
        if (rooms.Length > 3) House(parent, RoomCenter(rooms[3]), rng);

        // Broken playground (room C)
        if (rooms.Length > 2) Playground(parent, RoomCenter(rooms[2]), rng);

        // Wrecked cars, one per room except the spawn room
        if (rooms.Length > 1) Car(parent, RandomPointInRoom(rooms[1], rng, 3f), new Color(0.35f, 0.08f, 0.05f), rng, false);
        if (rooms.Length > 2) Car(parent, RandomPointInRoom(rooms[2], rng, 3f), new Color(0.05f, 0.25f, 0.28f), rng, true);
        if (rooms.Length > 3) Car(parent, RandomPointInRoom(rooms[3], rng, 3f), new Color(0.15f, 0.15f, 0.18f), rng, false);
    }

    // Underground city: many buildings, high-rises with lit floors and
    // neon signs (Stray vibe), plus dark underground mood (fog + dim sun).
    // High-rises stand only on the north/east/west edges, never on the
    // south edge: the camera looks from the south, and a tall tower there
    // would hide the player. Mid-rises stay under 6.5 m so they never
    // block the view either.
    public static void BuildCity(Transform parent, ArenaRooms.Room[] rooms, int seed)
    {
        var rng = new System.Random(seed + 777);
        Color[] neons = { new Color(0.1f, 0.95f, 1f), new Color(1f, 0.25f, 0.75f), new Color(1f, 0.6f, 0.1f), new Color(0.6f, 1f, 0.3f) };
        // Full skyline ring around the edges: smaller high-rises (8-11 m)
        // on the north, east and west sides.
        for (int i = 0; i < 6; i++)
            Tower(parent, new Vector3(6f + i * 9f, 0f, 51f), 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)]);
        foreach (float z in new float[] { 8f, 17f, 36f, 45f })
        {
            Tower(parent, new Vector3(51f, 0f, z), 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)]);
            Tower(parent, new Vector3(6f, 0f, z), 8f + (float)rng.NextDouble() * 3f, neons[rng.Next(neons.Length)]);
        }
        // South edge: low blocks only. The camera looks from the south, so
        // tall towers there would hide the player.
        foreach (float x in new float[] { 9f, 18f, 36f, 45f })
            MidRise(parent, new Vector3(x, 0f, 2f), 4f + (float)rng.NextDouble() * 1.5f, rng);

        if (rooms != null)
        {
            // Only one mid-rise per room, so the rooms stay walkable.
            foreach (var room in rooms)
            {
                if (!room.valid) continue;
                Vector3 p = RandomPointInRoom(room, rng, 4f);
                if (NearSpecial(p)) continue;
                MidRise(parent, p, 4f + (float)rng.NextDouble() * 1.5f, rng);
            }
        }
        UndergroundMood();
    }

    static void GrassTuft(Transform parent, Vector3 pos, System.Random rng)
    {
        float s = 0.7f + (float)rng.NextDouble() * 0.7f;
        var tuft = Part(parent, PrimitiveType.Cylinder, "GrassTuft", pos + new Vector3(0, 0.2f * s, 0),
            new Vector3(0.7f * s, 1.0f * s, 0.7f * s), new Color(0.08f, 0.3f, 0.08f), false);
        tuft.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 180f, 0);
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
        Tower(parent, new Vector3(-13f, 0f, 8f), 8f, new Color(1f, 0.25f, 0.75f));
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

    static void Tower(Transform parent, Vector3 pos, float height, Color neon)
    {
        var rng = new System.Random(pos.GetHashCode() + (int)(height * 100f));
        var t = new GameObject("HighRise");
        t.transform.SetParent(parent, false);
        t.transform.position = pos;
        Transform tr = t.transform;
        float w = 5f, d = 5f;
        Color facade = Facades[rng.Next(Facades.Length)];
        // Real facade texture from Janis's atlas instead of a flat colour.
        PartTex(tr, PrimitiveType.Cube, "TowerBase", new Vector3(0, height * 0.5f, 0), new Vector3(w, height, d), "wall_facade", true);
        // Darker ground floor + door + awning.
        Part(tr, PrimitiveType.Cube, "TowerGround", new Vector3(0, 0.6f, 0), new Vector3(w + 0.1f, 1.2f, d + 0.1f), facade * 0.6f, false);
        Part(tr, PrimitiveType.Cube, "TowerDoor", new Vector3(0.8f, 0.9f, -d * 0.5f - 0.08f), new Vector3(1f, 1.8f, 0.12f), new Color(0.05f, 0.05f, 0.06f), false);
        Part(tr, PrimitiveType.Cube, "TowerAwning", new Vector3(0.8f, 2f, -d * 0.5f - 0.4f), new Vector3(1.8f, 0.12f, 0.9f), new Color(0.5f, 0.1f, 0.1f), false);
        // Individual windows per floor, south + east faces, some lit.
        Windows(tr, w, d, height, rng, 2.8f);
        // Setback top floor + roof clutter: AC unit, water tank, antenna.
        Part(tr, PrimitiveType.Cube, "TowerTopFloor", new Vector3(0, height + 1f, 0), new Vector3(w * 0.7f, 2f, d * 0.7f), facade * 0.85f, false);
        Part(tr, PrimitiveType.Cube, "TowerAC", new Vector3(-1.4f, height + 0.4f, 1f), new Vector3(1f, 0.7f, 0.8f), new Color(0.45f, 0.45f, 0.42f), false);
        Part(tr, PrimitiveType.Cylinder, "TowerTank", new Vector3(1.3f, height + 0.8f, -1f), new Vector3(1f, 1.6f, 1f), new Color(0.3f, 0.28f, 0.25f), false);
        Part(tr, PrimitiveType.Cylinder, "TowerAntenna", new Vector3(0.5f, height + 1.8f, 1.2f), new Vector3(0.12f, 2.2f, 0.12f), new Color(0.1f, 0.1f, 0.12f), false);
        // Neon sign on the south face (facing the camera).
        Part(tr, PrimitiveType.Cube, "NeonSign", new Vector3(-1.6f, height * 0.55f, -d * 0.5f - 0.15f), new Vector3(0.9f, 2.4f, 0.15f), neon, false, true);
    }

    static void MidRise(Transform parent, Vector3 pos, float height, System.Random rng)
    {
        var b = new GameObject("CityBlock");
        b.transform.SetParent(parent, false);
        b.transform.position = pos;
        b.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 90f, 0);
        Transform tr = b.transform;
        float w = 4.5f, d = 4f;
        Color facade = Facades[rng.Next(Facades.Length)];
        // Real facade texture from Janis's atlas instead of a flat colour.
        string blockTex = rng.NextDouble() < 0.5 ? "building_facade" : "building_facade2";
        PartTex(tr, PrimitiveType.Cube, "BlockBase", new Vector3(0, height * 0.5f, 0), new Vector3(w, height, d), blockTex, true);
        Part(tr, PrimitiveType.Cube, "BlockGround", new Vector3(0, 0.55f, 0), new Vector3(w + 0.08f, 1.1f, d + 0.08f), facade * 0.6f, false);
        Part(tr, PrimitiveType.Cube, "BlockDoor", new Vector3(-0.8f, 0.8f, -d * 0.5f - 0.08f), new Vector3(0.9f, 1.6f, 0.12f), new Color(0.05f, 0.05f, 0.06f), false);
        Windows(tr, w, d, height, rng, 2.4f);
        Part(tr, PrimitiveType.Cube, "BlockAC", new Vector3(1.2f, height + 0.3f, 0.8f), new Vector3(0.9f, 0.6f, 0.7f), new Color(0.45f, 0.45f, 0.42f), false);
        Color[] neons = { new Color(0.1f, 0.95f, 1f), new Color(1f, 0.25f, 0.75f), new Color(1f, 0.6f, 0.1f) };
        Color neon = neons[rng.Next(neons.Length)];
        Part(tr, PrimitiveType.Cube, "NeonSign", new Vector3(1.2f, height * 0.5f, -d * 0.5f - 0.12f), new Vector3(0.8f, 1.8f, 0.12f), neon, false, true);
    }

    // Individual windows per floor: south face (3) + east face (2). Each
    // window is randomly lit warm amber, dark, or teal.
    static void Windows(Transform tr, float w, float d, float height, System.Random rng, float floorH)
    {
        for (float y = 2f; y < height - 0.3f; y += floorH)
        {
            for (int i = -1; i <= 1; i++)
                Window(tr, new Vector3(i * 1.3f, y, -d * 0.5f - 0.06f), new Vector3(0.7f, 0.9f, 0.12f), rng);
            for (int i = 0; i < 2; i++)
                Window(tr, new Vector3(w * 0.5f + 0.06f, y, -d * 0.25f + i * d * 0.5f), new Vector3(0.12f, 0.9f, 0.7f), rng);
        }
    }

    static void Window(Transform tr, Vector3 pos, Vector3 scale, System.Random rng)
    {
        double r = rng.NextDouble();
        Color c = r < 0.55 ? new Color(0.9f, 0.7f, 0.35f) : r < 0.85 ? new Color(0.05f, 0.05f, 0.07f) : new Color(0.1f, 0.9f, 0.9f);
        bool lit = r < 0.55 || r >= 0.85;
        Part(tr, PrimitiveType.Cube, "Window", pos, scale, c, false, lit);
    }

    static void UndergroundMood()
    {
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.05f);
        RenderSettings.fogDensity = 0.018f;
        RenderSettings.ambientLight = new Color(0.16f, 0.16f, 0.22f);
        // Much more light from above: the sun shines down bright now,
        // plus one big warm spotlight over the middle of the arena.
        // Remove an older spotlight first, so rebuilding the level (or
        // building level 2) does not stack a second one on the same spot.
        var sun = GameObject.Find("Sun");
        if (sun != null)
        {
            var light = sun.GetComponent<Light>();
            if (light != null) light.intensity = 0.9f;
        }
        var oldSpot = GameObject.Find("OverheadLight");
        if (oldSpot != null) DungeonCityVisuals.DestroyObject(oldSpot);
        DungeonLights.AddSpotLight(new Vector3(28f, 16f, 28f),
            new Color(1f, 0.95f, 0.8f), 42f, 5f, 80f);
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
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (!keepCollider) DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
        var m = DungeonCityVisuals.CreateTexturedMaterial(textureName);
        if (m != null) go.GetComponent<Renderer>().material = m;
        return go;
    }

    static void MeadowPatch(Transform parent, Vector3 pos, System.Random rng)
    {
        // No more flat green circles: a meadow is dense real grass.
        // Only a small dark soil patch underneath, then grass blades
        // all over it (some with glowing tips).
        Part(parent, PrimitiveType.Cylinder, "MeadowSoil", pos + new Vector3(0, 0.02f, 0),
            new Vector3(2.6f, 0.04f, 2.6f), new Color(0.02f, 0.10f, 0.03f), false);
        for (int i = 0; i < 10; i++)
        {
            Vector3 p = pos + new Vector3((float)rng.NextDouble() * 3.4f - 1.7f, 0f,
                (float)rng.NextDouble() * 3.4f - 1.7f);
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
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(1f, 0.25f, 0.75f);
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
        Color glowColor = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(1f, 0.25f, 0.75f);
        Part(parent, PrimitiveType.Sphere, "MushroomCap", pos + new Vector3(0, 0.55f * s, 0),
            new Vector3(0.55f * s, 0.3f * s, 0.55f * s), glowColor, false, true);
    }

    static void AlienPod(Transform parent, Vector3 pos, System.Random rng)
    {
        // Glowing alien egg, half-buried in the ground.
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(1f, 0.25f, 0.75f);
        float s = 0.6f + (float)rng.NextDouble() * 0.5f;
        Part(parent, PrimitiveType.Sphere, "AlienPod", pos + new Vector3(0, 0.35f * s, 0),
            new Vector3(0.8f * s, 1f * s, 0.8f * s), glow, false, true);
    }

    static void Crystal(Transform parent, Vector3 pos, System.Random rng)
    {
        // Jagged glowing crystal shard sticking out of the ground.
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.2f, 0.9f, 0.9f) : new Color(0.7f, 0.3f, 1f);
        var c = Part(parent, PrimitiveType.Cube, "AlienCrystal", pos + new Vector3(0, 0.6f, 0),
            new Vector3(0.4f, 1.4f, 0.4f), glow, false, true);
        c.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 20f - 10f, (float)rng.NextDouble() * 90f, (float)rng.NextDouble() * 20f - 10f);
    }

    // Baumpunkt an einer zufälligen Raumwand (1,2 m Abstand), damit die
    // Krone nicht über der Kampffläche hängt und Gegner verdeckt.
    static Vector3 TreePointNearWall(ArenaRooms.Room room, System.Random rng)
    {
        float m = 1.2f;
        float w = Mathf.Max(0.01f, room.max.x - room.min.x - m * 2f);
        float d = Mathf.Max(0.01f, room.max.y - room.min.y - m * 2f);
        switch (rng.Next(4))
        {
            case 0: return new Vector3(room.min.x + m, 0f, room.min.y + m + (float)rng.NextDouble() * d);
            case 1: return new Vector3(room.max.x - m, 0f, room.min.y + m + (float)rng.NextDouble() * d);
            case 2: return new Vector3(room.min.x + m + (float)rng.NextDouble() * w, 0f, room.min.y + m);
            default: return new Vector3(room.min.x + m + (float)rng.NextDouble() * w, 0f, room.max.y - m);
        }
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
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(1f, 0.25f, 0.75f);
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
        Color glow = rng.NextDouble() < 0.5f ? new Color(0.1f, 0.95f, 1f) : new Color(1f, 0.25f, 0.75f);
        Part(parent, PrimitiveType.Sphere, "JungleGlow1", pos + new Vector3(1.2f, h + 0.8f, 0.5f),
            new Vector3(0.35f, 0.35f, 0.35f), glow, false, true);
        Part(parent, PrimitiveType.Sphere, "JungleGlow2", pos + new Vector3(-1.1f, h + 1.2f, -0.6f),
            new Vector3(0.3f, 0.3f, 0.3f), glow, false, true);
    }

    static void GrassBlades(Transform parent, Vector3 pos, System.Random rng)
    {
        // Real grass blades with a glowing tip on some of them.
        // More blades per cluster and taller, so the meadow is dense.
        int blades = 7 + rng.Next(3);
        for (int i = 0; i < blades; i++)
        {
            Vector3 off = new Vector3((float)rng.NextDouble() * 0.8f - 0.4f, 0, (float)rng.NextDouble() * 0.8f - 0.4f);
            float bh = 1.0f + (float)rng.NextDouble() * 0.6f;
            var blade = Part(parent, PrimitiveType.Cylinder, "GrassBlade",
                pos + off + new Vector3(0, bh * 0.5f, 0),
                new Vector3(0.05f, bh, 0.05f), new Color(0.05f, 0.32f, 0.10f), false);
            blade.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 20f - 10f, 0, (float)rng.NextDouble() * 20f - 10f);
            if (rng.NextDouble() < 0.35)
            {
                // No turquoise any more: pink or warm amber only.
                Color glow = rng.NextDouble() < 0.5f ? new Color(1f, 0.25f, 0.75f) : new Color(1f, 0.7f, 0.3f);
                Part(parent, PrimitiveType.Sphere, "GrassGlow",
                    pos + off + new Vector3(0, bh + 0.05f, 0),
                    new Vector3(0.12f, 0.12f, 0.12f), glow, false, true);
            }
        }
    }

    // Ponds: shallow water in two rooms. No collider, so the player
    // wades straight through. Grass and meadow soil keep off them.
    static readonly Vector3[] PondCenters =
    {
        new Vector3(44f, 0f, 44f), new Vector3(12f, 0f, 40f)
    };
    static readonly float[] PondRadii = { 5f, 3.5f };

    static bool NearPond(Vector3 p)
    {
        for (int i = 0; i < PondCenters.Length; i++)
            if (Vector3.Distance(new Vector3(p.x, 0f, p.z), PondCenters[i]) < PondRadii[i] + 1f) return true;
        return false;
    }

    static void Water(Transform parent, System.Random rng)
    {
        for (int i = 0; i < PondCenters.Length; i++)
        {
            Vector3 c = PondCenters[i];
            float r = PondRadii[i];
            // Deep blue disc + lighter inner disc + sparkle dots.
            Part(parent, PrimitiveType.Cylinder, "Pond",
                c + new Vector3(0, 0.04f, 0), new Vector3(r * 2f, 0.06f, r * 2f),
                new Color(0.03f, 0.18f, 0.32f), false, true);
            Part(parent, PrimitiveType.Cylinder, "PondLight",
                c + new Vector3(0, 0.05f, 0), new Vector3(r * 1.4f, 0.06f, r * 1.4f),
                new Color(0.08f, 0.35f, 0.55f), false, true);
            for (int s = 0; s < 6; s++)
            {
                Vector3 sp = c + new Vector3(((float)rng.NextDouble() - 0.5f) * r * 1.4f, 0,
                    ((float)rng.NextDouble() - 0.5f) * r * 1.4f);
                Part(parent, PrimitiveType.Cylinder, "PondSparkle",
                    sp + new Vector3(0, 0.06f, 0), new Vector3(0.3f, 0.02f, 0.3f),
                    new Color(0.4f, 0.7f, 0.9f), false, true);
            }
            // Reeds around the edge.
            for (int rd = 0; rd < 8; rd++)
            {
                float a = (float)rd / 8f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
                Vector3 rp = c + new Vector3(Mathf.Cos(a) * (r + 0.3f), 0, Mathf.Sin(a) * (r + 0.3f));
                float rh = 1.2f + (float)rng.NextDouble() * 0.6f;
                Part(parent, PrimitiveType.Cylinder, "Reed",
                    rp + new Vector3(0, rh * 0.5f, 0), new Vector3(0.06f, rh, 0.06f),
                    new Color(0.06f, 0.35f, 0.12f), false);
            }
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
            // No turquoise any more: pink or warm amber only.
            Color glow = roll < 0.5 ? new Color(1f, 0.25f, 0.75f)
                : new Color(1f, 0.85f, 0.4f);
            var mote = Part(parent, PrimitiveType.Sphere, "Firefly",
                p, new Vector3(0.12f, 0.12f, 0.12f), glow, false, true);
            var drift = mote.AddComponent<FireflyDrift>();
            drift.phase = (float)rng.NextDouble() * 6.28f;
            drift.speed = 0.3f + (float)rng.NextDouble() * 0.5f;
        }
    }

    static void MossPatches(Transform parent, System.Random rng)
    {
        // Dark moss patches lying flat on the floor, between the grass.
        for (int i = 0; i < 30; i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 52f, 0f,
                2f + (float)rng.NextDouble() * 52f);
            if (NearSpecial(p) || NearPond(p)) continue;
            float d = 1.6f + (float)rng.NextDouble() * 1.6f;
            Part(parent, PrimitiveType.Cylinder, "MossPatch",
                p + new Vector3(0, 0.025f, 0), new Vector3(d, 0.04f, d),
                new Color(0.04f, 0.14f, 0.06f), false);
        }
    }

    static void GlowRunes(Transform parent, System.Random rng)
    {
        // Glowing cracks on the floor: thin neon strips, cyan or pink.
        for (int i = 0; i < 20; i++)
        {
            Vector3 p = new Vector3(2f + (float)rng.NextDouble() * 52f, 0f,
                2f + (float)rng.NextDouble() * 52f);
            if (NearSpecial(p) || NearPond(p)) continue;
            // No turquoise any more: pink or warm amber only.
            Color glow = rng.NextDouble() < 0.5f ? new Color(1f, 0.25f, 0.75f) : new Color(1f, 0.7f, 0.3f);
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

    static void House(Transform parent, Vector3 center, System.Random rng)
    {
        var house = new GameObject("RuinedHouse");
        house.transform.SetParent(parent, false);
        house.transform.position = center;
        house.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 90f, 0);
        Transform t = house.transform;

        // 4 walls (7 x 5 m) with a 2 m door gap on the front side.
        float w = 7f, d = 5f, h = 2.6f, th = 0.4f;
        Part(t, PrimitiveType.Cube, "HouseWallBack", new Vector3(0, h * 0.5f, -d * 0.5f), new Vector3(w, h, th), new Color(0.16f, 0.14f, 0.16f), true);
        Part(t, PrimitiveType.Cube, "HouseWallLeft", new Vector3(-w * 0.5f, h * 0.5f, 0), new Vector3(th, h, d), new Color(0.16f, 0.14f, 0.16f), true);
        Part(t, PrimitiveType.Cube, "HouseWallRight", new Vector3(w * 0.5f, h * 0.5f, 0), new Vector3(th, h, d), new Color(0.16f, 0.14f, 0.16f), true);
        Part(t, PrimitiveType.Cube, "HouseWallFrontL", new Vector3(-2.25f, h * 0.5f, d * 0.5f), new Vector3(2.5f, h, th), new Color(0.16f, 0.14f, 0.16f), true);
        Part(t, PrimitiveType.Cube, "HouseWallFrontR", new Vector3(2.25f, h * 0.5f, d * 0.5f), new Vector3(2.5f, h, th), new Color(0.16f, 0.14f, 0.16f), true);
        // Tilted broken roof slab.
        var roof = Part(t, PrimitiveType.Cube, "HouseRoof", new Vector3(0.4f, h + 0.25f, 0), new Vector3(w + 0.6f, 0.25f, d + 0.6f), new Color(0.1f, 0.09f, 0.12f), true);
        roof.transform.localRotation = Quaternion.Euler(0, 0, 10f);
        // Glowing window slits.
        Part(t, PrimitiveType.Cube, "HouseWindow", new Vector3(-1.2f, 1.6f, -d * 0.5f - 0.05f), new Vector3(1f, 0.5f, 0.1f), new Color(0.1f, 0.95f, 1f), false, true);
        Part(t, PrimitiveType.Cube, "HouseWindow2", new Vector3(1.4f, 1.6f, -d * 0.5f - 0.05f), new Vector3(1f, 0.5f, 0.1f), new Color(1f, 0.25f, 0.75f), false, true);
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
        Part(t, PrimitiveType.Cube, "SwingSeat2", new Vector3(1f, 0.7f, 0.3f), new Vector3(0.7f, 0.08f, 0.4f), new Color(1f, 0.25f, 0.75f), false, true);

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
        Part(t, PrimitiveType.Cube, "CarLight", new Vector3(2.12f, 0.7f, 0), new Vector3(0.08f, 0.25f, 1.4f), new Color(1f, 0.25f, 0.75f), false, true);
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
