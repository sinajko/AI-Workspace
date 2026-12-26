using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Level editor: builds the whole Dungeon City level into the scene as
// real, editable GameObjects (floor, walls, rooms, meadow, trees,
// houses, city, cave, safe room) instead of generating it at Play.
// Janis can then move, rotate, scale, copy, delete and add anything
// in the Editor, and it stays. At Play, FloorController finds the
// LevelData on the root and uses the scene level as-is.
public static class LevelBuilderEditor
{
    const string RootName = "DungeonCity_Level";

    [MenuItem("Dungeon City/Level in Szene bauen")]
    public static void BuildLevelInScene()
    {
        // Seed / Theme / Layout from the Bootstrap in the scene, else defaults.
        var bootstrap = Object.FindObjectOfType<BootstrapFull>();
        int seed = bootstrap != null ? bootstrap.seed : 1337;
        FloorTheme theme = bootstrap != null ? bootstrap.startTheme : FloorTheme.Fire;
        LayoutMode layout = bootstrap != null ? bootstrap.startLayout : LayoutMode.Open;
        int floorSeed = seed + 1337; // floor 1, same as FloorController

        var old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Dungeon City Level bauen");
        var levelData = root.AddComponent<LevelData>();

        ThemeProfile themeProfile = ThemeProfile.Make(theme);
        themeProfile.Apply();

        // Floor tiles.
        var generator = root.AddComponent<DungeonGenerator>();
        generator.contentRoot = root.transform;
        generator.theme = themeProfile;
        generator.layout = layout;
        generator.Build(floorSeed);

        // Nur Außenwände + Raum-Zonen (keine Trennwände mehr).
        float minX = -generator.tileSize * 0.5f;
        float minZ = -generator.tileSize * 0.5f;
        float maxX = generator.width * generator.tileSize - generator.tileSize * 0.5f;
        float maxZ = generator.height * generator.tileSize - generator.tileSize * 0.5f;
        ArenaRooms.Room[] floorRooms = ArenaRooms.Build(root.transform, minX, minZ, maxX, maxZ);

        // Returnal biome + city. The cave pocket is parked (Janis:
        // "oben ist besser") — level 2 replaces it, see Level 2 darunter
        // bauen. keepClearPoint still keeps the arch spot at (28, 0, 47)
        // free, since that is where the level-2 entrance stands.
        ReturnalBiome.keepClearPoint = CaveLevel.Entrance;
        ReturnalBiome.Build(root.transform, floorRooms, floorSeed);
        ReturnalBiome.BuildCity(root.transform, floorRooms, floorSeed);

        // Echte Deko-Props aus EMBERHOLD und dem Lite-Dungeon-Pack
        // (Tische, Fässer, Truhen ...). Fehlt ein Pack, passiert
        // still gar nichts – der Level bleibt wie bisher. Fackeln
        // und Bäume kommen aus ArenaRooms/ReturnalBiome.
        DungeonAssetProps.PlaceRoomProps(root.transform, floorRooms, floorSeed);

        // Inferno-Lava im Boss-Bereich + Cyborg-Wache im Safe Room
        // (Pack-Figur als Referenz). Fehlt ein Pack, passiert still
        // gar nichts.
        DungeonAssetProps.PlaceInfernoBossArea(root.transform, floorRooms, floorSeed);
        DungeonAssetProps.TryPlaceCyborgGuard(root.transform, new Vector3(27f, 0f, 32f), 56f);

        // Safe room at the centre (floor 1, same as FloorController).
        var special = root.AddComponent<SpecialRooms>();
        special.contentRoot = root.transform;
        Vector3 center = new Vector3(generator.width * generator.tileSize * 0.5f, 0f,
                                     generator.height * generator.tileSize * 0.5f);
        special.BuildSafeRoom(center + new Vector3(0f, 0f, 4f));

        // LevelData: rooms + grid bounds, so Play can use the scene level.
        levelData.roomMins = new Vector2[floorRooms.Length];
        levelData.roomMaxs = new Vector2[floorRooms.Length];
        for (int i = 0; i < floorRooms.Length; i++)
        {
            levelData.roomMins[i] = floorRooms[i].min;
            levelData.roomMaxs[i] = floorRooms[i].max;
        }
        levelData.minX = minX; levelData.minZ = minZ;
        levelData.maxX = maxX; levelData.maxZ = maxZ;
        levelData.cellSize = 1f;
        levelData.mapCellsX = Mathf.CeilToInt((maxX - minX) / levelData.cellSize);
        levelData.mapCellsZ = Mathf.CeilToInt((maxZ - minZ) / levelData.cellSize);
        levelData.seed = seed;

        // Steinwege in die LevelData, damit Play sie aus der Szene
        // wieder eintragen kann (Spawns meiden die Wege auch mit
        // Szenen-Level; Level 2 hat dieselben x/z-Wege, braucht keine
        // eigene Kopie).
        levelData.pathA = new Vector3[DungeonPaths.Segments.Count];
        levelData.pathB = new Vector3[DungeonPaths.Segments.Count];
        for (int i = 0; i < DungeonPaths.Segments.Count; i++)
        {
            levelData.pathA[i] = DungeonPaths.Segments[i].a;
            levelData.pathB[i] = DungeonPaths.Segments[i].b;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Dungeon City: Level in die Szene gebaut (" + floorRooms.Length + " Räume, " +
                  root.transform.childCount + " Objekte unter " + RootName + "). " +
                  "Jetzt kannst du alles anklicken, verschieben (W), drehen (E), skalieren (R), " +
                  "kopieren (Strg+D) und löschen. Szene speichern nicht vergessen!");
    }

    const string RootName2 = "DungeonCity_Level2";
    const string EntranceRootName = "DungeonCity_Level2_Entrance";
    const float Level2Depth = 10f; // level 2 floor is 10 m below the top level

    [MenuItem("Dungeon City/Level 2 darunter bauen")]
    public static void BuildLevel2Below()
    {
        // Same seed / theme / layout as the top level, so level 2 is an
        // exact copy of it, one floor down. The top level is NOT touched,
        // so Janis's hand edits up there stay.
        var bootstrap = Object.FindObjectOfType<BootstrapFull>();
        int seed = bootstrap != null ? bootstrap.seed : 1337;
        FloorTheme theme = bootstrap != null ? bootstrap.startTheme : FloorTheme.Fire;
        LayoutMode layout = bootstrap != null ? bootstrap.startLayout : LayoutMode.Open;
        int floorSeed = seed + 1337;

        // The old cave pocket sits at y=-8 and its floor would hang above
        // level 2 and block the camera, so it goes away (Janis parked it).
        var staleCave = GameObject.Find("CaveLevel");
        if (staleCave != null) Undo.DestroyObjectImmediate(staleCave);

        var old2 = GameObject.Find(RootName2);
        if (old2 != null) Undo.DestroyObjectImmediate(old2);
        var oldEntrance = GameObject.Find(EntranceRootName);
        if (oldEntrance != null) Undo.DestroyObjectImmediate(oldEntrance);

        // Build the copy at y=0 first, then shift the whole root down.
        var root2 = new GameObject(RootName2);
        Undo.RegisterCreatedObjectUndo(root2, "Dungeon City Level 2 bauen");

        ThemeProfile themeProfile = ThemeProfile.Make(theme);
        themeProfile.Apply();

        var generator = root2.AddComponent<DungeonGenerator>();
        generator.contentRoot = root2.transform;
        generator.theme = themeProfile;
        generator.layout = layout;
        generator.Build(floorSeed);

        float minX = -generator.tileSize * 0.5f;
        float minZ = -generator.tileSize * 0.5f;
        float maxX = generator.width * generator.tileSize - generator.tileSize * 0.5f;
        float maxZ = generator.height * generator.tileSize - generator.tileSize * 0.5f;
        ArenaRooms.Room[] floorRooms = ArenaRooms.Build(root2.transform, minX, minZ, maxX, maxZ);

        ReturnalBiome.keepClearPoint = CaveLevel.Entrance;
        ReturnalBiome.Build(root2.transform, floorRooms, floorSeed);
        ReturnalBiome.BuildCity(root2.transform, floorRooms, floorSeed);

        // Dieselben Pack-Props wie oben, damit Level 2 genauso aussieht.
        DungeonAssetProps.PlaceRoomProps(root2.transform, floorRooms, floorSeed);
        DungeonAssetProps.PlaceInfernoBossArea(root2.transform, floorRooms, floorSeed);
        DungeonAssetProps.TryPlaceCyborgGuard(root2.transform, new Vector3(27f, 0f, 32f), 56f);

        var special = root2.AddComponent<SpecialRooms>();
        special.contentRoot = root2.transform;
        Vector3 center = new Vector3(generator.width * generator.tileSize * 0.5f, 0f,
                                     generator.height * generator.tileSize * 0.5f);
        special.BuildSafeRoom(center + new Vector3(0f, 0f, 4f));

        // Exit portal back up, at the same relative spot as the old cave exit.
        BuildLevel2Exit(root2.transform, new Vector3(16f, 0.15f, 38f),
            new Vector3(CaveLevel.Entrance.x, 1f, CaveLevel.Entrance.z - 4f));

        // Now drop the whole copy one level down.
        root2.transform.position = new Vector3(0f, -Level2Depth, 0f);

        // Entrance: the stone arch on the top level, now leading down to
        // level 2 instead of the small cave.
        var entranceRoot = new GameObject(EntranceRootName);
        Undo.RegisterCreatedObjectUndo(entranceRoot, "Dungeon City Level-2-Eingang bauen");
        CaveLevel.BuildEntranceArch(entranceRoot.transform,
            new Vector3(CaveLevel.CaveCenter.x, -Level2Depth + 1f, CaveLevel.CaveCenter.z));

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Dungeon City: Level 2 gebaut (exakte Kopie vom Level oben, 10 m tiefer, " +
                  floorRooms.Length + " Räume). Eingang: der Steinbogen bei (28, 0, 47) auf dem oberen Level — " +
                  "einfach durchlaufen. Zurück nach oben: das leuchtende Portal auf Level 2 bei (16, -10, 38). " +
                  "Szene speichern nicht vergessen!");
    }

    // Glowing exit portal on level 2 that teleports the player back up.
    static void BuildLevel2Exit(Transform parent, Vector3 pos, Vector3 target)
    {
        var exit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        exit.name = "Level2ExitPortal";
        DungeonCityVisuals.DestroyObject(exit.GetComponent<Collider>());
        exit.transform.SetParent(parent, false);
        exit.transform.position = pos;
        exit.transform.localScale = new Vector3(1.6f, 0.2f, 1.6f);
        var exitMat = DungeonCityVisuals.CreateTexturedMaterial("neon_veins");
        if (exitMat == null) exitMat = DungeonCityVisuals.CreateMaterial(new Color(0.3f, 0.7f, 1f, 0.8f), true);
        if (exitMat != null) exit.GetComponent<Renderer>().material = exitMat;
        var exitTrigger = new GameObject("Level2ExitTrigger");
        exitTrigger.transform.SetParent(parent, false);
        exitTrigger.transform.position = pos + new Vector3(0, 1f, 0);
        var exitCol = exitTrigger.AddComponent<SphereCollider>();
        exitCol.isTrigger = true;
        exitCol.radius = 2.5f;
        var exitRb = exitTrigger.AddComponent<Rigidbody>();
        exitRb.useGravity = false;
        exitRb.isKinematic = true;
        var exitTp = exitTrigger.AddComponent<CaveTeleporter>();
        exitTp.target = target;
    }

    [MenuItem("Dungeon City/Level aus Szene löschen")]
    public static void DeleteLevelFromScene()
    {
        var old = GameObject.Find(RootName);
        if (old == null)
        {
            Debug.Log("Dungeon City: Kein Level in der Szene.");
            return;
        }
        Undo.DestroyObjectImmediate(old);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Dungeon City: Level aus der Szene gelöscht. Beim nächsten Play wird wieder frisch generiert.");
    }
}
