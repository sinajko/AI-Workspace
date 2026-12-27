using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Level editor: builds the whole Dungeon City level into the scene as
// real, editable GameObjects (floor, walls, rooms, meadow, trees,
// houses, city, safe room) instead of generating it at Play.
// Janis can then move, rotate, scale, copy, delete and add anything
// in the Editor, and it stays in the scene. At Play the level is
// always rebuilt fresh from code (FloorController.AlwaysFreshBuild),
// so Janis never sees a stale saved stand; his own objects belong
// under „Janis_Level", which Play never touches.
// Eine große Ebene (Janis, 26.12.): „Level in Szene bauen" baut
// West- und Ost-Halle nebeneinander auf y=0 (Durchgang in der
// gemeinsamen Wand) – die bisherige untere Ebene hängt jetzt
// daneben statt darunter. „Level 2 darunter bauen" ist stillgelegt
// (Code bleibt, FloorController.OneBigLevel = false holt ihn zurück).
[InitializeOnLoad]
public static class LevelBuilderEditor
{
    // Auto-Check (Janis, 26.12. 22:04: "ich sehe immernoch nur
    // die haelfte"): Die Map ist doppelt so gross (120x120,
    // 4 Hallen), aber die gespeicherte Szene war noch der alte
    // Stand, weil Compile-Fehler neuen Code blockiert hatten
    // und "Level in Szene bauen" nie lief. Jetzt prueft der
    // Editor beim Start/Szenen-Oeffnen selbst: Fehlen Hallen
    // in der Szene, fragt ein Dialog und baut + speichert alle
    // 4 Hallen. Janis_Level bleibt immer unberuehrt.
    static LevelBuilderEditor()
    {
        EditorSceneManager.sceneOpened += (scene, mode) =>
            EditorApplication.delayCall += CheckSceneHalls;
        EditorApplication.delayCall += CheckSceneHalls;
    }

    static void CheckSceneHalls()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "SampleScene") return;
        RemoveSunrayObjects();
        RemoveMissingScripts();
        bool allThere = GameObject.Find(RootName) != null &&
                        GameObject.Find(RootNameOst) != null &&
                        GameObject.Find(RootNameNordWest) != null &&
                        GameObject.Find(RootNameNordOst) != null;
        if (allThere)
        {
            // Editor-Ansicht = Play-Stand (Janis, 27.12. 00:20:
            // alte Wege in der Bearbeiten-Ansicht): Ist die
            // gespeicherte Szene aelter als der Code, baut der
            // Editor sie selbst neu und speichert. Eigene Sachen
            // unter Janis_Level bleiben immer unberuehrt.
            var levelData = Object.FindObjectOfType<LevelData>();
            int sceneVersion = levelData != null ? levelData.buildVersion : 0;
            // Pro Bau-Version nur einmal automatisch - aber jede
            // neue Version loest wieder aus, auch in derselben
            // Unity-Sitzung (Janis 27.12. 17:01: Aenderungen
            // auch im Bearbeiten-Modus sehen).
            string autoKey = "DC_AutoRebuilt_" +
                             LevelData.CurrentBuildVersion;
            if (sceneVersion < LevelData.CurrentBuildVersion &&
                !SessionState.GetBool(autoKey, false))
            {
                SessionState.SetBool(autoKey, true);
                // Sicherung vor Auto-Neubau (Janis, 27.12. 00:27:
                // "habe bearbeitet, bleibt das jetzt immer?"):
                // Szene als .bak kopieren, damit keine Hand-
                // Bearbeitung verloren geht, auch ausserhalb von
                // Janis_Level.
                try
                {
                    string scenePath = EditorSceneManager.GetActiveScene().path;
                    if (!string.IsNullOrEmpty(scenePath))
                    {
                        string backup = System.IO.Path.Combine(
                            System.IO.Path.GetDirectoryName(
                                System.IO.Path.GetDirectoryName(scenePath)),
                            "SampleScene-backup-" +
                            System.DateTime.Now.ToString("yyyyMMdd-HHmmss") +
                            ".unity.bak");
                        System.IO.File.Copy(scenePath, backup, true);
                        Debug.Log("Dungeon City: Szenen-Backup vor Neubau: " + backup);
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("Dungeon City: Szenen-Backup fehlgeschlagen: " + ex.Message);
                }
                Debug.Log("Dungeon City: Szene ist alter Stand (Version " +
                          sceneVersion + "), baue Editor-Level neu auf " +
                          "Play-Stand und speichere. Janis_Level bleibt.");
                BuildLevelInScene();
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                ShowAllHalls();
                Debug.Log("Dungeon City: Editor-Ansicht ist jetzt Play-Stand " +
                          "(Version " + LevelData.CurrentBuildVersion + ").");
                return;
            }
            if (!SessionState.GetBool("DC_HallsShown", false))
            {
                SessionState.SetBool("DC_HallsShown", true);
                ShowAllHalls();
            }
            return;
        }
        if (SessionState.GetBool("DC_HallsAsked", false)) return;
        SessionState.SetBool("DC_HallsAsked", true);
        bool build = EditorUtility.DisplayDialog(
            "Dungeon City – Map doppelt so groß",
            "Die Map ist doppelt so groß (120 x 120 m, 4 Hallen), " +
            "aber in deiner Szene fehlen noch Hallen – du siehst nur die Hälfte.\n\n" +
            "Jetzt alle 4 Hallen in die Szene bauen und speichern? " +
            "Deine eigenen Sachen unter Janis_Level bleiben.",
            "Ja, alle 4 Hallen bauen", "Nein, später");
        if (build)
        {
            BuildLevelInScene();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("Dungeon City: Alle 4 Hallen gebaut und Szene gespeichert. " +
                      "Die Map ist jetzt doppelt so groß (120x120).");
        }
        else
        {
            Debug.LogWarning("Dungeon City: Szene zeigt nur einen Teil der Map. " +
                "Menü \"Dungeon City → Level in Szene bauen\", dann Strg+S. " +
                "Im Play wird immer die volle doppelte Map gebaut.");
        }
    }

    // Strahlen-Cleanup (Janis, 26.12. 22:33: „sunray ist ja
    // immernoch da"): Die SunRays-Funktion ist gelöscht, aber in
    // der gespeicherten Szene standen noch alte SunRay-Sprites und
    // Nord-Tor-Lichtstrahlen. Die löscht der Editor jetzt selbst
    // und speichert – Janis_Level bleibt unberührt.
    static void RemoveSunrayObjects()
    {
        int removed = 0;
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
        {
            if (t == null) continue;
            if (t.name != "SunRay" &&
                t.name != "WorldNorthGateBeamL" &&
                t.name != "WorldNorthGateBeamR") continue;
            bool underJanis = false;
            for (Transform a = t; a != null; a = a.parent)
                if (a.name == JanisRootName) { underJanis = true; break; }
            if (underJanis) continue;
            Undo.DestroyObjectImmediate(t.gameObject);
            removed++;
        }
        if (removed > 0)
        {
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("Dungeon City: " + removed +
                      " alte Sunray-/Lichtstrahl-Objekte aus der Szene " +
                      "entfernt und gespeichert. Keine Strahlen mehr.");
        }
    }


    // Missing-Script-Cleanup (Janis, 27.12. 00:30: Fehler in
    // der Log): Pack-Prefabs bringen Komponenten mit, deren
    // Scripts geloescht/deaktiviert sind (TerrainDemo-Scripts,
    // BK-Fog, Demo-Scripts) - 341x "The referenced script
    // (Unknown) on this Behaviour is missing!" in der Log.
    // Diese leeren Komponenten werden aus den Level-Roots
    // entfernt und die Szene gespeichert. Janis_Level bleibt
    // unberuehrt.
    static void RemoveMissingScripts(bool save = true)
    {
        int removed = 0;
        foreach (string name in new[] { RootName, RootNameOst,
                                        RootNameNordWest, RootNameNordOst,
                                        RootName2, EntranceRootName })
        {
            var root = GameObject.Find(name);
            if (root == null) continue;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }
        if (removed > 0 && save && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("Dungeon City: " + removed +
                      " leere Missing-Script-Komponenten entfernt " +
                      "und Szene gespeichert. Keine Missing-Warnungen mehr.");
        }
    }

    const string RootName = "DungeonCity_Level";
    const string RootNameOst = "DungeonCity_Level_Ost";
    const string RootNameNordWest = "DungeonCity_Level_NordWest";
    const string RootNameNordOst = "DungeonCity_Level_NordOst";
    // Janis' eigener Bereich (26.12.): Alles unter „Janis_Level"
    // überlebt jeden Neuaufbau. Der Builder legt das Objekt nur an,
    // falls es fehlt, und löscht/verändert es nie – auch „Level aus
    // Szene löschen" und der Runtime-Aufbau im Play lassen es in
    // Ruhe. Nutzung: Objekt in der Hierarchy unter „Janis_Level"
    // ziehen, Strg+S, fertig.
    const string JanisRootName = "Janis_Level";

    static void EnsureJanisLevel()
    {
        if (GameObject.Find(JanisRootName) != null) return;
        var janis = new GameObject(JanisRootName);
        Undo.RegisterCreatedObjectUndo(janis, "Janis_Level anlegen");
        // Löschbarer Hinweis als Kind – wird nur beim allerersten
        // Anlegen erzeugt, nie erneut, wenn Janis ihn löscht.
        var hint = new GameObject("Hier eigene Sachen reinziehen (bleibt beim Neubau)");
        hint.transform.SetParent(janis.transform, false);
    }

    [MenuItem("Dungeon City/Level in Szene bauen")]
    public static void BuildLevelInScene()
    {
        // Seed / Theme / Layout from the Bootstrap in the scene, else defaults.
        var bootstrap = Object.FindObjectOfType<BootstrapFull>();
        int seed = bootstrap != null ? bootstrap.seed : 1337;
        FloorTheme theme = bootstrap != null ? bootstrap.startTheme : FloorTheme.Fire;
        LayoutMode layout = bootstrap != null ? bootstrap.startLayout : LayoutMode.Open;
        int floorSeed = seed + 1337; // floor 1, same as FloorController

        // Alte Level-Roots weg: West, Ost und ein evtl. noch
        // vorhandenes Level 2 unter dem Boden (samt Eingangs-Bogen).
        // „Janis_Level" bleibt immer stehen (Janis' eigene Sachen).
        EnsureJanisLevel();
        var old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var oldOst = GameObject.Find(RootNameOst);
        if (oldOst != null) Undo.DestroyObjectImmediate(oldOst);
        var oldNordWest = GameObject.Find(RootNameNordWest);
        if (oldNordWest != null) Undo.DestroyObjectImmediate(oldNordWest);
        var oldNordOst = GameObject.Find(RootNameNordOst);
        if (oldNordOst != null) Undo.DestroyObjectImmediate(oldNordOst);
        var staleLevel2 = GameObject.Find(RootName2);
        if (staleLevel2 != null) Undo.DestroyObjectImmediate(staleLevel2);
        var staleEntrance = GameObject.Find(EntranceRootName);
        if (staleEntrance != null) Undo.DestroyObjectImmediate(staleEntrance);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Dungeon City Level bauen");
        var levelData = root.AddComponent<LevelData>();

        // West-Hälfte (das bisherige Level). Eine große Ebene: mit
        // Durchgang in der Ostwand, Ost-Haus weg (stand vor dem
        // Durchgang), Safe Room + Cyborg-Wache hier.
        ArenaRooms.Room[] westRooms = BuildHalf(root.transform, theme, layout, floorSeed,
            openEast: FloorController.OneBigLevel, openWest: false,
            openNorth: FloorController.OneBigLevel, openSouth: false,
            east: false, skipEastHouse: FloorController.OneBigLevel,
            withSafeRoomAndCyborg: true);
        ArenaRooms.Room[] floorRooms = westRooms;
        GameObject eastRoot = null;
        GameObject northWestRoot = null;
        GameObject northEastRoot = null;

        // Arena-Grenzen aus den Zonen (Zonen haben 1,5 m Abstand
        // zur Wand).
        float minX = westRooms[0].min.x - 1.5f;
        float minZ = westRooms[0].min.y - 1.5f;
        float maxX = westRooms[5].max.x + 1.5f;
        float maxZ = westRooms[5].max.y + 1.5f;

        if (FloorController.OneBigLevel)
        {
            // Map doppelt so groß (Janis, 26.12. 19:41): 2x2
            // Hallen, Arena 120x120 m. Jede Halle lokal gebaut,
            // dann an ihren Platz geschoben. Verbinder + Tor-
            // Plätze unter dem West-Root, damit Janis sie
            // anfassen kann.
            var savedSegs = new System.Collections.Generic.List<DungeonPaths.Segment>(DungeonPaths.Segments);

            eastRoot = new GameObject(RootNameOst);
            Undo.RegisterCreatedObjectUndo(eastRoot, "Dungeon City Ost-Halle bauen");
            ArenaRooms.Room[] eastRooms = BuildHalf(eastRoot.transform, theme, layout, floorSeed + 555,
                openEast: false, openWest: true,
                openNorth: true, openSouth: false,
                east: true, skipEastHouse: false, withSafeRoomAndCyborg: false);
            eastRoot.transform.position = new Vector3(FloorController.HalfWidth, 0f, 0f);
            floorRooms = FloorController.MergeRooms(floorRooms, eastRooms,
                new Vector2(FloorController.HalfWidth, 0f));
            FloorController.MergePathSegments(savedSegs,
                new Vector3(FloorController.HalfWidth, 0f, 0f));
            savedSegs = new System.Collections.Generic.List<DungeonPaths.Segment>(DungeonPaths.Segments);

            northWestRoot = new GameObject(RootNameNordWest);
            Undo.RegisterCreatedObjectUndo(northWestRoot, "Dungeon City Nordwest-Halle bauen");
            ArenaRooms.Room[] northWestRooms = BuildHalf(northWestRoot.transform, theme, layout, floorSeed + 1111,
                openEast: true, openWest: false,
                openNorth: false, openSouth: true,
                east: false, skipEastHouse: true, withSafeRoomAndCyborg: false);
            northWestRoot.transform.position = new Vector3(0f, 0f, FloorController.HalfDepth);
            floorRooms = FloorController.MergeRooms(floorRooms, northWestRooms,
                new Vector2(0f, FloorController.HalfDepth));
            FloorController.MergePathSegments(savedSegs,
                new Vector3(0f, 0f, FloorController.HalfDepth));
            savedSegs = new System.Collections.Generic.List<DungeonPaths.Segment>(DungeonPaths.Segments);

            northEastRoot = new GameObject(RootNameNordOst);
            Undo.RegisterCreatedObjectUndo(northEastRoot, "Dungeon City Nordost-Halle bauen");
            ArenaRooms.Room[] northEastRooms = BuildHalf(northEastRoot.transform, theme, layout, floorSeed + 1666,
                openEast: false, openWest: true,
                openNorth: false, openSouth: true,
                east: true, skipEastHouse: false, withSafeRoomAndCyborg: false);
            northEastRoot.transform.position = new Vector3(FloorController.HalfWidth, 0f, FloorController.HalfDepth);
            floorRooms = FloorController.MergeRooms(floorRooms, northEastRooms,
                new Vector2(FloorController.HalfWidth, FloorController.HalfDepth));
            FloorController.MergePathSegments(savedSegs,
                new Vector3(FloorController.HalfWidth, 0f, FloorController.HalfDepth));

            maxX += FloorController.HalfWidth;
            maxZ += FloorController.HalfDepth;
        }

        // Hoehen-Terrain (Janis, 26.12. 23:00) auch in der
        // gespeicherten Szene: Boden-Hoehen-Mesh + alles aufs
        // Gelaende gehoben, je Halle (Verbinder/Torplaetze
        // haengen unter dem West-Root in Welt-Koordinaten).
        if (LevelPhase.Hills)
        {
            DungeonHeight.Apply(root.transform);
            if (eastRoot != null) DungeonHeight.Apply(eastRoot.transform);
            if (northWestRoot != null) DungeonHeight.Apply(northWestRoot.transform);
            if (northEastRoot != null) DungeonHeight.Apply(northEastRoot.transform);
        }

        // Eine Boden-Textur für beide Hallen (Wiese/Erde/Moos
        // eingemalt, Janis 26.12.) – Wege beider Hallen und der
        // Verbinder stehen jetzt, die Textur wird mit der Szene
        // gespeichert.
        DungeonGroundTexture.Apply(root.transform,
            eastRoot != null ? eastRoot.transform : null,
            northWestRoot != null ? northWestRoot.transform : null,
            northEastRoot != null ? northEastRoot.transform : null, floorSeed);
        // Fluss/See/Bruecken auch im Bearbeiten-Modus (Janis
        // 27.12. 17:01: "fluesse sehe ich keine") - wurde vorher
        // nur im Play gebaut, in der Szene fehlte er komplett.
        // Welt-Koordinaten unter dem West-Root (steht auf 0,0,0).
        DungeonRiver.Build(root.transform);
        if (LevelPhase.Full) DungeonReelTech.WetGround(root.transform);

        // Berg-Kulisse rund ums Level (Janis, 26.12.): Berge
        // außerhalb der Felswand, Level steht in einer Landschaft.
        if (LevelPhase.Nature)
            DungeonTerrain.BuildMountainBackdrop(root.transform, floorSeed);

        // Finaler Weg-Sweep mit Welt-Segmenten + Hoehen-
        // Korrektur (Janis 23:48: nichts auf den Wegen).
        DungeonPaths.ClearPaths(root.transform, true);
        if (eastRoot != null) DungeonPaths.ClearPaths(eastRoot.transform, true);
        if (northWestRoot != null) DungeonPaths.ClearPaths(northWestRoot.transform, true);
        if (northEastRoot != null) DungeonPaths.ClearPaths(northEastRoot.transform, true);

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
        levelData.buildVersion = LevelData.CurrentBuildVersion;

        // Steinwege in die LevelData, damit Play sie aus der Szene
        // wieder eintragen kann (Spawns meiden die Wege auch mit
        // Szenen-Level). Eine große Ebene: Segmente beider Hallen
        // plus Verbinder, alles in Welt-Koordinaten.
        levelData.pathA = new Vector3[DungeonPaths.Segments.Count];
        levelData.pathB = new Vector3[DungeonPaths.Segments.Count];
        levelData.pathW = new float[DungeonPaths.Segments.Count];
        for (int i = 0; i < DungeonPaths.Segments.Count; i++)
        {
            levelData.pathA[i] = DungeonPaths.Segments[i].a;
            levelData.pathB[i] = DungeonPaths.Segments[i].b;
            levelData.pathW[i] = DungeonPaths.Segments[i].width;
        }

        // Pink-Fix (Janis, 26.12.): Pack-Materialien mit Built-in-
        // Shadern (Gridness & Co.) rendern in URP lila – automatisch
        // auf URP umstellen, damit Janis nichts manuell upgraden muss.
        DungeonMaterialFix.FixUnder(root);
        if (eastRoot != null) DungeonMaterialFix.FixUnder(eastRoot);
        if (northWestRoot != null) DungeonMaterialFix.FixUnder(northWestRoot);
        if (northEastRoot != null) DungeonMaterialFix.FixUnder(northEastRoot);
        // Schatten-Einstellungen der Pipeline (Sonne von oben).
        URPNeonSetupPlus.TunePipeline();

        // Alle 4 Hallen sichtbar machen (Janis, 26.12. 21:26:
        // "wieso kann ich nicht alle ebenen sehen auch die die
        // hinter dem tor sind? so kann ich sie ja garnicht
        // bearbeiten"): Wurzeln aktiv, nichts versteckt, Scene-
        // Ansicht als Uebersicht ueber die ganze 120x120-Map.
        RemoveMissingScripts(false);
        ShowAllHalls();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Dungeon City: Level in die Szene gebaut (" + floorRooms.Length + " Zonen, " +
                  root.transform.childCount + " Objekte unter " + RootName +
                  (FloorController.OneBigLevel
                      ? ", alle 4 Hallen: " + RootName + " (Suedwest), " + RootNameOst +
                        " (Suedost), " + RootNameNordWest + ", " + RootNameNordOst +
                        " – Uebersicht ist eingestellt, Strg+S speichert"
                      : "") +
                  "). Jetzt kannst du alles anklicken, verschieben (W), drehen (E), skalieren (R), " +
                  "kopieren (Strg+D) und löschen. Szene speichern nicht vergessen! " +
                  "Play baut immer frisch aus dem Code – eigene Sachen unter Janis_Level bleiben.");
    }


    // Alle Hallen in der Scene-Ansicht zeigen (Janis, 26.12.
    // 21:26): Wurzeln aktiv schalten, Versteckt-Flags weg,
    // Auswahl auf alle Hallen + Janis_Level, Kamera als
    // Uebersicht ueber die Map-Mitte (57,57) mit grosser
    // Sichtweite, damit auch die Hallen hinter den Toren
    // sichtbar und bearbeitbar sind. Janis_Level wird nur
    // gezeigt, nie veraendert.
    [MenuItem("Dungeon City/Alle Hallen zeigen (Übersicht)")]
    public static void ShowAllHalls()
    {
        var roots = new System.Collections.Generic.List<GameObject>();
        foreach (string name in new[] { RootName, RootNameOst,
                                        RootNameNordWest, RootNameNordOst,
                                        JanisRootName })
        {
            var go = GameObject.Find(name);
            if (go == null) continue;
            go.SetActive(true);
            go.hideFlags = HideFlags.None;
            foreach (var child in go.GetComponentsInChildren<Transform>(true))
                child.gameObject.hideFlags = HideFlags.None;
            roots.Add(go);
        }
        if (roots.Count == 0)
        {
            Debug.LogWarning("Dungeon City: Noch kein Level in der Szene. " +
                "Erst \"Dungeon City → Level in Szene bauen\", dann Strg+S.");
            return;
        }
        Selection.objects = roots.ToArray();
        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.pivot = new Vector3(76f, 0f, 95f); // Map-Mitte 160x200
            view.rotation = Quaternion.Euler(55f, 0f, 0f);
            view.size = 95f;
            view.cameraSettings.farClip = 1200f;
            view.cameraSettings.nearClip = 0.1f;
            view.Repaint();
        }
        Debug.Log("Dungeon City: Alle Hallen sichtbar (" + roots.Count +
            " Wurzeln). Bearbeiten: Objekt anklicken, W verschieben, " +
            "E drehen, R skalieren. Eigene Sachen unter Janis_Level " +
            "ziehen, dann Strg+S – das bleibt beim Neubau und im Play.");
    }

    // Eine Level-Hälfte in die Szene bauen: Bodentiles, Außenwände
    // (ggf. mit Durchgang), Biome, Stadt, Pack-Props, Lava.
    // parent steht beim Bau auf (0,0,0) – die Ost-Hälfte wird
    // danach um HalfWidth nach Osten geschoben.
    static ArenaRooms.Room[] BuildHalf(Transform parent, FloorTheme theme, LayoutMode layout, int seed,
        bool openEast, bool openWest, bool openNorth, bool openSouth,
        bool east, bool skipEastHouse, bool withSafeRoomAndCyborg)
    {
        ThemeProfile themeProfile = ThemeProfile.Make(theme);
        themeProfile.Apply();

        var generator = parent.gameObject.AddComponent<DungeonGenerator>();
        generator.contentRoot = parent;
        generator.theme = themeProfile;
        generator.layout = layout;
        generator.Build(seed);

        // Nur Außenwände + Raum-Zonen (keine Trennwände mehr).
        float minX = -generator.tileSize * 0.5f;
        float minZ = -generator.tileSizeZ * 0.5f;
        float maxX = generator.width * generator.tileSize - generator.tileSize * 0.5f;
        float maxZ = generator.height * generator.tileSizeZ - generator.tileSizeZ * 0.5f;
        ArenaRooms.Room[] rooms = ArenaRooms.Build(parent, minX, minZ, maxX, maxZ,
            openEast, openWest, openNorth, openSouth);

        // Phase 1: nur Boden + Wege in der Szene, sonst nichts.
        if (LevelPhase.GroundOnly) return rooms;

        // Returnal biome + city. keepClearPoint hält den alten
        // Bogen-Platz (28, 0, 47) frei – dort steht kein Bogen
        // mehr, der Platz bleibt einfach offen.
        ReturnalBiome.keepClearPoint = CaveLevel.Entrance;
        ReturnalBiome.SkipEastHouse = skipEastHouse;
        // Schöne Welt: West = Stadt, Ost = Wildnis (openWest ist
        // die Ost-Halle mit Durchgang in der Westwand).
        ReturnalBiome.EastHall = east;
        ReturnalBiome.MusterHall = withSafeRoomAndCyborg;
        ReturnalBiome.Build(parent, rooms, seed);
        ReturnalBiome.BuildCity(parent, rooms, seed, east);

        // Echte Deko-Props aus EMBERHOLD und dem Lite-Dungeon-Pack
        // (Tische, Fässer, Truhen ...). Fehlt ein Pack, passiert
        // still gar nichts – der Level bleibt wie bisher. Fackeln
        // und Bäume kommen aus ArenaRooms/ReturnalBiome.
        DungeonAssetProps.PlaceRoomProps(parent, rooms, seed, east, openNorth, openSouth);

        // Felsring statt Mauer (Janis, 26.12.): große Pack-Felsen
        // entlang der Außenwände, Durchgang/Fluss/Fackeln frei.
        DungeonAssetProps.PlaceRockRing(parent, seed, openEast, openWest, openNorth, openSouth);

        // Inferno-Lava im Boss-Bereich. Fehlt ein Pack, passiert
        // still gar nichts.
        DungeonAssetProps.PlaceInfernoBossArea(parent, rooms, seed);

        // Welt-Deko (Markt/Lagerfeuer/Brunnen bzw. Friedhof/Ruinen,
        // Laternen an der Hauptstraße, Flussufer).
        DungeonWorld.BuildHalfDeco(parent, rooms, seed, east, openSouth);

        // Neue Packs (26.12.): Fallen-Truhen (Mimic), Vogelschwarm,
        // echte Veridian-Häuser in der West-Stadt.
        DungeonAssetProps.PlaceMimicTraps(parent, east);
        // Keine Vogelschwaerme mehr (Janis, 27.12. 00:21: fliegende Objekte raus).
        DungeonAssetProps.PlaceVeridianHouses(parent, east);
        DungeonAssetProps.PlaceAlienCacti(parent, east, seed);
        DungeonAssetProps.PlaceNewWorldAssets(parent, east, openSouth, seed);
        DungeonAssetProps.PlaceJanisAssets4(parent, east, openSouth, seed);

        if (withSafeRoomAndCyborg)
        {
            // Cyborg-Wache im Safe Room (Pack-Figur als Referenz).
            DungeonAssetProps.TryPlaceCyborgGuard(parent, new Vector3(27f, 0f, 32f), 56f);

            // Safe room at the centre (floor 1, same as FloorController).
            var special = parent.gameObject.AddComponent<SpecialRooms>();
            special.contentRoot = parent;
            Vector3 center = new Vector3(generator.width * generator.tileSize * 0.5f, 0f,
                                         generator.height * generator.tileSizeZ * 0.5f);
            special.BuildSafeRoom(center + new Vector3(0f, 0f, 4f));
        }
        // Nichts im Weg (Janis 23:39/23:48): Sweep erst am
        // Ende, NACH allen Pack-Platzierungen (Mimic/
        // Veridian/Kakteen/NewWorld/JanisAssets4/SafeRoom) –
        // vorher standen die danach platzierten Sachen
        // wieder auf den Wegen (Editor-Szene).
        if (withSafeRoomAndCyborg) { DungeonMusterHalle.Compose(parent); DungeonReelTech.Apply(parent); }
        DungeonPaths.ClearPaths(parent);
        return rooms;
    }

    const string RootName2 = "DungeonCity_Level2";
    const string EntranceRootName = "DungeonCity_Level2_Entrance";
    const float Level2Depth = 10f; // level 2 floor is 10 m below the top level

    [MenuItem("Dungeon City/Level 2 darunter bauen")]
    public static void BuildLevel2Below()
    {
        // Stillgelegt (eine große Ebene, Janis 26.12.): Die zweite
        // Halle hängt jetzt östlich daneben statt darunter –
        // einfach „Level in Szene bauen". Der Code bleibt stehen;
        // FloorController.OneBigLevel = false holt ihn zurück.
        if (FloorController.OneBigLevel)
        {
            Debug.Log("Dungeon City: Level 2 darunter ist stillgelegt – eine große Ebene. " +
                      "Die zweite Halle wird mit „Level in Szene bauen\" östlich daneben gebaut.");
            return;
        }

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
        float minZ = -generator.tileSizeZ * 0.5f;
        float maxX = generator.width * generator.tileSize - generator.tileSize * 0.5f;
        float maxZ = generator.height * generator.tileSizeZ - generator.tileSizeZ * 0.5f;
        ArenaRooms.Room[] floorRooms = ArenaRooms.Build(root2.transform, minX, minZ, maxX, maxZ);

        ReturnalBiome.keepClearPoint = CaveLevel.Entrance;
        ReturnalBiome.SkipEastHouse = false;
        ReturnalBiome.EastHall = false;
        ReturnalBiome.MusterHall = false;
        ReturnalBiome.Build(root2.transform, floorRooms, floorSeed);
        ReturnalBiome.BuildCity(root2.transform, floorRooms, floorSeed);

        // Dieselben Pack-Props wie oben, damit Level 2 genauso aussieht.
        DungeonAssetProps.PlaceRoomProps(root2.transform, floorRooms, floorSeed);
        DungeonAssetProps.PlaceRockRing(root2.transform, floorSeed, false, false);
        DungeonAssetProps.PlaceInfernoBossArea(root2.transform, floorRooms, floorSeed);
        DungeonAssetProps.TryPlaceCyborgGuard(root2.transform, new Vector3(27f, 0f, 32f), 56f);

        var special = root2.AddComponent<SpecialRooms>();
        special.contentRoot = root2.transform;
        Vector3 center = new Vector3(generator.width * generator.tileSize * 0.5f, 0f,
                                     generator.height * generator.tileSizeZ * 0.5f);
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

        // Boden-Textur wie beim Haupt-Level (West-Hälfte).
        DungeonGroundTexture.Apply(root2.transform, null, null, null, floorSeed);

        // Pink-Fix wie beim Haupt-Level (siehe BuildLevelInScene).
        DungeonMaterialFix.FixUnder(root2);
        DungeonMaterialFix.FixUnder(entranceRoot);
        URPNeonSetupPlus.TunePipeline();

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
        // Alle Level-Roots weg: West, Ost und ein evtl. altes
        // Level 2 unter dem Boden samt Eingangs-Bogen.
        // „Janis_Level" wird hier bewusst NICHT gelöscht.
        bool any = false;
        foreach (string name in new[] { RootName, RootNameOst, RootNameNordWest,
                                        RootNameNordOst, RootName2, EntranceRootName })
        {
            var obj = GameObject.Find(name);
            if (obj != null)
            {
                Undo.DestroyObjectImmediate(obj);
                any = true;
            }
        }
        if (!any)
        {
            Debug.Log("Dungeon City: Kein Level in der Szene.");
            return;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Dungeon City: Level aus der Szene gelöscht. Beim nächsten Play wird wieder frisch generiert.");
    }
}
