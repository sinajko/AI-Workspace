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

        // Walls + rooms.
        float minX = -generator.tileSize * 0.5f;
        float minZ = -generator.tileSize * 0.5f;
        float maxX = generator.width * generator.tileSize - generator.tileSize * 0.5f;
        float maxZ = generator.height * generator.tileSize - generator.tileSize * 0.5f;
        ArenaRooms.Room[] floorRooms = ArenaRooms.Build(root.transform, minX, minZ, maxX, maxZ);

        // Returnal biome + city + cave.
        ReturnalBiome.keepClearPoint = CaveLevel.Entrance;
        ReturnalBiome.Build(root.transform, floorRooms, floorSeed);
        ReturnalBiome.BuildCity(root.transform, floorRooms, floorSeed);
        CaveLevel.Build(root.transform, floorSeed);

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

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Dungeon City: Level in die Szene gebaut (" + floorRooms.Length + " Räume, " +
                  root.transform.childCount + " Objekte unter " + RootName + "). " +
                  "Jetzt kannst du alles anklicken, verschieben (W), drehen (E), skalieren (R), " +
                  "kopieren (Strg+D) und löschen. Szene speichern nicht vergessen!");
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
