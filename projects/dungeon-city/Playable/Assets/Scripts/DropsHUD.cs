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
        DungeonAudio.PlayDeath(isBoss);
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

    // Static so chests can drop the same real loot (gold, heal orbs,
    // items) instead of only decorative coins.
    public static void SpawnPickup(Vector3 position, PickupKind kind, int xp, int gold, ItemSO item, Transform parent = null)
    {
        GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pickup.name = kind == PickupKind.Experience ? "XP_Drop" :
                      kind == PickupKind.Gold ? "Gold_Drop" :
                      kind == PickupKind.Heal ? "Heal_Orb" : "Equipment_Drop";
        pickup.transform.position = position;
        // Keep drops inside the current floor hierarchy so floor changes clean them up.
        if (parent != null) pickup.transform.SetParent(parent, true);
        // Bigger and easier to see than before (was 0.28, too easy to miss).
        // The heal orb is the biggest (0.7) so it stands out at a glance.
        pickup.transform.localScale = Vector3.one * (kind == PickupKind.Item ? 0.6f : kind == PickupKind.Heal ? 0.7f : 0.5f);

        Collider collider = pickup.GetComponent<Collider>();
        collider.isTrigger = true;

        Rigidbody body = pickup.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;

        Renderer renderer = pickup.GetComponent<Renderer>();
        Color color;
        if (kind == PickupKind.Experience) color = new Color(0.25f, 0.9f, 1f);
        else if (kind == PickupKind.Gold) color = new Color(1f, 0.75f, 0.15f);
        else if (kind == PickupKind.Heal) color = new Color(1f, 0.15f, 0.15f);
        else color = item != null ? InventoryData.RarityColor(item.rarity) : Color.magenta;
        Material material = DungeonCityVisuals.CreateMaterial(color, true);
        if (renderer != null && material != null)
            renderer.material = material;

        DungeonPickup collectable = pickup.AddComponent<DungeonPickup>();
        collectable.kind = kind;
        collectable.xpAmount = xp;
        collectable.goldAmount = gold;
        collectable.item = item;
    }
}

public enum PickupKind { Experience, Gold, Item, Heal }

public class DungeonPickup : MonoBehaviour
{
    public PickupKind kind;
    public int xpAmount;
    public int goldAmount;
    public ItemSO item;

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
    private bool stylesReady;
    private Texture2D heroPortrait;
    private Texture2D krakenPortrait;
    private static float bossCardUntil;

    // Called by WaveManager when a boss wave starts: shows the kraken
    // portrait card for 3 seconds.
    public static void ShowBossCard() { bossCardUntil = Time.time + 3f; }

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

        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.Box(new Rect(x, y, width, 112f), GUIContent.none);
        GUI.color = Color.white;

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
        GUI.color = Color.white;
    }
}
