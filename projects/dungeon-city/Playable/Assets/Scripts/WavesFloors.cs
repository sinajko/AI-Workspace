using UnityEngine;

// Enemy art from Janis's 123456.png ("MONSTER SPRITES FOR UNITY"):
// each enemy shows one of these as a camera-facing billboard.
// Melee (ground): brute, hellhound, mech, soldier, blob.
// Flying: kraken, naga, wraith, spider. Boss: the big purple kraken.
public static class EnemySprites
{
    static readonly string[] Melee =
        { "brute_sprite", "enemy_hellhound", "enemy_brute2", "enemy_mech", "enemy_soldier", "enemy_blob" };
    static readonly string[] Flying =
        { "kraken_sprite", "enemy_kraken2", "enemy_naga", "enemy_wraith", "enemy_spider" };

    public static string PickMelee() { return Melee[Random.Range(0, Melee.Length)]; }
    public static string PickFlying() { return Flying[Random.Range(0, Flying.Length)]; }
}

public class WaveManager : MonoBehaviour
{
    public int currentWave = 0;
    public int alive = 0;
    public Transform player;
    public int bossEvery = 5;
    public System.Action OnCleared;
    // Fires on every enemy kill, so the quest giver can count them.
    public static System.Action OnEnemyKilled;
    public Transform contentRoot;
    public ArenaRooms.Room[] rooms;

    // Endless pressure: new enemies keep trickling in, and every
    // 15 kills an Elite spawns (Diablo-style).
    int kills;
    int killsSinceElite;
    int waveKillTarget;
    bool cleared;
    float trickleTimer;
    const float TrickleInterval = 5f;
    const int TrickleCap = 12;
    const int KillsPerElite = 15;

    // Random treasure chests: one spawns every 40 s at a random spot,
    // at most 3 at once, each with a golden beacon so Janis can find it.
    float chestTimer;
    const float ChestInterval = 40f;
    const int ChestCap = 3;
    int chestsAlive;

    public void StartWaves(int floorNumber)
    {
        currentWave = Mathf.Max(0, floorNumber - 1);
        alive = 0;
        Next();
    }

    void Update()
    {
        if (player == null || cleared) return;
        trickleTimer += Time.deltaTime;
        if (trickleTimer >= TrickleInterval && alive < TrickleCap)
        {
            trickleTimer = 0f;
            // Trickle-Nachschub zählt nicht zur Welle (countsTowardWave:
            // false), sonst endet die Welle durch Nachschub-Kills, obwohl
            // Wellengegner noch leben.
            if (SpawnEnemy(Random.value < 0.4f, false, false) != null) alive++;
        }
        // Random chest with real loot inside (gold, heal orb, 50% item).
        chestTimer += Time.deltaTime;
        if (chestTimer >= ChestInterval && chestsAlive < ChestCap)
        {
            chestTimer = 0f;
            SpawnChest();
        }
    }

    void SpawnChest()
    {
        Vector3 pos;
        if (rooms != null && rooms.Length > 0)
        {
            var room = rooms[Random.Range(0, rooms.Length)];
            pos = room.RandomPoint(2f);
        }
        else pos = GetSpawnPosition(8f);
        pos.y = player.position.y;
        if (Vector3.Distance(pos, player.position) < 8f) return;
        var chest = new GameObject("RandomChest");
        if (contentRoot != null) chest.transform.SetParent(contentRoot, true);
        chest.transform.position = pos;
        chest.AddComponent<ChestModel>();
        // Golden beacon pillar above the chest, so it is easy to spot.
        var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "ChestBeacon";
        Object.Destroy(beam.GetComponent<Collider>());
        beam.transform.SetParent(chest.transform, false);
        beam.transform.localPosition = new Vector3(0, 6f, 0);
        beam.transform.localScale = new Vector3(0.3f, 6f, 0.3f);
        var mat = DungeonCityVisuals.CreateMaterial(new Color(1f, 0.8f, 0.1f), true);
        if (mat != null) beam.GetComponent<Renderer>().material = mat;
        chestsAlive++;
        FloatingText.Spawn(pos + Vector3.up * 2.5f, "TRUHE!", new Color(1f, 0.8f, 0.1f));
    }

    // Called by ChestModel when a random chest is opened, so a new one
    // can spawn later (cap is 3 alive at once).
    public void OnChestOpened() { chestsAlive = Mathf.Max(0, chestsAlive - 1); }

    private void Next()
    {
        currentWave++;
        bool bossWave = bossEvery > 0 && currentWave % bossEvery == 0;
        if (bossWave) DungeonHUD.ShowBossCard();
        int count = bossWave ? 1 : 6 + currentWave * 2;
        alive = count;
        waveKillTarget = count;
        kills = 0;
        killsSinceElite = 0;
        cleared = false;
        trickleTimer = 0f;
        chestsAlive = 0;

        for (int i = 0; i < count; i++)
        {
            if (bossWave) SpawnBoss();
            else SpawnEnemy(Random.value < 0.4f);
        }
    }

    public Vector3 GetSpawnPosition(float minimumDistance)
    {
        if (GridPathfinder3D.Instance != null &&
            GridPathfinder3D.Instance.TryGetRandomWalkablePosition(player.position, minimumDistance, out Vector3 position))
            return position;

        Vector2 offset = Random.insideUnitCircle.normalized * Mathf.Max(minimumDistance, 8f);
        return player.position + new Vector3(offset.x, 0f, offset.y);
    }

    // Spawn-Raum: in der Hälfte der Fälle Janis' Raum (Gegner sofort
    // sichtbar), sonst zufällig. So steht er nie in einem leeren Level.
    private ArenaRooms.Room PickSpawnRoom()
    {
        if (rooms != null && rooms.Length > 0 && player != null && Random.value < 0.5f)
        {
            foreach (var r in rooms)
            {
                if (!r.valid) continue;
                if (player.position.x >= r.min.x && player.position.x <= r.max.x &&
                    player.position.z >= r.min.y && player.position.z <= r.max.y)
                    return r;
            }
        }
        return rooms[Random.Range(0, rooms.Length)];
    }

    // Begehbarer Spawnpunkt im Raum: bis zu 8 Versuche, sonst der erste
    // Punkt (der Pfadfinder sucht dann selbst eine begehbare Zelle).
    // Nicht auf den Steinwegen: Die Wege bleiben frei, damit Janis
    // und die Gegner sich dort begegnen, statt dass Gegner darauf
    // spawnen und im Weg stehen.
    private Vector3 WalkablePointInRoom(ArenaRooms.Room room)
    {
        Vector3 p = room.RandomPoint(2f);
        GridPathfinder3D grid = GridPathfinder3D.Instance;
        if (grid == null) return p;
        for (int i = 0; i < 8; i++)
        {
            Vector3 cand = i == 0 ? p : room.RandomPoint(2f);
            if (grid.IsWalkableAt(cand) && !DungeonPaths.IsOnPath(cand, 0.5f)) return cand;
            p = cand;
        }
        return p;
    }

    private GameObject SpawnEnemy(bool flying, bool forceElite = false, bool countsTowardWave = true)
    {
        if (player == null) return null;

        GameObject enemy;
        // Per-type stats: the fast chameleon and the heavy ghoul are
        // real enemy types now, not just colour variants.
        float typeSpeed = 2.6f;
        float typeHP = 1f;
        if (flying)
        {
            // Flying enemy is a kraken: purple head, glowing pink eyes,
            // 8 tentacles. (Janis's octopus concept art.) Haut: glänzende
            // violette Haut mit Saugnapf-Punkten statt flachem Lila.
            enemy = KrakenBuilder.Build("Enemy_Kraken", 1.3f, new Color(0.35f, 0.1f, 0.5f), new Color(1f, 0.25f, 0.75f), EnemySkinTextures.GetKraken());
            typeSpeed = 3.2f;
            var sc = enemy.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.center = new Vector3(0, 0.7f, 0);
            sc.radius = 0.6f;
        }
        else
        {
            // Melee enemy: one of three types, picked at random.
            // Fast chameleon, heavy ghoul, or the standard brute.
            // Each type gets its own size, speed, health and colours.
            // The real 3D figures from the art come later.
            float roll = Random.value;
            float height;
            float radius;
            if (roll < 0.35f)
            {
                // Fast chameleon: small, quick, less health. Haut: grüne
                // Schuppen statt flachem Dunkelgrün.
                height = 1.6f; radius = 0.35f;
                typeSpeed = 3.6f; typeHP = 0.7f;
                enemy = HumanoidBuilder.Build("Enemy_Chameleon", height,
                    new Color(0.10f, 0.25f, 0.15f), new Color(0.2f, 1f, 0.6f),
                    2, false, true, false, default(Color), EnemySkinTextures.GetChameleon());
            }
            else if (roll < 0.65f)
            {
                // Heavy ghoul: big, slow, lots of health. Haut: blass
                // graugrüne, fleckige, verrottete Haut.
                height = 2.2f; radius = 0.5f;
                typeSpeed = 1.9f; typeHP = 1.8f;
                enemy = HumanoidBuilder.Build("Enemy_Ghoul", height,
                    new Color(0.25f, 0.08f, 0.12f), new Color(1f, 0.2f, 0.6f),
                    2, false, true, false, default(Color), EnemySkinTextures.GetGhoul());
            }
            else
            {
                // Standard brute, as before: a humanoid figure with
                // head, torso, arms, legs and weapon, walk animation
                // included. Three dark colour variants (never flat red).
                // Haut: dunkle Rüstungsplatten, leicht in der jeweiligen
                // Variantenfarbe getönt.
                height = 1.9f; radius = 0.4f;
                Color[] bruteBodies = {
                    new Color(0.13f, 0.13f, 0.16f),
                    new Color(0.20f, 0.10f, 0.30f),
                    new Color(0.25f, 0.12f, 0.08f) };
                Color[] bruteAccents = {
                    new Color(0.2f, 1f, 0.3f),
                    new Color(1f, 0.3f, 0.8f),
                    new Color(1f, 0.5f, 0.1f) };
                int v = Random.Range(0, 3);
                enemy = HumanoidBuilder.Build("Enemy_Melee", height, bruteBodies[v], bruteAccents[v],
                    2, false, true, false, default(Color), EnemySkinTextures.GetBrute(v));
            }
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = "Shadow";
            shadow.transform.SetParent(enemy.transform, false);
            shadow.transform.localPosition = new Vector3(0, 0.03f, 0);
            float shadowScale = 0.9f * (height / 1.9f);
            shadow.transform.localScale = new Vector3(shadowScale, 0.05f, shadowScale);
            Object.Destroy(shadow.GetComponent<Collider>());
            Renderer shadowRenderer = shadow.GetComponent<Renderer>();
            if (shadowRenderer != null)
                shadowRenderer.material = DungeonCityVisuals.CreateMaterial(new Color(0.02f, 0.02f, 0.03f), true);
            var cap = enemy.AddComponent<CapsuleCollider>();
            cap.isTrigger = true; cap.height = height - 0.2f; cap.center = new Vector3(0, (height - 0.2f) / 2f, 0); cap.radius = radius;
        }
        if (contentRoot != null) enemy.transform.SetParent(contentRoot, true);
        // Spawn in einem Raum – in der Hälfte der Fälle in Janis' Raum
        // (damit er die Gegner sofort sieht), sonst zufällig. Der Punkt
        // muss begehbar sein: Seit den Pack-Props/Bäumen stehen überall
        // Collider (Stämme, Tische, Fässer) – ein Gegner, der in einem
        // Stamm spawnt, findet keinen Weg raus und steht nur rum.
        ArenaRooms.Room room = default;
        bool hasRoom = rooms != null && rooms.Length > 0;
        if (hasRoom) room = PickSpawnRoom();
        // Spawn on the player's floor: same x/z room, but y follows the
        // player, so enemies also appear on level 2 when he is down there.
        // The x/z pathfinding grid matches level 2 exactly (identical
        // layout), so they can chase him down there too.
        Vector3 spawnPos = hasRoom ? WalkablePointInRoom(room) : GetSpawnPosition(7f);
        spawnPos.y = player.position.y;
        enemy.transform.position = spawnPos;

        Collider collider = enemy.GetComponent<Collider>();
        Rigidbody body = enemy.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;

        // Diablo-style elite: 12% chance, bigger, 3x HP, guaranteed item.
        bool elite = forceElite || Random.value < 0.12f;
        if (elite)
        {
            enemy.name = "Elite_" + enemy.name;
            enemy.transform.localScale = Vector3.one * 1.35f;
        }

        Health health = enemy.AddComponent<Health>();
        health.Initialize(Mathf.RoundToInt((60 + currentWave * 6) * typeHP * (elite ? 3 : 1)));
        EnemyDropEmitter drops = enemy.AddComponent<EnemyDropEmitter>();
        drops.xpAmount = (8 + currentWave * 2) * (elite ? 3 : 1);
        drops.minGold = (2 + currentWave) * (elite ? 2 : 1);
        drops.maxGold = (6 + currentWave * 2) * (elite ? 2 : 1);
        drops.itemDropChance = elite ? 1f : 0.14f;
        EnemyAI ai = enemy.AddComponent<EnemyAI>();
        ai.moveSpeed = typeSpeed;
        if (hasRoom) { ai.hasRoom = true; ai.roomMin = room.min; ai.roomMax = room.max; }
        BindDeath(enemy, countsTowardWave);
        return enemy;
    }

    // One Elite after every 15 kills: bigger, 3x HP, guaranteed item.
    void SpawnElite()
    {
        GameObject elite = SpawnEnemy(false, true, false);
        if (elite == null) return;
        alive++;
        FloatingText.Spawn(elite.transform.position + Vector3.up * 2.2f,
            "ELITE!", new Color(1f, 0.8f, 0.1f));
    }

    private void SpawnBoss()
    {
        if (player == null) return;

        // Boss as a giant kraken: real 3D body, 3.4 m tall. Haut: die
        // gleiche glänzende violette Haut wie die fliegenden Kraken.
        GameObject boss = KrakenBuilder.Build("DungeonCity_Boss", 3.4f, new Color(0.35f, 0.1f, 0.5f), new Color(1f, 0.25f, 0.75f), EnemySkinTextures.GetKraken());
        if (contentRoot != null) boss.transform.SetParent(contentRoot, true);
        // Boss auf Janis' Etage spawnen (wie SpawnEnemy): sonst steht er
        // auf Floor 1 (y=0), während Janis auf Level 2 kämpft.
        Vector3 bossPos = GetSpawnPosition(10f);
        bossPos.y = player.position.y;
        boss.transform.position = bossPos;

        // Boss entrance: camera pulls back so the whole kraken fits in frame.
        CameraDirector.BossZoom();

        var cap = boss.AddComponent<CapsuleCollider>();
        cap.isTrigger = true; cap.height = 2.8f; cap.center = new Vector3(0, 1.4f, 0); cap.radius = 0.7f;
        Collider collider = boss.GetComponent<Collider>();
        Rigidbody body = boss.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;

        Health health = boss.AddComponent<Health>();
        health.Initialize(350 + currentWave * 12);
        EnemyDropEmitter drops = boss.AddComponent<EnemyDropEmitter>();
        drops.isBoss = true;
        drops.xpAmount = 80 + currentWave * 10;
        drops.minGold = 30 + currentWave * 5;
        drops.maxGold = 55 + currentWave * 8;
        drops.itemDropChance = 1f;
        boss.AddComponent<BossController>();
        BindDeath(boss);
    }

    // countsTowardWave=false für Trickle- und Elite-Nachschub: Nur die
    // Gegner zählen, die Next() für diese Welle gespawnt hat. Sonst endet
    // die Welle, sobald genug Nachschub gestorben ist, obwohl Wellengegner
    // noch leben (Portal spawnt zu früh).
    private void BindDeath(GameObject enemy, bool countsTowardWave = true)
    {
        Health health = enemy.GetComponent<Health>();
        if (health == null) return;
        health.OnDeath += () =>
        {
            alive = Mathf.Max(0, alive - 1);
            OnEnemyKilled?.Invoke();
            killsSinceElite++;
            if (killsSinceElite >= KillsPerElite)
            {
                killsSinceElite = 0;
                SpawnElite();
            }
            if (countsTowardWave)
            {
                kills++;
                if (kills >= waveKillTarget)
                {
                    cleared = true;
                    OnCleared?.Invoke();
                }
            }
        };
    }
}

public class FloorController : MonoBehaviour
{
    public int floorIndex = 1;
    public int totalFloors = 5;
    public int baseSeed = 12345;
    public FloorTheme theme = FloorTheme.Fire;
    public LayoutMode layout = LayoutMode.Open;
    [Min(0.2f)] public float pathCellSize = 1f;

    private DungeonGenerator generator;
    private WaveManager waves;
    private SpecialRooms specialRooms;
    private GridPathfinder3D pathfinder;
    private Transform contentRoot;
    private Transform portal;

    private void Awake()
    {
        GameObject content = new GameObject("FloorContent");
        content.transform.SetParent(transform, false);
        contentRoot = content.transform;

        generator = GetComponent<DungeonGenerator>() ?? gameObject.AddComponent<DungeonGenerator>();
        waves = GetComponent<WaveManager>() ?? gameObject.AddComponent<WaveManager>();
        specialRooms = GetComponent<SpecialRooms>() ?? gameObject.AddComponent<SpecialRooms>();
        pathfinder = GetComponent<GridPathfinder3D>() ?? gameObject.AddComponent<GridPathfinder3D>();
    }

    private void Start()
    {
        BuildFloor();
    }

    private void BuildFloor()
    {
        // Hand-built level in the scene ("Dungeon City / Level in Szene
        // bauen")? Use it as-is instead of generating a new one, so
        // everything Janis moved, copied or deleted stays put.
        LevelData sceneLevel = FindObjectOfType<LevelData>();
        if (sceneLevel != null)
        {
            UseSceneLevel(sceneLevel);
            return;
        }

        ClearFloorContent();

        ThemeProfile themeProfile = ThemeProfile.Make(theme);
        themeProfile.Apply();

        generator.contentRoot = contentRoot;
        generator.theme = themeProfile;
        generator.layout = layout;
        generator.Build(baseSeed + floorIndex * 1337);

        // Nur noch Außenwände (keine Trennwände mehr, Janis 26.12.)
        // + 6 Raum-Zonen als Spawn-/Wellen-Zonen.
        float minX = -generator.tileSize * 0.5f;
        float minZ = -generator.tileSize * 0.5f;
        float maxX = generator.width * generator.tileSize - generator.tileSize * 0.5f;
        float maxZ = generator.height * generator.tileSize - generator.tileSize * 0.5f;
        ArenaRooms.Room[] floorRooms = ArenaRooms.Build(contentRoot, minX, minZ, maxX, maxZ);

        // Returnal biome: meadow, alien trees, ruined houses, broken
        // playground and wrecked cars. Built before the pathfinding grid
        // rebuild, so enemies route around the solid props.
        ReturnalBiome.keepClearPoint = CaveLevel.Entrance;
        ReturnalBiome.Build(contentRoot, floorRooms, baseSeed + floorIndex * 1337);
        ReturnalBiome.BuildCity(contentRoot, floorRooms, baseSeed + floorIndex * 1337);

#if UNITY_EDITOR
        // Im Editor (Play ohne Szenen-Level) dieselben Pack-Props wie
        // beim Levelbau – im Player-Build fällt das weg, dann bleibt
        // der Code-Level. Fehlt das Pack, passiert still nichts.
        DungeonAssetProps.PlaceRoomProps(contentRoot, floorRooms, baseSeed + floorIndex * 1337);
        DungeonAssetProps.PlaceInfernoBossArea(contentRoot, floorRooms, baseSeed + floorIndex * 1337);
#endif

        // Underground cave level below the arena (rock arch entrance,
        // houses + kraken enemies down there, exit portal back up).
        CaveLevel.Build(contentRoot, baseSeed + floorIndex * 1337);

        specialRooms.contentRoot = contentRoot;
        Vector3 center = new Vector3(generator.width * generator.tileSize * 0.5f, 0f,
                                     generator.height * generator.tileSize * 0.5f);
        if (floorIndex % 5 == 0)
            specialRooms.BuildBossArena(center);
        else if (floorIndex % 3 == 0)
            specialRooms.BuildTreasureRoom(center + new Vector3(3f, 0f, 3f));
        else if (floorIndex % 2 == 0)
            specialRooms.BuildSpikeTrapRoom(center + new Vector3(-15f, 0f, -15f));
        else
            specialRooms.BuildSafeRoom(center + new Vector3(0f, 0f, 4f));

        float mapWidth = generator.width * generator.tileSize;
        float mapHeight = generator.height * generator.tileSize;
        Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (playerTransform != null)
            playerTransform.position = new Vector3(0f, 1f, 0f);

        pathfinder.Configure(
            new Vector3(-generator.tileSize * 0.5f, 0f, -generator.tileSize * 0.5f),
            Mathf.CeilToInt(mapWidth / pathCellSize),
            Mathf.CeilToInt(mapHeight / pathCellSize),
            pathCellSize);
        pathfinder.RebuildGrid();

        RestoreBiomeScripts();

        waves.contentRoot = contentRoot;
        waves.rooms = floorRooms;
        waves.player = playerTransform;
        waves.OnCleared = SpawnPortal;
        if (waves.player == null)
        {
            Debug.LogError("FloorController: Kein Player mit Tag 'Player' gefunden.", this);
            return;
        }
        waves.StartWaves(floorIndex);
    }

    // Play with a hand-built scene level: floor, walls, rooms, biome,
    // city, cave and safe room already exist in the scene. Only the
    // pathfinding grid (rebuilt from the scene colliders, so moved walls
    // count) and the waves still need to start.
    private void UseSceneLevel(LevelData level)
    {
        contentRoot = level.transform;

        // Steinwege aus der Szene wieder eintragen (ArenaRooms.Build
        // läuft hier nicht – die Wege stehen aber schon in der Szene,
        // und Spawns sollen sie meiden).
        DungeonPaths.SetSegments(level.pathA, level.pathB);

        ArenaRooms.Room[] floorRooms = new ArenaRooms.Room[level.roomMins.Length];
        for (int i = 0; i < floorRooms.Length; i++)
            floorRooms[i] = new ArenaRooms.Room { valid = true, min = level.roomMins[i], max = level.roomMaxs[i] };

        Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (playerTransform != null)
            playerTransform.position = new Vector3(0f, 1f, 0f);

        pathfinder.Configure(new Vector3(level.minX, 0f, level.minZ),
            level.mapCellsX, level.mapCellsZ, level.cellSize);
        pathfinder.RebuildGrid();

        RestoreBiomeScripts();

        waves.contentRoot = contentRoot;
        waves.rooms = floorRooms;
        waves.player = playerTransform;
        waves.OnCleared = SpawnPortal;
        if (waves.player == null)
        {
            Debug.LogError("FloorController: Kein Player mit Tag 'Player' gefunden.", this);
            return;
        }
        waves.StartWaves(floorIndex);
    }

    // Selbstheilung für Glühwürmchen, Sonnenstrahlen und Wasser: In der
    // Szene stehen 70 Firefly- und 12 SunRay-Objekte mit FireflyDrift-
    // bzw. FaceCameraY-Skripten, dazu 8 RiverWater-Planes + 1 Becken
    // (WaterSurface), 16 RiverSparkle-Glitzerpunkte (RiverSparkle)
    // und 4 BasinSparkle-Glitzerpunkte (WaterSparkle).
    // Die alten Namen PondWater/PondSparkle bleiben drin, damit ein
    // noch nicht neu gebautes Level (mit den alten Teichen) auch
    // weiterläuft, bis Janis neu baut. Nach dem Asset-Umbau meldet
    // Unity 68× "The referenced script (Unknown) is missing" – die
    // Referenzen sind beim Levelbau im Compile-Flux stale geworden,
    // die Motten driften nicht mehr. Bis Janis das Level neu baut,
    // hängen wir die Skripte hier zur Laufzeit wieder an. Harmlos,
    // wenn sie schon da sind (dann passiert gar nichts).
    private void RestoreBiomeScripts()
    {
        if (contentRoot == null) return;
        foreach (Transform t in contentRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Firefly" && t.GetComponent<FireflyDrift>() == null)
            {
                var drift = t.gameObject.AddComponent<FireflyDrift>();
                drift.phase = Random.Range(0f, 6.28f);
                drift.speed = Random.Range(0.3f, 0.8f);
            }
            else if (t.name == "SunRay" && t.GetComponent<FaceCameraY>() == null)
            {
                t.gameObject.AddComponent<FaceCameraY>();
            }
            else if ((t.name == "PondWater" || t.name == "RiverWater") && t.GetComponent<WaterSurface>() == null)
            {
                // Fluss-Planes scrollen in Flussrichtung (v-Achse),
                // Teich-Scheiben behalten den Standard-Scroll.
                var ws = t.gameObject.AddComponent<WaterSurface>();
                if (t.name == "RiverWater")
                {
                    ws.scrollX = 0.005f;
                    ws.scrollY = 0.06f;
                    ws.pulse = 0.005f;
                }
            }
            else if (t.name == "RiverSparkle" && t.GetComponent<RiverSparkle>() == null && t.GetComponent<WaterSparkle>() == null)
            {
                // Nächste RiverWater-Plane suchen: Ihre Rotation gibt
                // die Flussrichtung, ihre Länge die Treibstrecke.
                // Das Becken-Wasser (Zylinder, localScale.y < 0,5)
                // ist kein Fluss – das gehört zu BasinSparkle.
                Transform nearest = null;
                float best = float.MaxValue;
                foreach (Transform w in contentRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (w.name != "RiverWater") continue;
                    if (w.localScale.y < 0.5f) continue;
                    float d = Vector3.Distance(
                        new Vector3(w.localPosition.x, 0f, w.localPosition.z),
                        new Vector3(t.localPosition.x, 0f, t.localPosition.z));
                    if (d < best) { best = d; nearest = w; }
                }
                var drift = t.gameObject.AddComponent<RiverSparkle>();
                if (nearest != null)
                {
                    Vector3 dir = nearest.rotation * Vector3.forward;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
                    dir.Normalize();
                    float len = Mathf.Max(1f, nearest.localScale.z * 10f);
                    drift.dir = dir;
                    drift.length = len;
                    drift.start = nearest.localPosition - dir * (len * 0.5f);
                    drift.start.y = 0.1f;
                }
                else
                {
                    drift.start = t.localPosition;
                    drift.dir = Vector3.forward;
                    drift.length = 10f;
                }
                drift.speed = Random.Range(0.5f, 0.9f);
                drift.phase = Random.Range(0f, 4f);
            }
            else if (t.name == "BasinSparkle" && t.GetComponent<WaterSparkle>() == null)
            {
                // Becken-Glitzer kreist um die Beckenmitte (WaterSparkle,
                // nicht RiverSparkle – der treibt flussabwärts und würde
                // hier dagegen arbeiten). Das Becken-Wasser ist der
                // RiverWater-Zylinder (flach, localScale.y < 0,5),
                // die Fluss-Planes sind hochkant (localScale.y = 1).
                Transform nearest = null;
                float best = float.MaxValue;
                foreach (Transform w in contentRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (w.name != "RiverWater") continue;
                    if (w.localScale.y >= 0.5f) continue;
                    float d = Vector3.Distance(
                        new Vector3(w.localPosition.x, 0f, w.localPosition.z),
                        new Vector3(t.localPosition.x, 0f, t.localPosition.z));
                    if (d < best) { best = d; nearest = w; }
                }
                var sparkle = t.gameObject.AddComponent<WaterSparkle>();
                if (nearest != null)
                {
                    sparkle.center = nearest.localPosition;
                    sparkle.radius = Mathf.Max(0.3f, Vector3.Distance(
                        new Vector3(nearest.localPosition.x, 0f, nearest.localPosition.z),
                        new Vector3(t.localPosition.x, 0f, t.localPosition.z)));
                    sparkle.angle = Mathf.Atan2(
                        t.localPosition.z - nearest.localPosition.z,
                        t.localPosition.x - nearest.localPosition.x);
                }
                sparkle.height = t.localPosition.y;
                sparkle.speed = Random.Range(0.1f, 0.25f);
            }
            else if (t.name == "PondSparkle" && t.GetComponent<WaterSparkle>() == null)
            {
                // Nächsten Teich suchen, damit der Glitzerpunkt wieder
                // um die richtige Mitte kreist.
                Transform nearest = null;
                float best = float.MaxValue;
                foreach (Transform w in contentRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (w.name != "PondWater") continue;
                    float d = Vector3.Distance(
                        new Vector3(w.localPosition.x, 0f, w.localPosition.z),
                        new Vector3(t.localPosition.x, 0f, t.localPosition.z));
                    if (d < best) { best = d; nearest = w; }
                }
                var sparkle = t.gameObject.AddComponent<WaterSparkle>();
                if (nearest != null)
                {
                    sparkle.center = nearest.localPosition;
                    sparkle.radius = Mathf.Max(0.3f, Vector3.Distance(
                        new Vector3(nearest.localPosition.x, 0f, nearest.localPosition.z),
                        new Vector3(t.localPosition.x, 0f, t.localPosition.z)));
                    sparkle.angle = Mathf.Atan2(
                        t.localPosition.z - nearest.localPosition.z,
                        t.localPosition.x - nearest.localPosition.x);
                }
                sparkle.height = t.localPosition.y;
                sparkle.speed = Random.Range(0.1f, 0.25f);
            }
        }
    }

    private void ClearFloorContent()
    {
        portal = null;
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            GameObject child = contentRoot.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    private void SpawnPortal()
    {
        if (portal != null) return;
        GameObject portalObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        portalObject.name = "NextFloorPortal";
        if (contentRoot != null) portalObject.transform.SetParent(contentRoot, true);
        Collider collider = portalObject.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        portal = portalObject.transform;
        portal.position = new Vector3(0f, 0.1f, 3f);
        portal.localScale = new Vector3(1.4f, 0.2f, 1.4f);

        Renderer renderer = portal.GetComponent<Renderer>();
        if (renderer != null)
        {
            Material material = DungeonCityVisuals.CreateTexturedMaterial("neon_veins");
            if (material == null) material = DungeonCityVisuals.CreateMaterial(new Color(0.3f, 0.7f, 1f, 0.8f), true);
            if (material != null) renderer.material = material;
        }

        portalObject.AddComponent<PortalNext>().controller = this;

        // Cyan glow spilling from the portal.
        DungeonLights.AddGlowLight(contentRoot, new Vector3(0f, 1.5f, 3f),
            new Color(0.2f, 0.8f, 1f), 10f, 2f);
    }

    public void NextFloor()
    {
        if (floorIndex >= totalFloors)
        {
            Debug.Log("Dungeon City: Run complete!");
            return;
        }

        DungeonAudio.PlayPortal();
        floorIndex++;
        theme = (FloorTheme)(((int)theme + 1) % 5);
        layout = (LayoutMode)(((int)layout + 1) % 3);
        BuildFloor();
    }
}

public class PortalNext : MonoBehaviour
{
    public FloorController controller;

    private void Update()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || controller == null) return;

        if (Vector3.Distance(player.transform.position, transform.position) < 1.5f &&
            Input.GetKeyDown(KeyCode.E))
            controller.NextFloor();
    }
}