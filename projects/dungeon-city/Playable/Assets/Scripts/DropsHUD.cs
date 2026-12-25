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
        Vector3 position = transform.position + Vector3.up * 0.5f;
        if (xpAmount > 0)
            CreatePickup(position + Vector3.left * 0.35f, PickupKind.Experience, xpAmount, 0, null);

        int gold = Random.Range(minGold, Mathf.Max(minGold, maxGold) + 1);
        if (gold > 0)
            CreatePickup(position + Vector3.right * 0.35f, PickupKind.Gold, 0, gold, null);

        if (Random.value <= itemDropChance)
        {
            ItemSO item = CreateRandomItem();
            CreatePickup(position + Vector3.forward * 0.45f, PickupKind.Item, 0, 0, item);
        }
    }

    private ItemSO CreateRandomItem()
    {
        ItemSO item = ScriptableObject.CreateInstance<ItemSO>();
        int roll = Random.Range(0, 100);
        item.rarity = roll < 58 ? Rarity.Common :
                      roll < 84 ? Rarity.Uncommon :
                      roll < 95 ? Rarity.Rare :
                      roll < 99 ? Rarity.Epic : Rarity.Legendary;

        item.type = (ItemType)Random.Range(0, 3);
        string[] names = { "Waffe", "Amulett", "Ring" };
        item.itemName = (isBoss ? "Boss-" : "") + names[(int)item.type] + " " + item.rarity;
        item.description = "Gefundene Ausrüstung aus Dungeon City.";
        int rarityPower = (int)item.rarity + 1;
        item.damageBonus = item.type == ItemType.Weapon ? rarityPower * Random.Range(1, 3) : Random.Range(0, rarityPower + 1);
        item.critChanceBonus = Random.Range(0f, 0.015f * rarityPower);
        item.moveSpeedBonus = Random.Range(0f, 0.08f * rarityPower);
        item.attackSpeedBonus = Random.Range(0f, 0.05f * rarityPower);
        return item;
    }

    private void CreatePickup(Vector3 position, PickupKind kind, int xp, int gold, ItemSO item)
    {
        GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pickup.name = kind == PickupKind.Experience ? "XP_Drop" :
                      kind == PickupKind.Gold ? "Gold_Drop" : "Equipment_Drop";
        pickup.transform.position = position;
        // Keep drops inside the current floor hierarchy so floor changes clean them up.
        if (transform.parent != null) pickup.transform.SetParent(transform.parent, true);
        pickup.transform.localScale = Vector3.one * (kind == PickupKind.Item ? 0.42f : 0.28f);

        Collider collider = pickup.GetComponent<Collider>();
        collider.isTrigger = true;

        Rigidbody body = pickup.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;

        Renderer renderer = pickup.GetComponent<Renderer>();
        Color color = kind == PickupKind.Experience ? new Color(0.25f, 0.9f, 1f) :
                      kind == PickupKind.Gold ? new Color(1f, 0.75f, 0.15f) :
                      InventoryData.RarityColor(item.rarity);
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

public enum PickupKind { Experience, Gold, Item }

public class DungeonPickup : MonoBehaviour
{
    public PickupKind kind;
    public int xpAmount;
    public int goldAmount;
    public ItemSO item;

    private bool collected;

    private void OnDestroy()
    {
        // Runtime-created item definitions that were never collected must not leak across floors.
        if (!collected && item != null) Destroy(item);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        collected = true;
        if (kind == PickupKind.Experience)
        {
            XPProgress progression = player.GetComponent<XPProgress>();
            if (progression != null) progression.AddXP(xpAmount);
        }
        else if (kind == PickupKind.Gold)
        {
            Inventory inventory = player.GetComponent<Inventory>();
            if (inventory != null) inventory.gold += goldAmount;
        }
        else if (kind == PickupKind.Item && item != null)
        {
            InventoryData inventory = player.GetComponent<InventoryData>();
            if (inventory != null) inventory.Add(item);
            else
            {
                Debug.LogWarning("Dungeon City: Player besitzt keine InventoryData-Komponente.", player);
                collected = false;
                return;
            }
        }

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
    private bool stylesReady;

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

        GUI.Label(new Rect(x + 12f, y + 7f, width - 24f, 24f), "DUNGEON CITY", titleStyle);
        DrawBar(new Rect(x + 12f, y + 38f, width - 24f, 14f),
            health.maxHP > 0 ? (float)health.currentHP / health.maxHP : 0f,
            new Color(0.85f, 0.18f, 0.2f));
        GUI.Label(new Rect(x + 12f, y + 51f, width - 24f, 20f),
            "HP  " + health.currentHP + " / " + health.maxHP, labelStyle);

        if (progression != null)
        {
            DrawBar(new Rect(x + 12f, y + 76f, width - 24f, 10f),
                progression.next > 0 ? (float)progression.xp / progression.next : 0f,
                new Color(0.15f, 0.7f, 1f));
            GUI.Label(new Rect(x + 12f, y + 87f, width - 24f, 20f),
                "LV " + progression.level + "   XP " + progression.xp + " / " + progression.next, labelStyle);
        }

        string waveText = floor != null && floor.GetComponent<WaveManager>() != null
            ? "Floor " + floor.floorIndex + "  |  Wave " + floor.GetComponent<WaveManager>().currentWave +
              "  |  Enemies " + floor.GetComponent<WaveManager>().alive
            : "Dungeon";
        int gold = inventory != null ? inventory.gold : 0;
        GUI.Label(new Rect(x, y + 120f, width + 160f, 24f), waveText + "    Gold " + gold, titleStyle);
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
