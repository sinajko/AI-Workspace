using UnityEngine;

// Returnal-inspired alien overgrowth for the arena: dark meadow patches
// with glowing mushrooms, alien trees, ruined houses, a broken playground
// and wrecked cars. Props are placed inside rooms (never on doors, never
// on the player spawn or the portal) and the solid ones keep their
// colliders, so the pathfinding grid (rebuilt after this runs) routes
// enemies around them. All built from primitives, no new assets.
public static class ReturnalBiome
{
    public static void Build(Transform parent, ArenaRooms.Room[] rooms, int seed)
    {
        if (rooms == null || rooms.Length == 0) return;
        var rng = new System.Random(seed);

        foreach (var room in rooms)
        {
            if (!room.valid) continue;
            // Meadow patches + glowing mushrooms
            for (int i = 0; i < 2; i++)
                MeadowPatch(parent, RandomPointInRoom(room, rng, 2.5f));
            for (int i = 0; i < 3; i++)
                Mushroom(parent, RandomPointInRoom(room, rng, 2.5f), rng);
            // Trees along the room edges
            for (int i = 0; i < 2; i++)
                Tree(parent, RandomPointInRoom(room, rng, 3f), rng);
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
        if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
        var m = DungeonCityVisuals.CreateMaterial(color, unlit);
        if (m != null) go.GetComponent<Renderer>().material = m;
        return go;
    }

    static void MeadowPatch(Transform parent, Vector3 pos)
    {
        // Flat dark-green alien grass, walkable decoration.
        Part(parent, PrimitiveType.Cylinder, "Meadow", pos + new Vector3(0, 0.03f, 0),
            new Vector3(4f, 0.06f, 4f), new Color(0.04f, 0.22f, 0.07f), false);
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

    static void Tree(Transform parent, Vector3 pos, System.Random rng)
    {
        float h = 3f + (float)rng.NextDouble() * 1.5f;
        // Dark trunk (solid obstacle) + glowing alien canopy.
        Part(parent, PrimitiveType.Cylinder, "TreeTrunk", pos + new Vector3(0, h * 0.5f, 0),
            new Vector3(0.7f, h, 0.7f), new Color(0.07f, 0.05f, 0.07f), true);
        Part(parent, PrimitiveType.Sphere, "TreeTop1", pos + new Vector3(0, h + 0.6f, 0),
            new Vector3(2.2f, 1.6f, 2.2f), new Color(0.02f, 0.2f, 0.24f), false);
        Part(parent, PrimitiveType.Sphere, "TreeTop2", pos + new Vector3(0.9f, h + 0.1f, 0.4f),
            new Vector3(1.4f, 1f, 1.4f), new Color(0.03f, 0.28f, 0.2f), false);
        Part(parent, PrimitiveType.Sphere, "TreeGlow", pos + new Vector3(-0.6f, h + 0.9f, 0.5f),
            new Vector3(0.5f, 0.5f, 0.5f), new Color(0.1f, 0.95f, 1f), false, true);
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
