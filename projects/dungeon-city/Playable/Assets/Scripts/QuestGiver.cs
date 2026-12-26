using UnityEngine;

// Quest giver ("Alter Sammler") standing near the safe room. Walk up to
// him and press E to talk. Quest chain:
//   1) "Kräuterdiebe": kill 8 enemies -> +100 Gold, +25 HP
//   2) "Durst": find a Bottich (bucket) so he can drink -> +150 Gold, +20 max HP
//   3) "Hunger": find food for him -> +200 Gold, a random item, full heal
// All UI is OnGUI, no assets needed. The fetch items spawn far away from
// the player and are picked up by walking into them.
public class QuestGiver : MonoBehaviour
{
    public static QuestGiver Instance;
    public static bool IsPlayerNear { get; private set; }
    public static bool DialogOpen { get; private set; }

    public static void Ensure(Vector3 pos)
    {
        if (Instance != null) return;
        var go = new GameObject("QuestGiver");
        go.transform.position = pos;
        Instance = go.AddComponent<QuestGiver>();
    }

    readonly string[] questTitles = { "Kräuterdiebe", "Durst", "Hunger" };
    readonly string[] questTexts =
    {
        "Die Viecher fressen mir das ganze Kraut weg! Erledige 8 Gegner für mich, dann gibt es eine Belohnung.",
        "Ich verdurste hier unten! Finde einen Bottich, damit ich was trinken kann. Irgendwo da draußen liegt einer rum.",
        "Und jetzt knurrt mir der Magen. Besorg mir Essen! Irgendwo da draußen liegt was Essbares rum."
    };
    readonly int[] questKillsNeeded = { 8, 0, 0 };
    readonly string[] questItemNames = { null, "Bottich", "Essen" };

    int questIndex;          // 0..2, 3 = all done
    bool questAccepted;
    int killsDone;
    bool hasItem;
    bool windowOpen;
    GameObject marker;
    GameObject fetchItem;
    Transform player;
    Health playerHealth;
    Inventory playerInventory;
    WaveManager waveManager;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<Health>();
            playerInventory = p.GetComponent<Inventory>();
        }
        waveManager = FindObjectOfType<WaveManager>();
        WaveManager.OnEnemyKilled += OnKill;

        // The old collector: hooded figure in brown robes with gold trim,
        // no weapon. A golden "!" bobs above his head.
        // Asset-Modell statt Code-Figur (Janis, 26.12. 23:39).
        var body = new GameObject("QuestgeberBody");
        body.transform.SetParent(transform, false);
        if (!DungeonExternalHero.TryBuild(body.transform, 1.9f,
                new Color(1f, 0.8f, 0.2f), new Color(1f, 0.8f, 0.2f)))
        {
            var code = HumanoidBuilder.Build("QuestgeberCode", 1.9f,
                new Color(0.25f, 0.2f, 0.12f), new Color(1f, 0.8f, 0.2f), 2, false, false);
            code.transform.SetParent(body.transform, false);
        }
        // Fuesse exakt auf y=0 (Janis: "Also im Boden steckt der
        // fest"). Humanoid-Fuesse sitzen lokal y=0, der Root steht
        // auf y=0 - das alte -1 versenkte den halben Koerper.
        body.transform.localPosition = Vector3.zero;
        var shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shadow.name = "QuestShadow";
        Object.Destroy(shadow.GetComponent<Collider>());
        shadow.transform.SetParent(transform, false);
        shadow.transform.localPosition = new Vector3(0, 0.06f, 0);
        shadow.transform.localScale = new Vector3(0.95f, 0.05f, 0.95f);
        shadow.GetComponent<Renderer>().material =
            DungeonCityVisuals.CreateMaterial(new Color(0.02f, 0.02f, 0.03f), true);
        var cc = gameObject.AddComponent<CapsuleCollider>();
        cc.height = 1.9f; cc.center = new Vector3(0, 0.95f, 0); cc.radius = 0.4f;

        marker = new GameObject("QuestMarker");
        marker.transform.SetParent(transform, false);
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.transform.SetParent(marker.transform, false);
        bar.transform.localPosition = new Vector3(0, 2.6f, 0);
        bar.transform.localScale = new Vector3(0.12f, 0.5f, 0.12f);
        bar.GetComponent<Renderer>().material = DungeonCityVisuals.CreateMaterial(new Color(1f, 0.8f, 0.1f), true);
        Object.Destroy(bar.GetComponent<Collider>());
        var dot = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dot.transform.SetParent(marker.transform, false);
        dot.transform.localPosition = new Vector3(0, 2.2f, 0);
        dot.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
        dot.GetComponent<Renderer>().material = DungeonCityVisuals.CreateMaterial(new Color(1f, 0.8f, 0.1f), true);
        Object.Destroy(dot.GetComponent<Collider>());
    }

    void OnDestroy()
    {
        WaveManager.OnEnemyKilled -= OnKill;
        if (Instance == this) { Instance = null; IsPlayerNear = false; DialogOpen = false; }
    }

    void FindPlayer()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        player = p.transform;
        playerHealth = p.GetComponent<Health>();
        playerInventory = p.GetComponent<Inventory>();
        if (waveManager == null) waveManager = FindObjectOfType<WaveManager>();
    }

    float FlatDistance()
    {
        if (player == null) return float.PositiveInfinity;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    void OnKill()
    {
        if (questAccepted && questIndex == 0) killsDone++;
    }

    void Update()
    {
        if (marker != null)
            marker.transform.localPosition = new Vector3(0, Mathf.Sin(Time.time * 2f) * 0.12f, 0);
        if (player == null) FindPlayer();
        float d = FlatDistance();
        IsPlayerNear = d <= 4.2f;
        if (d > 4.2f) { windowOpen = false; DialogOpen = false; return; }
        // Zum Spieler drehen, damit man ihn ansprechen kann.
        if (player != null && d > 0.05f)
        {
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(to.normalized, Vector3.up), Time.deltaTime * 5f);
        }
        if (!DrivableCar.IsDriving && Input.GetKeyDown(KeyCode.E))
            windowOpen = !windowOpen;
        DialogOpen = windowOpen;
        // Ego-Modus: Cursor ist gefangen, Buttons nicht klickbar.
        // Tasten 1/2/3 machen dasselbe wie die Buttons.
        if (windowOpen)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) PrimaryAction();
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Alpha3))
            { windowOpen = false; DialogOpen = false; }
        }
    }

    void PrimaryAction()
    {
        if (questIndex >= 3) { windowOpen = false; DialogOpen = false; return; }
        if (!questAccepted)
        {
            questAccepted = true;
            killsDone = 0;
            hasItem = false;
            if (questIndex > 0) SpawnFetchItem();
            FloatingText.Spawn(transform.position + Vector3.up * 2.5f,
                "Neue Quest: " + questTitles[questIndex], new Color(1f, 0.8f, 0.1f));
        }
        else if (QuestDone())
        {
            GiveReward();
            questIndex++;
            questAccepted = false;
            killsDone = 0;
            hasItem = false;
            windowOpen = false;
            DialogOpen = false;
        }
    }

    bool QuestDone()
    {
        if (!questAccepted || questIndex >= 3) return false;
        if (questIndex == 0) return killsDone >= questKillsNeeded[0];
        return hasItem;
    }

    string ProgressText()
    {
        if (!questAccepted) return "Noch keine Quest angenommen.";
        if (questIndex == 0) return "Gegner erledigt: " + killsDone + " / " + questKillsNeeded[0];
        return hasItem ? "Du hast das Item! Gib es beim Sammler ab." : "Item noch nicht gefunden: " + questItemNames[questIndex];
    }

    void OnGUI()
    {
        if (player == null) return;
        float d = FlatDistance();
        if (d > 4.2f) return;
        if (!windowOpen)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
            };
            style.normal.textColor = Color.white;
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.Box(new Rect(Screen.width / 2f - 150f, Screen.height - 96f, 300f, 42f), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width / 2f - 150f, Screen.height - 90f, 300f, 32f),
                "E – Reden", style);
            return;
        }
        GUILayout.Window(9, new Rect(Screen.width / 2f - 230f, Screen.height - 280f, 460f, 240f),
            DrawWindow, "Alter Sammler");
    }

    void DrawWindow(int id)
    {
        if (questIndex >= 3)
        {
            GUILayout.Label("Danke, Held! Ohne dich wäre ich hier unten verhungert und verdurstet. Komm später wieder vorbei.");
            if (GUILayout.Button("Schließen (2)")) { windowOpen = false; DialogOpen = false; }
            return;
        }
        GUILayout.Label(questTitles[questIndex], GUI.skin.label);
        GUILayout.Label(questTexts[questIndex]);
        GUILayout.Label(ProgressText());
        if (!questAccepted)
        {
            if (GUILayout.Button("Quest annehmen (1)")) PrimaryAction();
        }
        else if (QuestDone())
        {
            if (GUILayout.Button("Abgeben (1)")) PrimaryAction();
        }
        else GUILayout.Label("Noch nicht fertig – komm wieder, wenn es erledigt ist.");
        if (GUILayout.Button("Schließen (2)")) { windowOpen = false; DialogOpen = false; }
    }

    void SpawnFetchItem()
    {
        if (fetchItem != null) Object.Destroy(fetchItem);
        Vector3 pos = waveManager != null
            ? waveManager.GetSpawnPosition(10f)
            : transform.position + new Vector3(12f, 0, 12f);
        // Auf Janis' Etage, nicht auf y=0.5: Auf Level 2 (y=-10) schwebte
        // das Item sonst 10 m über ihm und war unerreichbar (Trigger r=2).
        float floorRef = player != null ? player.position.y - 1f : transform.position.y;
        pos.y = DungeonGrounding.GroundY(pos, floorRef, floorRef) + 0.55f;
        fetchItem = new GameObject("QuestItem_" + questItemNames[questIndex]);
        fetchItem.transform.position = pos;
        if (questIndex == 1)
        {
            // Bottich: brown bucket with a gold glow ring underneath.
            var bucket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bucket.transform.SetParent(fetchItem.transform, false);
            bucket.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            bucket.GetComponent<Renderer>().material = DungeonCityVisuals.CreateMaterial(new Color(0.4f, 0.25f, 0.1f));
            Object.Destroy(bucket.GetComponent<Collider>());
        }
        else
        {
            // Essen: wooden crate with a red apple on top.
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.transform.SetParent(fetchItem.transform, false);
            crate.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            crate.GetComponent<Renderer>().material = DungeonCityVisuals.CreateMaterial(new Color(0.45f, 0.3f, 0.12f));
            Object.Destroy(crate.GetComponent<Collider>());
            var apple = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            apple.transform.SetParent(fetchItem.transform, false);
            apple.transform.localPosition = new Vector3(0, 0.55f, 0);
            apple.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
            apple.GetComponent<Renderer>().material = DungeonCityVisuals.CreateMaterial(new Color(0.9f, 0.1f, 0.1f), true);
            Object.Destroy(apple.GetComponent<Collider>());
        }
        // Gold beacon so the item is easy to spot.
        var beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beacon.transform.SetParent(fetchItem.transform, false);
        beacon.transform.localPosition = new Vector3(0, -0.5f, 0);
        beacon.transform.localScale = new Vector3(1.2f, 0.05f, 1.2f);
        beacon.GetComponent<Renderer>().material = DungeonCityVisuals.CreateMaterial(new Color(1f, 0.8f, 0.1f), true);
        Object.Destroy(beacon.GetComponent<Collider>());
        // Trigger with its own Rigidbody (like the cave teleporter):
        // the player uses a CharacterController, so the trigger needs
        // the Rigidbody on this side to fire OnTriggerEnter.
        var trigger = fetchItem.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 2f;
        var rb = fetchItem.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
        fetchItem.AddComponent<QuestItemPickup>().giver = this;
    }

    public void OnItemPickedUp(GameObject item)
    {
        if (item != fetchItem) return;
        hasItem = true;
        Object.Destroy(item);
        fetchItem = null;
        FloatingText.Spawn(player.position + Vector3.up * 2.2f,
            questItemNames[questIndex] + " gefunden! Bring es zum Sammler.", new Color(1f, 0.8f, 0.1f));
    }

    void GiveReward()
    {
        if (questIndex == 0)
        {
            if (playerInventory != null) playerInventory.gold += 100;
            if (playerHealth != null) playerHealth.Heal(25);
            FloatingText.Spawn(player.position + Vector3.up * 2.2f, "QUEST FERTIG! +100 Gold, +25 HP", new Color(1f, 0.8f, 0.1f));
        }
        else if (questIndex == 1)
        {
            if (playerInventory != null) playerInventory.gold += 150;
            if (playerHealth != null)
            {
                playerHealth.maxHP += 20;
                playerHealth.Heal(20);
            }
            FloatingText.Spawn(player.position + Vector3.up * 2.2f, "QUEST FERTIG! +150 Gold, +20 Max-HP", new Color(1f, 0.8f, 0.1f));
        }
        else
        {
            if (playerInventory != null) playerInventory.gold += 200;
            if (playerHealth != null) playerHealth.Heal(playerHealth.maxHP);
            if (player != null)
                EnemyDropEmitter.SpawnPickup(player.position + Vector3.forward * 1.5f, PickupKind.Item, 0, 0,
                    EnemyDropEmitter.CreateRandomItem(false), null);
            FloatingText.Spawn(player.position + Vector3.up * 2.2f, "QUEST FERTIG! +200 Gold + Item", new Color(1f, 0.8f, 0.1f));
        }
    }

    // Walks into the fetch item to pick it up.
    public class QuestItemPickup : MonoBehaviour
    {
        public QuestGiver giver;
        void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
                giver?.OnItemPickedUp(gameObject);
        }
    }
}
