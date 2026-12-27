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
    const int TrickleCap = 16; // Map doppelt so groß: etwas mehr Nachschub
    const int KillsPerElite = 15;

    // Random treasure chests: one spawns every 40 s at a random spot,
    // at most 3 at once, each with a golden beacon so Janis can find it.
    float chestTimer;
    const float ChestInterval = 40f;
    const int ChestCap = 5; // Map doppelt so groß: mehr Truhen verteilt
    int chestsAlive;

    public void StartWaves(int floorNumber)
    {
        currentWave = Mathf.Max(0, floorNumber - 1);
        alive = 0;
        Next();
    }

    // Nächste Welle auf derselben Ebene (Eine-Ebenen-Modus, Level 2
    // deaktiviert – siehe FloorController.OneBigLevel).
    public void NextWave()
    {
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
            // Nicht in Felsen/Props spawnen (Innen-Felsen haben
            // jetzt Collider, das Grid kennt sie): bis zu 8
            // begehbare Kandidaten versuchen, sonst keine Truhe.
            var grid = GridPathfinder3D.Instance;
            if (grid != null)
            {
                bool walkable = grid.IsWalkableAt(pos);
                for (int i = 0; i < 8 && !walkable; i++)
                {
                    pos = room.RandomPoint(2f);
                    walkable = grid.IsWalkableAt(pos);
                }
                if (!walkable) return;
            }
        }
        else pos = GetSpawnPosition(8f);
        // Truhe auf den Boden (vorher Spieler-Y = 1 m schwebend).
        pos.y = DungeonGrounding.GroundY(pos, 0f, 0f);
        Vector3 chestDelta = pos - player.position;
        chestDelta.y = 0f;
        if (chestDelta.magnitude < 8f) return;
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
        // Wellen-Sound (Janis, 26.12.): kurzer dunkler Sting bei
        // jeder Welle, Boss-Gebrüll statt Sting bei der Boss-Welle.
        // Boss-Gebruell kommt positionsgenau beim SpawnBoss
        // (nur hoerbar, wenn der Boss in der Naehe ist) statt
        // global vom Spawn aus (Janis, 26.12. 22:24).
        if (!bossWave) DungeonAudio.PlayWaveStart();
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
        // Sonst eine Zone in Spielernähe (Map ist jetzt 120x120,
        // 24 Zonen – Gegner am anderen Ende der Welt wären leer
        // statt bedrohlich). Fallback: irgendeine Zone.
        var near = new System.Collections.Generic.List<ArenaRooms.Room>();
        foreach (var r in rooms)
        {
            if (!r.valid) continue;
            Vector2 c = (r.min + r.max) * 0.5f;
            float dx = c.x - player.position.x;
            float dz = c.y - player.position.z;
            if (dx * dx + dz * dz <= 55f * 55f) near.Add(r);
        }
        if (near.Count > 0) return near[Random.Range(0, near.Count)];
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
            if (roll < 0.30f)
            {
                // Fast chameleon: small, quick, less health. Haut: grüne
                // Schuppen statt flachem Dunkelgrün.
                height = 1.6f; radius = 0.35f;
                typeSpeed = 3.6f; typeHP = 0.7f;
                // Asset statt Code-Figur (Janis, 26.12. 23:39):
                // schneller Ghoul-Pack, Code nur Fallback.
                enemy = new GameObject("Enemy_Chameleon");
                bool fastPack = false;
#if UNITY_EDITOR
                fastPack = DungeonAssetProps.TryBuildGhoul(enemy.transform, height);
#endif
                if (!fastPack)
                {
                    var fast = HumanoidBuilder.Build("ChameleonVisual", height,
                        new Color(0.10f, 0.25f, 0.15f), new Color(0.2f, 1f, 0.6f),
                        2, false, true, false, default(Color), EnemySkinTextures.GetChameleon());
                    fast.transform.SetParent(enemy.transform, false);
                }
            }
            else if (roll < 0.55f)
            {
                // Heavy ghoul: big, slow, lots of health. Seit
                // 26.12. echtes animiertes Monster (MonsterMutant
                // 7) statt Code-Figur; ohne Pack Code-Ghul wie
                // bisher (blass graugrüne, verrottete Haut).
                height = 2.2f; radius = 0.5f;
                typeSpeed = 1.9f; typeHP = 1.8f;
                enemy = new GameObject("Enemy_Ghoul");
                bool mutant = false;
#if UNITY_EDITOR
                mutant = DungeonAssetProps.TryBuildMutant(enemy.transform, height);
#endif
                if (!mutant)
                {
                    var ghoul = HumanoidBuilder.Build("GhoulVisual", height,
                        new Color(0.25f, 0.08f, 0.12f), new Color(1f, 0.2f, 0.6f),
                        2, false, true, false, default(Color), EnemySkinTextures.GetGhoul());
                    ghoul.transform.SetParent(enemy.transform, false);
                }
            }
            else if (roll < 0.75f)
            {
                // Ghoul / AnkleGrabber (Janis-Asset 26.12. 16:59):
                // kleines, schnelles Beißer-Wesen, wenig Leben.
                // Ohne Pack kleine dunkle Code-Figur.
                height = 1.05f; radius = 0.35f;
                typeSpeed = 3.9f; typeHP = 0.55f;
                enemy = new GameObject("Enemy_AnkleGhoul");
                bool ghoulPack = false;
#if UNITY_EDITOR
                ghoulPack = DungeonAssetProps.TryBuildGhoul(enemy.transform, height);
#endif
                if (!ghoulPack)
                {
                    var small = HumanoidBuilder.Build("GhoulVisual", height,
                        new Color(0.30f, 0.10f, 0.10f), new Color(1f, 0.3f, 0.2f),
                        2, false, true, false, default(Color), EnemySkinTextures.GetGhoul());
                    small.transform.SetParent(enemy.transform, false);
                }
            }
            else if (roll < 0.90f)
            {
                // Swamper (Janis-Asset 26.12. 19:55): Sumpf-
                // Monster, mittelgroß, zäh. Ohne Pack Code-Figur.
                height = 2.0f; radius = 0.45f;
                typeSpeed = 2.4f; typeHP = 1.25f;
                enemy = new GameObject("Enemy_Swamper");
                bool swamperPack = false;
#if UNITY_EDITOR
                swamperPack = DungeonAssetProps.TryBuildSwamper(enemy.transform, height);
#endif
                if (!swamperPack)
                {
                    var swamp = HumanoidBuilder.Build("SwamperVisual", height,
                        new Color(0.16f, 0.22f, 0.10f), new Color(0.6f, 1f, 0.2f),
                        2, false, true, false, default(Color), EnemySkinTextures.GetGhoul());
                    swamp.transform.SetParent(enemy.transform, false);
                }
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
                // Asset statt Code-Figur (Janis, 26.12. 23:39):
                // MonsterMutant, Code nur Fallback.
                enemy = new GameObject("Enemy_Melee");
                bool brutePack = false;
#if UNITY_EDITOR
                brutePack = DungeonAssetProps.TryBuildMutant(enemy.transform, height);
#endif
                if (!brutePack)
                {
                    var brute = HumanoidBuilder.Build("MeleeVisual", height, bruteBodies[v], bruteAccents[v],
                        2, false, true, false, default(Color), EnemySkinTextures.GetBrute(v));
                    brute.transform.SetParent(enemy.transform, false);
                }
            }
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = "Shadow";
            shadow.transform.SetParent(enemy.transform, false);
            shadow.transform.localPosition = new Vector3(0, 0.06f, 0);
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
        // Fuesse auf den Boden (Janis: "Die Gegner schweben").
        // Der Spieler-Root steht 1 m ueber den Fuessen, Gegner-
        // Fuesse sitzen am Root - Spieler-Y kopieren liess sie
        // 1 m schweben. Referenz: Spieler-Fussboden (Root - 1).
        Vector3 spawnPos = hasRoom ? WalkablePointInRoom(room) : GetSpawnPosition(7f);
        float floorRef = player.position.y - 1f;
        spawnPos.y = DungeonGrounding.GroundY(spawnPos, floorRef, floorRef);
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
        // Boss-Tentakel auf den Boden (wie SpawnEnemy).
        Vector3 bossPos = GetSpawnPosition(10f);
        float bossFloorRef = player.position.y - 1f;
        bossPos.y = DungeonGrounding.GroundY(bossPos, bossFloorRef, bossFloorRef);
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
        DungeonAudio.PlayBossRoar(bossPos + Vector3.up * 1.6f);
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
    // Eine große Ebene (Janis, 26.12.): Die bisherige untere Ebene
    // (Level 2, y=-10) wird als Fläche östlich an Level 1
    // drangehängt – ein großes zusammenhängendes Level auf y=0,
    // Durchgang in der gemeinsamen Wand, kein Abstieg, kein
    // Portal nach unten. Wellen laufen endlos auf der großen
    // Ebene weiter (Boss alle 5 Wellen). Der alte Zwei-Ebenen-
    // Code (Floor-Portal, Cave, Editor-„Level 2 darunter bauen")
    // bleibt stehen: Flag auf false setzen, dann läuft alles
    // wieder wie vorher.
    public static bool OneBigLevel = true;
    // Runtime-Selbstheilung (Janis, 26.12.): Play baut das Level
    // IMMER frisch aus dem Code, statt das in der Szene
    // gespeicherte Level zu benutzen. Vorher nahm Play das
    // Szenen-Level 1:1 – stand dort noch ein alter Stand (nicht
    // neu gebaut), sah Janis alte Flaggen/Bäume/Wiese, obwohl
    // der Code längst neuer war. Jetzt werden die Szenen-Roots
    // (DungeonCity_Level / _Ost) beim Play-Start nur zur
    // Laufzeit entfernt und alles neu gebaut – die gespeicherte
    // Szene bleibt unverändert, „Janis_Level" (Janis' eigene
    // Sachen) wird nie angefasst. Auf false setzen, wenn Play
    // wieder das Szenen-Level wie gespeichert benutzen soll.
    public static bool AlwaysFreshBuild = true;
    // Breite einer Level-Hälfte; die Ost-Hälfte steht um so viel
    // versetzt neben der West-Hälfte (Arena x = -3..57, Ost-Halle
    // x = 57..117).
    public const float HalfWidth = 80f; // Halle 80 m breit, Map 160x200
    public const float HalfDepth = 100f; // Halle 100 m tief
    // Verbinder-Steinweg durch den Durchgang (z = 24..36):
    // West-Ring (47,27) -> Durchgang-Mitte (57,30) -> Ost-Ring (67,27).
    public static readonly Vector3 ConnectorA = new Vector3(47f, 0f, 27f);
    public static readonly Vector3 ConnectorMid = new Vector3(57f, 0f, 30f);
    public static readonly Vector3 ConnectorB = new Vector3(70f, 0f, 27f); // ans Ost-Netz (Laengsachse x=10 lokal)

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

    // Ladebalken (Janis, 26.12. 23:57): Bootstrap setzt
    // deferBuild und ruft BeginBuild, wenn seine Schritte
    // durch sind. Ohne Bootstrap (Szene direkt) baut Start.
    public bool deferBuild;
    private bool buildStarted;

    private void Start()
    {
        if (!deferBuild) BeginBuild();
    }

    public void BeginBuild()
    {
        if (buildStarted) return;
        buildStarted = true;
        StartCoroutine(BuildFloorRoutine());
    }

    // Levelbau in Schritten: Jeder Schritt meldet echten
    // Fortschritt an den Ladebalken und gibt einen Frame ab,
    // damit der Balken malt statt das Spiel einzufrieren.
    private System.Collections.IEnumerator BuildFloorRoutine()
    {
        DungeonLoading.Set(0.11f, "Altes Level wird geraeumt ...");
        yield return null;
        // Eine große Ebene: ein altes Level 2 unter dem Boden
        // (samt Eingangs-Bogen) aus der Szene entfernen, damit
        // nichts unter y=0 hängt und kein Teleporter nach unten
        // führt. Ändert die gespeicherte Szene nicht – „Level in
        // Szene bauen" räumt es im Editor endgültig weg und baut
        // die Ost-Halle daneben.
        if (OneBigLevel)
        {
            var staleLevel2 = GameObject.Find("DungeonCity_Level2");
            if (staleLevel2 != null) Destroy(staleLevel2);
            var staleEntrance = GameObject.Find("DungeonCity_Level2_Entrance");
            if (staleEntrance != null) Destroy(staleEntrance);
        }

        // Hand-built level in the scene ("Dungeon City / Level in Szene
        // bauen")? Früher wurde es 1:1 benutzt – dann sah Janis
        // beim Play den alten gespeicherten Stand (Flaggen,
        // Bäume, Wiese), wenn er nicht neu gebaut hatte. Jetzt
        // (AlwaysFreshBuild) wird das Szenen-Level zur Laufzeit
        // entfernt und frisch aus dem Code gebaut, damit Play
        // immer den aktuellen Stand zeigt. Die gespeicherte
        // Szene ändert sich dadurch nicht, und „Janis_Level"
        // bleibt immer stehen.
        // NOTFALL-FIX (Janis, 27.12. 00:16: "es ist alles weg"):
        // Szenen-Level bleibt waehrend des Neubaus stehen und
        // wird erst entfernt, wenn der frische Bau fertig ist
        // (vor Pfadfinder/Wellen unten). Friert ein Bauschritt
        // ein oder bricht ab, ist die Welt nicht leer. Die
        // gespeicherte Szene aendert sich nie, Janis_Level nie.
        if (AlwaysFreshBuild)
        {
            Debug.Log("Dungeon City: Levelbau startet, Szenen-Level bleibt bis zum fertigen Neubau stehen.");
        }
        else
        {
            LevelData sceneLevel = FindObjectOfType<LevelData>();
            if (sceneLevel != null)
            {
                yield return StartCoroutine(UseSceneLevelRoutine(sceneLevel));
                yield break;
            }
        }

        ClearFloorContent();

        int floorSeed = baseSeed + floorIndex * 1337;

        // West-Hälfte (das bisherige Level). Eine große Ebene: mit
        // Durchgang in der Ostwand, Ost-Haus weg (stand vor dem
        // Durchgang).
        ArenaRooms.Room[] floorRooms = null;
        yield return StartCoroutine(BuildHalfRoutine(contentRoot, generator, floorSeed,
            openEast: OneBigLevel, openWest: false,
            openNorth: OneBigLevel, openSouth: false,
            east: false, skipEastHouse: OneBigLevel, mainHall: true,
            0.13f, 0.31f, "Stadt Suedwest",
            r => floorRooms = r));
        Transform eastRoot = null;
        Transform northWestRoot = null;
        Transform northEastRoot = null;

        if (OneBigLevel)
        {
            // Map doppelt so groß (Janis, 26.12. 19:41): 2x2
            // Hallen statt 2 – Arena 120x120 m (x/z -3..117),
            // Fläche exakt doppelt. Südwest Stadt (Spawn/Safe
            // Room), Südost Crimson, Nordwest Stadt, Nordost
            // Crimson. Jede Halle wird lokal bei (0,0,0) gebaut
            // und dann an ihren Platz geschoben; Durchgänge in
            // allen gemeinsamen Wänden, Verbinder-Wege + Tor-
            // Plätze an jedem Durchgang.
            var savedSegs = new System.Collections.Generic.List<DungeonPaths.Segment>(DungeonPaths.Segments);

            var eastObj = new GameObject("LevelOst");
            eastRoot = eastObj.transform;
            eastObj.transform.SetParent(contentRoot, false);
            var eastGen = eastObj.AddComponent<DungeonGenerator>();
            eastGen.hallOffset = new Vector3(HalfWidth, 0f, 0f);
            ArenaRooms.Room[] eastRooms = null;
            yield return StartCoroutine(BuildHalfRoutine(eastObj.transform, eastGen, floorSeed + 555,
                openEast: false, openWest: true,
                openNorth: true, openSouth: false,
                east: true, skipEastHouse: false, mainHall: false,
                0.32f, 0.49f, "Ruinen Suedost",
                r => eastRooms = r));
            eastObj.transform.position = new Vector3(HalfWidth, 0f, 0f);
            floorRooms = MergeRooms(floorRooms, eastRooms, new Vector2(HalfWidth, 0f));
            MergePathSegments(savedSegs, new Vector3(HalfWidth, 0f, 0f));
            savedSegs = new System.Collections.Generic.List<DungeonPaths.Segment>(DungeonPaths.Segments);

            var northWestObj = new GameObject("LevelNordWest");
            northWestRoot = northWestObj.transform;
            northWestObj.transform.SetParent(contentRoot, false);
            var northWestGen = northWestObj.AddComponent<DungeonGenerator>();
            northWestGen.hallOffset = new Vector3(0f, 0f, HalfDepth);
            ArenaRooms.Room[] northWestRooms = null;
            yield return StartCoroutine(BuildHalfRoutine(northWestObj.transform, northWestGen, floorSeed + 1111,
                openEast: true, openWest: false,
                openNorth: false, openSouth: true,
                east: false, skipEastHouse: true, mainHall: false,
                0.50f, 0.64f, "Stadt Nordwest",
                r => northWestRooms = r));
            northWestObj.transform.position = new Vector3(0f, 0f, HalfDepth);
            floorRooms = MergeRooms(floorRooms, northWestRooms, new Vector2(0f, HalfDepth));
            MergePathSegments(savedSegs, new Vector3(0f, 0f, HalfDepth));
            savedSegs = new System.Collections.Generic.List<DungeonPaths.Segment>(DungeonPaths.Segments);

            var northEastObj = new GameObject("LevelNordOst");
            northEastRoot = northEastObj.transform;
            northEastObj.transform.SetParent(contentRoot, false);
            var northEastGen = northEastObj.AddComponent<DungeonGenerator>();
            northEastGen.hallOffset = new Vector3(HalfWidth, 0f, HalfDepth);
            ArenaRooms.Room[] northEastRooms = null;
            yield return StartCoroutine(BuildHalfRoutine(northEastObj.transform, northEastGen, floorSeed + 1666,
                openEast: false, openWest: true,
                openNorth: false, openSouth: true,
                east: true, skipEastHouse: false, mainHall: false,
                0.65f, 0.78f, "Ruinen Nordost",
                r => northEastRooms = r));
            northEastObj.transform.position = new Vector3(HalfWidth, 0f, HalfDepth);
            floorRooms = MergeRooms(floorRooms, northEastRooms, new Vector2(HalfWidth, HalfDepth));
            MergePathSegments(savedSegs, new Vector3(HalfWidth, 0f, HalfDepth));

            // Verbinder-Steinwege durch alle Durchgänge – Ost/West
            // in Hauptweg-Breite, Nord-Verbinder als geprüfte
            // Route (DungeonPaths.NorthConnectors). Dazu die
            // Tor-Plätze (Säulen, Banner, Wegweiser).
            // Laternen-Spur zu den Nord-Toren, damit man die
            // neuen Nord-Hallen findet (Janis, 26.12. 20:01).
        }
        else
        {
            // Underground cave level below the arena (rock arch
            // entrance, houses + kraken enemies down there, exit
            // portal back up). Nur im alten Zwei-Ebenen-Modus –
            // eine große Ebene hat keine untere Ebene mehr.
            CaveLevel.Build(contentRoot, floorSeed);
        }

        // Hoehen-Terrain (Janis, 26.12. 23:00: Terrain war
        // immer noch gleich eben): Boden wird Hoehen-Mesh,
        // alles Gebaute wird aufs Gelaende gehoben. Vor der
        // Boden-Textur, damit sie auf dem Gitter landet.
        DungeonLoading.Set(0.80f, LevelPhase.Hills
            ? "Terrain: Huegel und Senken ..."
            : "Phase 1: nur Boden ...");
        yield return null;
        if (LevelPhase.Hills) DungeonHeight.Apply(contentRoot);

        // Eine Boden-Textur für beide Hallen (Wiese/Erde/Moos
        // eingemalt) – erst jetzt, weil die Weg-Segmente beider
        // Hallen + Verbinder bekannt sein müssen.
        DungeonLoading.Set(0.86f, "Boden-Textur wird gemalt ...");
        yield return null;
        DungeonGroundTexture.Apply(contentRoot, eastRoot,
            northWestRoot, northEastRoot, floorSeed);
        // Fluss (Janis 27.12. 16:36): See NW erhoeht, Wasser
        // fliesst, Bruecken an Weg-Kreuzungen.
        DungeonLoading.Set(0.88f, "Fluss und Bruecken ...");
        yield return null;
        DungeonRiver.Build(contentRoot);
        // Reel-Technik: nasser Boden-Glanz nur Muster-Halle.
        if (LevelPhase.Full) DungeonReelTech.WetGround(contentRoot);

        // Berg-Kulisse rund ums Level + (ohne Packs im Player-
        // Build) Code-Felsring statt Mauer.
        DungeonLoading.Set(0.90f, "Berge und Sonderraeume ...");
        yield return null;
        if (LevelPhase.Nature)
            DungeonTerrain.BuildMountainBackdrop(contentRoot, floorSeed);
#if !UNITY_EDITOR
        if (LevelPhase.Nature)
        DungeonTerrain.BuildRockRingCode(contentRoot, floorSeed,
            OneBigLevel, false, OneBigLevel, false);
        if (eastRoot != null)
            DungeonTerrain.BuildRockRingCode(eastRoot, floorSeed + 555,
                false, true, true, false);
        if (northWestRoot != null)
            DungeonTerrain.BuildRockRingCode(northWestRoot, floorSeed + 1111,
                true, false, false, true);
        if (northEastRoot != null)
            DungeonTerrain.BuildRockRingCode(northEastRoot, floorSeed + 1666,
                false, true, false, true);
#endif

        specialRooms.contentRoot = contentRoot;
        Vector3 center = new Vector3(generator.width * generator.tileSize * 0.5f, 0f,
                                     generator.height * generator.tileSizeZ * 0.5f);
        // Sonderraeume auf Terrainhoehe (Safe Room ist flache
        // Senke, Boss/Truhe/Stacheln folgen dem Gelaende).
        center.y = DungeonHeight.HeightAtWorld(center.x, center.z);
        if (!LevelPhase.Full)
        {
            // Phase 1-4: keine Sonderraeume, kein Vendor.
        }
        else if (floorIndex % 5 == 0)
            specialRooms.BuildBossArena(center);
        else if (floorIndex % 3 == 0)
            specialRooms.BuildTreasureRoom(center + new Vector3(3f, 0f, 3f));
        else if (floorIndex % 2 == 0)
            specialRooms.BuildSpikeTrapRoom(center + new Vector3(-15f, 0f, -15f));
        else
            specialRooms.BuildSafeRoom(center + new Vector3(0f, 0f, 4f));

        // Finaler Weg-Sweep (Janis 23:48: nichts auf den
        // Wegen): Sonderraeume + Kulisse werden erst nach
        // dem Hallen-Sweep gebaut, darum hier nochmal mit
        // Welt-Segmenten und Hoehen-Korrektur ueber alle
        // Hallen-Roots.
        DungeonLoading.Set(0.93f, "Wege werden freigeraeumt ...");
        yield return null;
        DungeonPaths.ClearPaths(contentRoot, true);
        if (eastRoot != null) DungeonPaths.ClearPaths(eastRoot, true);
        if (northWestRoot != null) DungeonPaths.ClearPaths(northWestRoot, true);
        if (northEastRoot != null) DungeonPaths.ClearPaths(northEastRoot, true);

        // Frischer Bau steht: jetzt erst das alte Szenen-Level
        // zur Laufzeit entfernen, damit Pfadfinder/Wellen nur
        // den neuen Stand sehen (Janis_Level bleibt immer).
        if (AlwaysFreshBuild) RemoveSceneLevelRoots();

        float mapWidth = generator.width * generator.tileSize * (OneBigLevel ? 2f : 1f);
        float mapHeight = generator.height * generator.tileSizeZ * (OneBigLevel ? 2f : 1f);
        Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        PlacePlayerAtSpawn(playerTransform);

        pathfinder.Configure(
            new Vector3(-generator.tileSize * 0.5f, 0f, -generator.tileSizeZ * 0.5f),
            Mathf.CeilToInt(mapWidth / pathCellSize),
            Mathf.CeilToInt(mapHeight / pathCellSize),
            pathCellSize);
        DungeonLoading.Set(0.96f, "Gegner finden ihre Wege ...");
        yield return null;
        pathfinder.RebuildGrid();

        RestoreBiomeScripts();

        // Pink-Fix für den frischen Runtime-Bau: Pack-Materialien
        // mit Built-in-Shadern (Gridness-Flaggen, Regal, Waffen)
        // auf URP umstellen. BootstrapFull.FixScene läuft vor dem
        // Levelbau (FloorController.Start kommt später), darum
        // hier nochmal nach dem Bau – sonst wären die frisch
        // gebauten Pack-Props lila.
        DungeonLoading.Set(0.98f, "Materialien werden gerichtet ...");
        yield return null;
        DungeonMaterialFix.FixScene();

        waves.contentRoot = contentRoot;
        waves.rooms = floorRooms;
        waves.player = playerTransform;
        waves.OnCleared = OnWaveCleared;
        if (waves.player == null)
        {
            Debug.LogError("FloorController: Kein Player mit Tag 'Player' gefunden.", this);
            DungeonLoading.Hide();
            yield break;
        }
        DungeonLoading.Set(0.99f, LevelPhase.Full
            ? "Monster erwachen ..." : "Phase 1: Boden bereit, keine Monster.");
        yield return null;
        if (LevelPhase.Full) waves.StartWaves(floorIndex);
        else Debug.Log("Dungeon City: Phase " + LevelPhase.Current +
            " - nur Boden + Wege, keine Monster/Haeuser/Deko. " +
            "Janis testet, Phase 2 erst nach OK.");
        DungeonLoading.Set(1f, "Bereit!");
        yield return null;
        DungeonLoading.Hide();
        Debug.Log("Dungeon City: Level fertig gebaut, Spiel laeuft.");

        if (OneBigLevel)
        {
            // Sichtbar machen, dass die Map doppelt so groß ist:
            // Banner beim Start + Log-Zeile mit den Maßen
            // (Janis, 26.12. 20:01: „das ist nicht grösser" –
            // gebaut war sie, nur die Nord-Hallen waren nicht
            // zu sehen/finden).
            Debug.Log("Dungeon City: Map 160x200 m (2x2 Hallen, " +
                "doppelt so groß) – neue Nord-Hallen durch die " +
                "Nord-Tore bei x=30 und x=90, z=57.");
            if (LevelPhase.Full) DungeonHUD.ShowMapBanner();
        }
    }

    // Eine Level-Hälfte bauen: Bodentiles, Außenwände (ggf. mit
    // Durchgang zur anderen Halle), Biome, Stadt, Pack-Props,
    // Lava. parent steht beim Bau auf (0,0,0), alle Platzierungen
    // laufen in lokalen Koordinaten – die Ost-Hälfte wird danach
    // um HalfWidth nach Osten geschoben (wie früher Level 2 nach
    // unten). Gebaut wird vor dem Pfadfinder-Grid-Rebuild, damit
    // Gegner um die festen Props herum laufen.
    // Spieler sicher auf den Spawn setzen: CharacterController
    // kurz aus, damit das Teleportieren ihn nicht in den Boden
    // klemmt; Root 1,05 m = Fuesse 5 cm ueber y=0, er setzt
    // weich auf (Janis, 26.12. 22:24: durch Boden gefallen).
    private static void PlacePlayerAtSpawn(Transform playerTransform)
    {
        if (playerTransform == null) return;
        var controller = playerTransform.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        playerTransform.position = new Vector3(4f, 1.05f, 4f); // auf skalierter Spawn-Kurve (Zeichnung)
        if (controller != null) controller.enabled = true;
    }

    // Eine Halle in Teilschritten (Ladebalken): Boden/Waende,
    // Biome, Stadt/Haeuser, Pack-Props, Deko, Wege frei.
    // p0..p1 ist der Fortschritts-Bereich dieser Halle.
    private System.Collections.IEnumerator BuildHalfRoutine(
        Transform parent, DungeonGenerator gen, int seed,
        bool openEast, bool openWest, bool openNorth, bool openSouth,
        bool east, bool skipEastHouse, bool mainHall,
        float p0, float p1, string label,
        System.Action<ArenaRooms.Room[]> done)
    {
        float Step(float f) => p0 + (p1 - p0) * f;
        ThemeProfile themeProfile = ThemeProfile.Make(theme);
        themeProfile.Apply();

        DungeonLoading.Set(Step(0f), label + ": Boden und Waende ...");
        yield return null;
        gen.contentRoot = parent;
        gen.theme = themeProfile;
        gen.layout = layout;
        gen.Build(seed);

        // Nur noch Außenwände (keine Trennwände mehr, Janis 26.12.)
        // + 6 Raum-Zonen als Spawn-/Wellen-Zonen.
        float minX = -gen.tileSize * 0.5f;
        float minZ = -gen.tileSizeZ * 0.5f;
        float maxX = gen.width * gen.tileSize - gen.tileSize * 0.5f;
        float maxZ = gen.height * gen.tileSizeZ - gen.tileSizeZ * 0.5f;
        ArenaRooms.Room[] rooms = ArenaRooms.Build(parent, minX, minZ, maxX, maxZ,
            openEast, openWest, openNorth, openSouth);

        if (LevelPhase.GroundOnly)
        {
            // Phase 1: Boden + Zeichnungs-Wege stehen (ArenaRooms
            // traegt die Segmente ein, Boden-Textur malt sie).
            // Kein Biome, keine Haeuser, keine Assets, keine Deko.
            DungeonLoading.Set(p1, label + " fertig (nur Boden)");
            Debug.Log("Dungeon City: Halle fertig (Phase 1, nur Boden): " + label);
            done?.Invoke(rooms);
            yield break;
        }

        DungeonLoading.Set(Step(0.25f), label + ": Biome und Wege ...");
        yield return null;

        ReturnalBiome.keepClearPoint = CaveLevel.Entrance;
        ReturnalBiome.SkipEastHouse = skipEastHouse;
        // Schöne Welt: West-Hallen = Stadt, Ost-Hallen = Crimson-
        // Wildnis (Identität hängt an der Spalte, nicht am Tor).
        ReturnalBiome.EastHall = east;
        // Muster-Halle nur Suedwest (mainHall), Plan in
        // MUSTER-HALLE-PLAN.md.
        ReturnalBiome.MusterHall = mainHall;
        ReturnalBiome.Build(parent, rooms, seed);
        DungeonLoading.Set(Step(0.5f), label + ": Haeuser ...");
        yield return null;
        ReturnalBiome.BuildCity(parent, rooms, seed, east);

        DungeonLoading.Set(Step(0.7f), label + ": Assets und Deko ...");
        yield return null;
#if UNITY_EDITOR
        // Im Editor (Play ohne Szenen-Level) dieselben Pack-Props wie
        // beim Levelbau – im Player-Build fällt das weg, dann bleibt
        // der Code-Level. Fehlt das Pack, passiert still nichts.
        DungeonAssetProps.PlaceRoomProps(parent, rooms, seed, east, openNorth, openSouth);
        // Cyborg-Waechter auch im frischen Play-Level (vorher nur
        // im Editor-Levelbau, Play loeschte ihn weg). Nur in der
        // Haupt-Halle (Südwest, neben Safe Room/Quest).
        if (mainHall && parent.Find("PackCyborgGuard") == null)
            DungeonAssetProps.TryPlaceCyborgGuard(parent, new Vector3(29.2f, 0f, 32.4f), 215f);
        DungeonAssetProps.PlaceRockRing(parent, seed, openEast, openWest, openNorth, openSouth);
        DungeonAssetProps.PlaceInfernoBossArea(parent, rooms, seed);
        // Neue Packs (26.12.): Fallen-Truhen (Mimic), Vogelschwarm
        // über der Halle, echte Veridian-Häuser in den West-Städten.
        DungeonAssetProps.PlaceMimicTraps(parent, east);
        // Keine Vogelschwaerme mehr (Janis, 27.12. 00:21: fliegende Objekte raus).
        DungeonAssetProps.PlaceVeridianHouses(parent, east);
        // Zweite Asset-Runde (16:59): Alien-Kakteen-Gruppen.
        DungeonAssetProps.PlaceAlienCacti(parent, east, seed);
        // Dritte Asset-Runde (19:55): Natur/Sci-Fi-Deko + Hütte.
        // openSouth = Nord-Halle (Durchgang nach Süden).
        DungeonAssetProps.PlaceNewWorldAssets(parent, east, openSouth, seed);
        DungeonAssetProps.PlaceJanisAssets4(parent, east, openSouth, seed);
#else
        // Player-Build ohne Packs: Fallen-Truhen als Code-Variante.
        MimicTrap.PlaceAll(parent, east);
#endif
        // Welt-Deko (Markt/Lagerfeuer/Brunnen bzw. Friedhof/Ruinen,
        // Laternen an der Hauptstraße, Flussufer) – Code-Deko läuft
        // auch im Player-Build, Pack-Teile nur im Editor.
        DungeonLoading.Set(Step(0.9f), label + ": Wege frei raeumen ...");
        yield return null;
        DungeonWorld.BuildHalfDeco(parent, rooms, seed, east, openSouth);
        if (mainHall) { DungeonMusterHalle.Compose(parent); DungeonReelTech.Apply(parent); DungeonBlenderGate.Place(parent); }
        // Nichts mitten im Weg (Janis, 26.12. 23:39).
        DungeonPaths.ClearPaths(parent);
        DungeonLoading.Set(p1, label + " fertig");
        Debug.Log("Dungeon City: Halle fertig: " + label);
        done?.Invoke(rooms);
    }

    // Raum-Zonen beider Hallen zu einer Liste (Ost-Zonen um
    // HalfWidth nach Osten versetzt, Welt-Koordinaten) – Spawns,
    // Truhen und Wellen nutzen dann das ganze große Level.
    public static ArenaRooms.Room[] MergeRooms(ArenaRooms.Room[] west, ArenaRooms.Room[] east,
        Vector2 offset)
    {
        var merged = new ArenaRooms.Room[west.Length + east.Length];
        west.CopyTo(merged, 0);
        for (int i = 0; i < east.Length; i++)
        {
            merged[west.Length + i] = new ArenaRooms.Room
            {
                valid = east[i].valid,
                min = east[i].min + offset,
                max = east[i].max + offset,
            };
        }
        return merged;
    }

    // Weg-Segmente beider Hallen zusammenführen: westSegs sind die
    // gesicherten West-Segmente, DungeonPaths.Segments enthält
    // gerade die Ost-Segmente in lokalen Koordinaten – die werden
    // um HalfWidth versetzt dazu gepackt. Danach den Verbinder
    // durch den Durchgang mit AddSegment ergänzen.
    public static void MergePathSegments(System.Collections.Generic.List<DungeonPaths.Segment> westSegs,
        Vector3 offset)
    {
        var merged = new System.Collections.Generic.List<DungeonPaths.Segment>(westSegs);
        foreach (var s in DungeonPaths.Segments)
            merged.Add(new DungeonPaths.Segment(s.a + offset, s.b + offset, s.width));
        var a = new Vector3[merged.Count];
        var b = new Vector3[merged.Count];
        var w = new float[merged.Count];
        for (int i = 0; i < merged.Count; i++) { a[i] = merged[i].a; b[i] = merged[i].b; w[i] = merged[i].width; }
        DungeonPaths.SetSegments(a, b, w);
    }

    // Welle geschafft: Eine große Ebene – kein Portal nach unten,
    // nächste Welle startet nach kurzer Pause auf derselben Ebene
    // (endlos, Boss alle 5 Wellen). Alter Modus: Portal zum
    // nächsten Floor wie bisher.
    private void OnWaveCleared()
    {
        if (!OneBigLevel)
        {
            SpawnPortal();
            return;
        }
        Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (playerTransform != null)
            FloatingText.Spawn(playerTransform.position + Vector3.up * 2.5f,
                "WELLE GESCHAFFT!", new Color(0.4f, 1f, 0.5f));
        StartCoroutine(NextWaveAfterDelay());
    }

    private System.Collections.IEnumerator NextWaveAfterDelay()
    {
        // Kurze Pause zum Loot-Einsammeln, dann nächste Welle.
        yield return new WaitForSeconds(3f);
        waves.NextWave();
    }

    // Szenen-Level-Roots zur Laufzeit entfernen (nur Play, die
    // gespeicherte Szene bleibt unverändert), damit danach frisch
    // aus dem Code gebaut wird. „Janis_Level" wird bewusst nie
    // angefasst – dort liegen Janis' eigene Sachen. Objekte
    // werden erst deaktiviert, damit ihre Collider den
    // Pfadfinder-Grid-Rebuild nicht mehr sehen (Destroy wirkt
    // erst am Frame-Ende).
    private void RemoveSceneLevelRoots()
    {
        int removed = 0;
        foreach (var level in FindObjectsOfType<LevelData>())
        {
            if (level == null) continue;
            GameObject root = level.gameObject;
            // Nie etwas unter „Janis_Level" anfassen.
            bool underJanis = false;
            for (Transform t = level.transform; t != null; t = t.parent)
                if (t.name == "Janis_Level") { underJanis = true; break; }
            if (underJanis) continue;
            root.SetActive(false);
            Destroy(root);
            removed++;
        }
        foreach (string rootName in new[]
                 { "DungeonCity_Level", "DungeonCity_Level_Ost",
                   "DungeonCity_Level_NordWest", "DungeonCity_Level_NordOst" })
        {
            var root = GameObject.Find(rootName);
            if (root != null)
            {
                root.SetActive(false);
                Destroy(root);
                removed++;
            }
        }
        if (removed > 0)
            Debug.Log("Dungeon City: Szenen-Level zur Laufzeit entfernt, " +
                      "Level wird frisch aus dem Code gebaut " +
                      "(Janis_Level bleibt).");
    }

    // Play with a hand-built scene level: floor, walls, rooms, biome,
    // city, cave and safe room already exist in the scene. Only the
    // pathfinding grid (rebuilt from the scene colliders, so moved walls
    // count) and the waves still need to start.
    private System.Collections.IEnumerator UseSceneLevelRoutine(LevelData level)
    {
        DungeonLoading.Set(0.5f, "Level aus der Szene ...");
        yield return null;
        contentRoot = level.transform;

        // Steinwege aus der Szene wieder eintragen (ArenaRooms.Build
        // läuft hier nicht – die Wege stehen aber schon in der Szene,
        // und Spawns sollen sie meiden).
        DungeonPaths.SetSegments(level.pathA, level.pathB, level.pathW);

        ArenaRooms.Room[] floorRooms = new ArenaRooms.Room[level.roomMins.Length];
        for (int i = 0; i < floorRooms.Length; i++)
            floorRooms[i] = new ArenaRooms.Room { valid = true, min = level.roomMins[i], max = level.roomMaxs[i] };

        Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        PlacePlayerAtSpawn(playerTransform);

        pathfinder.Configure(new Vector3(level.minX, 0f, level.minZ),
            level.mapCellsX, level.mapCellsZ, level.cellSize);
        DungeonLoading.Set(0.85f, "Gegner finden ihre Wege ...");
        yield return null;
        pathfinder.RebuildGrid();

        RestoreBiomeScripts();

        waves.contentRoot = contentRoot;
        waves.rooms = floorRooms;
        waves.player = playerTransform;
        waves.OnCleared = OnWaveCleared;
        if (waves.player == null)
        {
            Debug.LogError("FloorController: Kein Player mit Tag 'Player' gefunden.", this);
            DungeonLoading.Hide();
            yield break;
        }
        DungeonLoading.Set(1f, "Bereit!");
        yield return null;
        DungeonLoading.Hide();
        waves.StartWaves(floorIndex);
    }

    // Selbstheilung für Glühwürmchen und Wasser, plus Strahlen-
    // Cleanup: In der Szene stehen 70 Firefly-Objekte mit FireflyDrift-
    // Skripten (alte SunRay-Objekte werden gelöscht), dazu 8 RiverWater-Planes + 1 Becken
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
            if (t.name == "SunRay" ||
                     t.name == "WorldNorthGateBeamL" ||
                     t.name == "WorldNorthGateBeamR" ||
                     t.name == "StrayPipe" ||
                     t.name == "MossMound" ||
                     t.name == "CliffMoss" ||
                     t.name == "RuinWallMoss" ||
                     t.name == "ForestPath" ||
                     t.name == "FloatingShard" ||
                     t.name == "Spore" ||
                     t.name == "Firefly" ||
                     t.name == "PackVogelschwarm" ||
                     t.name == "AmbientDust")
            {
                // Strahlen entfernt (Janis, 26.12. 22:33: „sunray ist
                // ja immernoch da"): Alte SunRay-Sprites und Nord-Tor-
                // Lichtstrahlen aus der gespeicherten Szene löschen
                // statt sie zu heilen.
                t.gameObject.SetActive(false);
                Destroy(t.gameObject);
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
        // Eine große Ebene: kein Portal nach unten (OnWaveCleared
        // startet stattdessen die nächste Welle hier).
        if (OneBigLevel || portal != null) return;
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
            new Color(0.07f, 0.36f, 0.48f), 10f, 4f); // Licht-Pass 26.12.: 2 -> 4
    }

    public void NextFloor()
    {
        // Eine große Ebene: kein Floor-Wechsel, der Spieler bleibt
        // oben. Alter Zwei-Ebenen-Modus nur mit OneBigLevel = false.
        if (OneBigLevel) return;
        if (floorIndex >= totalFloors)
        {
            Debug.Log("Dungeon City: Run complete!");
            return;
        }

        DungeonAudio.PlayPortal();
        floorIndex++;
        theme = (FloorTheme)(((int)theme + 1) % 5);
        layout = (LayoutMode)(((int)layout + 1) % 3);
        buildStarted = true;
        StartCoroutine(BuildFloorRoutine());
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