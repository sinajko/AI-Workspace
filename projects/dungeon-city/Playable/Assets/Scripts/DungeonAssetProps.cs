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
//   Materialien sind Standard/Built-in – in URP pink, bis Janis sie
//   einmal umstellt (Edit -> Render Pipeline -> Universal Render
//   Pipeline -> Upgrade Project Materials).
// - Idyllic Fantasy Nature (Edenity): echte Bäume (Broadleaf,
//   Willow, Blossom) mit LODs und Collider.
//
// Die Packs müssen in Unity importiert sein (Package Manager ->
// My Assets -> Import). Fehlt ein Pack, passiert still gar nichts:
// Jeder Aufruf fällt dann auf die alte Code-Variante oder das
// andere Pack zurück, ohne Compile-Fehler, ohne NullReference und
// ohne Log-Spam.
//
// NICHT drin: Fantasy Forest (TriForge) – nur heruntergeladen,
// nicht importiert. RPG-Animationen (DoubleL) – die .anim-Clips
// brauchen eine geriggte Figur mit Animator, und die Code-Figuren
// haben weder Rig noch Animator.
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

    // Höhe, auf der der Gridness-Truhen-Deckel über dem Unterteil
    // sitzt (Unterteil + Deckel = eine Truhe). Falls der Deckel in
    // der Szene schwebt oder versinkt, hier anpassen.
    public const float ChestLidHeight = 0.58f;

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

    // Deko-Props aus EMBERHOLD und Lite-Dungeon-Pack in allen Räumen:
    // Tische mit Stühlen, Kessel, Fässer, Kisten, Deko-Truhen,
    // Kohlenbecken, Schränke, Banner. Läuft beim Levelbau
    // ("Dungeon City -> Level in Szene bauen") und im Editor auch
    // bei der Laufzeit-Generierung (FloorController). Fehlt ein Pack,
    // nimmt es das andere oder passiert still gar nichts. Die
    // funktionierenden Truhen (ChestModel, E zum Öffnen) bleiben
    // unberührt – die Pack-Truhen hier sind reine Deko.
    public static void PlaceRoomProps(Transform parent, ArenaRooms.Room[] rooms, int seed)
    {
        if (rooms == null || rooms.Length == 0) return;
        if (FirstAvailable(EmberBarrelPrefab, BarrelPrefab) == null &&
            FirstAvailable(EmberTablePrefab, TablePrefab) == null) return;
        var rng = new System.Random(seed + 4242);
        for (int i = 0; i < rooms.Length; i++)
        {
            var room = rooms[i];
            if (!room.valid) continue;
            // Tischgruppe (nicht im Spawn-Raum 0).
            if (i != 0 && rng.NextDouble() < 0.8) PlaceTableSet(parent, room, rng);
            // Kessel + Töpfe in zwei Räumen.
            if ((i == 1 || i == 4) && rng.NextDouble() < 0.8) PlaceCauldronSet(parent, room, rng);
            // Fässer: zwei pro Raum.
            for (int b = 0; b < 2; b++) PlaceBarrel(parent, room, rng);
            // Deko-Truhe in zwei Räumen.
            if ((i == 2 || i == 5) && rng.NextDouble() < 0.9) PlaceChest(parent, room, rng);
            // Kistenstapel in zwei Räumen.
            if ((i == 0 || i == 3) && rng.NextDouble() < 0.7) PlaceCrateStack(parent, room, rng);
            // Kohlenbecken mit Feuer in zwei Räumen.
            if ((i == 2 || i == 5) && rng.NextDouble() < 0.5) PlaceBrazier(parent, room, rng);
            // Regal/Schrank in zwei Räumen.
            if ((i == 1 || i == 3) && rng.NextDouble() < 0.7) PlaceShelf(parent, room, rng);
            // Banner an der Wand.
            if ((i == 0 || i == 5) && rng.NextDouble() < 0.8) PlaceFlag(parent, room, rng);
        }
    }

    static void PlaceTableSet(Transform parent, ArenaRooms.Room room, System.Random rng)
    {
        Vector3 p = RandomPointInRoom(room, rng, 4f);
        if (KeepOut(p)) return;
        float rot = (float)rng.NextDouble() * 360f;
        string tablePath = FirstAvailable(EmberTablePrefab, TablePrefab);
        string chairPath = FirstAvailable(EmberChairPrefab, ChairPrefab);
        var table = InstantiateProp(parent, tablePath, p, rot, 1f);
        if (table == null) return;
        table.name = "PackTable";
        // Stühle links/rechts vom Tisch, Richtung Tisch.
        Vector3 right = new Vector3(Mathf.Cos(rot * Mathf.Deg2Rad), 0f, -Mathf.Sin(rot * Mathf.Deg2Rad));
        var c1 = InstantiateProp(parent, chairPath, p + right * 1.1f, rot + 90f, 1f);
        if (c1 != null) c1.name = "PackChair";
        var c2 = InstantiateProp(parent, chairPath, p - right * 1.1f, rot - 90f, 1f);
        if (c2 != null) c2.name = "PackChair";
        // Manchmal ein Trank auf dem Tisch (nur Gridness hat Tränke).
        if (rng.NextDouble() < 0.5)
        {
            string potion = rng.NextDouble() < 0.5 ? PotionRedPrefab : PotionBluePrefab;
            var pot = InstantiateProp(parent, potion, p + right * 0.25f + new Vector3(0f, 0.8f, 0.15f), rot, 1f);
            if (pot != null) pot.name = "PackPotion";
        }
    }

    static void PlaceCauldronSet(Transform parent, ArenaRooms.Room room, System.Random rng)
    {
        Vector3 p = RandomPointInRoom(room, rng, 4f);
        if (KeepOut(p)) return;
        float rot = (float)rng.NextDouble() * 360f;
        var cauldron = InstantiateProp(parent, CauldronPrefab, p, rot, 1f);
        if (cauldron == null) return;
        cauldron.name = "PackCauldron";
        var pot = InstantiateProp(parent, PotPrefab, p + new Vector3(0.9f, 0f, 0.4f), rot + 40f, 1f);
        if (pot != null) pot.name = "PackPot";
        if (rng.NextDouble() < 0.5)
        {
            var potion = InstantiateProp(parent, PotionBluePrefab, p + new Vector3(-0.7f, 0f, 0.6f), rot, 1f);
            if (potion != null) potion.name = "PackPotion";
        }
    }

    static void PlaceBarrel(Transform parent, ArenaRooms.Room room, System.Random rng)
    {
        Vector3 p = RandomPointInRoom(room, rng, 3.5f);
        if (KeepOut(p)) return;
        string path = FirstAvailable(EmberBarrelPrefab, BarrelPrefab);
        var barrel = InstantiateProp(parent, path, p, (float)rng.NextDouble() * 360f, 1f);
        if (barrel != null) barrel.name = "PackBarrel";
    }

    static void PlaceChest(Transform parent, ArenaRooms.Room room, System.Random rng)
    {
        Vector3 p = RandomPointInRoom(room, rng, 4f);
        if (KeepOut(p)) return;
        float rot = (float)rng.NextDouble() * 360f;
        // EMBERHOLD-Truhe ist ein Teil; Gridness braucht Unterteil + Deckel.
        var chest = InstantiateProp(parent, EmberChestPrefab, p, rot, 1f);
        if (chest != null) { chest.name = "PackChest"; return; }
        var bottom = InstantiateProp(parent, ChestBottomPrefab, p, rot, 1f);
        if (bottom == null) return;
        bottom.name = "PackChestBottom";
        var top = InstantiateProp(parent, ChestTopPrefab, p + new Vector3(0f, ChestLidHeight, 0f), rot, 1f);
        if (top != null) top.name = "PackChestTop";
    }

    static void PlaceCrateStack(Transform parent, ArenaRooms.Room room, System.Random rng)
    {
        Vector3 p = RandomPointInRoom(room, rng, 4f);
        if (KeepOut(p)) return;
        float rot = (float)rng.NextDouble() * 360f;
        var big = InstantiateProp(parent, EmberCrateMediumPrefab, p, rot, 1f);
        if (big == null) return;
        big.name = "PackCrate";
        var small = InstantiateProp(parent, EmberCrateSmallPrefab, p + new Vector3(0.5f, 0f, 0.5f), rot + 30f, 1f);
        if (small != null) small.name = "PackCrate";
    }

    static void PlaceBrazier(Transform parent, ArenaRooms.Room room, System.Random rng)
    {
        Vector3 p = RandomPointInRoom(room, rng, 4f);
        if (KeepOut(p)) return;
        var brazier = InstantiateProp(parent, EmberBrazierLitPrefab, p, (float)rng.NextDouble() * 360f, 1f);
        if (brazier != null) brazier.name = "PackBrazier";
    }

    static void PlaceShelf(Transform parent, ArenaRooms.Room room, System.Random rng)
    {
        // Regal an der Westwand des Raums, Richtung Raummitte.
        float z = room.min.y + 2f + (float)rng.NextDouble() * Mathf.Max(0.01f, (room.max.y - room.min.y - 4f));
        Vector3 p = new Vector3(room.min.x + 0.9f, 0f, z);
        if (KeepOut(p)) return;
        // Gridness-Regal steht frei; EMBERHOLD-Schrank als Ersatz.
        string path = FirstAvailable(ShelfPrefab, EmberCupboardPrefab);
        var shelf = InstantiateProp(parent, path, p, 90f, 1f);
        if (shelf != null) shelf.name = "PackShelf";
    }

    static void PlaceFlag(Transform parent, ArenaRooms.Room room, System.Random rng)
    {
        Vector3 p = new Vector3(room.min.x + 0.7f, 0f, room.min.y + 0.7f);
        if (KeepOut(p)) return;
        var flag = InstantiateProp(parent, FlagPrefab, p, 45f, 1f);
        if (flag != null) flag.name = "PackFlag";
    }

    // Zufallspunkt im Raum (eigener RNG, damit der Levelbau
    // deterministisch bleibt) – wie ReturnalBiome.RandomPointInRoom.
    // Nicht auf den Steinwegen: Tische, Fässer, Truhen, Kisten und
    // Kessel stehen neben dem Weg, nicht darauf.
    static Vector3 RandomPointInRoom(ArenaRooms.Room room, System.Random rng, float margin)
    {
        Vector3 last = new Vector3((room.min.x + room.max.x) * 0.5f, 0f, (room.min.y + room.max.y) * 0.5f);
        for (int tries = 0; tries < 8; tries++)
        {
            float x = room.min.x + margin + (float)rng.NextDouble() * Mathf.Max(0.01f, (room.max.x - room.min.x - margin * 2f));
            float z = room.min.y + margin + (float)rng.NextDouble() * Mathf.Max(0.01f, (room.max.y - room.min.y - margin * 2f));
            last = new Vector3(x, 0f, z);
            if (!DungeonPaths.IsOnPath(last, 0.5f)) return last;
        }
        return last;
    }

    // Stellen, die frei bleiben müssen: Höhleneingang (Level-2-Bogen),
    // Spieler-Spawn und Safe Room mit Vendor.
    static bool KeepOut(Vector3 p)
    {
        if (Vector3.Distance(p, ReturnalBiome.keepClearPoint) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(0f, 0f, 0f)) < 5f) return true;
        if (Vector3.Distance(p, new Vector3(30f, 0f, 34f)) < 4f) return true;
        return false;
    }
#endif
}
