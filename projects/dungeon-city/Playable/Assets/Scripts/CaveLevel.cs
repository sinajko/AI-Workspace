using UnityEngine;

// Underground cave level below the arena: walk into the rock arch on the
// surface and you drop one level down into a cavern with its own houses,
// crystals and kraken enemies. A glowing exit portal brings you back up.
// Everything is underground, like Stray's Walled City. The cave has no
// pathfinding grid, so its enemies steer straight at the player.
public static class CaveLevel
{
    public static readonly Vector3 Entrance = new Vector3(28f, 0f, 47f);
    public static readonly Vector3 CaveCenter = new Vector3(28f, -8f, 44f);
    const float CaveW = 34f; // x: 11..45
    const float CaveD = 22f; // z: 33..55

    public static void Build(Transform parent, int seed)
    {
        var rng = new System.Random(seed + 4242);

        // Cave pocket root, one level down.
        var cave = new GameObject("CaveLevel");
        cave.transform.SetParent(parent, false);
        cave.transform.position = CaveCenter;
        Transform ct = cave.transform;

        // Cave floor (dark stone).
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "CaveFloor";
        floor.transform.SetParent(ct, false);
        floor.transform.localPosition = Vector3.zero;
        floor.transform.localScale = new Vector3(CaveW * 0.1f, 1f, CaveD * 0.1f);
        var floorMat = DungeonCityVisuals.CreateTexturedMaterial("floor_stone");
        if (floorMat != null) floor.GetComponent<Renderer>().material = floorMat;

        // Rock walls around the pocket so nobody walks off into the void.
        Color rock = new Color(0.16f, 0.16f, 0.18f);
        RockWall(ct, new Vector3(0, 3f, -CaveD * 0.5f), new Vector3(CaveW + 2f, 6f, 1f), rock);
        RockWall(ct, new Vector3(0, 3f, CaveD * 0.5f), new Vector3(CaveW + 2f, 6f, 1f), rock);
        RockWall(ct, new Vector3(-CaveW * 0.5f, 3f, 0), new Vector3(1f, 6f, CaveD), rock);
        RockWall(ct, new Vector3(CaveW * 0.5f, 3f, 0), new Vector3(1f, 6f, CaveD), rock);

        // Houses, crystals, mushrooms, stalagmites inside the cave.
        ReturnalBiome.BuildCaveDistrict(ct, rng);

        // Cave enemies: krakens + brutes that hunt the player down here.
        for (int i = 0; i < 4; i++)
            SpawnCaveEnemy(ct, true, new Vector3(-12f + i * 8f, 0f, -6f + (i % 2) * 10f));
        for (int i = 0; i < 2; i++)
            SpawnCaveEnemy(ct, false, new Vector3(-8f + i * 16f, 0f, 6f));

        // Exit portal back up to the surface.
        var exit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        exit.name = "CaveExitPortal";
        DungeonCityVisuals.DestroyObject(exit.GetComponent<Collider>());
        exit.transform.SetParent(ct, false);
        exit.transform.localPosition = new Vector3(-12f, 0.15f, -6f);
        exit.transform.localScale = new Vector3(1.6f, 0.2f, 1.6f);
        var exitMat = DungeonCityVisuals.CreateTexturedMaterial("neon_veins");
        if (exitMat == null) exitMat = DungeonCityVisuals.CreateMaterial(new Color(0.3f, 0.7f, 1f, 0.8f), true);
        if (exitMat != null) exit.GetComponent<Renderer>().material = exitMat;
        var exitTrigger = new GameObject("CaveExitTrigger");
        exitTrigger.transform.SetParent(ct, false);
        exitTrigger.transform.localPosition = new Vector3(-12f, 1f, -6f);
        var exitCol = exitTrigger.AddComponent<SphereCollider>();
        exitCol.isTrigger = true;
        exitCol.radius = 2.5f;
        var exitRb = exitTrigger.AddComponent<Rigidbody>();
        exitRb.useGravity = false;
        exitRb.isKinematic = true;
        var exitTp = exitTrigger.AddComponent<CaveTeleporter>();
        exitTp.target = new Vector3(Entrance.x, 1f, Entrance.z - 4f);

        // Surface entrance: rock arch + glowing disc + trigger.
        BuildEntranceArch(parent, new Vector3(CaveCenter.x, CaveCenter.y + 1f, CaveCenter.z));
    }

    // Stone arch entrance on the surface: walk through it and you are
    // teleported down to `target` (the cave, or level 2). The trigger
    // carries its own kinematic Rigidbody so OnTriggerEnter always
    // fires, even though the player uses a CharacterController.
    public static void BuildEntranceArch(Transform parent, Vector3 target)
    {
        Color rock = new Color(0.16f, 0.16f, 0.18f);
        var mouth = new GameObject("CaveEntrance");
        mouth.transform.SetParent(parent, false);
        mouth.transform.position = Entrance;
        Transform mt = mouth.transform;
        var pillarMat = DungeonCityVisuals.CreateMaterial(rock, false);
        for (int s = -1; s <= 1; s += 2)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "CaveArchPillar";
            pillar.transform.SetParent(mt, false);
            pillar.transform.localPosition = new Vector3(s * 2.2f, 1.5f, 0);
            pillar.transform.localScale = new Vector3(1f, 3f, 1f);
            if (pillarMat != null) pillar.GetComponent<Renderer>().material = pillarMat;
        }
        var lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lintel.name = "CaveArchLintel";
        lintel.transform.SetParent(mt, false);
        lintel.transform.localPosition = new Vector3(0, 3.2f, 0);
        lintel.transform.localScale = new Vector3(5.4f, 0.8f, 1.2f);
        if (pillarMat != null) lintel.GetComponent<Renderer>().material = pillarMat;
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "CaveMouth";
        DungeonCityVisuals.DestroyObject(disc.GetComponent<Collider>());
        disc.transform.SetParent(mt, false);
        disc.transform.localPosition = new Vector3(0, 0.12f, 0);
        disc.transform.localScale = new Vector3(2.4f, 0.2f, 2.4f);
        var discMat = DungeonCityVisuals.CreateTexturedMaterial("neon_veins");
        if (discMat == null) discMat = DungeonCityVisuals.CreateMaterial(new Color(0.6f, 0.2f, 1f, 0.8f), true);
        if (discMat != null) disc.GetComponent<Renderer>().material = discMat;
        var trigger = new GameObject("CaveEntranceTrigger");
        trigger.transform.SetParent(mt, false);
        trigger.transform.localPosition = new Vector3(0, 1f, 0);
        var col = trigger.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 2.5f;
        var rb = trigger.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
        var tp = trigger.AddComponent<CaveTeleporter>();
        tp.target = target;
    }

    static void RockWall(Transform parent, Vector3 localPos, Vector3 size, Color color)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "CaveRockWall";
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = size;
        var mat = DungeonCityVisuals.CreateMaterial(color, false);
        if (mat != null) wall.GetComponent<Renderer>().material = mat;
    }

    static void SpawnCaveEnemy(Transform caveRoot, bool kraken, Vector3 localPos)
    {
        GameObject enemy;
        if (kraken)
        {
            // Gleiche Krake-Haut wie oben (Saugnapf-Punkte, glänzend).
            enemy = KrakenBuilder.Build("Cave_Kraken", 1.3f, new Color(0.35f, 0.1f, 0.5f), new Color(1f, 0.25f, 0.75f), EnemySkinTextures.GetKraken());
            var sc = enemy.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.center = new Vector3(0, 0.7f, 0);
            sc.radius = 0.6f;
        }
        else
        {
            // Gleiche Platten-Haut wie der Brute oben (Variante 2, rot).
            enemy = HumanoidBuilder.Build("Cave_Brute", 1.7f, new Color(0.45f, 0.08f, 0.1f), new Color(1f, 0.15f, 0.2f),
                2, false, true, false, default(Color), EnemySkinTextures.GetBrute(2));
            var cap = enemy.AddComponent<CapsuleCollider>();
            cap.isTrigger = true; cap.height = 1.7f; cap.center = new Vector3(0, 0.85f, 0); cap.radius = 0.4f;
        }
        enemy.transform.SetParent(caveRoot, false);
        enemy.transform.localPosition = localPos;
        var rb = enemy.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
        var health = enemy.AddComponent<Health>();
        health.Initialize(80);
        var drops = enemy.AddComponent<EnemyDropEmitter>();
        drops.xpAmount = 10;
        drops.minGold = 3;
        drops.maxGold = 8;
        drops.itemDropChance = 0.14f;
        var ai = enemy.AddComponent<EnemyAI>();
        ai.moveSpeed = kraken ? 3.2f : 2.6f;
        ai.directSteering = true;
    }
}

// Teleports the player (and only the player) to the target point.
public class CaveTeleporter : MonoBehaviour
{
    public Vector3 target;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerController>() == null &&
            !other.CompareTag("Player")) return;
        Transform player = other.GetComponentInParent<PlayerController>() != null
            ? other.GetComponentInParent<PlayerController>().transform
            : other.transform;
        player.position = target;
    }
}
