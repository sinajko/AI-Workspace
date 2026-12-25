using UnityEngine;

// Walls and zones for the arena: 4 outer walls plus staggered divider
// walls with door gaps, splitting the arena into 3 uneven areas instead
// of 4 equal squares: a big west meadow/forest zone, a north-east city
// zone and a south-east ruins zone. Enemies spawn and wander inside one
// zone each (see EnemyAI), but they chase the player across the whole
// arena once he is close enough.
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
        float midX = (minX + maxX) * 0.5f;
        float midZ = (minZ + maxZ) * 0.5f;

        // Outer walls
        Wall(parent, new Vector3((minX + maxX) * 0.5f, WallHeight * 0.5f, minZ - WallThick * 0.5f),
            new Vector3(maxX - minX + WallThick * 2f, WallHeight, WallThick));
        Wall(parent, new Vector3((minX + maxX) * 0.5f, WallHeight * 0.5f, maxZ + WallThick * 0.5f),
            new Vector3(maxX - minX + WallThick * 2f, WallHeight, WallThick));
        Wall(parent, new Vector3(minX - WallThick * 0.5f, WallHeight * 0.5f, (minZ + maxZ) * 0.5f),
            new Vector3(WallThick, WallHeight, maxZ - minZ + WallThick * 2f));
        Wall(parent, new Vector3(maxX + WallThick * 0.5f, WallHeight * 0.5f, (minZ + maxZ) * 0.5f),
            new Vector3(WallThick, WallHeight, maxZ - minZ + WallThick * 2f));

        // Staggered divider walls with door gaps, so the zones feel like
        // areas, not 4 squares.
        float divX = minX + (maxX - minX) * 0.42f; // vertical divider
        float divZ = minZ + (maxZ - minZ) * 0.62f; // horizontal divider (east half only)
        // Vertical divider at x = divX, door gap at z = 40..46.
        Wall(parent, new Vector3(divX, WallHeight * 0.5f, (minZ + 40f) * 0.5f),
            new Vector3(WallThick, WallHeight, 40f - minZ));
        Wall(parent, new Vector3(divX, WallHeight * 0.5f, (46f + maxZ) * 0.5f),
            new Vector3(WallThick, WallHeight, maxZ - 46f));
        // Horizontal divider at z = divZ, only in the east half, door gap at x = 48..54.
        Wall(parent, new Vector3((divX + 48f) * 0.5f, WallHeight * 0.5f, divZ),
            new Vector3(48f - divX, WallHeight, WallThick));
        Wall(parent, new Vector3((54f + maxX) * 0.5f, WallHeight * 0.5f, divZ),
            new Vector3(maxX - 54f, WallHeight, WallThick));

        float inset = 1.5f;
        return new Room[]
        {
            // West: big meadow/forest zone.
            new Room { valid = true, min = new Vector2(minX + inset, minZ + inset), max = new Vector2(divX - inset, maxZ - inset) },
            // North-east: city zone.
            new Room { valid = true, min = new Vector2(divX + inset, divZ + inset), max = new Vector2(maxX - inset, maxZ - inset) },
            // South-east: ruins/playground zone.
            new Room { valid = true, min = new Vector2(divX + inset, minZ + inset), max = new Vector2(maxX - inset, divZ - inset) },
        };
    }

    static void Wall(Transform parent, Vector3 center, Vector3 size)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Wall";
        wall.transform.SetParent(parent, false);
        wall.transform.position = center;
        wall.transform.localScale = size;
        var mat = DungeonCityVisuals.CreateTexturedMaterial("wall_metal");
        if (mat != null) wall.GetComponent<Renderer>().material = mat;

        // Thin glowing strip on top of the wall.
        var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = "WallNeon";
        Object.Destroy(strip.GetComponent<Collider>());
        strip.transform.SetParent(parent, false);
        strip.transform.position = center + new Vector3(0, size.y * 0.5f + 0.08f, 0);
        strip.transform.localScale = new Vector3(size.x + 0.05f, 0.16f, size.z + 0.05f);
        var glow = DungeonCityVisuals.CreateMaterial(new Color(0.1f, 0.95f, 1f), true);
        if (glow != null) strip.GetComponent<Renderer>().material = glow;
    }
}
