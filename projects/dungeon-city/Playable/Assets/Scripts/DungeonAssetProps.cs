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
        if (DungeonPaths.IsOnPath(pos, 1f)) return false;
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
        // Außenwände der Arena (Zonen haben 1,5 m Abstand zur Wand):
        // Regale und Banner hängen an den Außenwänden, nicht an den
        // alten Trennlinien mitten in der Halle (die sind seit dem
        // 26.12. weg – Janis: nur Außenwände).
        Vector2 arenaMin = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 arenaMax = new Vector2(float.MinValue, float.MinValue);
        foreach (var room in rooms)
        {
            if (!room.valid) continue;
            arenaMin = new Vector2(Mathf.Min(arenaMin.x, room.min.x - 1.5f), Mathf.Min(arenaMin.y, room.min.y - 1.5f));
            arenaMax = new Vector2(Mathf.Max(arenaMax.x, room.max.x + 1.5f), Mathf.Max(arenaMax.y, room.max.y + 1.5f));
        }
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
            // Regal/Schrank an einer Außenwand.
            if ((i == 1 || i == 3) && rng.NextDouble() < 0.7) PlaceShelf(parent, room, rng, arenaMin, arenaMax);
            // Banner an den Außenwand-Ecken (Südwest- und Nordost-Ecke).
            if (i == 0 && rng.NextDouble() < 0.8) PlaceFlag(parent, new Vector3(arenaMin.x + 0.7f, 0f, arenaMin.y + 0.7f), rng);
            if (i == 5 && rng.NextDouble() < 0.8) PlaceFlag(parent, new Vector3(arenaMax.x - 0.7f, 0f, arenaMax.y - 0.7f), rng);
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

    static void PlaceShelf(Transform parent, ArenaRooms.Room room, System.Random rng, Vector2 arenaMin, Vector2 arenaMax)
    {
        // Regal an einer Außenwand, Richtung Hallenmitte.
        bool west = rng.NextDouble() < 0.5;
        float x = west ? arenaMin.x + 0.9f : arenaMax.x - 0.9f;
        float z = arenaMin.y + 2f + (float)rng.NextDouble() * Mathf.Max(0.01f, (arenaMax.y - arenaMin.y - 4f));
        Vector3 p = new Vector3(x, 0f, z);
        if (KeepOut(p)) return;
        // Gridness-Regal steht frei; EMBERHOLD-Schrank als Ersatz.
        string path = FirstAvailable(ShelfPrefab, EmberCupboardPrefab);
        var shelf = InstantiateProp(parent, path, p, west ? 90f : -90f, 1f);
        if (shelf != null) shelf.name = "PackShelf";
    }

    static void PlaceFlag(Transform parent, Vector3 corner, System.Random rng)
    {
        if (KeepOut(corner)) return;
        var flag = InstantiateProp(parent, FlagPrefab, corner, 45f, 1f);
        if (flag != null) flag.name = "PackFlag";
    }

    // --- Schöne Welt (DungeonWorld): gezielte Prop-Gruppen statt
    // Zufallsstreuung. Die Positionen kommen aus DungeonWorld
    // (per Skript geprüft: nicht auf Wegen/Flüssen/Sonderstellen),
    // deshalb hier kein KeepOut – nur Pack-oder-nichts. ---

    // Banner/Flagge an einem festen Punkt (Marktplatz, Tor).
    public static bool TryPlaceBannerAt(Transform parent, Vector3 pos, float rotY)
    {
        var flag = InstantiateProp(parent, FlagPrefab, pos, rotY, 1f);
        if (flag == null) return false;
        flag.name = "PackBanner";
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

    // Zufallspunkt im Raum (eigener RNG, damit der Levelbau
    // deterministisch bleibt) – wie ReturnalBiome.RandomPointInRoom.
    // Nicht auf den Steinwegen: Tische, Fässer, Truhen, Kisten und
    // Kessel stehen neben dem Weg, nicht darauf. Auch nicht im Fluss.
    static Vector3 RandomPointInRoom(ArenaRooms.Room room, System.Random rng, float margin)
    {
        Vector3 last = new Vector3((room.min.x + room.max.x) * 0.5f, 0f, (room.min.y + room.max.y) * 0.5f);
        for (int tries = 0; tries < 8; tries++)
        {
            float x = room.min.x + margin + (float)rng.NextDouble() * Mathf.Max(0.01f, (room.max.x - room.min.x - margin * 2f));
            float z = room.min.y + margin + (float)rng.NextDouble() * Mathf.Max(0.01f, (room.max.y - room.min.y - margin * 2f));
            last = new Vector3(x, 0f, z);
            if (!DungeonPaths.IsOnPath(last, 0.5f) && !ReturnalBiome.IsInRiver(last, 0.5f)) return last;
        }
        return last;
    }

    // Stellen, die frei bleiben müssen: Höhleneingang (Level-2-Bogen),
    // Spieler-Spawn, Safe Room mit Vendor, Questgeber und Cyborg-Wache.
    static bool KeepOut(Vector3 p)
    {
        if (Vector3.Distance(p, ReturnalBiome.keepClearPoint) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(0f, 0f, 0f)) < 5f) return true;
        if (Vector3.Distance(p, new Vector3(30f, 0f, 34f)) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(24f, 0f, 30f)) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(27f, 0f, 32f)) < 4f) return true;
        // Welt-Deko-Plätze (DungeonWorld): Marktplatz, Lagerfeuer,
        // Brunnen, Park/Ruinen, Friedhof, Karren – keine Zufalls-
        // Tische/Fässer in den Gruppen.
        if (Vector3.Distance(p, new Vector3(27f, 0f, 25f)) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(16.5f, 0f, 6.5f)) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(21.5f, 0f, 34f)) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(17f, 0f, 46f)) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(45.5f, 0f, 6.5f)) < 4f) return true;
        if (Vector3.Distance(p, new Vector3(36f, 0f, 26.8f)) < 4f) return true;
        return false;
    }
#endif
}
