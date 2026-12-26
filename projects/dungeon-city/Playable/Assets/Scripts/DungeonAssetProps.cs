using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// DungeonAssetProps: echte Props und Bäume aus den kostenlosen
// Asset-Packs, statt Code-Primitiven.
//
// - EMBERHOLD FREE (LowPolyDungeonFree): Wände/Böden/Props –
//   Fackeln (Wand, lit), Fässer, Kisten, Truhen, Tische, Stühle,
//   Kohlenbecken. URP-tauglich.
// - Lite Dungeon Pack (Gridness): Fackel, Truhe (Unterteil+Deckel),
//   Fass, Tisch, Stuhl, Kessel, Töpfe, Tränke, Regal, Banner.
//   Materialien sind Standard/Built-in – in URP pink. Seit
//   26.12. stellt DungeonMaterialFix sie beim Levelbau automatisch
//   auf URP um, Janis muss nichts mehr manuell upgraden.
// - Idyllic Fantasy Nature (Edenity): echte Bäume (Broadleaf,
//   Willow, Blossom) mit LODs und Collider, dazu Grasbüschel und
//   Blumenwiesen für die echte Wiese auf der Boden-Textur.
//
// Die Packs müssen in Unity importiert sein (Package Manager ->
// My Assets -> Import). Fehlt ein Pack, passiert still gar nichts:
// Jeder Aufruf fällt dann auf die alte Code-Variante oder das
// andere Pack zurück, ohne Compile-Fehler, ohne NullReference und
// ohne Log-Spam.
//
// NICHT drin: Fantasy Forest (TriForge) – nur heruntergeladen,
// nicht importiert.
//
// Neue Packs vom 26.12.2026 (Janis hat sie reingeladen):
// - Mimic prototype (bl4st): prozedurales Bein-Wesen als
//   Fallen-Truhe (DungeonNewAssets.MimicTrap).
// - MonsterMutant 7: echtes animiertes Monster, ersetzt die
//   Code-Ghul-Figur (schwerer Gegner).
// - Birds (Zacxophone, URP): Vogelschwärme über den Hallen.
// - Veridian BuildingBuilder: echte Häuser an der Stadt-Kante.
// - RPGAnimationsPackFREE (DoubleL): Humanoid-Clips auf dem
//   Cyborg-Wächter (Idle + Dialog-Gesten). Held hat kein Rig.
// - ALP GrassFlowersFREE: nur Texturen/Terrain-Demo, keine
//   Prefabs – nicht eingebaut (Wiese ist schon echt).
// Zweite Runde (Janis, 26.12. 16:59 Uhr):
// - Ghoul / AnkleGrabber: neuer schneller Beißer-Gegner.
// - 3D Sci-fi Alien Cactus (URP-Prefabs): leuchtende Alien-
//   Kakteen-Gruppen in beiden Hallen (Ost mehr als West).
// Dritte Runde (Janis, 26.12. 19:55 Uhr, „sortiere aus was wir
// brauchen und wende es an"):
// - Swamper: Sumpf-Monster (Humanoid-Rig) als neuer Gegner-Typ.
// - RTS Sci-Fi Game Assets: Strukturen/Türme/Fahrzeuge als
//   Sci-Fi-Deko in den Ost-Hallen (Plasma-FX/UI ungenutzt).
// - Ultimate Nature Starter (Innerverse): Fichten, Klippen,
//   Pilze, Büsche, Stämme in allen Hallen.
// - Vegetation Part1: Kakteen/Agaven für Crimson, Blumentöpfe
//   und Büsche für die Stadt.
// - Scan Stump Vol.1 (GreenBugGames): echte Baumstümpfe.
// - The Wood Cabin: Holzhütte in der Nordwest-Stadt.
// - TerrainDemoScene_URP: nur Felsen/Konifere als Deko, Demo-
//   Szene/Terrain/Licht ungenutzt. Seine Demo-Skripte brauchten
//   Unity VisualScripting (nicht im Projekt) und blockierten
//   den Compile – Scripts-Ordner liegt im Papierkorb.
// - Yughues Cobble Materials: nur Texturen + .unitypackage-
//   Dateien, nicht importiert – ungenutzt (Boden ist eine
//   eigene Textur, Wege sind Pack-Platten).
public static class DungeonAssetProps
{
    // Pfade der Packs nach dem Import.
    public const string EmberRoot = "Assets/LowPolyDungeonFree/Prefabs/";
    public const string LiteDungeonRoot = "Assets/Gridness Studios/Elementary Dungeon Pack Lite/";
    public const string IdyllicRoot = "Assets/Idyllic Fantasy Nature/Prefabs/";

    // EMBERHOLD (erste Wahl, URP-tauglich).
    public const string EmberTorchWallLitPrefab = EmberRoot + "04_Lighting/SM_LPD_Light_TorchWallLit_01.prefab";
    public const string EmberBrazierLitPrefab   = EmberRoot + "04_Lighting/SM_LPD_Light_BrazierTripodLit_01.prefab";
    public const string EmberBarrelPrefab       = EmberRoot + "05_Containers/SM_LPD_Crate_BarrelUpright_01.prefab";
    public const string EmberCrateMediumPrefab  = EmberRoot + "05_Containers/SM_LPD_Crate_CrateMedium_01.prefab";
    public const string EmberCrateSmallPrefab   = EmberRoot + "05_Containers/SM_LPD_Crate_CrateSmall_01.prefab";
    public const string EmberChestPrefab        = EmberRoot + "05_Containers/SM_LPD_Crate_ChestSmall_01.prefab";
    public const string EmberTablePrefab        = EmberRoot + "06_Furniture/SM_LPD_Furn_TableSmall_01.prefab";
    public const string EmberChairPrefab        = EmberRoot + "06_Furniture/SM_LPD_Furn_ChairPlain_01.prefab";
    public const string EmberCupboardPrefab     = EmberRoot + "06_Furniture/SM_LPD_Furn_CupboardClosed_01.prefab";

    // EMBERHOLD-Bodenplatten für die Steinwege (02_Floors):
    // Flagstone ist die Hauptplatte, Worn/Cracked/Cobble die
    // Abwechslung. PavingBorderCourse ist die Bordsteinkante.
    public const string EmberFloorFlagstonePrefab = EmberRoot + "02_Floors/SM_LPD_Floor_PavingFlagstone_01.prefab";
    public const string EmberFloorWornPrefab      = EmberRoot + "02_Floors/SM_LPD_Floor_PavingFlagstoneWorn_01.prefab";
    public const string EmberFloorCrackedPrefab   = EmberRoot + "02_Floors/SM_LPD_Floor_PavingCracked_01.prefab";
    public const string EmberFloorCobblePrefab    = EmberRoot + "02_Floors/SM_LPD_Floor_PavingCobble_01.prefab";
    public const string EmberFloorBorderPrefab    = EmberRoot + "02_Floors/SM_LPD_Floor_PavingBorderCourse_01.prefab";

    // Pack-Waffen für die Gegner (erste Wahl PurePoly – ein Ordner,
    // klare Namen; zweite Wahl Fantasy Armory). Der Held behält seine
    // Neon-Axt aus dem Code (Key Art); die Gegner bekommen echte
    // Schwerter/Äxte statt des Code-Schwert-Würfels.
    public const string PurePolySwordOneHandedPrefab = "Assets/PurePoly/Free Fantasy RPG Weapons/Prefabs/PP_Theme_11_Sword_One-Handed_003.prefab";
    public const string PurePolySwordTwoHandedPrefab = "Assets/PurePoly/Free Fantasy RPG Weapons/Prefabs/PP_Theme_06_Sword_Two-Handed_001.prefab";
    public const string PurePolyAxeOneHandedPrefab   = "Assets/PurePoly/Free Fantasy RPG Weapons/Prefabs/PP_Theme_11_Axe_One_Handed_002.prefab";
    public const string ArmorySwordPrefab            = "Assets/Daniel Mistage/Stylized Fantasy Armory/Prefabs/Weapons and Shields/Swords/Sword.001.prefab";
    public const string ArmoryBroadswordPrefab       = "Assets/Daniel Mistage/Stylized Fantasy Armory/Prefabs/Weapons and Shields/Broadswords/Broadsword.001.prefab";
    public const string ArmoryAxePrefab              = "Assets/Daniel Mistage/Stylized Fantasy Armory/Prefabs/Weapons and Shields/Axes/Axe.001.prefab";

    // Cyborg-Pawn: eine echte geriggte Roboter-Figur mit Animator +
    // Controller (keine eigenen Skripte, keine Collider im Prefab).
    // Steht als Wächter/Figur-Referenz im Safe Room – noch kein
    // Gegner-Ersatz (siehe TASKS.md).
    public const string CyborgPawnPrefab = "Assets/Cyborg-Pawn/Prefabs/Cyborg-Pawn.prefab";

    // Inferno World (Lava-Welt): kein Lava-Prefab, nur ein Lava-
    // Material (Unity-6-Shadergraph – in 2022.3 evtl. pink, dann
    // greift die prozedurale Lava) plus Lavastein-Felsen und ein
    // Kohlenbecken als Deko um die Lava-Tümpel.
    public const string InfernoLavaMat       = "Assets/ithappy/Inferno_World_Free/Materials/Lava.mat";
    public const string InfernoCrag1Prefab   = "Assets/ithappy/Inferno_World_Free/Prefabs/Rocks/Crag_001.prefab";
    public const string InfernoCrag3Prefab   = "Assets/ithappy/Inferno_World_Free/Prefabs/Rocks/Crag_003.prefab";
    public const string InfernoBrazierPrefab = "Assets/ithappy/Inferno_World_Free/Prefabs/Props/Brazier_002.prefab";

    // Lite Dungeon Pack (Gridness, zweite Wahl / nur hier vorhanden).
    public const string TorchPrefab       = LiteDungeonRoot + "Prefabs/Torch.001.prefab";
    public const string ChestBottomPrefab = LiteDungeonRoot + "Prefabs/SquareChest_Bottom.prefab";
    public const string ChestTopPrefab    = LiteDungeonRoot + "Prefabs/SquareChest_Top.prefab";
    public const string BarrelPrefab      = LiteDungeonRoot + "Prefabs/Barrel_C.prefab";
    public const string TablePrefab       = LiteDungeonRoot + "Prefabs/Table.003.prefab";
    public const string ChairPrefab       = LiteDungeonRoot + "Prefabs/Chair_Small.001.prefab";
    public const string CauldronPrefab    = LiteDungeonRoot + "Prefabs/Cauldron.prefab";
    public const string PotPrefab         = LiteDungeonRoot + "Prefabs/Pot.prefab";
    public const string PotionRedPrefab   = LiteDungeonRoot + "Prefabs/Potion_Red.prefab";
    public const string PotionBluePrefab  = LiteDungeonRoot + "Prefabs/Potion_Blue.prefab";
    public const string ShelfPrefab       = LiteDungeonRoot + "Prefabs/Shelf_Framed.prefab";
    public const string FlagPrefab        = LiteDungeonRoot + "Prefabs/Flag.004.prefab";

    // Lite Dungeon Pack: flache Bodenplatte als zweite Wahl für die
    // Steinwege (wenn EMBERHOLD fehlt).
    public const string LiteFloorFlatPrefab = LiteDungeonRoot + "Prefabs/Floor_Flat.prefab";

    // Idyllic-Bäume, nur grün: Der lilafarbene Broadleaf-Baum
    // (seltener Alien-Akzent) ist raus – Janis will kein Lila mehr.
    // Alle mit LODs und Stamm-Collider, ca. 7 m hoch.
    public static readonly string[] TreePrefabs =
    {
        IdyllicRoot + "BroadleafTree_01_Green.prefab",
        IdyllicRoot + "BroadleafTree_02_Green.prefab",
        IdyllicRoot + "BroadleafTree_03_Green.prefab",
        IdyllicRoot + "BroadleafTree_04_Green.prefab",
        IdyllicRoot + "BroadleafTree_05_Green.prefab",
        IdyllicRoot + "WillowTree_01_Green.prefab",
    };

    // Idyllic-Grasbüschel und Blumenwiesen (echte Wiese, Janis
    // 26.12.) – stehen als 3D-Deko auf der eingemalten Wiese der
    // Boden-Textur. Blumen nur gedeckte Farben, kein Pink/Lila.
    public static readonly string[] GrassPrefabs =
    {
        IdyllicRoot + "Grass_01.prefab",
        IdyllicRoot + "Grass_02.prefab",
        IdyllicRoot + "Grass_03.prefab",
    };
    public static readonly string[] FlowerMeadowPrefabs =
    {
        IdyllicRoot + "FlowerMeadow_White.prefab",
        IdyllicRoot + "FlowerMeadow_Blue.prefab",
        IdyllicRoot + "FlowerMeadow_Orange.prefab",
        IdyllicRoot + "FlowerMeadow_RedOrange.prefab",
    };

    // Idyllic-Felsen für den Felsring statt Mauer + Felsgruppen
    // im Level (Janis, 26.12.: „dass nicht eine Mauer eine Wand
    // ist, sondern dass Felsen da sind").
    public static readonly string[] RockBigPrefabs =
    {
        IdyllicRoot + "Rock_Big_01.prefab",
        IdyllicRoot + "Rock_Big_02.prefab",
        IdyllicRoot + "Rock_Big_03.prefab",
        IdyllicRoot + "Rock_Medium_01.prefab",
        IdyllicRoot + "Rock_Medium_02.prefab",
        IdyllicRoot + "Rock_Medium_03.prefab",
    };
    public static readonly string[] RockSmallPrefabs =
    {
        IdyllicRoot + "Rock_Small_01.prefab",
        IdyllicRoot + "Rock_Small_02.prefab",
        IdyllicRoot + "Rock_Small_03.prefab",
        IdyllicRoot + "Rock_Medium_01.prefab",
    };

    // Höhe, auf der der Gridness-Truhen-Deckel über dem Unterteil
    // sitzt (Unterteil + Deckel = eine Truhe). Falls der Deckel in
    // der Szene schwebt oder versinkt, hier anpassen.
    public const float ChestLidHeight = 0.58f;

    // Neue Packs vom 26.12.2026 (siehe Kopfkommentar).
    public const string MimicPrefab = "Assets/Mimic/Prefabs/Mimic.prefab";
    public const string GhoulPrefab = "Assets/Ghoul/Assets/Prefabs/AnkleGrabber.prefab";
    // Alien-Kakteen, nur die URP-Varianten (HDRP/Built-in bleiben
    // ungenutzt liegen, nichts wird gelöscht).
    public static readonly string[] AlienCactusPrefabs =
    {
        "Assets/3D_Sci-fi_Alien_cactus_01/URP/Prefabs_URP/pcactus_L2_01_URP.prefab",
        "Assets/3D_Sci-fi_Alien_cactus_01/URP/Prefabs_URP/pcactus_L2_02_URP.prefab",
        "Assets/3D_Sci-fi_Alien_cactus_01/URP/Prefabs_URP/pcactus_L2_03_URP.prefab",
        "Assets/3D_Sci-fi_Alien_cactus_01/URP/Prefabs_URP/pcactus_L2_04_URP.prefab",
    };
    // Dritte Asset-Runde (26.12. 19:55 Uhr).
    public const string SwamperPrefab = "Assets/Swamper/Prefab/SK_SWAMPER Variant.prefab";
    public const string SwamperFbx = "Assets/Swamper/Base_mesh/SK_SWAMPER.fbx";
    public const string RtsStructure1 = "Assets/RTS_Scifi_game_assets/Models/Structures/Structure_v1/Structure_v1.prefab";
    public const string RtsStructure2 = "Assets/RTS_Scifi_game_assets/Models/Structures/Structure_v2/Structure_v2.prefab";
    public const string RtsStructure3 = "Assets/RTS_Scifi_game_assets/Models/Structures/Structure_v3/Structure_v3_1.prefab";
    public const string RtsTurret = "Assets/RTS_Scifi_game_assets/Models/Turrets/Turret_v1.prefab";
    public const string RtsLaserTower = "Assets/RTS_Scifi_game_assets/Models/Vehicle/Vehicle_v1/Laser_tower_v1.prefab";
    public const string RtsVehicle1 = "Assets/RTS_Scifi_game_assets/Models/Vehicle/Vehicle_v1/Vehicle_v1.prefab";
    public const string RtsVehicle3 = "Assets/RTS_Scifi_game_assets/Models/Vehicle/Vehicle_v3/Vehicle_v3.prefab";
    public const string NatureRoot = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";
    public const string WoodCabinPrefab = "Assets/the_wood_cabin/Prefabs/THE_WOOD_CABIN_01.prefab";
    public const string MutantPrefab = "Assets/MonsterMutant 7/Prefab/Base mesh MonsterMutant7 skin1.prefab";
    public const string BirdsPrefab = "Assets/Zacxophone/Birds/URP/Prefabs/05BirdsPrefab.prefab";
    public static readonly string[] VeridianHousePrefabs =
    {
        "Assets/Veridian/BuildingBuilder/Demo/Assets/Prefabs/2Story_CleanStone_Shingles.prefab",
        "Assets/Veridian/BuildingBuilder/Demo/Assets/Prefabs/2Story_WoodSiding_Shingles.prefab",
        "Assets/Veridian/BuildingBuilder/Demo/Assets/Prefabs/1Story_CleanStone_Shingles.prefab",
    };
    // DoubleL Humanoid-Clips (FBX, AnimationType Humanoid).
    public const string DoubleLIdleFbx =
        "Assets/DoubleL/FBX Unity/One Hand Up/Movement/Idle/Idle/1Hand_Up_Stand_Idle_A_2.fbx";
    public static readonly string[] DoubleLDialogueFbx =
    {
        "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_1.fbx",
        "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_2.fbx",
        "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_3.fbx",
        "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_4.fbx",
        "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_5.fbx",
    };

#if UNITY_EDITOR
    // Lädt ein Pack-Prefab. Gibt null zurück, wenn das Pack nicht
    // importiert ist – der Aufrufer nimmt dann den Code-Weg oder
    // das andere Pack.
    static GameObject LoadPrefab(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // Erster vorhandener Pfad aus der Liste, sonst null.
    static string FirstAvailable(params string[] paths)
    {
        foreach (string p in paths)
            if (LoadPrefab(p) != null) return p;
        return null;
    }

    // Instanziert ein Pack-Prefab als Kind von parent (mit Prefab-
    // Verbindung, damit Janis es in der Szene weiter bearbeiten kann).
    // Gibt null zurück, wenn das Pack fehlt.
    public static GameObject InstantiateProp(Transform parent, string path, Vector3 pos, float rotY = 0f, float scale = 1f)
    {
        var prefab = LoadPrefab(path);
        if (prefab == null) return null;
        var instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (instance == null) instance = Object.Instantiate(prefab, parent);
        instance.transform.localPosition = pos;
        instance.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        if (Mathf.Abs(scale - 1f) > 0.001f) instance.transform.localScale = Vector3.one * scale;
        instance.name = prefab.name;
        return instance;
    }

    // Echter Baum aus Idyllic Fantasy Nature. Gibt true zurück, wenn
    // der Baum gesetzt wurde, sonst false (Fallback: Code-Baum in
    // ReturnalBiome.Tree).
    public static bool TryPlaceTree(Transform parent, Vector3 pos, System.Random rng)
    {
        string path = TreePrefabs[rng.Next(TreePrefabs.Length)];
        // Kleiner als vorher (0,70–1,00 statt 0,85–1,25): Die 7-m-Kronen
        // der Pack-Bäume verdecken von der Top-Down-Kamera sonst die
        // Gegner auf dem Boden – Janis sah nach dem Asset-Umbau keine
        // Gegner mehr, obwohl sie gespawnt sind.
        float s = 0.7f + (float)rng.NextDouble() * 0.3f; // 0.70 – 1.00
        var tree = InstantiateProp(parent, path, pos, (float)rng.NextDouble() * 360f, s);
        if (tree == null) return false;
        tree.name = "PackTree";
        // Baum wiegt sich leicht im Wind (Animationen, 20:10).
        // Amplitude winzig – Krone bewegt sich, Stamm bleibt.
        // Moos am Baumstamm (Janis, 27.12. 00:11).
        float mossYaw = (float)rng.NextDouble() * 360f;
        Vector3 mossDir = Quaternion.Euler(0f, mossYaw, 0f)
            * Vector3.forward;
        DungeonMoss.Patch(parent,
            pos + mossDir * 0.30f + new Vector3(0f, 0.75f, 0f),
            mossDir, 0.85f, 1.5f, rng);
        var treeSway = tree.AddComponent<WindSway>();
        treeSway.amplitude = 0.7f;
        treeSway.phase = pos.x * 1.1f + pos.z * 0.7f;
        // Blätter dunkles Dungeon-Grün (Janis, 26.12.: „Bäume sind
        // immer noch grün" – zu hell). Blatt-Materialien (Shadergraph
        // mit _TopColor/_BottomColor) werden geklont und dunkler/
        // satter gestellt, damit es in der Szene gespeichert bleibt;
        // Stamm-Materialien (ohne _TopColor) bleiben braun wie sie sind.
        foreach (var r in tree.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].HasProperty("_TopColor")) continue;
                var clone = new Material(mats[i]);
                // Klar grün lesbar (Janis, 26.12.: „Bäume, dass
                // die endlich wieder grün sind") – dunkles
                // Dungeon-Grün, aber nicht fast schwarz, nicht
                // gelb, nicht giftgrün.
                clone.SetColor("_TopColor", new Color(0.018f, 0.115f, 0.040f));
                if (clone.HasProperty("_BottomColor"))
                    clone.SetColor("_BottomColor", new Color(0.012f, 0.070f, 0.028f));
                // Falls der Shader zusätzlich _Color/_BaseColor
                // multipliziert: Weiß dort würde die Blätter
                // aufhellen/auswaschen – auf Grün setzen.
                if (clone.HasProperty("_Color"))
                    clone.SetColor("_Color", new Color(0.70f, 1.00f, 0.70f));
                if (clone.HasProperty("_BaseColor"))
                    clone.SetColor("_BaseColor", new Color(0.70f, 1.00f, 0.70f));
                mats[i] = clone;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
        return true;
    }

    // Echter Grasbüschel aus Idyllic Fantasy Nature. Kein
    // Collider (Wiese ist begehbar), keine Schatten (Performance,
    // keine dunklen Kleckse von oben). False = Pack fehlt,
    // Code-Grashalme in ReturnalBiome tragen die Wiese allein.
    public static bool TryPlaceGrassClump(Transform parent, Vector3 pos,
                                          System.Random rng, float scale = 1f)
    {
        string path = GrassPrefabs[rng.Next(GrassPrefabs.Length)];
        var grass = InstantiateProp(parent, path, pos,
            (float)rng.NextDouble() * 360f, scale);
        if (grass == null) return false;
        grass.name = "PackGrass";
        DestroyColliders(grass);
        foreach (var r in grass.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return true;
    }

    // Blumenwiesen-Stück aus Idyllic (vereinzelt, vor allem West).
    public static bool TryPlaceFlowerMeadow(Transform parent, Vector3 pos,
                                            System.Random rng, float scale = 1f)
    {
        string path = FlowerMeadowPrefabs[rng.Next(FlowerMeadowPrefabs.Length)];
        var flowers = InstantiateProp(parent, path, pos,
            (float)rng.NextDouble() * 360f, scale);
        if (flowers == null) return false;
        flowers.name = "PackFlowerMeadow";
        DestroyColliders(flowers);
        foreach (var r in flowers.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return true;
    }

    // Echte Fackel an einer Tür. Erste Wahl: EMBERHOLD-Wandfackel
    // (hängt an der Wand, Flamme bei ca. 2,3 m). Zweite Wahl:
    // Gridness-Standfackel auf dem Boden neben der Tür. wallNormal
    // zeigt von der Wand in den Raum. Gibt true zurück, wenn die
    // Fackel gesetzt wurde, sonst false (Fallback: primitive
    // Glut-Kugel in ArenaRooms.Torch).
    public static bool TryPlaceTorch(Transform parent, Vector3 pos, Vector3 wallNormal)
    {
        // EMBERHOLD-Wandfackel: an der Wand, Flamme nach oben.
        var torch = InstantiateProp(parent, EmberTorchWallLitPrefab,
            pos + wallNormal * 0.55f + new Vector3(0f, 1.6f, 0f), 0f, 1f);
        if (torch != null)
        {
            torch.name = "PackTorch";
            // Die Flamme sitzt an der Vorderseite (+z) der Fackel.
            torch.transform.localRotation = Quaternion.LookRotation(wallNormal, Vector3.up);
            return true;
        }
        // Gridness-Standfackel: auf dem Boden neben der Tür.
        torch = InstantiateProp(parent, TorchPrefab, pos + wallNormal * 0.7f, 0f, 1f);
        if (torch == null) return false;
        torch.name = "PackTorch";
        torch.transform.localRotation = Quaternion.LookRotation(wallNormal, Vector3.up);
        return true;
    }

    // Bounds eines Objekts (alle Renderer) im lokalen Raum von space.
    // Robust auch, wenn space beim Bau nicht auf (0,0,0) steht (Level 2
    // wird erst nach dem Bau 10 m nach unten geschoben).
    static Bounds LocalBounds(Transform space, GameObject obj)
    {
        var bounds = new Bounds();
        bool first = true;
        foreach (var r in obj.GetComponentsInChildren<Renderer>())
        {
            if (r == null || !r.enabled) continue;
            Bounds wb = r.bounds;
            Vector3 c = wb.center, e = wb.extents;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 p = space.InverseTransformPoint(c + new Vector3(e.x * x, e.y * y, e.z * z));
                        if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                        else bounds.Encapsulate(p);
                    }
        }
        return bounds;
    }

    // Alle Collider einer Pack-Instanz weg: Pack-Modelle haben oft
    // MeshCollider – auf dem Weg würden sie den Pfadfinder-Grid
    // blockieren, in der Hand den Gegner. (Die Pack-Bäume/Props
    // behalten ihre Collider bewusst – nur Wege und Waffen nicht.)
    static void DestroyColliders(GameObject obj)
    {
        foreach (var c in obj.GetComponentsInChildren<Collider>())
            DungeonCityVisuals.DestroyObject(c);
    }

    // Ein Weg-Segment aus Pack-Bodenplatten: EMBERHOLD-Flagstone
    // (mit Worn/Cracked/Cobble als Abwechslung), Bordsteine aus dem
    // PavingBorderCourse. Zweite Wahl für die Platten: Gridness
    // Floor_Flat. Die Platten werden ausgemessen (Fussabdruck bei
    // Skalierung 1) und so skaliert, dass sie exakt 2,4 m breit
    // liegen – egal, wie gross das Pack-Modell wirklich ist.
    // Gibt false zurück, wenn kein Pack da ist oder etwas schiefgeht –
    // dann baut DungeonPaths den Plane-Streifen (Fallback).

    // Texturen vervielfaeltigen (Janis, 26.12. 21:25: "du hast
    // einzelne texturen nur einmal verwendet. vervielfaeltige sie
    // und bau sie ein wo sie passen"): Die 13 Yughues-Kopfstein-
    // pflaster-Materialien (M_YFCM_01..13, Diffuse+Normal+Spec)
    // lagen ungenutzt im Projekt. CobbleMaterial liefert je Seed
    // eine andere Variante als Klon mit Tiling/Tint – Wege,
    // Plaetze, Hausplatten und Sockel sehen dadurch abwechs-
    // lungsreich aus statt ueberall gleich. Nur Editor (Asset-
    // Database), im Player-Build null -> Aufrufer faellt auf die
    // bisherige Textur zurueck. Original-Assets unveraendert.
    public static Material CobbleMaterial(int seed, Vector2 tiling, Color tint)
    {
#if UNITY_EDITOR
        try
        {
            int idx = 1 + Mathf.Abs(seed) % 13;
            string path = "Assets/YughuesFreeCobbleMaterials/Materials/M_YFCM_"
                + idx.ToString("00") + ".mat";
            var src = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (src == null) return null;
            var clone = new Material(src);
            clone.name = src.name + " (DungeonCity)";
            clone.mainTextureScale = tiling;
            if (clone.HasProperty("_BaseColor")) clone.SetColor("_BaseColor", tint);
            if (clone.HasProperty("_Color")) clone.SetColor("_Color", tint);
            return clone;
        }
        catch { return null; }
#else
        return null;
#endif
    }

    public static bool TryBuildPath(Transform parent, Vector3 a, Vector3 b, Vector3 mid, Quaternion rot, Vector3 dir, Vector3 perp, float len, float width, Material curbMat)
    {
        try
        {
            string tilePath = FirstAvailable(EmberFloorFlagstonePrefab, LiteFloorFlatPrefab);
            if (tilePath == null) return false;
            bool ember = tilePath == EmberFloorFlagstonePrefab;

            // Probe-Kachel messen (Fussabdruck), dann als erste Kachel
            // wiederverwenden. Lange Seite läuft entlang des Weges.
            var first = InstantiateProp(parent, tilePath, parent.InverseTransformPoint(new Vector3(mid.x, 0f, mid.z)), 0f, 1f);
            if (first == null) return false;
            first.transform.localRotation = rot;
            DestroyColliders(first);
            Bounds lb = LocalBounds(parent, first);
            if (lb.size.x <= 0.01f || lb.size.z <= 0.01f) { Object.Destroy(first); return false; }
            float across = lb.size.x, along = lb.size.z;
            Quaternion tileRot = rot;
            if (across > along)
            {
                tileRot = rot * Quaternion.Euler(0f, 90f, 0f);
                float t = across; across = along; along = t;
            }
            float u = width / across;
            float tileLen = along * u;
            float tileY = 0.02f - lb.min.y * u;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / tileLen));
            float spacing = len / n;
            Vector3 la = parent.InverseTransformPoint(a);
            Vector3 lb2 = parent.InverseTransformPoint(b);
            Vector3 ldir = lb2 - la; ldir.y = 0f; ldir.Normalize();

            // Deterministische Abwechslung: meist Flagstone, manchmal
            // Worn/Cracked/Cobble (nur EMBERHOLD, gleiche Plattengrösse).
            int segSeed = (int)(a.x * 131f + a.z * 17f + b.x * 7f + b.z * 3f);
            var rng = new System.Random(segSeed);

            first.name = "PackPathTile";
            first.transform.localRotation = tileRot;
            first.transform.localScale = Vector3.one * u;
            first.transform.localPosition = la + ldir * spacing * 0.5f + new Vector3(0f, tileY, 0f);
            for (int i = 1; i < n; i++)
            {
                string variant = tilePath;
                if (ember)
                {
                    double r = rng.NextDouble();
                    if (r < 0.15) variant = EmberFloorWornPrefab;
                    else if (r < 0.25) variant = EmberFloorCrackedPrefab;
                    else if (r < 0.35) variant = EmberFloorCobblePrefab;
                }
                var tile = InstantiateProp(parent, variant, Vector3.zero, 0f, 1f);
                if (tile == null) tile = InstantiateProp(parent, tilePath, Vector3.zero, 0f, 1f);
                if (tile == null) continue;
                tile.name = "PackPathTile";
                tile.transform.localRotation = tileRot;
                tile.transform.localScale = Vector3.one * u;
                tile.transform.localPosition = la + ldir * spacing * (i + 0.5f) + new Vector3(0f, tileY, 0f);
                DestroyColliders(tile);
            }

            // Bordsteine: EMBERHOLD-BorderCourse, sonst Code-Kisten.
            if (!TryBuildPathCurbs(parent, a, b, mid, rot, dir, perp, len, width))
                DungeonPaths.BuildCodeCurbs(parent, mid, rot, perp, len, width, curbMat);
            return true;
        }
        catch
        {
            // Still zurückfallen: Der Aufrufer baut dann den
            // Plane-Streifen. Kein Fehler, kein Log-Spam.
            return false;
        }
    }

    // Bordsteine aus dem EMBERHOLD-PavingBorderCourse, wie die Platten
    // ausgemessen und auf 0,25 m Breite skaliert. Gibt false zurück,
    // wenn das Prefab fehlt – dann Code-Bordsteine (Aufrufer).
    static bool TryBuildPathCurbs(Transform parent, Vector3 a, Vector3 b, Vector3 mid, Quaternion rot, Vector3 dir, Vector3 perp, float len, float width)
    {
        try
        {
            string curbPath = FirstAvailable(EmberFloorBorderPrefab);
            if (curbPath == null) return false;
            var probe = InstantiateProp(parent, curbPath, parent.InverseTransformPoint(new Vector3(mid.x, 0f, mid.z)), 0f, 1f);
            if (probe == null) return false;
            probe.transform.localRotation = rot;
            DestroyColliders(probe);
            Bounds lb = LocalBounds(parent, probe);
            if (lb.size.x <= 0.01f || lb.size.z <= 0.01f) { Object.Destroy(probe); return false; }
            float across = lb.size.x, along = lb.size.z;
            Quaternion curbRot = rot;
            if (across > along)
            {
                curbRot = rot * Quaternion.Euler(0f, 90f, 0f);
                float t = across; across = along; along = t;
            }
            float u = 0.25f / across;
            float curbLen = along * u;
            float curbY = 0.01f - lb.min.y * u;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / curbLen));
            float spacing = len / n;
            Vector3 la = parent.InverseTransformPoint(a);
            Vector3 lb2 = parent.InverseTransformPoint(b);
            Vector3 ldir = lb2 - la; ldir.y = 0f; ldir.Normalize();
            Vector3 lperp = new Vector3(ldir.z, 0f, -ldir.x);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 edge = lperp * (side * (width * 0.5f + 0.125f));
                for (int i = 0; i < n; i++)
                {
                    GameObject piece;
                    if (side == -1 && i == 0) piece = probe;
                    else
                    {
                        piece = InstantiateProp(parent, curbPath, Vector3.zero, 0f, 1f);
                        if (piece == null) continue;
                        DestroyColliders(piece);
                    }
                    piece.name = "PackPathCurb";
                    piece.transform.localRotation = curbRot;
                    piece.transform.localScale = Vector3.one * u;
                    piece.transform.localPosition = la + ldir * spacing * (i + 0.5f) + edge + new Vector3(0f, curbY, 0f);
                }
            }
            return true;
        }
        catch { return false; }
    }

    // Pack-Waffe (PurePoly/Armory) in die rechte Hand einer
    // HumanoidBuilder-Figur statt des Code-Schwert-Würfels. Misst das
    // Pack-Modell aus (längste Achse = Klinge), dreht die Klinge nach
    // vorne (+Z, wie das Code-Schwert) und skaliert sie auf die
    // Code-Schwert-Länge (0,85 × s). Der Griff sitzt an der Hand.
    // Gibt false zurück, wenn kein Pack da ist oder etwas schiefgeht –
    // dann baut HumanoidBuilder das Code-Schwert wie bisher.
    public static bool TryAttachPackWeapon(GameObject handPivot, float s)
    {
        if (handPivot == null) return false;
        try
        {
            string path = FirstAvailable(
                PurePolySwordOneHandedPrefab,
                ArmorySwordPrefab,
                PurePolySwordTwoHandedPrefab,
                ArmoryBroadswordPrefab,
                PurePolyAxeOneHandedPrefab,
                ArmoryAxePrefab);
            if (path == null) return false;
            var prefab = LoadPrefab(path);
            if (prefab == null) return false;
            var weapon = PrefabUtility.InstantiatePrefab(prefab, handPivot.transform) as GameObject;
            if (weapon == null) weapon = Object.Instantiate(prefab, handPivot.transform);
            weapon.name = "PackWeapon";
            DestroyColliders(weapon);

            // Messen: alle Renderer im lokalen Raum des Hand-Pivots.
            Bounds lb = LocalBounds(handPivot.transform, weapon);
            if (lb.size.x <= 0.01f && lb.size.y <= 0.01f && lb.size.z <= 0.01f)
            {
                Object.Destroy(weapon);
                return false;
            }
            // Längste Achse finden und nach +Z (vorne) drehen.
            float sx = lb.size.x, sy = lb.size.y, sz = lb.size.z;
            Quaternion rot = Quaternion.identity;
            float longest = sz;
            if (sx >= sy && sx >= sz) { rot = Quaternion.Euler(0f, -90f, 0f); longest = sx; }
            else if (sy >= sx && sy >= sz) { rot = Quaternion.Euler(90f, 0f, 0f); longest = sy; }
            weapon.transform.localRotation = rot;

            // Skalieren: längste Achse = Code-Schwert-Länge (0,85 × s).
            float targetLen = 0.85f * s;
            float u = longest > 0.01f ? targetLen / longest : 1f;
            weapon.transform.localScale = Vector3.one * u;

            // Neu messen (nach Drehung/Skalierung) und so setzen, dass
            // die Klinge nach vorne zeigt und das Griff-Ende (das Ende
            // näher am Hand-Pivot) an der Hand sitzt.
            Bounds lb2 = LocalBounds(handPivot.transform, weapon);
            Vector3 hand = new Vector3(0f, -0.62f * s, 0.1f * s);
            float zNear = Mathf.Abs(lb2.min.z) <= Mathf.Abs(lb2.max.z) ? lb2.min.z : lb2.max.z;
            float zGrip = hand.z - 0.1f * s;
            weapon.transform.localPosition = new Vector3(
                hand.x - lb2.center.x,
                hand.y - lb2.center.y,
                zGrip - zNear);
            // Pink-Fix: PurePoly-/Armory-Materialien sind teils
            // Standard/Built-in und wären in URP lila.
            DungeonMaterialFix.FixUnder(weapon);
            return true;
        }
        catch { return false; }
    }

    // Cyborg-Pawn als Wächter/Figur-Referenz im Safe Room (neben dem
    // Questgeber): eine echte geriggte Figur mit Animator im Spiel.
    // Noch kein Gegner – erst muss Janis in Play sehen, ob die Figur
    // gut aussieht und sich bewegt (siehe TASKS.md). Misst die Figur
    // aus und skaliert sie auf 1,9 m. Gibt false zurück, wenn das
    // Pack fehlt oder der Punkt auf einem Weg liegt.
    public static bool TryPlaceCyborgGuard(Transform parent, Vector3 pos, float rotY)
    {
        if (parent == null) return false;
        if (DungeonPaths.IsOnPath(pos, 0.45f)) return false;
        try
        {
            var prefab = LoadPrefab(CyborgPawnPrefab);
            if (prefab == null) return false;
            var guard = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (guard == null) guard = Object.Instantiate(prefab, parent);
            guard.name = "PackCyborgGuard";
            guard.transform.localPosition = parent.InverseTransformPoint(pos);
            guard.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            // Auf 1,9 m skalieren (gemessene Höhe, egal wie gross das
            // Pack-Modell wirklich ist), Füsse auf den Boden.
            Bounds lb = LocalBounds(parent, guard);
            float u = 1f;
            if (lb.size.y > 0.1f)
            {
                u = 1.9f / lb.size.y;
                guard.transform.localScale = Vector3.one * u;
                Bounds lb2 = LocalBounds(parent, guard);
                Vector3 lp = guard.transform.localPosition;
                lp.y = -lb2.min.y;
                guard.transform.localPosition = lp;
            }
            // Solider Körper, damit man nicht durch ihn durchläuft
            // (der Pfadfinder-Grid baut sich danach neu und weicht aus).
            var cap = guard.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.95f / u, 0f);
            cap.height = 1.9f / u;
            cap.radius = 0.4f / u;
            // RPG-Animationen (DoubleL) auf den Wächter: Idle +
            // Dialog-Gesten statt Pack-Demo-Schleife.
            AttachCyborgRpgAnimations(guard);
            return true;
        }
        catch { return false; }
    }

    // Held als echtes 3D-Modell (Janis, 26.12. 22:49): Cyborg-
    // Pawn statt Code-Kugeln, DoubleL Idle/Walk/Run/Attack,
    // dazu Trailer-Design: Cyan-Visier am Kopf, Mantel-
    // Schuerze hinten, Neon-Axt in der rechten Hand, Energie-
    // Ring links, Boden-Glow-Ring. false = Code-Held-Fallback.
    public static bool TryBuildHeroModel(Transform parent, float height,
                                         Color accent, Color visor)
    {
        try
        {
            var prefab = LoadPrefab(CyborgPawnPrefab);
            if (prefab == null) return false;
            var hero = PrefabUtility.InstantiatePrefab(prefab, parent)
                as GameObject;
            if (hero == null) hero = Object.Instantiate(prefab, parent);
            hero.name = "PackHeroModel";
            hero.transform.localPosition = Vector3.zero;
            hero.transform.localRotation = Quaternion.identity;
            Bounds lb = LocalBounds(parent, hero);
            if (lb.size.y > 0.1f)
            {
                float u = height / lb.size.y;
                hero.transform.localScale = Vector3.one * u;
                Bounds lb2 = LocalBounds(parent, hero);
                Vector3 lp = hero.transform.localPosition;
                lp.y = -lb2.min.y;
                lp.x = -(lb2.center.x - parent.position.x);
                lp.z = -(lb2.center.z - parent.position.z);
                hero.transform.localPosition = lp;
            }
            DestroyColliders(hero);
            DungeonMaterialFix.FixUnder(hero);
            // Bones fuer Anbauteile finden (UE-Namen).
            Transform head = null, handR = null, handL = null,
                      pelvis = null;
            foreach (var t in hero.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n == "head") head = t;
                else if (n.Contains("hand_r") || n == "handr") handR = t;
                else if (n.Contains("hand_l") || n == "handl") handL = t;
                else if (n == "pelvis") pelvis = t;
            }
            float s = height / 1.8f;
            Material visorGlow = DungeonCityVisuals.CreateMaterial(visor, true);
            Material pinkGlow = DungeonCityVisuals.CreateMaterial(accent, true);
            if (head != null)
            {
                var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
                band.name = "HeroVisor";
                band.transform.SetParent(head, false);
                band.transform.localPosition = new Vector3(0f, 0.02f, 0.10f);
                band.transform.localScale = new Vector3(0.24f, 0.055f, 0.10f);
                DungeonCityVisuals.DestroyObject(band.GetComponent<Collider>());
                if (visorGlow != null)
                    band.GetComponent<Renderer>().material = visorGlow;
            }
            if (pelvis != null)
            {
                var coat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                coat.name = "HeroCoatBack";
                coat.transform.SetParent(pelvis, false);
                coat.transform.localPosition = new Vector3(0f, -0.38f, -0.20f);
                coat.transform.localScale = new Vector3(0.52f, 0.85f, 0.06f);
                coat.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                DungeonCityVisuals.DestroyObject(coat.GetComponent<Collider>());
                coat.GetComponent<Renderer>().material =
                    DungeonCityVisuals.CreateMaterial(
                        new Color(0.09f, 0.07f, 0.07f), false);
            }
            if (handR != null)
            {
                var axePivot = new GameObject("HeroAxe");
                axePivot.transform.SetParent(handR, false);
                axePivot.transform.localPosition = Vector3.zero;
                axePivot.transform.localRotation =
                    Quaternion.Euler(90f, 0f, 0f);
                DungeonAxe.Build(axePivot.transform, s, accent);
            }
            if (handL != null)
            {
                for (int i = 0; i < 14; i++)
                {
                    float a = i * Mathf.PI * 2f / 14f;
                    var seg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    seg.name = "HeroEnergyRing";
                    seg.transform.SetParent(handL, false);
                    seg.transform.localPosition = new Vector3(
                        Mathf.Cos(a) * 0.17f, Mathf.Sin(a) * 0.17f, 0.08f);
                    seg.transform.localScale =
                        new Vector3(0.045f, 0.045f, 0.045f);
                    DungeonCityVisuals.DestroyObject(
                        seg.GetComponent<Collider>());
                    if (visorGlow != null)
                        seg.GetComponent<Renderer>().material = visorGlow;
                }
            }
            // Boden-Glow-Ring wie Trailer-Zielmarkierung.
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                seg.name = "HeroGlowRing";
                seg.transform.SetParent(parent, false);
                seg.transform.localPosition = new Vector3(
                    Mathf.Cos(a) * 0.62f * s, 0.035f,
                    Mathf.Sin(a) * 0.62f * s);
                seg.transform.localScale =
                    new Vector3(0.09f * s, 0.035f, 0.09f * s);
                DungeonCityVisuals.DestroyObject(seg.GetComponent<Collider>());
                if (visorGlow != null)
                    seg.GetComponent<Renderer>().material = visorGlow;
            }
            var animator = hero.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                var driver = hero.AddComponent<HeroAnimDriver>();
                driver.Init(animator,
                    LoadClip(DoubleLIdleFbx),
                    LoadClip("Assets/DoubleL/FBX Unity/One Hand Up/Movement/Walk/Base/InPlace/1Hand_Up_Walk_A_F_InPlace.fbx"),
                    LoadClip("Assets/DoubleL/FBX Unity/One Hand Up/Movement/Run/Base/InPlace/1Hand_Up_Run_A_F_InPlace.fbx"),
                    LoadClip("Assets/DoubleL/FBX Unity/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_1_InPlace.fbx"));
            }
            Debug.Log("Dungeon City: Held als echtes Modell " +
                      "(Cyborg-Pawn + DoubleL-Animationen).");
            return true;
        }
        catch { return false; }
    }

    // Inferno-Lava im Boss-Bereich: 3 Lava-Tümpel (Raum 5 oben rechts
    // = Boss-Ecke, einer in Raum 2 unten rechts), mit kleinen
    // Lavastein-Felsen an der Wandseite und einem Kohlenbecken
    // daneben. Die Tümpel liegen abseits der Wege, der Flüsse und
    // der Räume-Grenzen (geprüft). Lava ist vorerst nur Deko (kein
    // Schaden) – Schaden kommt als nächster Schritt, wenn Janis
    // ihn will.
    public static void PlaceInfernoBossArea(Transform parent, ArenaRooms.Room[] rooms, int seed)
    {
        if (parent == null) return;
        // Lava-Tümpel in der Boss-Ecke und in Raum 2. ACHTUNG: Die
        // alten Positionen (51,51), (42,53), (52,8) lagen MITTEN IN
        // den Türmen von ReturnalBiome.BuildCity (5x5 m) – die Lava
        // war unsichtbar im Turm versteckt. Jetzt ein paar Meter
        // verrückt, gleiche Ecken, sichtbar in den Lücken zwischen
        // den Türmen: (37,5,52) zwischen den Nord-Türmen, (46,5,54)
        // zwischen Nord-Turm und Außenwand, (52,12,5) in der Lücke
        // zwischen den Ost-Türmen.
        Vector3[] pools =
        {
            new Vector3(37.5f, 0f, 52f),
            new Vector3(46.5f, 0f, 54f),
            new Vector3(52f, 0f, 12.5f),
        };
        float[] radii = { 2f, 1.8f, 2f };
        // Rand-Richtung pro Tümpel (Winkel zur nächsten Außenwand):
        // Tümpel 1+2 an die Nordwand, Tümpel 3 an die Ostwand.
        // Janis (26.12.): Die Lavastein-Felsen waren „Riesenteile"
        // mitten im Level – jetzt klein (ausgemessen, 1,0–1,5 m)
        // und in den Streifen zwischen Tümpel und Außenwand gezogen.
        float[] edgeAngle = { 1.5708f, 1.5708f, 0f };
        // Flüsse (ReturnalBiome): Lava darf nicht ins Wasser laufen.
        var rng = new System.Random(seed + 777);
        Material lavaMat = LoadLavaMaterial();
        if (lavaMat == null)
            lavaMat = DungeonCityVisuals.CreateMaterial(new Color(1f, 0.32f, 0.05f), true);
        for (int i = 0; i < pools.Length; i++)
        {
            Vector3 p = pools[i];
            if (DungeonPaths.IsOnPath(p, radii[i] + 0.5f)) continue;
            bool insideRoom = false;
            if (rooms != null)
                foreach (var room in rooms)
                    if (room.valid && p.x >= room.min.x && p.x <= room.max.x && p.z >= room.min.y && p.z <= room.max.y)
                        insideRoom = true;
            if (!insideRoom) continue;
            if (ReturnalBiome.IsInRiver(p, radii[i] + 0.5f)) continue;

            var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pool.name = "LavaPool";
            DungeonCityVisuals.DestroyObject(pool.GetComponent<Collider>());
            pool.transform.SetParent(parent, false);
            pool.transform.localPosition = parent.InverseTransformPoint(p) + new Vector3(0f, 0.03f, 0f);
            pool.transform.localScale = new Vector3(radii[i] * 2f, 0.06f, radii[i] * 2f);
            if (lavaMat != null) pool.GetComponent<Renderer>().material = lavaMat;
            // Warmes Glühen über dem Tümpel (Licht-Pass 26.12.:
            // 4 -> 6, damit die Lava die Umgebung sichtbar färbt).
            DungeonLights.AddGlowLight(parent, p + new Vector3(0f, 1.5f, 0f), new Color(1f, 0.35f, 0.05f), 7f, 6f);
            // Lavastein-Felsen: klein und an der Wandseite des
            // Tümpels (nicht mehr rundherum im Level, nicht in den
            // Türmen – die stehen direkt daneben).
            var placedRocks = new System.Collections.Generic.List<Vector3>();
            for (int r = 0; r < 3; r++)
            {
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    float ang = edgeAngle[i] + ((float)rng.NextDouble() - 0.5f) * 1.5f;
                    Vector3 rp = p + new Vector3(Mathf.Cos(ang) * (radii[i] + 0.35f), 0f, Mathf.Sin(ang) * (radii[i] + 0.35f));
                    // In der Halle bleiben (Außenwände bei -3/57,
                    // Fels-Radius max. 0,75 m).
                    if (rp.x < -2.2f || rp.x > 56.2f || rp.z < -2.2f || rp.z > 56.2f) continue;
                    if (DungeonPaths.IsOnPath(rp, 0.6f)) continue;
                    if (ReturnalBiome.NearTower(rp, 3f)) continue;
                    if (ReturnalBiome.IsInRiver(rp, 0.6f)) continue;
                    bool tooClose = false;
                    foreach (var q in placedRocks)
                        if (Vector3.Distance(rp, q) < 0.9f) { tooClose = true; break; }
                    if (tooClose) continue;
                    string rockPath = rng.NextDouble() < 0.5 ? InfernoCrag1Prefab : InfernoCrag3Prefab;
                    var rock = InstantiateProp(parent, rockPath, rp, (float)rng.NextDouble() * 360f, 1f);
                    if (rock == null) break; // Pack fehlt – nicht weiter probieren
                    rock.name = "PackLavaRock";
                    // Ausmessen und auf Deko-Grösse schrumpfen – die
                    // Pack-Modelle sind von Haus aus riesig.
                    ShrinkPropToSize(parent, rock, 1f + (float)rng.NextDouble() * 0.5f);
                    placedRocks.Add(rp);
                    break;
                }
            }
        }
        // Kohlenbecken in der Boss-Ecke (Feuer-Deko, wie die
        // EMBERHOLD-Kohlenbecken). Steht bei (49,54) – zwischen
        // Nord-Turm und Außenwand, trocken und abseits vom Wasser
        // (das Becken des Ostflusses liegt bei (43,45) in der Nähe).
        // Alter Platz (46,53) war zu nah am neuen Lava-Tümpel.
        var brazier = InstantiateProp(parent, InfernoBrazierPrefab, new Vector3(49f, 0f, 54f), 45f, 1f);
        if (brazier != null)
        {
            brazier.name = "PackInfernoBrazier";
            // Auch das Kohlenbecken auf Deko-Grösse kappen, falls das
            // Pack-Modell riesig ist (wie die Felsen).
            ShrinkPropToSize(parent, brazier, 1.2f);
        }
    }

    // Pack-Prop ausmessen und auf eine Ziel-Grösse schrumpfen
    // (längste Seite = targetExtent Meter) und IMMER auf den Boden
    // setzen: Unterkante genau auf lokal y=0. Die Inferno-Felsen
    // haben ihren Pivot in der Mitte und ragten unter den Boden
    // von Level 1 in Level 2 hinein (Janis, 26.12.) – nach dem
    // Anheben steht nichts mehr unter y=0. Schon kleine Props
    // werden nicht aufgeblasen, aber trotzdem auf den Boden
    // gesetzt; bei kaputtem Mass bleibt das Prop, wie es ist –
    // kein Fehler, kein Log.
    static void ShrinkPropToSize(Transform parent, GameObject obj, float targetExtent)
    {
        try
        {
            Bounds lb = LocalBounds(parent, obj);
            float extent = Mathf.Max(lb.size.x, Mathf.Max(lb.size.y, lb.size.z));
            if (extent <= 0.01f) return;
            float u = Mathf.Min(1f, targetExtent / extent);
            if (u < 1f) obj.transform.localScale = obj.transform.localScale * u;
            Vector3 lp = obj.transform.localPosition;
            lp.y -= lb.min.y * u;
            obj.transform.localPosition = lp;
        }
        catch { }
    }

    // Pack-Prop auf eine Ziel-Höhe skalieren (auch vergrößern)
    // und Unterkante auf lokal y=0 setzen. Für den Felsring:
    // Felsen sollen 3–6 m hoch über die 3-m-Wand ragen, egal wie
    // groß das Pack-Modell von Haus aus ist.
    static void ScalePropToHeight(Transform parent, GameObject obj,
                                  float targetHeight)
    {
        try
        {
            Bounds lb = LocalBounds(parent, obj);
            if (lb.size.y <= 0.01f) return;
            float u = targetHeight / lb.size.y;
            obj.transform.localScale = obj.transform.localScale * u;
            Vector3 lp = obj.transform.localPosition;
            lp.y -= lb.min.y * u;
            obj.transform.localPosition = lp;
        }
        catch { }
    }

    // Ein Pack-Fels an fester Stelle, auf Ziel-Höhe skaliert,
    // ohne Schattenwurf (Performance), mit Schattenempfang.
    // Felsring-Felsen (outward/innerLimit gesetzt): Der Fels wird
    // ausgemessen und so an die Wandlinie gerückt, dass seine
    // Innenkante genau an der Wand-Innenfläche sitzt (Janis,
    // 26.12.: „Die Felsen müssen ein bisschen mehr an die Ecken
    // ran" + „Manche Bäume sind verschwunden unter dem Felsen.
    // Und ich spawne auch im Felsen" + „Ich kann auch durch die
    // Felsen laufen"). Vorher stand die Fels-Mitte auf der
    // Wandlinie – der Fußabdruck der Pack-Felsen ragte meterweit
    // in die Spielfläche: Bäume an der Wand verschwanden darin,
    // der Spawn (0,0) in der Ecke steckte im Eckfels, und ohne
    // Collider lief man sichtbar durch den Fels. Jetzt frisst
    // der Ring keine Spielfläche mehr, die Collider-Wand von
    // ArenaRooms ist die einzige Grenze und nichts ragt darüber.
    // Innen-Felsen (solid): bekommen einen BoxCollider in
    // Fußabdruck-Größe (leicht kleiner als das Mesh, keine
    // unsichtbare Blockade vor dem Fels) – Spieler
    // (CharacterController), Gegner und Pfadfinder-Grid (Physik-
    // Overlap) beachten ihn, Durchlaufen geht nicht mehr.
    static bool PlaceRockAt(Transform parent, Vector3 pos, float height,
                            System.Random rng, string name,
                            float rotY = -1f, float stretchTangent = 1f,
                            bool tangentIsX = true,
                            Vector3 outward = default,
                            float innerLimit = float.NaN,
                            bool solid = false,
                            float clearMin = float.NaN,
                            float clearMax = float.NaN)
    {
        string path = height < 1.1f
            ? RockSmallPrefabs[rng.Next(RockSmallPrefabs.Length)]
            : RockBigPrefabs[rng.Next(RockBigPrefabs.Length)];
        float rot = rotY >= 0f ? rotY + (float)rng.NextDouble() * 36f - 18f
                               : (float)rng.NextDouble() * 360f;
        var rock = InstantiateProp(parent, path, pos, rot, 1f);
        if (rock == null) return false;
        rock.name = name;
        ScalePropToHeight(parent, rock, height);
        if (Mathf.Abs(stretchTangent - 1f) > 0.01f)
        {
            Vector3 sc = rock.transform.localScale;
            if (tangentIsX) sc.x *= stretchTangent;
            else sc.z *= stretchTangent;
            rock.transform.localScale = sc;
        }
        DestroyColliders(rock);
        foreach (var r in rock.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
        }
        try
        {
            Bounds lb = LocalBounds(parent, rock);
            if (!float.IsNaN(innerLimit) && lb.size.sqrMagnitude > 0.01f)
            {
                // Innenkante exakt auf die Wandlinie: ragt der Fels
                // in die Fläche, rückt er nach außen; bleibt eine
                // Lücke zur Wand, rückt er heran (geschlossene
                // Felswand, Fuß an der Wand statt im Raum).
                Vector3 lp = rock.transform.localPosition;
                if (Mathf.Abs(outward.z) > 0.5f)
                {
                    float edge = outward.z < 0f ? lb.max.z : lb.min.z;
                    lp.z += innerLimit - edge;
                }
                else if (Mathf.Abs(outward.x) > 0.5f)
                {
                    float edge = outward.x < 0f ? lb.max.x : lb.min.x;
                    lp.x += innerLimit - edge;
                }
                rock.transform.localPosition = lp;
            }
            else if (solid && lb.size.sqrMagnitude > 0.01f)
            {
                // Collider in voller Fußabdruck-Größe (Janis:
                // "Ich kann durch die Felsen laufen" - 85 % liess
                // die Raender sichtbar betretbar). Keine
                // unsichtbare Wand davor: Box = Mesh-Fußabdruck.
                var blocker = new GameObject(name + "Collider");
                blocker.transform.SetParent(parent, false);
                blocker.transform.localPosition = lb.center;
                var box = blocker.AddComponent<BoxCollider>();
                box.size = new Vector3(lb.size.x,
                                       Mathf.Max(lb.size.y, 0.5f),
                                       lb.size.z);
            }
            // Tor-Schneise frei halten (Janis, 26.12. 20:05:
            // "ich habe kein zugang zur nordwand. wegen den
            // felsen"): Felsen neben einem Durchgang sind bis
            // 6 m hoch und tangential gestreckt – ihr gemessener
            // Fußabdruck (samt Collider) ragte von den Zentren
            // bei 20/41 m in die 12-m-Öffnung (24..36) hinein,
            // auf beiden Seiten der gemeinsamen Wand doppelt.
            // Jetzt wird jeder Ring-Fels an einer offenen Seite
            // tangential so weit vom Tor weggerückt, dass sein
            // Fußabdruck die Schneise (Tor + 3 m je Seite, also
            // 21..39) nicht mehr berührt. Erst danach entsteht
            // der Collider unten – aus den verschobenen Bounds.
            if (!float.IsNaN(clearMin) && lb.size.sqrMagnitude > 0.01f)
            {
                Vector3 lp = rock.transform.localPosition;
                if (Mathf.Abs(outward.z) > 0.5f)
                {
                    if (lb.max.x > clearMin && lb.min.x < clearMax)
                        lp.x += lb.center.x < (clearMin + clearMax) * 0.5f
                            ? clearMin - lb.max.x
                            : clearMax - lb.min.x;
                }
                else if (Mathf.Abs(outward.x) > 0.5f)
                {
                    if (lb.max.z > clearMin && lb.min.z < clearMax)
                        lp.z += lb.center.z < (clearMin + clearMax) * 0.5f
                            ? clearMin - lb.max.z
                            : clearMax - lb.min.z;
                }
                rock.transform.localPosition = lp;
            }
            // Ring-Felsen fest (Janis, 26.12.: "Und ich kann durch
            // die Felsen laufen"): eigener Blocker an der
            // sichtbaren Felsfront. Die Innenkante sitzt an der
            // Wandlinie, der Blocker fuellt den gemessenen
            // Fußabdruck dahinter - keine unsichtbare Wand vor
            // dem Fels, kein Einsinken in den Fels, auch im Ego-
            // Modus nicht. Passage/Flussdurchlaesse haben keine
            // Ring-Felsen, bleiben also offen.
            if (!float.IsNaN(innerLimit) && lb.size.sqrMagnitude > 0.01f)
            {
                Bounds front = LocalBounds(parent, rock);
                var blocker = new GameObject(name + "Collider");
                blocker.transform.SetParent(parent, false);
                blocker.transform.localPosition = front.center;
                var box = blocker.AddComponent<BoxCollider>();
                box.size = new Vector3(
                    Mathf.Max(front.size.x, 0.6f),
                    Mathf.Max(front.size.y, 1.2f),
                    Mathf.Max(front.size.z, 0.6f));
            }
        }
        catch { }
        return true;
    }

    // Felsring statt Mauer (Janis, 26.12.): Entlang aller
    // Außenwände stehen große, überlappende Felsen (3,4–6 m
    // hoch, alle ca. 4,2 m einer), sodass eine natürliche
    // Felswand entsteht und die glatte Mauer dahinter
    // verschwindet. Der Fuß sitzt an der Wandlinie (Innenkante
    // ausgemessen, siehe PlaceRockAt) – der Ring frisst keine
    // Spielfläche, Bäume/Spawn bleiben frei und man läuft nicht
    // mehr durch Felsen. Die Collider-Wand von ArenaRooms
    // bleibt die Gameplay-Grenze. Durchgang (gemeinsame Wand,
    // z 24–36), Fluss-
    // Durchlässe in Süd-/Nordwand und Fackeln bleiben frei/
    // sichtbar. Dazu Felsgruppen an Flussufern/Ecken und
    // Geröll vereinzelt im Level.
    public static void PlaceRockRing(Transform parent, int seed,
                                     bool openEast, bool openWest,
                                     bool openNorth = false, bool openSouth = false)
    {
        if (parent == null) return;
        if (LoadPrefab(RockBigPrefabs[0]) == null)
        {
            // Kein Fels-Pack: Code-Felswaende + Deko (Player-Build).
            var codeRng = new System.Random(seed + 90210);
            PlaceCodeCliffWalls(parent, codeRng, openEast, openWest,
                                openNorth, openSouth);
            PlaceDecorRocks(parent, codeRng, true);
            return;
        }
        var rng = new System.Random(seed + 90210);

        // Fackel-Positionen an den Wänden (ArenaRooms) – dort
        // rückt der Fels nach außen und bleibt niedriger, damit
        // die Flamme sichtbar bleibt.
        Vector3[] torches =
        {
            new Vector3(6f, 0f, -3f), new Vector3(27f, 0f, -3f),
            new Vector3(50f, 0f, -3f), new Vector3(20f, 0f, 57f),
            new Vector3(34f, 0f, 57f), new Vector3(50f, 0f, 57f),
            new Vector3(-3f, 0f, 15f), new Vector3(-3f, 0f, 30f),
            new Vector3(-3f, 0f, 45f), new Vector3(57f, 0f, 15f),
            new Vector3(57f, 0f, 30f), new Vector3(57f, 0f, 45f),
        };

        // Felswaende richtig (Janis, 26.12. 22:49, Returnal
        // Biom 1): grosse natuerliche Klippen als Weltgrenze
        // und Hintergrund, ueberwuchert, keine flache Mauer.
        // Zwei versetzte Reihen an Aussen-Seiten (vorne 6,5-
        // 10,5 m, hinten 9-13 m) geben Tiefe wie in den
        // Overgrown Ruins; Tor-Seiten niedriger (3,8-5,6 m),
        // Tore/Wege frei, unsichtbare Grenze dahinter.
        bool rockWallEnabled = true;
        // Seiten: 0 Süd, 1 Nord, 2 West, 3 Ost.
        for (int side = 0; rockWallEnabled && side < 4; side++)
        {
            bool alongX = side < 2;
            Vector3 outward = side == 0 ? new Vector3(0f, 0f, -1f)
                : side == 1 ? new Vector3(0f, 0f, 1f)
                : side == 2 ? new Vector3(-1f, 0f, 0f)
                : new Vector3(1f, 0f, 0f);
            float rotY = side == 0 ? 0f : side == 1 ? 180f
                : side == 2 ? 90f : -90f;
            for (float t = -1f; t <= 55.5f; t += 3.6f)
            {
                float along = t + (float)rng.NextDouble() * 0.9f - 0.45f;
                Vector3 pos = side == 0 ? new Vector3(along, 0f, -3.35f)
                    : side == 1 ? new Vector3(along, 0f, 57.35f)
                    : side == 2 ? new Vector3(-3.35f, 0f, along)
                    : new Vector3(57.35f, 0f, along);
                // Durchgang zur anderen Halle frei lassen – groß-
                // zügig (Janis, 26.12. 20:05: kein Zugang zur
                // Nordwand, Felsen verdecken alles): kein Fels-
                // Zentrum zwischen 17,5 und 42,5 (Tor 24..36 plus
                // je 6,5 m), und die Nachbar-Felsen werden in
                // PlaceRockAt zusätzlich aus der Schneise
                // 21..39 gerückt. Gilt für alle vier Tore.
                bool gateSide = (openEast && side == 3) ||
                                (openWest && side == 2) ||
                                (openNorth && side == 1) ||
                                (openSouth && side == 0);
                if (gateSide && along > 17.5f && along < 42.5f)
                    continue;
                // Fluss-Durchlässe: Südwand x≈13,5 und 41,
                // Nordwand x≈9 – Wasser fließt durch die Felsen.
                if (side == 0 && (Mathf.Abs(along - 13.5f) < 2.9f ||
                                  Mathf.Abs(along - 41f) < 2.9f)) continue;
                if (side == 1 && Mathf.Abs(along - 9f) < 2.9f) continue;

                // Felsen weiter weg (Janis, 20:10: „die Felsen die
                // immer noch zu nah am lvl sind"): An den geschlos-
                // senen Außen-Seiten rückt die Felsfront 2,6 m
                // HINTER die Wandlinie und wird höher (4,6-7,8 m) –
                // Klippen-Kulisse hinter der Stadt wie im Trailer,
                // statt Felsen, die ins Level ragen/verdecken.
                // An gemeinsamen Wänden (Tor-Seiten) bleibt die
                // Front an der Wandlinie (sonst stünde der Fels in
                // der Nachbar-Halle), wird aber niedriger
                // (2,9-4,3 m), damit man über sie in die nächste
                // Halle sieht und die Tore offen wirken.
                bool sharedSide = gateSide;
                float height = sharedSide
                    ? 3.8f + (float)rng.NextDouble() * 1.8f
                    : 6.5f + (float)rng.NextDouble() * 4.0f;
                if (along < 2f || along > 52f)
                    height += 0.7f; // Ecken höher
                bool nearTorch = false;
                foreach (var torch in torches)
                    if (Vector3.Distance(pos, torch) < 2.4f) nearTorch = true;
                if (nearTorch && sharedSide)
                {
                    pos += outward * 1.15f;
                    height = Mathf.Min(height, 3.0f);
                }
                // Innenkante: Außen-Seiten 2,6 m hinter der Wand-
                // Innenfläche (Arena x/z = -3..57), Tor-Seiten an
                // der Wandlinie. Collider entsteht aus den
                // verschobenen Bounds (PlaceRockAt) – die Wand
                // bleibt die Gameplay-Grenze, kein Durchlaufen.
                float setback = sharedSide ? 0.4f : 3.2f;
                float innerLimit = side == 0 ? -3f - setback
                    : side == 1 ? 57f + setback
                    : side == 2 ? -3f - setback : 57f + setback;
                PlaceRockAt(parent, pos, height, rng, "CliffWall",
                    rotY, 1.35f + (float)rng.NextDouble() * 0.35f, alongX,
                    outward, innerLimit, solid: false,
                    clearMin: gateSide ? 21f : float.NaN,
                    clearMax: gateSide ? 39f : float.NaN);
                PlaceCliffOvergrowth(parent, pos, outward, alongX,
                                     height, rng);
                // Hintere, hoehere Klippen-Reihe nur an Aussen-
                // Seiten, versetzt: Bergwand-Tiefe statt Mauer.
                if (!sharedSide)
                {
                    Vector3 backPos = pos + outward * 4.2f +
                        (alongX ? new Vector3(1.8f, 0f, 0f)
                                : new Vector3(0f, 0f, 1.8f));
                    float backLimit = side == 0 ? -3f - 7.4f
                        : side == 1 ? 57f + 7.4f
                        : side == 2 ? -3f - 7.4f : 57f + 7.4f;
                    PlaceRockAt(parent, backPos,
                        9f + (float)rng.NextDouble() * 4f, rng,
                        "CliffWallBack", rotY + 40f, 1.5f, alongX,
                        outward, backLimit, solid: false);
                }
            }
        }

        // Felsgruppen im Level an sinnvollen Stellen: Flussufer,
        // Park-/Ruinen-Ecke. Nicht auf Wegen, nicht im Wasser.
        // Innen-Felsen nur noch gezielt + kleiner (20:10): drei
        // statt fünf, max. 1,4 m, abseits von Wegen/Gebäuden.
        PlaceRockAt(parent, new Vector3(10.8f, 0f, 20f), 1.25f, rng, "PackRock", solid: true);
        PlaceRockAt(parent, new Vector3(37.8f, 0f, 17.6f), 1.15f, rng, "PackRock", solid: true);
        PlaceRockAt(parent, new Vector3(47.5f, 0f, 36f), 1.4f, rng, "PackRock", solid: true);

        // Geröll vereinzelt (Weg-/Ufer-Nähe, aber nie auf Weg,
        // Fluss oder Sonderstellen).
        Vector3[] keepOut =
        {
            new Vector3(0f, 0f, 0f), new Vector3(27f, 0f, 26f),
            new Vector3(30f, 0f, 34f), new Vector3(24f, 0f, 30f),
            new Vector3(16.5f, 0f, 6.5f), new Vector3(45.5f, 0f, 6.5f),
            new Vector3(37.5f, 0f, 52f), new Vector3(46.5f, 0f, 54f),
            new Vector3(52f, 0f, 12.5f),
        };
        int placed = 0;
        for (int attempt = 0; attempt < 80 && placed < 7; attempt++)
        {
            var p = new Vector3(2f + (float)rng.NextDouble() * 52f, 0f,
                                2f + (float)rng.NextDouble() * 52f);
            if (DungeonPaths.IsOnPath(p, 2.4f)) continue;
            if (ReturnalBiome.IsInRiver(p, 1.5f)) continue;
            bool bad = false;
            foreach (var k in keepOut)
                if (Vector3.Distance(p, k) < 6f) bad = true;
            if (bad) continue;
            if (PlaceRockAt(parent, p,
                    0.45f + (float)rng.NextDouble() * 0.4f, rng, "PackRubble",
                    solid: true))
                placed++;
        }

        // Felsen als Deko zurueck (Janis, 26.12. 22:42: „Felsen
        // als Deko zurueck, Mauer bleibt weg"). Die Rock-Wall
        // oben bleibt aus, aber einzelne Felsgruppen stehen
        // wieder sichtbar in jeder Halle.
        PlaceDecorRocks(parent, rng, false);
    }

    // Ueberwuchs an der Felswand (Returnal Biom 1): Moos-
    // Huegel + Ranken-Streifen + Teal-Leuchtpilze am Fuss,
    // innen vor der Wand, ohne Collider, Wege bleiben frei
    // (Fuss liegt an der Wandlinie, Deko ragt max. 0,8 m ein).
    static void PlaceCliffOvergrowth(Transform parent, Vector3 pos,
                                     Vector3 outward, bool alongX,
                                     float height, System.Random rng)
    {
        Vector3 foot = pos - outward * 0.6f;
        // Echtes Moos an der Felswand (Janis, 27.12. 00:11):
        // zwei Flecken an der Front statt CliffMoss-Kreisen,
        // dazu manchmal Alien-Farn am Fuss (Returnal Biom 1).
        for (int i = 0; i < 2; i++)
        {
            float off = (float)rng.NextDouble() * 3.4f - 1.7f;
            Vector3 p = foot - outward * 0.15f +
                (alongX ? new Vector3(off, 0f, 0f)
                        : new Vector3(0f, 0f, off));
            p.y = 0.8f + i * (1.1f + (float)rng.NextDouble());
            DungeonMoss.Patch(parent, p, -outward,
                2.6f + (float)rng.NextDouble() * 1.8f,
                1.8f + (float)rng.NextDouble() * 1.4f, rng);
        }
        if (rng.NextDouble() < 0.5)
            DungeonMoss.FernCluster(parent,
                new Vector3(foot.x, 0f, foot.z), 1.05f, rng);
        // Ranken: schmale dunkelgruene Streifen an der Wandfront.
        for (int i = 0; i < 2; i++)
        {
            float off = (float)rng.NextDouble() * 3f - 1.5f;
            float len = height * (0.35f + (float)rng.NextDouble() * 0.3f);
            Vector3 p = foot - outward * 0.25f +
                (alongX ? new Vector3(off, 0f, 0f)
                        : new Vector3(0f, 0f, off));
            var strand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strand.name = "CliffVine";
            strand.transform.SetParent(parent, false);
            strand.transform.localScale = alongX
                ? new Vector3(0.22f, len, 0.10f)
                : new Vector3(0.10f, len, 0.22f);
            strand.transform.localPosition =
                new Vector3(p.x, height - len * 0.5f, p.z);
            DungeonCityVisuals.DestroyObject(strand.GetComponent<Collider>());
            strand.GetComponent<Renderer>().material =
                DungeonCityVisuals.CreateMaterial(
                    new Color(0.10f, 0.28f, 0.14f), false);
        }
        if (rng.NextDouble() < 0.45)
        {
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "CliffGlowShroom";
            glow.transform.SetParent(parent, false);
            glow.transform.localScale = new Vector3(0.28f, 0.20f, 0.28f);
            glow.transform.localPosition =
                new Vector3(foot.x, 0.22f, foot.z);
            DungeonCityVisuals.DestroyObject(glow.GetComponent<Collider>());
            glow.GetComponent<Renderer>().material =
                DungeonCityVisuals.CreateMaterial(
                    new Color(0.05f, 0.42f, 0.52f), true);
        }
    }

    // Code-Felswaende ohne Pack (Player-Build): grosse Code-
    // Felsen in zwei Reihen wie die Pack-Klippen, Tore frei.
    static void PlaceCodeCliffWalls(Transform parent, System.Random rng,
                                    bool openEast, bool openWest,
                                    bool openNorth, bool openSouth)
    {
        for (int side = 0; side < 4; side++)
        {
            bool gateSide = (openEast && side == 3) ||
                            (openWest && side == 2) ||
                            (openNorth && side == 1) ||
                            (openSouth && side == 0);
            Vector3 outward = side == 0 ? new Vector3(0f, 0f, -1f)
                : side == 1 ? new Vector3(0f, 0f, 1f)
                : side == 2 ? new Vector3(-1f, 0f, 0f)
                : new Vector3(1f, 0f, 0f);
            for (float t = -1f; t <= 55.5f; t += 3.8f)
            {
                if (gateSide && t > 17.5f && t < 42.5f) continue;
                Vector3 pos = side == 0 ? new Vector3(t, 0f, -6.2f)
                    : side == 1 ? new Vector3(t, 0f, 60.2f)
                    : side == 2 ? new Vector3(-6.2f, 0f, t)
                    : new Vector3(60.2f, 0f, t);
                float h = gateSide ? 4.2f + (float)rng.NextDouble() * 1.4f
                                   : 7f + (float)rng.NextDouble() * 3.5f;
                PlaceCodeRock(parent, pos, h, rng);
                PlaceCliffOvergrowth(parent, pos - outward * 2.6f,
                                     outward, side < 2, h, rng);
                if (!gateSide)
                    PlaceCodeRock(parent, pos + outward * 4.5f,
                                  h + 3f, rng);
            }
        }
    }

    // Deko-Felsgruppen in jeder Halle: Ecken/Raender/Park-/
    // Ruinen-Stellen, Hauptfels 1,7-2,8 m + zwei Begleiter.
    // Keine geschlossene Mauer, nichts auf Wegen/Hauptstrasse/
    // Toren/Fluessen/Spawn/Haeusern (Plaetze ausgespart +
    // IsOnPath/IsInRiver-Check je Fels). Grosse Felsen fest
    // (Collider), kleine Geroll-Begleiter ohne.
    static void PlaceDecorRocks(Transform parent, System.Random rng,
                                bool codeOnly)
    {
        // (x, z, Hoehe) lokal je Halle (Arena -3..57, Haeuser
        // x=6/51 + z=2/51 + Avenue z=15,6/29,4 ausgespart,
        // Tor-Schneisen x/z 21..39 an den Raendern frei).
        var spots = new[]
        {
            (12f, 10f, 2.4f), (44f, 11f, 2.8f), (12f, 40f, 2.6f),
            (44f, 40f, 2.4f), (18f, 46f, 2.0f), (40f, 46f, 2.2f),
            (12f, 26f, 1.9f), (46f, 26f, 2.1f), (27f, 10f, 1.7f),
            (18f, 36f, 1.8f), (38f, 36f, 1.8f),
        };
        string[] variety =
        {
            "Assets/Holotna/Mountain/Prefabs/Rock01.prefab",
            "Assets/Holotna/Mountain/Prefabs/Rock02.prefab",
            "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_D.prefab",
            "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_Overgrown_A.prefab",
            NatureRoot + "Rocks/Forest/Prefabs/UNS_Standard_Rock_01.prefab",
        };
        int placed = 0;
        for (int i = 0; i < spots.Length; i++)
        {
            var (x, z, h) = spots[i];
            // Hauptfels + zwei Begleiter versetzt daneben.
            var rocks = new[]
            {
                (new Vector3(x, 0f, z), h),
                (new Vector3(x + 1.9f, 0f, z + 0.7f), h * 0.55f),
                (new Vector3(x - 1.6f, 0f, z - 1.1f), h * 0.38f),
            };
            for (int r = 0; r < rocks.Length; r++)
            {
                var (pos, height) = rocks[r];
                if (DungeonPaths.IsOnPath(pos, 2.0f)) continue;
                if (ReturnalBiome.IsInRiver(pos, 1.8f)) continue;
                bool solid = height > 1.0f;
                if (codeOnly)
                {
                    PlaceCodeRock(parent, pos, height, rng);
                    placed++;
                }
                else if (r == 1 && i % 2 == 0)
                {
                    // Abwechslung: Holotna/TerrainDemo/Nature-Fels
                    // als Begleiter (PlaceMeasured prueft Weg/
                    // Fluss selbst, Material-Fix inklusive).
                    PlaceMeasured(parent, variety[i % variety.Length],
                        pos, (float)rng.NextDouble() * 360f, height,
                        solid, "PackDekoFels", 1.6f);
                    placed++;
                }
                else if (PlaceRockAt(parent, pos, height, rng,
                             "PackDekoFels", solid: solid))
                    placed++;
            }
        }
        Debug.Log("Dungeon City: Deko-Felsen je Halle " + placed +
                  " (Gruppen an Ecken/Raendern, keine Mauer).");
    }

    // Code-Fels-Fallback ohne Pack: gedrueckte Kugel, grau,
    // grosser Fels mit Collider, Unterkante auf y=0.
    static void PlaceCodeRock(Transform parent, Vector3 pos,
                              float height, System.Random rng)
    {
        var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rock.name = "CodeDekoFels";
        rock.transform.SetParent(parent, false);
        float w = height * (1.1f + (float)rng.NextDouble() * 0.5f);
        rock.transform.localScale = new Vector3(w, height,
            w * (0.8f + (float)rng.NextDouble() * 0.4f));
        rock.transform.localPosition =
            new Vector3(pos.x, height * 0.32f, pos.z);
        rock.transform.localRotation = Quaternion.Euler(
            (float)rng.NextDouble() * 16f - 8f,
            (float)rng.NextDouble() * 360f,
            (float)rng.NextDouble() * 16f - 8f);
        rock.GetComponent<Renderer>().material =
            DungeonCityVisuals.CreateMaterial(
                new Color(0.32f, 0.33f, 0.34f), false);
        if (height <= 1.0f)
            DungeonCityVisuals.DestroyObject(
                rock.GetComponent<Collider>());
    }

    // Großer Fels für die Berg-Kulisse außerhalb des Levels
    // (DungeonTerrain): stark hochskaliert, kein Collider.
    public static bool TryPlaceBackdropRock(Transform parent, Vector3 pos,
                                            System.Random rng, float height)
    {
        return PlaceRockAt(parent, pos, height, rng, "PackMountainRock");
    }

    // Inferno-Lava-Material – nur, wenn der Shader wirklich läuft.
    // Ein Unity-6-Shadergraph kann in 2022.3 kaputt sein (dann ist der
    // Shader der interne Fehler-Shader oder nicht unterstützt) – dann
    // null, und der Aufrufer nimmt die prozedurale Lava.
    static Material LoadLavaMaterial()
    {
        try
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(InfernoLavaMat);
            if (mat == null || mat.shader == null) return null;
            if (!mat.shader.isSupported) return null;
            if (mat.shader.name == "Hidden/InternalErrorShader") return null;
            return mat;
        }
        catch { return null; }
    }

    // Deko-Props aus EMBERHOLD und Lite-Dungeon-Pack – aber
    // NICHT mehr zufällig in den Raummitten (Janis, 26.12.:
    // „Wieso steht da einfach irgendwo ein Regal rum, Alter?").
    // Früher standen Tischgruppen, Fässer, Truhen und Kessel an
    // Zufallspunkten mitten in der Halle/Wiese und das Regal an
    // einer zufälligen Wandstelle ohne Zusammenhang. Jetzt gibt
    // es nur noch feste, sinnvolle Gruppen: Markt-Lager mit
    // Regal, Haus-Vorplatz mit Tisch/Stühlen, Wand-Lager mit
    // Regal/Kisten/Fässern, Alchemie-Ecke mit Kessel an der
    // Wand, Truhen-Ecke an der Wand. Was keinen sinnvollen Platz
    // hat, steht gar nicht erst da. Positionen per Skript gegen
    // Wege/Flüsse/Türme/Häuser/Sonderstellen geprüft.
    // Läuft beim Levelbau und im Editor bei der Laufzeit-
    // Generierung. Fehlt ein Pack, nimmt es das andere oder
    // passiert still gar nichts. Die funktionierenden Truhen
    // (ChestModel, E zum Öffnen) bleiben unberührt.
    public static void PlaceRoomProps(Transform parent, ArenaRooms.Room[] rooms,
                                      int seed, bool east = false,
                                      bool openNorth = false,
                                      bool openSouth = false)
    {
        if (rooms == null || rooms.Length == 0) return;
        if (FirstAvailable(EmberBarrelPrefab, BarrelPrefab) == null &&
            FirstAvailable(EmberTablePrefab, TablePrefab) == null) return;
        var rng = new System.Random(seed + 4242);

        // Haus-Vorplatz am Süd-Haus (beide Hallen): Tisch mit
        // Stühlen vor der Hausfront, Fass + Kiste daneben, Tür frei.
        PlaceTableSetAt(parent, new Vector3(23.6f, 0f, 8.7f), 0f, rng);
        TryPlaceBarrelAt(parent, new Vector3(21.9f, 0f, 7.8f), 0f);
        TryPlaceCrateAt(parent, new Vector3(25.4f, 0f, 8.1f), 15f, true);

        // Wand-Lager an der Südwand (zwischen Süd-Haus und Block):
        // Regal flach an der Wand, Kiste + Fass davor/daneben.
        // Ist die Südwand offen (Nord-Hallen, Tor x 24..36),
        // rückt die Gruppe östlich daneben – sie stand sonst
        // mitten im Süd-Durchgang (Janis, 26.12. 20:05).
        float southShelfX = openSouth ? 44f : 31.5f;
        PlaceShelfAt(parent, new Vector3(southShelfX, 0f, -1.7f), 0f);
        TryPlaceCrateAt(parent, new Vector3(southShelfX + 1.1f, 0f, -1.5f), -12f, true);
        TryPlaceBarrelAt(parent, new Vector3(southShelfX - 1.4f, 0f, -1.8f), 0f);

        // Wand-Lager an der Nordwand: Regal + Kisten + Fass als
        // eine Gruppe an der Wand, nicht einzeln im Raum. Bei
        // offenem Nord-Tor (x 24..36) östlich daneben statt bei
        // x=20 direkt am Tor-Rand, wo es mit dem Nachbar-Fels
        // den Zugang zubaute (Janis, 26.12. 20:05).
        float northShelfX = openNorth ? 44f : 20f;
        PlaceShelfAt(parent, new Vector3(northShelfX, 0f, 55.8f), 180f);
        TryPlaceCrateAt(parent, new Vector3(northShelfX - 1.4f, 0f, 55.7f), 10f, false);
        TryPlaceBarrelAt(parent, new Vector3(northShelfX + 1.4f, 0f, 55.7f), 0f);

        // Alchemie-Ecke an der Westwand: Kessel + Topf + Trank
        // als Gruppe an der Wand (südlich vom Durchgang).
        PlaceCauldronSetAt(parent, new Vector3(2.2f, 0f, 21.5f), 90f, rng);

        // Kleine Banner flach an Süd- und Nordwand, im Level,
        // nichts ragt durch die Wand (siehe TryPlaceBannerAt).
        // Direkt vor der Felswand (Felsen stehen bei z=-3,35 /
        // 57,35, Front ca. z=-2 / 56) – vorher hingen sie bei
        // z=-1,35 / 55,35 frei in der Luft (Janis, 26.12.:
        // „Die Flaggen hängen auch noch doof da").
        TryPlaceBannerAt(parent, new Vector3(3f, 2.75f, -2.1f), 0f, 0.45f);
        // Nord-Banner bei offenem Tor nicht in die Öffnung
        // hängen (x=33 lag mitten im Nord-Tor), sondern daneben.
        TryPlaceBannerAt(parent,
            new Vector3(openNorth ? 44f : 33f, 2.75f, 56.1f), 180f, 0.45f);

        if (!east)
        {
            // Markt-Lager westlich der Marktstände: Regal als
            // Rückwand des Lagers, Kisten/Fass davor – gehört zum
            // Markt, steht nicht sinnlos in der Halle.
            PlaceShelfAt(parent, new Vector3(20.6f, 0f, 26f), 90f);
            TryPlaceCrateAt(parent, new Vector3(20.5f, 0f, 24.9f), 15f, false);
            TryPlaceCrateAt(parent, new Vector3(21.2f, 0f, 27.8f), -10f, true);
            TryPlaceBarrelAt(parent, new Vector3(19.7f, 0f, 27.6f), 0f);

            // Truhen-Ecke an der Ostwand südlich vom Tor: Truhe,
            // Fass und Kiste als Gruppe an der Wand.
            PlaceChestAt(parent, new Vector3(54.8f, 0f, 18f), -90f);
            TryPlaceBarrelAt(parent, new Vector3(54.8f, 0f, 16.2f), 0f);
            TryPlaceCrateAt(parent, new Vector3(54.6f, 0f, 19.8f), 20f, true);
        }
        else
        {
            // Sitzplatz am End-Platz vor dem Ost-Haus: Tisch mit
            // Stühlen neben dem Platz, Fass + Kiste dazu.
            PlaceTableSetAt(parent, new Vector3(48.6f, 0f, 31.8f), 0f, rng);
            TryPlaceBarrelAt(parent, new Vector3(47.2f, 0f, 32.6f), 0f);
            TryPlaceCrateAt(parent, new Vector3(50f, 0f, 32.4f), -15f, true);

            // Werkzeug-Ecke am Friedhof (außerhalb vom Zaun):
            // Kistenstapel + Fass, gehört zum Friedhof.
            PlaceCrateStackAt(parent, new Vector3(49.6f, 0f, 3.4f), 25f);
            TryPlaceBarrelAt(parent, new Vector3(50.6f, 0f, 4.6f), 0f);
        }
    }

    static void PlaceTableSetAt(Transform parent, Vector3 p, float rot,
                                System.Random rng)
    {
        string tablePath = FirstAvailable(EmberTablePrefab, TablePrefab);
        string chairPath = FirstAvailable(EmberChairPrefab, ChairPrefab);
        var table = InstantiateProp(parent, tablePath, p, rot, 1f);
        if (table == null) return;
        table.name = "PackTable";
        // Stühle links/rechts vom Tisch, Richtung Tisch.
        Vector3 right = new Vector3(Mathf.Cos(rot * Mathf.Deg2Rad), 0f,
                                    -Mathf.Sin(rot * Mathf.Deg2Rad));
        var c1 = InstantiateProp(parent, chairPath, p + right * 1.1f, rot + 90f, 1f);
        if (c1 != null) c1.name = "PackChair";
        var c2 = InstantiateProp(parent, chairPath, p - right * 1.1f, rot - 90f, 1f);
        if (c2 != null) c2.name = "PackChair";
        // Manchmal ein Trank auf dem Tisch (nur Gridness hat Tränke).
        if (rng.NextDouble() < 0.5)
        {
            string potion = rng.NextDouble() < 0.5 ? PotionRedPrefab : PotionBluePrefab;
            var pot = InstantiateProp(parent, potion,
                p + right * 0.25f + new Vector3(0f, 0.8f, 0.15f), rot, 1f);
            if (pot != null) pot.name = "PackPotion";
        }
    }

    static void PlaceCauldronSetAt(Transform parent, Vector3 p, float rot,
                                   System.Random rng)
    {
        var cauldron = InstantiateProp(parent, CauldronPrefab, p, rot, 1f);
        if (cauldron == null) return;
        cauldron.name = "PackCauldron";
        Vector3 side = new Vector3(Mathf.Cos(rot * Mathf.Deg2Rad), 0f,
                                   -Mathf.Sin(rot * Mathf.Deg2Rad));
        var pot = InstantiateProp(parent, PotPrefab, p + side * 0.9f, rot + 40f, 1f);
        if (pot != null) pot.name = "PackPot";
        if (rng.NextDouble() < 0.5)
        {
            var potion = InstantiateProp(parent, PotionBluePrefab,
                p - side * 0.8f, rot, 1f);
            if (potion != null) potion.name = "PackPotion";
        }
    }

    static void PlaceChestAt(Transform parent, Vector3 p, float rot)
    {
        // EMBERHOLD-Truhe ist ein Teil; Gridness braucht Unterteil + Deckel.
        var chest = InstantiateProp(parent, EmberChestPrefab, p, rot, 1f);
        if (chest != null) { chest.name = "PackChest"; return; }
        var bottom = InstantiateProp(parent, ChestBottomPrefab, p, rot, 1f);
        if (bottom == null) return;
        bottom.name = "PackChestBottom";
        var top = InstantiateProp(parent, ChestTopPrefab,
            p + new Vector3(0f, ChestLidHeight, 0f), rot, 1f);
        if (top != null) top.name = "PackChestTop";
    }

    static void PlaceCrateStackAt(Transform parent, Vector3 p, float rot)
    {
        var big = InstantiateProp(parent, EmberCrateMediumPrefab, p, rot, 1f);
        if (big == null) return;
        big.name = "PackCrate";
        var small = InstantiateProp(parent, EmberCrateSmallPrefab,
            p + new Vector3(0.5f, 0f, 0.5f), rot + 30f, 1f);
        if (small != null) small.name = "PackCrate";
    }

    // Regal/Schrank flach an einer Wand oder als Lager-Rückwand.
    // Das Gridness-Regal ist 1,78 m breit, 2,96 m hoch, 0,68 m
    // tief (FBX-Maße) – auf 0,85 skaliert passt es unter die
    // 3-m-Außenwand. rotY zeigt die Front in den Raum.
    static void PlaceShelfAt(Transform parent, Vector3 p, float rot)
    {
        string path = FirstAvailable(ShelfPrefab, EmberCupboardPrefab);
        var shelf = InstantiateProp(parent, path, p, rot, 0.85f);
        if (shelf != null) shelf.name = "PackShelf";
    }

    // --- Schöne Welt (DungeonWorld): gezielte Prop-Gruppen statt
    // Zufallsstreuung. Die Positionen kommen aus DungeonWorld
    // (per Skript geprüft: nicht auf Wegen/Flüssen/Sonderstellen),
    // deshalb hier kein KeepOut – nur Pack-oder-nichts. ---

    // Banner an Wand/Säule (Markt, Tor, Außenwände). Das
    // Gridness-Banner ist ein Riesenteil: 2,48 m breit, 4,45 m
    // hoch, und der Pivot sitzt OBEN – das Mesh hängt von y=0
    // nach unten (FBX-Maße). Früher wurde es bei y=0 in
    // Originalgröße gesetzt: Es hing größtenteils unter dem
    // Boden / ragte aus dem Level heraus (Janis, 26.12.: „Und
    // warum hängen da so Flaggen aus dem Level raus?"). Jetzt:
    // pos.y ist die Oberkante (Aufhängepunkt), scale deutlich
    // kleiner (0,42–0,55 = Deko-Größe, ca. 1,0–1,4 m breit,
    // 1,9–2,4 m hoch), flach an Wand/Säule, kein Collider.
    public static bool TryPlaceBannerAt(Transform parent, Vector3 pos,
                                        float rotY, float scale = 0.45f)
    {
        var flag = InstantiateProp(parent, FlagPrefab, pos, rotY, scale);
        if (flag == null) return false;
        flag.name = "PackBanner";
        DestroyColliders(flag);
        foreach (var r in flag.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Doppelseitig: Die Flagge muss von der Raumseite
            // sichtbar sein, egal wie das Mesh gedreht ist –
            // sonst hängt sie „doof" bzw. unsichtbar an der Wand
            // (Janis, 26.12.). Material klonen, Original bleibt.
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].HasProperty("_Cull")) continue;
                var clone = new Material(mats[i]);
                clone.SetFloat("_Cull", 0f);
                mats[i] = clone;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
        // Gemessen statt geraten (Janis, 26.12.: „Die Flaggen
        // hängen auch noch doof da"): Echte Bounds nehmen, auf
        // ca. 1,1 m Breite skalieren und so schieben, dass die
        // Mitte an pos hängt und die Oberkante bei pos.y sitzt.
        // Damit ist egal, wo der Pivot im Mesh sitzt – nichts
        // hängt unter dem Boden oder aus dem Level.
        Bounds b = LocalBounds(parent, flag);
        float width = Mathf.Max(b.size.x, b.size.z);
        if (width > 0.01f)
        {
            float factor = 1.1f / width;
            flag.transform.localScale *= factor;
            b = LocalBounds(parent, flag);
        }
        Vector3 shift = new Vector3(
            pos.x - b.center.x,
            pos.y - b.max.y,
            pos.z - b.center.z);
        // Unterkante nie unter 0,35 m (nicht im Boden/Weg).
        if (b.min.y + shift.y < 0.35f)
            shift.y += 0.35f - (b.min.y + shift.y);
        flag.transform.localPosition += shift;
        // Banner weht im Wind (Animationen, 20:10): leichtes
        // Schaukeln um die Aufhängung, Phase aus der Position,
        // damit nicht alle synchron wackeln.
        var sway = flag.AddComponent<WindSway>();
        sway.amplitude = 2.6f;
        sway.phase = pos.x * 0.9f + pos.z * 1.3f;
        return true;
    }

    // Kiste (mittel oder klein) an einem festen Punkt.
    public static bool TryPlaceCrateAt(Transform parent, Vector3 pos, float rotY, bool small)
    {
        string path = small
            ? FirstAvailable(EmberCrateSmallPrefab, EmberCrateMediumPrefab)
            : FirstAvailable(EmberCrateMediumPrefab, EmberCrateSmallPrefab);
        var crate = InstantiateProp(parent, path, pos, rotY, 1f);
        if (crate == null) return false;
        crate.name = "PackCrate";
        return true;
    }

    // Fass an einem festen Punkt.
    public static bool TryPlaceBarrelAt(Transform parent, Vector3 pos, float rotY)
    {
        string path = FirstAvailable(EmberBarrelPrefab, BarrelPrefab);
        var barrel = InstantiateProp(parent, path, pos, rotY, 1f);
        if (barrel == null) return false;
        barrel.name = "PackBarrel";
        return true;
    }

    // Tisch an einem festen Punkt (Marktstand-Theke).
    public static bool TryPlaceTableAt(Transform parent, Vector3 pos, float rotY)
    {
        string path = FirstAvailable(EmberTablePrefab, TablePrefab);
        var table = InstantiateProp(parent, path, pos, rotY, 1f);
        if (table == null) return false;
        table.name = "PackTable";
        return true;
    }

    // Trank (rot/blau) an einem festen Punkt, z.B. auf dem
    // Marktstand. Nur Gridness hat Tränke.
    public static bool TryPlacePotionAt(Transform parent, Vector3 pos, float rotY, bool red)
    {
        var potion = InstantiateProp(parent, red ? PotionRedPrefab : PotionBluePrefab, pos, rotY, 1f);
        if (potion == null) return false;
        potion.name = "PackPotion";
        return true;
    }

    // Kohlenbecken mit Feuer an einem festen Punkt (Marktplatz,
    // Tor, Friedhof).
    public static bool TryPlaceBrazierAt(Transform parent, Vector3 pos, float rotY)
    {
        var brazier = InstantiateProp(parent, EmberBrazierLitPrefab, pos, rotY, 1f);
        if (brazier == null) return false;
        brazier.name = "PackBrazier";
        return true;
    }

    // ------------------------------------------------------------
    // Neue Packs vom 26.12.2026 (Janis hat sie reingeladen).
    // ------------------------------------------------------------

    // AnimationClip aus einer FBX holen (erster echter Clip,
    // keine __preview__-Kopie). Null, wenn Pack/Clip fehlt.
    static AnimationClip LoadClip(string fbxPath)
    {
        try
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                var clip = obj as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
        }
        catch { }
        return null;
    }

    // DoubleL-RPG-Clips an den Cyborg-Wächter hängen (Idle +
    // Dialog-Gesten). Der Avatar wird zur Laufzeit gebaut
    // (CyborgRpgIdle), bei Problemen bleibt der Pack-Controller.
    static void AttachCyborgRpgAnimations(GameObject guard)
    {
        try
        {
            var idle = LoadClip(DoubleLIdleFbx);
            if (idle == null) return;
            var gestures = new System.Collections.Generic.List<AnimationClip>();
            foreach (string p in DoubleLDialogueFbx)
            {
                var c = LoadClip(p);
                if (c != null) gestures.Add(c);
            }
            var animator = guard.GetComponentInChildren<Animator>();
            if (animator == null) return;
            var driver = guard.AddComponent<CyborgRpgIdle>();
            driver.Init(animator, idle, gestures.ToArray());
        }
        catch { }
    }

    // MonsterMutant 7 als schwerer Gegner (ersetzt die Code-Ghul-
    // Figur): echtes animiertes 3D-Monster, gemessen auf Zielhöhe
    // skaliert, Füße auf Root-Höhe. Animation steuert
    // MutantAnimDriver (Pack-Controller ist eine Demo-Schleife).
    // Gibt false zurück, wenn das Pack fehlt -> Code-Ghul.
    public static bool TryBuildMutant(Transform parent, float height)
    {
        try
        {
            var prefab = LoadPrefab(MutantPrefab);
            if (prefab == null) return false;
            var mutant = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (mutant == null) mutant = Object.Instantiate(prefab, parent);
            mutant.name = "PackMutant";
            mutant.transform.localPosition = Vector3.zero;
            mutant.transform.localRotation = Quaternion.identity;
            Bounds lb = LocalBounds(parent, mutant);
            if (lb.size.y > 0.1f)
            {
                float u = height / lb.size.y;
                mutant.transform.localScale = Vector3.one * u;
                Bounds lb2 = LocalBounds(parent, mutant);
                Vector3 lp = mutant.transform.localPosition;
                lp.y = -lb2.min.y;
                lp.x = -(lb2.center.x - parent.position.x);
                lp.z = -(lb2.center.z - parent.position.z);
                mutant.transform.localPosition = lp;
            }
            // Keine eigenen Collider (Gegner-Root hat den Trigger).
            foreach (var col in mutant.GetComponentsInChildren<Collider>())
                DungeonCityVisuals.DestroyObject(col);
            // Pink-Fix sofort (Spawn passiert nach dem Level-Fix).
            DungeonMaterialFix.FixUnder(mutant);
            var animator = mutant.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                var driver = mutant.AddComponent<MutantAnimDriver>();
                driver.Init(animator);
            }
            return true;
        }
        catch { return false; }
    }

    // Fallen-Truhen (Mimic prototype): je 2 pro Halle, abseits
    // von Wegen/Flüssen. Truhe = EMBERHOLD-Pack-Truhe (sonst
    // Code-Truhe), Wesen = Mimic-Pack (sonst Code-Krake).
    // Steuerung/Loot: MimicTrap (DungeonNewAssets).
    public static void PlaceMimicTraps(Transform parent, bool east)
    {
        int placed = 0;
        foreach (var pos in MimicTrap.Candidates(east))
        {
            if (placed >= 2) break;
            if (!MimicTrap.SpotFree(pos)) continue;
            try
            {
                var root = new GameObject("MimicFalle");
                root.transform.SetParent(parent, false);
                root.transform.localPosition = pos;
                root.transform.localRotation = Quaternion.Euler(0f, placed * 140f + 35f, 0f);

                GameObject chest = InstantiateProp(root.transform, EmberChestPrefab, Vector3.zero, 0f, 1f);
                if (chest != null)
                {
                    chest.name = "FallenTruhe";
                    Bounds cb = LocalBounds(root.transform, chest);
                    if (cb.size.x > 0.05f)
                    {
                        float u = 1.15f / Mathf.Max(cb.size.x, cb.size.z);
                        chest.transform.localScale = Vector3.one * u;
                        Bounds cb2 = LocalBounds(root.transform, chest);
                        Vector3 lp = chest.transform.localPosition;
                        lp.y = -cb2.min.y;
                        chest.transform.localPosition = lp;
                    }
                    foreach (var col in chest.GetComponentsInChildren<Collider>())
                        DungeonCityVisuals.DestroyObject(col);
                }
                else chest = MimicTrap.BuildCodeChest(root.transform);

                GameObject creature = InstantiateProp(root.transform, MimicPrefab,
                    new Vector3(0f, 0.85f, 0f), 0f, 2.2f);
                if (creature != null)
                {
                    creature.name = "MimicWesen";
                    foreach (var col in creature.GetComponentsInChildren<Collider>())
                        DungeonCityVisuals.DestroyObject(col);
                    DungeonMaterialFix.FixUnder(creature);
                }
                else
                {
                    creature = KrakenBuilder.Build("MimicWesen", 1.15f,
                        new Color(0.16f, 0.05f, 0.22f), new Color(1f, 0.25f, 0.4f));
                    creature.transform.SetParent(root.transform, false);
                }
                MimicTrap.FinishSetup(root, creature, chest);
                placed++;
            }
            catch { }
        }
    }

    // Vogelschwärme (Zacxophone Birds, URP): kreisen über der
    // Halle. Gemessen auf ~7 m Schwarmbreite skaliert.
    public static void PlaceBirdFlocks(Transform parent, bool east)
    {
        try
        {
            var prefab = LoadPrefab(BirdsPrefab);
            if (prefab == null) return;
            var flock = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (flock == null) flock = Object.Instantiate(prefab, parent);
            flock.name = "PackVogelschwarm";
            flock.transform.localPosition = new Vector3(27f, 16f, 27f);
            Bounds lb = LocalBounds(parent, flock);
            float width = Mathf.Max(lb.size.x, lb.size.z);
            if (width > 0.1f)
                flock.transform.localScale = Vector3.one * (7f / width);
            foreach (var col in flock.GetComponentsInChildren<Collider>())
                DungeonCityVisuals.DestroyObject(col);
            DungeonMaterialFix.FixUnder(flock);
            var driver = flock.AddComponent<BirdFlock>();
            driver.center = new Vector3(27f, 0f, 27f);
            driver.radius = east ? 20f : 24f;
            driver.height = east ? 18f : 15f;
            driver.angularSpeed = east ? -0.045f : 0.055f;
            driver.phase = east ? 2.1f : 0.4f;
        }
        catch { }
    }

    // Echte Häuser (Veridian BuildingBuilder) in der West-Stadt.
    // Hausdesign-Pass (Janis, 26.12. 17:02 Uhr): Die alten Plätze
    // (6,44)/(6,16)/(48,44) waren falsch – zwei wurden von der
    // Weg-Prüfung (IsOnPath mit 4,5 m Margin um die Mitte) still
    // verworfen, das dritte stand im Turm (51,45). Jetzt drei
    // echte Straßenplätze, geometrisch gegen Wege/Flüsse/Türme/
    // Süd-Häuser/Sonderstellen geprüft: zwei an der Westwand
    // (Front nach Osten zum Weg), eins in der Südost-Ecke (Front
    // nach Norden). Gemessen auf ~6,4–6,8 m Grundfläche, Bounds-
    // Mitte exakt auf dem Platz, Füße y=0, Pack-Collider bleiben
    // (kein zweiter Voll-Box-Collider mehr), Materialien auf den
    // gemeinsamen Hausstil abgestimmt (warme Fenster, Holz-
    // schindeln), Vorgarten mit Zaun/Tor/Laterne/Hausnummer wie
    // bei den Code-Häusern. Nur West-Halle, Ost bleibt Ruinen.
    public static void PlaceVeridianHouses(Transform parent, bool east)
    {
        if (east) return;
        var spots = new[]
        {
            new Vector3(0.2f, 0f, 17f),
            new Vector3(0.2f, 0f, 25.5f),
            new Vector3(52f, 0f, 0.2f),
        };
        var rotations = new[] { 90f, 90f, 0f };
        var fronts = new[] { Vector3.right, Vector3.right, Vector3.forward };
        var targets = new[] { 6.4f, 6.4f, 6.8f };
        var numbers = new[] { 2, 4, 12 };
        var rng = new System.Random(26012);
        for (int i = 0; i < spots.Length; i++)
        {
            try
            {
                string path = VeridianHousePrefabs[i % VeridianHousePrefabs.Length];
                var house = InstantiateProp(parent, path, spots[i], rotations[i], 1f);
                if (house == null) continue;
                house.name = "PackHaus";
                Bounds lb = LocalBounds(parent, house);
                float foot = Mathf.Max(lb.size.x, lb.size.z);
                if (foot <= 0.1f)
                {
                    DungeonCityVisuals.DestroyObject(house);
                    continue;
                }
                float u = targets[i] / foot;
                // Häuser größer (20:10): Veridian wächst in der
                // Höhe x1,38 (2 Stockwerke lesbar wie die Code-
                // Häuser), Grundfläche bleibt – breiter würde in
                // Türme/Westwand ragen und die Platz-Prüfung
                // verwerfen. Türen werden mit höher, bleiben aber
                // im Rahmen (Pack-Tür ~2,1 m -> ~2,9 m am Giebel-
                // haus, Front bleibt glaubwürdig).
                house.transform.localScale = new Vector3(u, u * 1.38f, u);
                Bounds lb2 = LocalBounds(parent, house);
                Vector3 lp = house.transform.localPosition;
                lp.x += spots[i].x - lb2.center.x;
                lp.z += spots[i].z - lb2.center.z;
                lp.y -= lb2.min.y;
                house.transform.localPosition = lp;
                Bounds placed = LocalBounds(parent, house);
                if (!VeridianPlotFree(placed))
                {
                    // Lieber kein Haus als eins im Weg/Turm/Fluss.
                    DungeonCityVisuals.DestroyObject(house);
                    continue;
                }
                // Pack-Collider behalten; nur falls ein Prefab keine
                // hat, einen passenden Box-Collider aus den Bounds
                // in Haus-lokalen Maßen setzen.
                if (house.GetComponentsInChildren<Collider>().Length == 0)
                {
                    Bounds local = LocalBounds(house.transform, house);
                    var box = house.AddComponent<BoxCollider>();
                    box.center = local.center;
                    box.size = local.size;
                }
                DungeonMaterialFix.FixUnder(house);
                HarmonizeVeridianMaterials(house);
                // Vorgarten vor der Front (Zaun mit Torluecke,
                // Blumen, Laterne, Hausnummer) – gleicher Bau wie
                // bei den Code-Haeusern, Wege/Fluss werden pro
                // Segment geprueft.
                Vector3 front = fronts[i];
                Vector3 right = Vector3.Cross(Vector3.up, front);
                float halfWidth = Mathf.Abs(right.x) > 0.5f
                    ? placed.extents.x : placed.extents.z;
                Vector3 frontCenter = new Vector3(placed.center.x, 0f, placed.center.z)
                    + front * (Mathf.Abs(front.x) > 0.5f
                        ? placed.extents.x : placed.extents.z);
                ReturnalBiome.BuildFrontGarden(parent, frontCenter, front,
                    halfWidth + 0.25f, i == 2 ? 1.25f : 1.55f, 0f,
                    false, numbers[i], rng);
                PackHousePolish(parent, frontCenter, front);
            }
            catch { }
        }
    }


    // Alle Häuser geiler (Janis, 26.12. 21:23): Finish-Pass auch
    // für Pack-Häuser (Veridian, Holzhütte) – warme Türlaternen,
    // Steinplatten zur Tür, Hängekörbe. Keine Collider, keine
    // echten Lichter, Front bleibt zur Straße.
    static void PackHousePolish(Transform parent, Vector3 frontCenter, Vector3 front)
    {
        try
        {
            Vector3 right = Vector3.Cross(Vector3.up, front).normalized;
            float rotY = Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg;
            Material lantern = DungeonCityVisuals.CreateMaterial(
                new Color(1f, 0.72f, 0.32f), true);
            Material stone = DungeonCityVisuals.CreateMaterial(
                new Color(0.55f, 0.53f, 0.48f));
            Material leaf = DungeonCityVisuals.CreateMaterial(
                new Color(0.10f, 0.30f, 0.14f));
            foreach (float sx in new[] { -1.05f, 1.05f })
            {
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lamp.name = "PackHouseLantern";
                DungeonCityVisuals.DestroyObject(lamp.GetComponent<Collider>());
                lamp.transform.SetParent(parent, false);
                lamp.transform.localPosition = frontCenter + right * sx
                    + front * 0.42f + new Vector3(0f, 2.22f, 0f);
                lamp.transform.localScale = new Vector3(0.24f, 0.30f, 0.24f);
                if (lantern != null) lamp.GetComponent<Renderer>().material = lantern;
                var basket = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                basket.name = "PackHouseBasket";
                DungeonCityVisuals.DestroyObject(basket.GetComponent<Collider>());
                basket.transform.SetParent(parent, false);
                basket.transform.localPosition = frontCenter + right * (sx * 2.2f)
                    + front * 0.34f + new Vector3(0f, 2.85f, 0f);
                basket.transform.localScale = new Vector3(0.42f, 0.34f, 0.42f);
                if (leaf != null) basket.GetComponent<Renderer>().material = leaf;
            }
            for (int i = 0; i < 3; i++)
            {
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "PackHouseStepSlab";
                DungeonCityVisuals.DestroyObject(slab.GetComponent<Collider>());
                slab.transform.SetParent(parent, false);
                slab.transform.localPosition = frontCenter
                    + front * (0.85f + i * 0.78f) + new Vector3(0f, 0.045f, 0f);
                slab.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
                slab.transform.localScale = new Vector3(1.15f, 0.09f, 0.62f);
                Material cobble = CobbleMaterial(i * 3 + 5, new Vector2(1f, 0.6f),
                    new Color(0.85f, 0.82f, 0.78f));
                slab.GetComponent<Renderer>().material = cobble != null ? cobble : stone;
            }
        }
        catch { }
    }

    // Grundriss-Prüfung für ein Veridian-Haus: Arena-Grenzen,
    // Wege und Flüsse entlang des ganzen Umrisses (nicht nur die
    // Mitte), keine Überlappung mit Türmen oder Süd-Häusern.
    static bool VeridianPlotFree(Bounds b)
    {
        if (b.min.x < -2.75f || b.max.x > 56.75f ||
            b.min.z < -2.75f || b.max.z > 56.75f) return false;
        for (int i = 0; i <= 8; i++)
        {
            float tx = b.min.x + b.size.x * i / 8f;
            float tz = b.min.z + b.size.z * i / 8f;
            Vector3[] edge =
            {
                new Vector3(tx, 0f, b.min.z), new Vector3(tx, 0f, b.max.z),
                new Vector3(b.min.x, 0f, tz), new Vector3(b.max.x, 0f, tz),
            };
            foreach (var p in edge)
                if (DungeonPaths.IsOnPath(p, 0.35f) ||
                    ReturnalBiome.IsInRiver(p, 0.30f)) return false;
        }
        foreach (var tower in ReturnalBiome.TowerSpots)
        {
            if (Mathf.Abs(b.center.x - tower.x) < b.extents.x + 2.85f &&
                Mathf.Abs(b.center.z - tower.z) < b.extents.z + 2.85f)
                return false;
        }
        Vector3[] southHouses =
        {
            new Vector3(8.3f, 0f, 2f), new Vector3(18f, 0f, 2f),
            new Vector3(27f, 0f, 5f), new Vector3(36f, 0f, 2f),
            new Vector3(45.7f, 0f, 2f),
        };
        foreach (var h in southHouses)
        {
            // Maße der vergrößerten Häuser (20:10).
            float hx = h.x == 27f ? 3.9f : 2.9f;
            float hz = h.x == 27f ? 3.2f : 2.55f;
            if (Mathf.Abs(b.center.x - h.x) < b.extents.x + hx &&
                Mathf.Abs(b.center.z - h.z) < b.extents.z + hz)
                return false;
        }
        return true;
    }

    // Veridian-Materialien auf den gemeinsamen Hausstil abstimmen:
    // Fenster warm bernstein (wie Code-Häuser), Holzschindeln warm
    // braun, Stein/Holz leicht warm getönt. Original-Assets bleiben
    // unverändert – es werden nur Klone an der Instanz getönt.
    static void HarmonizeVeridianMaterials(GameObject house)
    {
        foreach (var renderer in house.GetComponentsInChildren<Renderer>())
        {
            if (renderer == null) continue;
            var mats = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string n = mats[i].name.ToLowerInvariant();
                Color tint;
                bool emissive = false;
                if (n.Contains("window"))
                {
                    tint = new Color(1.15f, 0.82f, 0.42f);
                    emissive = true;
                }
                else if (n.Contains("shingle") || n.Contains("roof"))
                    tint = new Color(0.62f, 0.66f, 0.72f); // Schiefer wie alle Daecher
                else if (n.Contains("stone") || n.Contains("brick"))
                    tint = new Color(0.80f, 0.88f, 0.82f); // Stein gruen-grau
                else if (n.Contains("wood") || n.Contains("board") || n.Contains("log"))
                    tint = new Color(0.82f, 0.86f, 0.78f); // Holz gedaempft
                else continue;
                var clone = new Material(mats[i]);
                clone.name = mats[i].name + " (Hausstil)";
                if (clone.HasProperty("_BaseColor")) clone.SetColor("_BaseColor", tint);
                if (clone.HasProperty("_Color")) clone.SetColor("_Color", tint);
                if (emissive && clone.HasProperty("_EmissionColor"))
                {
                    clone.EnableKeyword("_EMISSION");
                    clone.SetColor("_EmissionColor",
                        new Color(0.85f, 0.52f, 0.18f));
                }
                mats[i] = clone;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = mats;
        }
    }

    // Ghoul / AnkleGrabber als neuer schneller Beißer-Gegner:
    // echtes animiertes Wesen, gemessen auf Zielhöhe skaliert,
    // Füße auf Root-Höhe. Das Pack-Demo-Skript (AnkleGrabber-
    // Example) hört auf Tasten (E/W/Q/Y ...) – deaktivieren,
    // sonst tanzt der Gegner, wenn Janis läuft/Quest drückt.
    // Animation steuert GhoulAnimDriver. False = Pack fehlt,
    // dann Code-Figur (WavesFloors).
    public static bool TryBuildGhoul(Transform parent, float height)
    {
        try
        {
            var prefab = LoadPrefab(GhoulPrefab);
            if (prefab == null) return false;
            var ghoul = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (ghoul == null) ghoul = Object.Instantiate(prefab, parent);
            ghoul.name = "PackGhoul";
            ghoul.transform.localPosition = Vector3.zero;
            ghoul.transform.localRotation = Quaternion.identity;
            Bounds lb = LocalBounds(parent, ghoul);
            if (lb.size.y > 0.1f)
            {
                float u = height / lb.size.y;
                ghoul.transform.localScale = Vector3.one * u;
                Bounds lb2 = LocalBounds(parent, ghoul);
                Vector3 lp = ghoul.transform.localPosition;
                lp.y = -lb2.min.y;
                lp.x = -(lb2.center.x - parent.position.x);
                lp.z = -(lb2.center.z - parent.position.z);
                ghoul.transform.localPosition = lp;
            }
            foreach (var col in ghoul.GetComponentsInChildren<Collider>())
                DungeonCityVisuals.DestroyObject(col);
            foreach (var c in ghoul.GetComponentsInChildren<Component>(true))
            {
                if (c != null && c.GetType().Name == "AnkleGrabberExample"
                    && c is Behaviour b) b.enabled = false;
            }
            // Skinned Mesh darf in Top-Down/Ego nicht weg-culled
            // werden (Bounds sind klein, Kamera schaut schräg).
            foreach (var smr in ghoul.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;
            DungeonMaterialFix.FixUnder(ghoul);
            var animator = ghoul.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var driver = ghoul.AddComponent<GhoulAnimDriver>();
                driver.Init(animator);
            }
            return true;
        }
        catch { return false; }
    }

    // Leuchtende Alien-Kakteen (3D Sci-fi Alien Cactus, URP):
    // Gruppen abseits von Wegen/Flüssen, Ost-Halle (Wildnis) mehr
    // als West (Stadt). Gemessen auf 1,1–2,3 m skaliert, Füße auf
    // y=0, kleiner fester Collider (Pfadfinder läuft drumherum).
    public static void PlaceAlienCacti(Transform parent, bool east, int seed)
    {
        var spots = east
            ? new[]
              {
                  new Vector3(4f, 0f, 52f),  new Vector3(52f, 0f, 52f),
                  new Vector3(52f, 0f, 4f),  new Vector3(4f, 0f, 4f),
                  new Vector3(20f, 0f, 52f), new Vector3(40f, 0f, 4f),
                  new Vector3(20f, 0f, 4f),  new Vector3(40f, 0f, 52f),
              }
            : new[]
              {
                  new Vector3(52f, 0f, 52f), new Vector3(52f, 0f, 6f),
                  new Vector3(4f, 0f, 52f),  new Vector3(16f, 0f, 52f),
                  new Vector3(44f, 0f, 6f),
              };
        var rng = new System.Random(seed + (east ? 777 : 333));
        foreach (var spot in spots)
        {
            int count = 2 + rng.Next(2); // 2-3 pro Gruppe
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = spot + new Vector3(
                    (float)(rng.NextDouble() * 2.4 - 1.2), 0f,
                    (float)(rng.NextDouble() * 2.4 - 1.2));
                if (DungeonPaths.IsOnPath(pos, 1.2f)) continue;
                if (ReturnalBiome.IsInRiver(pos, 1.2f)) continue;
                try
                {
                    string path = AlienCactusPrefabs[rng.Next(AlienCactusPrefabs.Length)];
                    var cactus = InstantiateProp(parent, path, pos,
                        (float)rng.NextDouble() * 360f, 1f);
                    if (cactus == null) return; // Pack fehlt -> gar nichts
                    cactus.name = "PackAlienKaktus";
                    Bounds lb = LocalBounds(parent, cactus);
                    if (lb.size.y > 0.05f)
                    {
                        float targetH = 1.1f + (float)rng.NextDouble() * 1.2f;
                        float u = targetH / lb.size.y;
                        cactus.transform.localScale = Vector3.one * u;
                        Bounds lb2 = LocalBounds(parent, cactus);
                        Vector3 lp = cactus.transform.localPosition;
                        lp.y = -lb2.min.y;
                        cactus.transform.localPosition = lp;
                        // Fester Collider am Stamm (lokale Maße,
                        // Skalierung wirkt mit -> durch u teilen).
                        var cap = cactus.AddComponent<CapsuleCollider>();
                        cap.center = new Vector3(0f, lb2.size.y * 0.4f / u, 0f);
                        cap.height = lb2.size.y * 0.8f / u;
                        cap.radius = Mathf.Min(0.30f, lb2.size.x * 0.22f) / u;
                    }
                    DungeonMaterialFix.FixUnder(cactus);
                }
                catch { }
            }
        }
    }

    // ------------------------------------------------------------
    // Dritte Asset-Runde (Janis, 26.12. 19:55 Uhr).
    // ------------------------------------------------------------

    // Swamper als neuer Gegner-Typ: Sumpf-Monster mit Humanoid-
    // Rig. Clips kommen aus der FBX (falls vorhanden), sonst
    // bewegt der Treiber die Figur prozedural. False = Pack
    // fehlt, dann Code-Figur (WavesFloors).
    public static bool TryBuildSwamper(Transform parent, float height)
    {
        try
        {
            var prefab = LoadPrefab(SwamperPrefab);
            if (prefab == null) return false;
            var swamper = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (swamper == null) swamper = Object.Instantiate(prefab, parent);
            swamper.name = "PackSwamper";
            swamper.transform.localPosition = Vector3.zero;
            swamper.transform.localRotation = Quaternion.identity;
            Bounds lb = LocalBounds(parent, swamper);
            if (lb.size.y > 0.1f)
            {
                float u = height / lb.size.y;
                swamper.transform.localScale = Vector3.one * u;
                Bounds lb2 = LocalBounds(parent, swamper);
                Vector3 lp = swamper.transform.localPosition;
                lp.y = -lb2.min.y;
                lp.x = -(lb2.center.x - parent.position.x);
                lp.z = -(lb2.center.z - parent.position.z);
                swamper.transform.localPosition = lp;
            }
            foreach (var col in swamper.GetComponentsInChildren<Collider>())
                DungeonCityVisuals.DestroyObject(col);
            foreach (var smr in swamper.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;
            DungeonMaterialFix.FixUnder(swamper);
            var animator = swamper.GetComponentInChildren<Animator>();
            if (animator == null) animator = swamper.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // Clips aus der FBX nach Namen sortieren (idle/walk/
            // run/attack/hit), Rest als Fallback.
            AnimationClip idle = null, walk = null, attack = null, hit = null, any = null;
            try
            {
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(SwamperFbx))
                {
                    var clip = obj as AnimationClip;
                    if (clip == null || clip.name.StartsWith("__preview__")) continue;
                    if (any == null) any = clip;
                    string n = clip.name.ToLowerInvariant();
                    if (idle == null && n.Contains("idle")) idle = clip;
                    else if (walk == null && (n.Contains("walk") || n.Contains("run"))) walk = clip;
                    else if (attack == null && (n.Contains("attack") || n.Contains("bite") || n.Contains("hit") && n.Contains("attack"))) attack = clip;
                    else if (hit == null && (n.Contains("hurt") || n.Contains("damage") || n.Contains("gethit"))) hit = clip;
                }
            }
            catch { }
            var driver = swamper.AddComponent<SwamperAnimDriver>();
            driver.Init(animator, idle ?? any, walk ?? any, attack, hit);
            return true;
        }
        catch { return false; }
    }


    // Echter Pack-Busch statt Glow-Klumpen (Janis, 26.12. 21:29:
    // "glow bush sieht auch immernoch kacke aus"): Ultimate-
    // Nature-/Vegetation-Busch, gemessen ~1,1 m, kein Collider.
    // False, wenn kein Pack da ist (Player-Build) – dann baut
    // ReturnalBiome den Code-Busch.
    public static bool TryPlacePackBush(Transform parent, Vector3 pos, int seed)
    {
#if UNITY_EDITOR
        string name = "PackBush" + seed;
        string path = seed % 2 == 0
            ? NatureRoot + "Vegetation/Bushes/Prefabs/UNS_Bush.prefab"
            : "Assets/Vegetation Part1/Prefab/Bush01 Variant.prefab";
        PlaceMeasured(parent, path, pos, (seed * 47) % 360, 1.1f, false, name, 0.4f);
        return parent.Find(name) != null;
#else
        return false;
#endif
    }

    // Ein Deko-Stück aus den neuen Packs: gemessen auf Zielhöhe
    // skaliert, Füße y=0, optional fester Box-Collider (Pfad-
    // finder läuft drumherum), Material-Fix gegen Pink. Steht
    // der Platz auf Weg/Fluss, wird er übersprungen.
    static void PlaceMeasured(Transform parent, string path, Vector3 pos,
                              float rotY, float targetHeight, bool solid,
                              string name, float margin = 1.0f)
    {
        if (DungeonPaths.IsOnPath(pos, margin)) return;
        if (ReturnalBiome.IsInRiver(pos, margin)) return;
        try
        {
            var obj = InstantiateProp(parent, path, pos, rotY, 1f);
            if (obj == null) return;
            obj.name = name;
            Bounds lb = LocalBounds(parent, obj);
            if (lb.size.y <= 0.03f)
            {
                DungeonCityVisuals.DestroyObject(obj);
                return;
            }
            float u = targetHeight / lb.size.y;
            obj.transform.localScale = Vector3.one * u;
            Bounds lb2 = LocalBounds(parent, obj);
            Vector3 lp = obj.transform.localPosition;
            lp.x += pos.x - lb2.center.x;
            lp.z += pos.z - lb2.center.z;
            lp.y -= lb2.min.y;
            obj.transform.localPosition = lp;
            // Pack-Collider raus, eigener passender rein (oder gar
            // keiner bei kleiner Deko wie Pilzen/Blumen).
            DestroyColliders(obj);
            if (solid)
            {
                Bounds placed = LocalBounds(parent, obj);
                var box = obj.AddComponent<BoxCollider>();
                // Lokale Maße: Skalierung wirkt mit -> durch u.
                box.center = new Vector3(0f, placed.size.y * 0.5f / u, 0f);
                box.size = new Vector3(
                    Mathf.Max(0.3f, placed.size.x * 0.8f) / u,
                    placed.size.y / u,
                    Mathf.Max(0.3f, placed.size.z * 0.8f) / u);
            }
            DungeonMaterialFix.FixUnder(obj);
        }
        catch { }
    }

    // Neue Welt-Deko in allen vier Hallen: West = Stadt/Natur,
    // Ost = Crimson/Sci-Fi. north = obere Hallen (Holzhütte nur
    // Nordwest, damit sie nicht doppelt steht).
    public static void PlaceNewWorldAssets(Transform parent, bool east, bool north, int seed)
    {
        var rng = new System.Random(seed + (east ? 4242 : 1717) + (north ? 99 : 0));
        float J() => (float)(rng.NextDouble() * 2.0 - 1.0);
        Vector3 P(float x, float z) => new Vector3(x + J(), 0f, z + J());
        float R() => (float)rng.NextDouble() * 360f;

        if (!east)
        {
            // Stadt-Natur: Fichten/Konifere an den Rändern, echte
            // Stümpfe, Stamm, Büsche, Pilze, Blumentöpfe.
            PlaceMeasured(parent, NatureRoot + "Trees/Fir/Prefabs/UNS_Spruce_01.prefab", P(6f, 52f), R(), 5.5f, true, "PackFichte");
            PlaceMeasured(parent, NatureRoot + "Trees/Fir/Prefabs/UNS_Spruce_02.prefab", P(50f, 52f), R(), 5.0f, true, "PackFichte");
            PlaceMeasured(parent, NatureRoot + "Trees/Fir/Prefabs/UNS_Spruce_01.prefab", P(52f, 18f), R(), 4.6f, true, "PackFichte");
            PlaceMeasured(parent, "Assets/TerrainDemoScene_URP/Prefabs/Trees/Conifer/Conifer.prefab", P(12f, 52f), R(), 6.0f, true, "PackKonifere");
            PlaceMeasured(parent, "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_Overgrown_A.prefab", P(48f, 8f), R(), 1.6f, true, "PackFels");
            PlaceMeasured(parent, "Assets/GreenBugGames/Scan Stump Vol.1/Prefabs/Stump_fresh_prefab.prefab", P(14f, 44f), R(), 0.8f, true, "PackStumpf");
            PlaceMeasured(parent, "Assets/GreenBugGames/Scan Stump Vol.1/Prefabs/Stump_two_prefab.prefab", P(44f, 14f), R(), 0.9f, true, "PackStumpf");
            PlaceMeasured(parent, NatureRoot + "Props/Logs/Prefabs/UNS_Log.prefab", P(20f, 50f), R(), 0.7f, true, "PackStamm");
            PlaceMeasured(parent, NatureRoot + "Props/Logs/Prefabs/UNS_Stump.prefab", P(36f, 50f), R(), 0.8f, true, "PackStumpf");
            PlaceMeasured(parent, NatureRoot + "Vegetation/Bushes/Prefabs/UNS_Bush.prefab", P(8f, 36f), R(), 1.1f, false, "PackBusch");
            PlaceMeasured(parent, NatureRoot + "Vegetation/Bushes/Prefabs/UNS_Bush.prefab", P(48f, 40f), R(), 1.0f, false, "PackBusch");
            PlaceMeasured(parent, "Assets/Vegetation Part1/Prefab/Bush01 Variant.prefab", P(16f, 14f), R(), 1.0f, false, "PackBusch");
            PlaceMeasured(parent, NatureRoot + "Vegetation/Mushrooms/Prefabs/UNS_Mushroom_Patch.prefab", P(10f, 46f), R(), 0.5f, false, "PackPilze");
            PlaceMeasured(parent, NatureRoot + "Vegetation/Flowers/Prefabs/UNS_Flower.prefab", P(24f, 44f), R(), 0.6f, false, "PackBlumen");
            PlaceMeasured(parent, "Assets/Vegetation Part1/Prefab/FlowerPotRed001 Variant.prefab", P(23f, 35f), R(), 0.6f, false, "PackBlumentopf", 0.6f);
            PlaceMeasured(parent, "Assets/Vegetation Part1/Prefab/FlowerPotYellow001 Variant.prefab", P(33f, 35f), R(), 0.6f, false, "PackBlumentopf", 0.6f);
            PlaceMeasured(parent, NatureRoot + "Rocks/River/Prefabs/UNS_Tiny_Rock_01.prefab", P(40f, 46f), R(), 0.7f, true, "PackStein");
            PlaceMeasured(parent, NatureRoot + "Rocks/Forest/Prefabs/UNS_Standard_Rock_01.prefab", P(6f, 24f), R(), 1.8f, true, "PackFels");

            // Holzhütte nur in der Nordwest-Stadt (echtes Haus,
            // gemessen, fest, warme Fenster wie Hausstil).
            if (north)
            {
                PlaceMeasured(parent, WoodCabinPrefab, new Vector3(46f, 0f, 46f),
                              225f, 5.2f, true, "PackHolzhütte", 3.2f);
                var cabin = parent.Find("PackHolzhütte");
                if (cabin != null) HarmonizeVeridianMaterials(cabin.gameObject);
                PackHousePolish(parent, new Vector3(43.9f, 0f, 43.9f),
                    new Vector3(-0.707f, 0f, -0.707f));
            }
        }
        else
        {
            // Crimson/Sci-Fi: RTS-Strukturen, Türme, Wrack-Fahr-
            // zeuge, Klippen, Kakteen/Agaven, tote Stümpfe.
            PlaceMeasured(parent, RtsStructure1, P(8f, 50f), 35f, 4.5f, true, "PackSciFiStruktur", 2.6f);
            PlaceMeasured(parent, RtsStructure2, P(50f, 50f), 200f, 5.0f, true, "PackSciFiStruktur", 2.6f);
            PlaceMeasured(parent, RtsStructure3, P(50f, 8f), 120f, 4.2f, true, "PackSciFiStruktur", 2.6f);
            PlaceMeasured(parent, RtsTurret, P(14f, 40f), R(), 2.6f, true, "PackTurm", 1.6f);
            PlaceMeasured(parent, RtsLaserTower, P(42f, 18f), R(), 3.4f, true, "PackLaserturm", 1.8f);
            PlaceMeasured(parent, RtsVehicle1, P(18f, 12f), 70f, 1.9f, true, "PackWrack", 1.8f);
            PlaceMeasured(parent, RtsVehicle3, P(38f, 44f), 250f, 2.2f, true, "PackWrack", 1.8f);
            PlaceMeasured(parent, NatureRoot + "Rocks/Cliffs/Prefabs/UNS_Rock_Cliff_01.prefab", P(6f, 30f), R(), 3.6f, true, "PackKlippe", 2.0f);
            PlaceMeasured(parent, NatureRoot + "Rocks/Cliffs/Prefabs/UNS_Rock_Cliff_03.prefab", P(52f, 32f), R(), 3.2f, true, "PackKlippe", 2.0f);
            PlaceMeasured(parent, "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_D.prefab", P(28f, 52f), R(), 2.0f, true, "PackFels");
            PlaceMeasured(parent, "Assets/Vegetation Part1/Prefab/BigStraightCactus Variant.prefab", P(10f, 20f), R(), 2.2f, true, "PackKaktus");
            PlaceMeasured(parent, "Assets/Vegetation Part1/Prefab/Cactus01 Variant.prefab", P(46f, 28f), R(), 1.6f, true, "PackKaktus");
            PlaceMeasured(parent, "Assets/Vegetation Part1/Prefab/Agave Variant.prefab", P(24f, 8f), R(), 1.0f, false, "PackAgave");
            PlaceMeasured(parent, "Assets/Vegetation Part1/Prefab/Maguey Variant.prefab", P(34f, 14f), R(), 1.1f, false, "PackAgave");
            PlaceMeasured(parent, "Assets/Vegetation Part1/Prefab/BigCactusSphere01 Variant.prefab", P(16f, 48f), R(), 1.0f, true, "PackKaktus");
            PlaceMeasured(parent, "Assets/GreenBugGames/Scan Stump Vol.1/Prefabs/Stump_old_prefab.prefab", P(30f, 36f), R(), 0.9f, true, "PackStumpf");
            PlaceMeasured(parent, "Assets/GreenBugGames/Scan Stump Vol.1/Prefabs/Stump_nobark_prefab.prefab", P(8f, 8f), R(), 0.8f, true, "PackStumpf");
            PlaceMeasured(parent, NatureRoot + "Vegetation/Mushrooms/Prefabs/UNS_Mushroom_Patch.prefab", P(44f, 48f), R(), 0.5f, false, "PackPilze");
            PlaceMeasured(parent, NatureRoot + "Props/Branches/Prefabs/UNS_Branch.prefab", P(22f, 28f), R(), 0.6f, false, "PackAst");
        }
    }


    // Vierte Asset-Runde (Janis, 26.12. 22:02 Uhr: "ich habe
    // asesets hinzugefuegt. nutze sie"). Neu importiert:
    // - VillagePack: BigHouse/OldHouse/Well/Fence (echte Haeuser).
    // - Holotna Mountain: Baeume/Buesche/Gras/Blumen/Felsen/
    //   Kiesel + Mountain01 als Berg-Kulisse hinter Nord-Hallen.
    //   Demo-Szene/Lightmaps/Terrain ungenutzt.
    // - Free Tree 03: ein echter Baum (Showcase-Szene ungenutzt).
    // - VegetationSpawner: Werkzeug ist Terrain-basiert, unser
    //   Level ist flacher Code - Tool ungenutzt, aber seine
    //   Demo-Baeume (Spruce/Broadleaf) stehen in den Hallen.
    //   Sein TerrainCollider-Compile-Fehler ist durch das
    //   TerrainPhysics-Modul im Manifest behoben.
    // Aussortiert (nichts geloescht): Point-Grass-Renderer
    // (Verteilungs-Tool, Wiese existiert schon), Adaptive
    // Performance (nur Settings, kein Bild), Post-Processing-
    // Paket (URP-Volume existiert), Standard Assets/Environment
    // (keine Prefabs), BK Pure_VolumetricFog (Unity-6-API,
    // blockierte Compile - Ordner liegt im Papierkorb).
    public static void PlaceJanisAssets4(Transform parent, bool east, bool north, int seed)
    {
        var rng = new System.Random(seed + (east ? 777 : 333) + (north ? 55 : 0));
        float J() => (float)(rng.NextDouble() * 2.0 - 1.0);
        Vector3 P(float x, float z) => new Vector3(x + J(), 0f, z + J());
        float R() => (float)rng.NextDouble() * 360f;
        const string Holo = "Assets/Holotna/Mountain/Prefabs/";

        if (!east)
        {
            // Stadt: VillagePack-Haeuser + Brunnen + Zaeune.
            PlaceMeasured(parent, "Assets/VillagePack/BigHouse/BigHousePrefab.prefab",
                          new Vector3(10f, 0f, 48f), 180f, 6.5f, true, "PackVillageBigHouse", 3.5f);
            var big = parent.Find("PackVillageBigHouse");
            if (big != null) HarmonizeVeridianMaterials(big.gameObject);
            PlaceMeasured(parent, "Assets/VillagePack/OldHouse/OldHousePrefab.prefab",
                          new Vector3(44f, 0f, 48f), 180f, 5.5f, true, "PackVillageOldHouse", 3.2f);
            var old = parent.Find("PackVillageOldHouse");
            if (old != null) HarmonizeVeridianMaterials(old.gameObject);
            PlaceMeasured(parent, "Assets/VillagePack/Well/Well.prefab",
                          P(18f, 40f), R(), 1.8f, true, "PackBrunnen", 1.2f);
            PlaceMeasured(parent, "Assets/VillagePack/Fence/FencePrefab.prefab",
                          new Vector3(5f, 0f, 43f), 0f, 1.1f, true, "PackZaun", 0.8f);
            PlaceMeasured(parent, "Assets/VillagePack/Fence/FencePrefab.prefab",
                          new Vector3(9f, 0f, 43f), 0f, 1.1f, true, "PackZaun", 0.8f);
            // Holotna-Natur + Free Tree + Spawner-Demo-Baeume.
            PlaceMeasured(parent, Holo + "Tree01A.prefab", P(52f, 52f), R(), 6.0f, true, "PackHolotnaBaum");
            PlaceMeasured(parent, Holo + "Tree01B.prefab", P(4f, 16f), R(), 5.5f, true, "PackHolotnaBaum");
            PlaceMeasured(parent, "Assets/Free Tree 03/Pref_Tree_03.prefab", P(30f, 52f), R(), 6.5f, true, "PackFreeTree");
            PlaceMeasured(parent, "Assets/VegetationSpawner/_Demo/Prefabs/DemoSpruce.prefab", P(16f, 52f), R(), 6.0f, true, "PackDemoFichte");
            PlaceMeasured(parent, "Assets/VegetationSpawner/_Demo/Prefabs/DemoBroadleaf.prefab", P(48f, 16f), R(), 5.5f, true, "PackDemoBaum");
            PlaceMeasured(parent, Holo + "Bush01.prefab", P(36f, 52f), R(), 1.1f, false, "PackHolotnaBusch");
            PlaceMeasured(parent, Holo + "Grass01A.prefab", P(14f, 36f), R(), 0.6f, false, "PackHolotnaGras");
            PlaceMeasured(parent, Holo + "Grass01B.prefab", P(40f, 36f), R(), 0.6f, false, "PackHolotnaGras");
            PlaceMeasured(parent, Holo + "Flowers01A.prefab", P(22f, 48f), R(), 0.6f, false, "PackHolotnaBlumen");
            PlaceMeasured(parent, Holo + "Flower01B.prefab", P(34f, 44f), R(), 0.6f, false, "PackHolotnaBlumen");
            PlaceMeasured(parent, Holo + "Pebbles01.prefab", P(48f, 36f), R(), 0.5f, true, "PackKiesel");
            PlaceMeasured(parent, Holo + "Rock01.prefab", P(54f, 44f), R(), 1.8f, true, "PackHolotnaFels");
        }
        else
        {
            // Crimson: altes Haus als Ruine, Zaeune, Felsen, tote Natur.
            PlaceMeasured(parent, "Assets/VillagePack/OldHouse/OldHousePrefab.prefab",
                          new Vector3(10f, 0f, 48f), 195f, 5.5f, true, "PackVillageRuine", 3.2f);
            PlaceMeasured(parent, "Assets/VillagePack/Fence/FencePrefab.prefab",
                          new Vector3(15f, 0f, 43f), 8f, 1.1f, true, "PackZaun", 0.8f);
            PlaceMeasured(parent, "Assets/VillagePack/Fence/FencePrefab.prefab",
                          new Vector3(19f, 0f, 43f), -6f, 1.1f, true, "PackZaun", 0.8f);
            PlaceMeasured(parent, "Assets/Free Tree 03/Pref_Tree_03.prefab", P(30f, 52f), R(), 6.5f, true, "PackFreeTree");
            PlaceMeasured(parent, "Assets/VegetationSpawner/_Demo/Prefabs/DemoSpruce.prefab", P(16f, 16f), R(), 6.0f, true, "PackDemoFichte");
            PlaceMeasured(parent, Holo + "Tree01B.prefab", P(52f, 16f), R(), 5.5f, true, "PackHolotnaBaum");
            PlaceMeasured(parent, Holo + "Rock02.prefab", P(52f, 52f), R(), 2.2f, true, "PackHolotnaFels");
            PlaceMeasured(parent, Holo + "Rock01.prefab", P(6f, 16f), R(), 1.8f, true, "PackHolotnaFels");
            PlaceMeasured(parent, Holo + "Pebbles01.prefab", P(36f, 44f), R(), 0.5f, true, "PackKiesel");
            PlaceMeasured(parent, Holo + "Bush01.prefab", P(44f, 36f), R(), 1.1f, false, "PackHolotnaBusch");
            PlaceMeasured(parent, Holo + "Grass01C.prefab", P(24f, 48f), R(), 0.6f, false, "PackHolotnaGras");
        }

        // Berg-Kulisse nur hinter den Nord-Hallen (ausserhalb der
        // Arena, kein Collider, verdeckt keine Wege/Tore).
        if (north)
        {
            PlaceMeasured(parent, Holo + "Mountain01.prefab",
                          new Vector3(27f, 0f, 70f), 20f, 16f, false, "PackBergKulisse", 0f);
            PlaceMeasured(parent, Holo + "Mountain01.prefab",
                          new Vector3(2f, 0f, 72f), 140f, 12f, false, "PackBergKulisse", 0f);
            PlaceMeasured(parent, Holo + "Mountain01.prefab",
                          new Vector3(52f, 0f, 72f), 260f, 13f, false, "PackBergKulisse", 0f);
        }
    }

#endif
}
