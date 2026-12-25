using UnityEngine;

// Walls and rooms for the arena: 4 outer walls plus 2 divider walls with
// door gaps, splitting the arena into 4 rooms. Enemies are locked into one
// room each (see EnemyAI) and walk around inside it until the player comes in.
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

        // Divider walls with a door gap in the middle.
        // Vertical divider at x = midX
        Wall(parent, new Vector3(midX, WallHeight * 0.5f, (minZ + midZ - DoorHalf) * 0.5f),
            new Vector3(WallThick, WallHeight, (midZ - DoorHalf) - minZ));
        Wall(parent, new Vector3(midX, WallHeight * 0.5f, (midZ + DoorHalf + maxZ) * 0.5f),
            new Vector3(WallThick, WallHeight, maxZ - (midZ + DoorHalf)));
        // Horizontal divider at z = midZ
        Wall(parent, new Vector3((minX + midX - DoorHalf) * 0.5f, WallHeight * 0.5f, midZ),
            new Vector3((midX - DoorHalf) - minX, WallHeight, WallThick));
        Wall(parent, new Vector3((midX + DoorHalf + maxX) * 0.5f, WallHeight * 0.5f, midZ),
            new Vector3(maxX - (midX + DoorHalf), WallHeight, WallThick));

        float inset = 1.5f;
        return new Room[]
        {
            new Room { valid = true, min = new Vector2(minX + inset, minZ + inset), max = new Vector2(midX - inset, midZ - inset) },
            new Room { valid = true, min = new Vector2(midX + inset, minZ + inset), max = new Vector2(maxX - inset, midZ - inset) },
            new Room { valid = true, min = new Vector2(minX + inset, midZ + inset), max = new Vector2(midX - inset, maxZ - inset) },
            new Room { valid = true, min = new Vector2(midX + inset, midZ + inset), max = new Vector2(maxX - inset, maxZ - inset) },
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
