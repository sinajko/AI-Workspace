using UnityEngine;

/// <summary>
/// Creates session-only XP, gold and equipment drops when an enemy dies.
/// Uses the existing XPProgress, Inventory and InventoryData components.
/// </summary>
public class EnemyDropEmitter : MonoBehaviour
{
    [Min(0)] public int xpAmount = 8;
    [Min(0)] public int minGold = 2;
    [Min(0)] public int maxGold = 6;
    [Range(0f, 1f)] public float itemDropChance = 0.12f;
    public bool isBoss;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health != null)
            health.OnDeath += Drop;
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDeath -= Drop;
    }

    private void Drop()
    {
        DungeonAudio.PlayDeath(isBoss, transform.position + Vector3.up * 0.8f);
        Vector3 position = transform.position + Vector3.up * 0.5f;
        if (xpAmount > 0)
            SpawnPickup(position + Vector3.left * 0.35f, PickupKind.Experience, xpAmount, 0, null, transform.parent);

        int gold = Random.Range(minGold, Mathf.Max(minGold, maxGold) + 1);
        if (gold > 0)
            SpawnPickup(position + Vector3.right * 0.35f, PickupKind.Gold, 0, gold, null, transform.parent);

        // Diablo-style red healing orb: 40% chance, and always from
        // elites and bosses, so health drops are actually there when
        // Janis needs them instead of almost never showing up.
        if (isBoss || itemDropChance >= 1f || Random.value <= 0.40f)
            SpawnPickup(position + Vector3.back * 0.45f, PickupKind.Heal, 0, 0, null, transform.parent);

        if (Random.value <= itemDropChance)
        {
            ItemSO item = CreateRandomItem(isBoss);
            SpawnPickup(position + Vector3.forward * 0.45f, PickupKind.Item, 0, 0, item, transform.parent);
        }
    }

    public static ItemSO CreateRandomItem(bool boss = false)
    {
        ItemSO item = ScriptableObject.CreateInstance<ItemSO>();
        int roll = Random.Range(0, 100);
        item.rarity = roll < 58 ? Rarity.Common :
                      roll < 84 ? Rarity.Uncommon :
                      roll < 95 ? Rarity.Rare :
                      roll < 99 ? Rarity.Epic : Rarity.Legendary;

        item.type = (ItemType)Random.Range(0, 3);
        string[] names = { "Waffe", "Amulett", "Ring" };
        item.itemName = (boss ? "Boss-" : "") + names[(int)item.type] + " " + item.rarity;
        item.description = "Gefundene Ausrüstung aus Dungeon City.";
        int rarityPower = (int)item.rarity + 1;
        item.damageBonus = item.type == ItemType.Weapon ? rarityPower * Random.Range(1, 3) : Random.Range(0, rarityPower + 1);
        item.critChanceBonus = Random.Range(0f, 0.015f * rarityPower);
        item.moveSpeedBonus = Random.Range(0f, 0.08f * rarityPower);
        item.attackSpeedBonus = Random.Range(0f, 0.05f * rarityPower);
        return item;
    }

    // Static so chests can drop the same real loot (gold, heal,
    // items) instead of only decorative coins.
    // Loot-Optik (Janis, 26.12.): Waffe sieht aus wie eine Waffe,
    // Leben wie ein Herz, Gold wie Muenzen - vorher war alles
    // eine farbige Kugel. Magnet/Pickup-Logik unveraendert.
    public static void SpawnPickup(Vector3 position, PickupKind kind, int xp, int gold, ItemSO item, Transform parent = null)
    {
        // Auf einheitliche Schwebehoehe ueber dem Boden ziehen,
        // egal ob Gegner-, Truhen- oder Quest-Loot.
        float floorRef = position.y - 0.5f;
        float ground = DungeonGrounding.GroundY(position, floorRef, floorRef);
        position.y = ground + 0.62f;

        GameObject pickup = new GameObject(
            kind == PickupKind.Experience ? "XP_Drop" :
            kind == PickupKind.Gold ? "Gold_Drop" :
            kind == PickupKind.Heal ? "Heal_Heart" : "Equipment_Drop");
        pickup.transform.position = position;
        if (parent != null) pickup.transform.SetParent(parent, true);

        SphereCollider collider = pickup.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = 0.62f;
        Rigidbody body = pickup.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;

        Color color;
        if (kind == PickupKind.Experience) color = new Color(0.25f, 0.9f, 1f);
        else if (kind == PickupKind.Gold) color = new Color(1f, 0.75f, 0.15f);
        else if (kind == PickupKind.Heal) color = new Color(1f, 0.16f, 0.22f);
        else color = item != null ? InventoryData.RarityColor(item.rarity) : Color.magenta;

        GameObject visual = new GameObject("LootVisual");
        visual.transform.SetParent(pickup.transform, false);
        BuildLootVisual(visual, kind, item, color, gold);
        BuildGlowRing(pickup.transform, color, kind == PickupKind.Item ? 0.72f : 0.55f);
        // Lichtsäule über wichtigem Loot (Polish 26.12.): von
        // weitem sichtbar, Farbe = Seltenheit/Art.
        if (kind == PickupKind.Item || kind == PickupKind.Heal)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "LootPillar";
            Object.Destroy(pillar.GetComponent<Collider>());
            pillar.transform.SetParent(pickup.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            pillar.transform.localScale = new Vector3(0.34f, 2.1f, 0.34f);
            Material pm = ShotFX.GlowMaterial(color, 1.1f, 0.20f);
            if (pm != null) pillar.GetComponent<Renderer>().sharedMaterial = pm;
            pillar.GetComponent<Renderer>().shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        DungeonPickup collectable = pickup.AddComponent<DungeonPickup>();
        collectable.kind = kind;
        collectable.xpAmount = xp;
        collectable.goldAmount = gold;
        collectable.item = item;
        collectable.visual = visual.transform;
    }

    static GameObject LootPart(GameObject parent, PrimitiveType type, string name,
        Vector3 pos, Vector3 scale, Color color, bool glow = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());
        Material mat = glow
            ? ShotFX.GlowMaterial(color, 1.9f, 0.96f)
            : DungeonCityVisuals.CreateMaterial(color);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        go.GetComponent<Renderer>().shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static void BuildGlowRing(Transform parent, Color color, float radius)
    {
        // Flacher Glow-Ring unter dem Loot: von oben sofort zu
        // sehen, welche Seltenheit/Art da liegt.
        const int segs = 18;
        Material mat = ShotFX.GlowMaterial(color, 1.7f, 0.75f);
        for (int i = 0; i < segs; i++)
        {
            float a = i * Mathf.PI * 2f / segs;
            var seg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            seg.name = "LootRing";
            Object.Destroy(seg.GetComponent<Collider>());
            seg.transform.SetParent(parent, false);
            seg.transform.localPosition = new Vector3(
                Mathf.Cos(a) * radius, -0.5f, Mathf.Sin(a) * radius);
            seg.transform.localScale = new Vector3(0.11f, 0.045f, 0.11f);
            if (mat != null) seg.GetComponent<Renderer>().sharedMaterial = mat;
            seg.GetComponent<Renderer>().shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static void BuildLootVisual(GameObject visual, PickupKind kind, ItemSO item, Color color, int gold)
    {
        Color metal = new Color(0.16f, 0.17f, 0.20f);
        Color dark = new Color(0.07f, 0.07f, 0.09f);
        if (kind == PickupKind.Heal)
        {
            // Rotes 3D-Herz: zwei Rundungen + Spitze, pulsiert
            // ueber DungeonPickup (Scale), weisser Glanzpunkt.
            Color heart = new Color(0.92f, 0.08f, 0.16f);
            LootPart(visual, PrimitiveType.Sphere, "HeartL",
                new Vector3(-0.20f, 0.16f, 0f), new Vector3(0.42f, 0.42f, 0.34f), heart, true);
            LootPart(visual, PrimitiveType.Sphere, "HeartR",
                new Vector3(0.20f, 0.16f, 0f), new Vector3(0.42f, 0.42f, 0.34f), heart, true);
            var tip = LootPart(visual, PrimitiveType.Cube, "HeartTip",
                new Vector3(0f, -0.16f, 0f), new Vector3(0.52f, 0.52f, 0.32f), heart, true);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            LootPart(visual, PrimitiveType.Sphere, "HeartShine",
                new Vector3(-0.18f, 0.28f, 0.16f), new Vector3(0.13f, 0.13f, 0.08f),
                new Color(1f, 0.85f, 0.88f), true);
            return;
        }
        if (kind == PickupKind.Gold)
        {
            // Muenzen-Stapel + ein paar lose Muenzen.
            int coins = Mathf.Clamp(3 + gold / 8, 3, 8);
            for (int i = 0; i < coins; i++)
            {
                var coin = LootPart(visual, PrimitiveType.Cylinder, "GoldCoin",
                    new Vector3(Random.Range(-0.10f, 0.10f), -0.28f + i * 0.085f,
                        Random.Range(-0.10f, 0.10f)),
                    new Vector3(0.46f, 0.07f, 0.46f), color, true);
                coin.transform.localRotation = Quaternion.Euler(
                    Random.Range(-7f, 7f), Random.Range(0f, 360f), Random.Range(-7f, 7f));
            }
            for (int i = 0; i < 3; i++)
            {
                var coin = LootPart(visual, PrimitiveType.Cylinder, "GoldCoinLoose",
                    new Vector3(Random.Range(-0.42f, 0.42f), -0.34f, Random.Range(-0.42f, 0.42f)),
                    new Vector3(0.34f, 0.06f, 0.34f), color, true);
                coin.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
            return;
        }
        if (kind == PickupKind.Experience)
        {
            // Cyan-Kristall statt Kugel.
            var crystal = LootPart(visual, PrimitiveType.Cube, "XPCrystal",
                Vector3.zero, new Vector3(0.34f, 0.78f, 0.34f), color, true);
            crystal.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            LootPart(visual, PrimitiveType.Sphere, "XPCore",
                Vector3.zero, new Vector3(0.20f, 0.20f, 0.20f), Color.white, true);
            return;
        }
        // Equipment: Waffe / Amulett / Ring erkennbar bauen.
        ItemType type = item != null ? item.type : ItemType.Weapon;
        if (type == ItemType.Amulet)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                LootPart(visual, PrimitiveType.Sphere, "AmuletChain",
                    new Vector3(Mathf.Cos(a) * 0.34f, Mathf.Sin(a) * 0.40f + 0.08f, 0f),
                    new Vector3(0.07f, 0.07f, 0.07f), metal);
            }
            LootPart(visual, PrimitiveType.Sphere, "AmuletGem",
                new Vector3(0f, -0.34f, 0.03f), new Vector3(0.34f, 0.44f, 0.18f), color, true);
            return;
        }
        if (type == ItemType.Ring)
        {
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                LootPart(visual, PrimitiveType.Sphere, "RingBand",
                    new Vector3(Mathf.Cos(a) * 0.34f, Mathf.Sin(a) * 0.34f, 0f),
                    new Vector3(0.11f, 0.11f, 0.11f), new Color(0.85f, 0.65f, 0.18f));
            }
            LootPart(visual, PrimitiveType.Sphere, "RingGem",
                new Vector3(0f, 0.42f, 0.04f), new Vector3(0.26f, 0.26f, 0.20f), color, true);
            return;
        }
        // Waffe: abwechselnd Axt / Schwert / Gun, Seltenheits-
        // Farbe an Klinge/Kern. Schwebend, rotiert langsam.
        int variant = Random.Range(0, 3);
        visual.transform.localRotation = Quaternion.Euler(-18f, 0f, 24f);
        if (variant == 0)
        {
            // Neon-Axt wie beim Helden (DungeonAxe), Klinge in
            // Seltenheitsfarbe, ohne Trails (schwebt nur).
            var lootAxe = DungeonAxe.Build(visual.transform, 0.85f, color, trails: false);
            lootAxe.transform.localPosition = new Vector3(0f, -0.18f, 0f);
        }
        else if (variant == 1)
        {
            // Schwert: Klinge, Spitze, Parierstange, Griff, Knauf.
            LootPart(visual, PrimitiveType.Cube, "LootSwordBlade",
                new Vector3(0f, 0.34f, 0f), new Vector3(0.13f, 0.92f, 0.05f), color, true);
            var tip = LootPart(visual, PrimitiveType.Cube, "LootSwordTip",
                new Vector3(0f, 0.88f, 0f), new Vector3(0.13f, 0.22f, 0.05f), color, true);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            LootPart(visual, PrimitiveType.Cube, "LootSwordGuard",
                new Vector3(0f, -0.16f, 0f), new Vector3(0.52f, 0.09f, 0.12f), metal);
            LootPart(visual, PrimitiveType.Cylinder, "LootSwordGrip",
                new Vector3(0f, -0.38f, 0f), new Vector3(0.09f, 0.36f, 0.09f), dark);
            LootPart(visual, PrimitiveType.Sphere, "LootSwordPommel",
                new Vector3(0f, -0.62f, 0f), new Vector3(0.16f, 0.16f, 0.16f), color, true);
        }
        else
        {
            // Gun: Gehaeuse, Lauf, Griff, Magazin, Neon-Kern.
            visual.transform.localRotation = Quaternion.Euler(0f, -28f, 0f);
            LootPart(visual, PrimitiveType.Cube, "LootGunBody",
                new Vector3(0f, 0.08f, 0f), new Vector3(0.18f, 0.26f, 0.88f), metal);
            var barrel = LootPart(visual, PrimitiveType.Cylinder, "LootGunBarrel",
                new Vector3(0f, 0.16f, 0.58f), new Vector3(0.09f, 0.42f, 0.09f), dark);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var grip = LootPart(visual, PrimitiveType.Cube, "LootGunGrip",
                new Vector3(0f, -0.24f, -0.24f), new Vector3(0.15f, 0.42f, 0.18f), dark);
            grip.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            LootPart(visual, PrimitiveType.Cube, "LootGunCore",
                new Vector3(0f, 0.08f, 0.08f), new Vector3(0.20f, 0.08f, 0.55f), color, true);
            LootPart(visual, PrimitiveType.Sphere, "LootGunTip",
                new Vector3(0f, 0.16f, 0.82f), new Vector3(0.13f, 0.13f, 0.13f), color, true);
        }
    }
}

public enum PickupKind { Experience, Gold, Item, Heal }

public class DungeonPickup : MonoBehaviour
{
    public PickupKind kind;
    public int xpAmount;
    public int goldAmount;
    public ItemSO item;
    public Transform visual;

    private bool collected;
    private Transform player;
    private float baseY;
    private float bobPhase;

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;
        baseY = transform.position.y;
        bobPhase = Random.Range(0f, 6f);
    }

    private void Update()
    {
        if (collected) return;
        // Gentle bob so drops are easy to spot.
        transform.position = new Vector3(transform.position.x,
            baseY + Mathf.Sin(Time.time * 3f + bobPhase) * 0.12f,
            transform.position.z);
        // Visual rotiert langsam; Herz pulsiert deutlich.
        if (visual != null)
        {
            visual.Rotate(0f, 85f * Time.deltaTime, 0f, Space.Self);
            float pulse = kind == PickupKind.Heal
                ? 1f + Mathf.Sin(Time.time * 6f + bobPhase) * 0.16f
                : 1f + Mathf.Sin(Time.time * 3f + bobPhase) * 0.05f;
            visual.localScale = Vector3.one * pulse;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
            else return;
        }

        // Diablo-style magnet: drops fly to the player when he comes close,
        // so loot can never be missed by walking past it.
        Vector3 delta = player.position - transform.position;
        delta.y = 0f;
        float dist = delta.magnitude;
        if (dist < 3.5f && dist > 0.01f)
            transform.position += delta.normalized * (5f - dist) * Time.deltaTime;
        if (dist < 1.1f)
            Collect(player.GetComponent<PlayerController>());
    }

    private void OnDestroy()
    {
        // Runtime-created item definitions that were never collected must not leak across floors.
        if (!collected && item != null) Destroy(item);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        PlayerController playerController = other.GetComponentInParent<PlayerController>();
        if (playerController != null) Collect(playerController);
    }

    private void Collect(PlayerController playerController)
    {
        if (collected || playerController == null) return;

        DungeonAudio.PlayPickup(kind);
        if (kind == PickupKind.Experience)
        {
            XPProgress progression = playerController.GetComponent<XPProgress>();
            if (progression != null) progression.AddXP(xpAmount);
            FloatingText.Spawn(transform.position + Vector3.up * 0.5f, "+" + xpAmount + " XP", new Color(0.25f, 0.9f, 1f));
        }
        else if (kind == PickupKind.Gold)
        {
            Inventory inventory = playerController.GetComponent<Inventory>();
            if (inventory != null) inventory.gold += goldAmount;
            FloatingText.Spawn(transform.position + Vector3.up * 0.5f, "+" + goldAmount + " Gold", new Color(1f, 0.75f, 0.15f));
        }
        else if (kind == PickupKind.Heal)
        {
            Health health = playerController.GetComponent<Health>();
            if (health != null) health.Heal(25);
            FloatingText.Spawn(transform.position + Vector3.up * 0.5f, "+25 HP", new Color(1f, 0.3f, 0.3f));
        }
        else if (kind == PickupKind.Item && item != null)
        {
            InventoryData inventory = playerController.GetComponent<InventoryData>();
            if (inventory != null)
            {
                inventory.Add(item);
                FloatingText.Spawn(transform.position + Vector3.up * 0.5f, item.itemName, InventoryData.RarityColor(item.rarity));
            }
            else
            {
                Debug.LogWarning("Dungeon City: Player besitzt keine InventoryData-Komponente.", playerController);
                return;
            }
        }

        collected = true;
        Destroy(gameObject);
    }
}

/// <summary>
/// Lightweight runtime HUD. Deliberately uses IMGUI so the source pack does
/// not depend on a separately configured Canvas or legacy UI package.
/// </summary>
public class DungeonHUD : MonoBehaviour
{
    public Transform player;
    public FloorController floor;

    private Health health;
    private XPProgress progression;
    private Inventory inventory;
    private GUIStyle labelStyle;
    private GUIStyle titleStyle;
    private GUIStyle centerStyle;
    private GUIStyle centerSmallStyle;
    private bool stylesReady;
    private Texture2D heroPortrait;
    private Texture2D krakenPortrait;
    private static float bossCardUntil;
    private static float mapBannerUntil;

    // Called by WaveManager when a boss wave starts: shows the kraken
    // portrait card for 3 seconds.
    public static void ShowBossCard() { bossCardUntil = Time.time + 3f; }

    // Called by FloorController after the level build: the map is
    // twice as big (2x2 halls), the new halls are in the north.
    // Janis (26.12. 20:01) did not notice the doubling because
    // spawn + first hall look unchanged – so say it on screen.
    public static void ShowMapBanner() { mapBannerUntil = Time.time + 7f; }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }

        if (floor == null) floor = FindObjectOfType<FloorController>();
        if (player != null)
        {
            health = player.GetComponent<Health>();
            progression = player.GetComponent<XPProgress>();
            inventory = player.GetComponent<Inventory>();
        }

    }

    // GUI.skin may only be read inside OnGUI - accessing it in Start()
    // throws "You can only call GUI functions from inside OnGUI".
    private void EnsureStyles()
    {
        if (stylesReady) return;
        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 15;
        labelStyle.normal.textColor = Color.white;
        titleStyle = new GUIStyle(labelStyle);
        titleStyle.fontSize = 18;
        titleStyle.fontStyle = FontStyle.Bold;
        centerStyle = new GUIStyle(titleStyle);
        centerStyle.alignment = TextAnchor.MiddleCenter;
        centerStyle.fontSize = 22;
        centerSmallStyle = new GUIStyle(labelStyle);
        centerSmallStyle.alignment = TextAnchor.MiddleCenter;
        centerSmallStyle.fontSize = 16;
        if (heroPortrait == null) heroPortrait = Resources.Load<Texture2D>("DungeonCity/hero");
        if (krakenPortrait == null) krakenPortrait = Resources.Load<Texture2D>("DungeonCity/kraken");
        stylesReady = true;
    }

    private void OnGUI()
    {
        if (player == null || health == null) return;
        EnsureStyles();

        float x = 18f;
        float y = 18f;
        float width = Mathf.Min(300f, Screen.width * 0.42f);

        // Panel mit Neon-Rand (Polish 26.12.).
        GUI.color = new Color(0.10f, 0.75f, 0.95f, 0.85f);
        GUI.Box(new Rect(x - 2f, y - 2f, width + 4f, 116f), GUIContent.none);
        GUI.color = new Color(0.02f, 0.03f, 0.07f, 0.88f);
        GUI.Box(new Rect(x, y, width, 112f), GUIContent.none);
        GUI.color = Color.white;
        // Niedrig-HP: pulsierende rote Vignette am Bildschirmrand.
        float hpFrac = health.maxHP > 0 ? (float)health.currentHP / health.maxHP : 1f;
        if (hpFrac < 0.32f)
        {
            float pulse = 0.16f + Mathf.Sin(Time.time * 5.5f) * 0.07f;
            GUI.color = new Color(0.85f, 0.05f, 0.08f, pulse);
            float edge = 46f;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - edge, Screen.width, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 0, edge, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Screen.width - edge, 0, edge, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // Hero portrait from the key art, left of the bars.
        float tx = x + 12f;
        float tw = width - 24f;
        if (heroPortrait != null)
        {
            GUI.DrawTexture(new Rect(x + 8f, y + 8f, 96f, 96f), heroPortrait);
            tx = x + 112f;
            tw = width - 124f;
        }

        GUI.Label(new Rect(tx, y + 7f, tw, 24f), "DUNGEON CITY", titleStyle);
        DrawBar(new Rect(tx, y + 38f, tw, 14f),
            health.maxHP > 0 ? (float)health.currentHP / health.maxHP : 0f,
            new Color(0.85f, 0.18f, 0.2f));
        GUI.Label(new Rect(tx, y + 51f, tw, 20f),
            "HP  " + health.currentHP + " / " + health.maxHP, labelStyle);

        if (progression != null)
        {
            DrawBar(new Rect(tx, y + 76f, tw, 10f),
                progression.next > 0 ? (float)progression.xp / progression.next : 0f,
                new Color(0.15f, 0.7f, 1f));
            GUI.Label(new Rect(tx, y + 87f, tw, 20f),
                "LV " + progression.level + "   XP " + progression.xp + " / " + progression.next, labelStyle);
        }

        string waveText = floor != null && floor.GetComponent<WaveManager>() != null
            ? "Floor " + floor.floorIndex + "  |  Wave " + floor.GetComponent<WaveManager>().currentWave +
              "  |  Enemies " + floor.GetComponent<WaveManager>().alive
            : "Dungeon";
        int gold = inventory != null ? inventory.gold : 0;
        GUI.Label(new Rect(x, y + 120f, width + 160f, 24f), waveText + "    Gold " + gold, titleStyle);

        // Map banner at level start: twice as big, new halls north.
        if (Time.time < mapBannerUntil)
        {
            float bw = Mathf.Min(760f, Screen.width * 0.9f);
            float bx = (Screen.width - bw) / 2f;
            float by = Screen.height * 0.10f;
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.Box(new Rect(bx - 10f, by - 8f, bw + 20f, 84f), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(bx, by, bw, 34f),
                "BIOM 1: OVERGROWN RUINS", centerStyle);
            GUI.Label(new Rect(bx, by + 38f, bw, 30f),
                "Neuer Look aktiv – dunkle Ruinen, Nebel, Teal-Glühen",
                centerSmallStyle);
        }

        // Boss intro card: the kraken portrait, 3 seconds at wave start.
        if (krakenPortrait != null && Time.time < bossCardUntil)
        {
            float size = Mathf.Min(380f, Screen.width * 0.5f);
            float cx = (Screen.width - size) / 2f;
            float cy = Screen.height * 0.16f;
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.Box(new Rect(cx - 10f, cy - 10f, size + 20f, size + 52f), GUIContent.none);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx, cy, size, size), krakenPortrait);
            GUI.Label(new Rect(cx, cy + size + 8f, size, 30f), "BOSS-WELLE", centerStyle);
        }
    }

    private void DrawBar(Rect rect, float value, Color fillColor)
    {
        GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.95f);
        GUI.Box(rect, GUIContent.none);
        rect.width = Mathf.Max(0f, rect.width - 4f) * Mathf.Clamp01(value);
        rect.x += 2f;
        rect.y += 2f;
        rect.height -= 4f;
        GUI.color = fillColor;
        GUI.Box(rect, GUIContent.none);
        // Glanzstreifen oben + Segment-Trenner (Polish 26.12.).
        GUI.color = new Color(1f, 1f, 1f, 0.35f);
        GUI.Box(new Rect(rect.x, rect.y, rect.width, Mathf.Max(2f, rect.height * 0.38f)), GUIContent.none);
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        for (int i = 1; i < 10; i++)
        {
            float sx = rect.x + rect.width * i / 10f;
            if (sx < rect.x + rect.width - 2f)
                GUI.Box(new Rect(sx, rect.y, 2f, rect.height), GUIContent.none);
        }
        GUI.color = Color.white;
    }
}
