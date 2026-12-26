using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Neue Asset-Packs vom 26.12.2026 (Janis: „Guck mal ich habe ein
// paar Assets reingeladen guck mal, ob du damit was Geiles
// anfangen kannst."):
// - Mimic prototype (bl4st): prozedurales Bein-Wesen, hier als
//   Fallen-Truhe – steht wie eine normale Truhe, wacht auf, wenn
//   Janis nah rangeht, jagt ihn und lässt Loot fallen.
// - MonsterMutant 7: ersetzt die Code-Ghul-Figur (schwerer
//   Gegner) durch ein echtes animiertes 3D-Monster.
// - Birds (Zacxophone): Vogelschwärme kreisen über beiden Hallen.
// - RPGAnimationsPackFREE (DoubleL): Humanoid-Clips auf dem
//   Cyborg-Wächter (Idle + Dialog-Gesten). Der Held ist aus Code
//   gebaut (kein Rig), DoubleL-Clips brauchen ein Skelett – sie
//   auf den Helden zu legen hieße, sein Key-Art-Aussehen durch
//   eine graue Mannequin-Figur zu ersetzen. Deshalb Cyborg.
//
// Zweite Runde (Janis, 26.12. 16:59 Uhr: „Ich habe noch mehr
// importiert."):
// - Ghoul / AnkleGrabber: kleines animiertes Beißer-Wesen, neuer
//   schneller Gegner-Typ (GhoulAnimDriver unten). Das Pack-
//   Demo-Skript hört auf Tasten (E/W/Q ...) und wird deaktiviert.
// - 3D Sci-fi Alien Cactus (URP): leuchtende Alien-Kakteen als
//   Deko-Gruppen in beiden Hallen (DungeonAssetProps).
//
// Dritte Runde (26.12. 19:55 Uhr): Swamper als neuer Gegner-
// Typ (SwamperAnimDriver unten), dazu Welt-Deko in
// DungeonAssetProps.PlaceNewWorldAssets.
//
// Wichtig: Diese Datei referenziert KEINE Typen aus den Packs
// (MimicSpace usw.), damit der Code auch ohne die Packs und im
// Player-Build kompiliert. Pack-Komponenten werden über den
// Typnamen gefunden und per Reflection gesteuert. Die Prefabs
// selbst lädt DungeonAssetProps (nur im Editor, wie alle Packs).

// ----------------------------------------------------------------
// Fallen-Truhe: schläft als Truhe, wacht auf und jagt den Spieler.
// Das Wesen selbst ist das Mimic-Pack-Prefab (Kugelkörper mit
// prozeduralen Beinen) oder – ohne Pack – eine kleine dunkle
// Code-Krake. Schaden/Loot laufen über die normalen Systeme
// (Health, EnemyDropEmitter), zählt nicht zur Welle.
// ----------------------------------------------------------------
public class MimicTrap : MonoBehaviour
{
    public GameObject creature;    // schlafend unsichtbar in der Truhe
    public GameObject chestVisual; // die Truhe, die Janis sieht

    Transform player;
    Health playerHealth;
    bool awake;
    float wakeAt = -1f;
    float nextBiteAt;
    Vector3 lastPos;
    Vector3 smoothVel;

    // Mimic-Pack-Komponente + Felder (per Reflection, s. Kopf).
    Component mimicComp;
    FieldInfo fVelocity, fLegCount, fDeployedLegs;
    static readonly List<MimicTrap> All = new List<MimicTrap>();

    const float WakeRange = 3.4f;
    const float ChaseSpeed = 2.9f;
    const float BiteRange = 1.5f;
    const int BiteDamage = 9;

    public void Init(GameObject creatureObject, GameObject chestObject)
    {
        creature = creatureObject;
        chestVisual = chestObject;
        if (creature != null)
        {
            creature.SetActive(false);
            foreach (var c in creature.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string tn = c.GetType().Name;
                // Pack-eigene Steuerung aus: „Movement" liest sonst
                // Janis' WASD und würde das Wesen mitbewegen.
                if (tn == "Movement" && c is Behaviour b) b.enabled = false;
                if (tn == "Mimic")
                {
                    mimicComp = c;
                    var t = c.GetType();
                    fVelocity = t.GetField("velocity");
                    fLegCount = t.GetField("legCount");
                    fDeployedLegs = t.GetField("deployedLegs");
                    // Weniger Beine/Auflösung = mobile-ready.
                    SetField(t, c, "numberOfLegs", 4);
                    SetField(t, c, "partsPerLeg", 3);
                    SetField(t, c, "legResolution", 18);
                    SetField(t, c, "newLegRadius", 1.9f);
                    SetField(t, c, "minLegDistance", 1.3f);
                }
            }
        }
        lastPos = transform.position;
    }

    static void SetField(System.Type t, object o, string name, object value)
    {
        try { t.GetField(name)?.SetValue(o, value); } catch { }
    }

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.transform; playerHealth = p.GetComponent<Health>(); }
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform; playerHealth = p.GetComponent<Health>();
        }

        if (!awake)
        {
            // Schläft: nur auf Nähe prüfen. Kurz vorher wackelt die
            // Truhe als Warnung, dann bricht das Wesen heraus.
            float d = HorizontalDistance(transform.position, player.position);
            if (wakeAt < 0f && d < WakeRange) wakeAt = Time.time + 0.45f;
            if (wakeAt > 0f)
            {
                if (chestVisual != null)
                    chestVisual.transform.localRotation =
                        Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 40f) * 4f);
                if (Time.time >= wakeAt) Wake();
            }
            return;
        }

        // Wach: Spieler jagen (direkt, wie die anderen Gegner über
        // den Boden; Fluss/Wände bremsen über die Grounding-Höhe
        // nicht – das Wesen klettert notfalls über Ufer, Beine
        // finden per Raycast Halt).
        Vector3 to = player.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        Vector3 vel = Vector3.zero;
        if (dist > 0.9f)
        {
            vel = to.normalized * ChaseSpeed;
            transform.position += vel * Time.deltaTime;
            Quaternion look = Quaternion.LookRotation(to.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 6f * Time.deltaTime);
        }
        float ground = DungeonGrounding.GroundY(transform.position, 0f, 0f);
        Vector3 pos = transform.position;
        pos.y = Mathf.Lerp(pos.y, ground, 8f * Time.deltaTime);
        transform.position = pos;

        // Echte Geschwindigkeit ans Pack geben (Bein-Platzierung).
        if (Time.deltaTime > 0f)
        {
            Vector3 inst = (transform.position - lastPos) / Time.deltaTime;
            smoothVel = Vector3.Lerp(smoothVel, inst, 0.35f);
            lastPos = transform.position;
        }
        if (mimicComp != null && fVelocity != null)
        {
            try { fVelocity.SetValue(mimicComp, smoothVel); } catch { }
        }

        // Beißen mit Abklingzeit (fair, wie Gegner-Kontakt).
        if (dist < BiteRange && Time.time >= nextBiteAt)
        {
            nextBiteAt = Time.time + 0.85f;
            if (playerHealth != null) playerHealth.Take(BiteDamage);
            DungeonAudio.PlayGrowl();
            if (creature != null)
                creature.transform.localPosition = Vector3.forward * 0.35f;
        }
        else if (creature != null)
        {
            creature.transform.localPosition = Vector3.Lerp(
                creature.transform.localPosition, Vector3.zero, 6f * Time.deltaTime);
        }
    }

    void Wake()
    {
        awake = true;
        // Truhe bleibt offen/kaputt zurück, Wesen kommt raus.
        if (chestVisual != null)
        {
            chestVisual.transform.localRotation = Quaternion.Euler(-38f, 24f, 8f);
            chestVisual.transform.SetParent(transform.parent, true);
        }
        if (creature != null) creature.SetActive(true);
        DungeonAudio.PlayGrowl();
        FloatingText.Spawn(transform.position + Vector3.up * 1.6f, "MIMIC!", new Color(1f, 0.35f, 0.2f));
        BloodHit.Spawn(transform.position + Vector3.up * 0.5f);

        // Pack-Eigenheit: Mimic.Start/ResetMimic zerstört ALLE
        // Beine in der Szene (auch die schon wacher Mimics) und
        // deren Zähler bleiben stehen – sie blieben beinlos.
        // Darum hier bei den anderen Zähler zurücksetzen, dann
        // wachsen ihre Beine von selbst nach.
        foreach (var other in All)
        {
            if (other == null || other == this || !other.awake) continue;
            try
            {
                other.fLegCount?.SetValue(other.mimicComp, 0);
                other.fDeployedLegs?.SetValue(other.mimicComp, 0);
            }
            catch { }
        }
        lastPos = transform.position;
    }

    static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Kandidaten-Plätze pro Halle (lokale Koordinaten, abseits
    // der Hauptstraße): nahe Häusern/Ruinen/Ecken, wo eine Truhe
    // glaubwürdig steht. Geprüft wird zusätzlich Weg + Fluss.
    public static Vector3[] Candidates(bool east)
    {
        return east
            ? new[]
              {
                  new Vector3(10f, 0f, 48f), new Vector3(50f, 0f, 10f),
                  new Vector3(14f, 0f, 8f),  new Vector3(46f, 0f, 50f),
                  new Vector3(30f, 0f, 48f), new Vector3(30f, 0f, 8f),
              }
            : new[]
              {
                  new Vector3(8f, 0f, 10f),  new Vector3(48f, 0f, 48f),
                  new Vector3(12f, 0f, 50f), new Vector3(50f, 0f, 12f),
                  new Vector3(24f, 0f, 10f), new Vector3(40f, 0f, 50f),
              };
    }

    public static bool SpotFree(Vector3 pos)
    {
        return !DungeonPaths.IsOnPath(pos, 1.3f)
            && !ReturnalBiome.IsInRiver(pos, 1.6f);
    }

    // Gemeinsamer Abschluss für Pack- und Code-Variante: Leben,
    // garantierter Loot (Item + Gold), Treffer-Collider.
    public static MimicTrap FinishSetup(GameObject root, GameObject creature, GameObject chest)
    {
        var cap = root.AddComponent<CapsuleCollider>();
        cap.isTrigger = true;
        cap.center = new Vector3(0f, 0.55f, 0f);
        cap.height = 1.1f;
        cap.radius = 0.55f;
        var body = root.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;
        var health = root.AddComponent<Health>();
        health.Initialize(150);
        var drops = root.AddComponent<EnemyDropEmitter>();
        drops.xpAmount = 30;
        drops.minGold = 18;
        drops.maxGold = 30;
        drops.itemDropChance = 1f; // Falle = Belohnung
        var trap = root.AddComponent<MimicTrap>();
        trap.Init(creature, chest);
        return trap;
    }

    // Player-Build / ohne Packs: Code-Truhe + kleine dunkle Krake.
    public static void PlaceAll(Transform parent, bool east)
    {
        int placed = 0;
        foreach (var pos in Candidates(east))
        {
            if (placed >= 2) break;
            if (!SpotFree(pos)) continue;
            var root = new GameObject("MimicFalle");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, placed * 140f + 35f, 0f);
            var chest = BuildCodeChest(root.transform);
            var creature = KrakenBuilder.Build("MimicWesen", 1.15f,
                new Color(0.16f, 0.05f, 0.22f), new Color(1f, 0.25f, 0.4f));
            creature.transform.SetParent(root.transform, false);
            FinishSetup(root, creature, chest);
            placed++;
        }
    }

    // Schlichte Holztruhe mit Metallbändern und Schloss – sieht
    // aus wie Loot, ist aber die Falle.
    public static GameObject BuildCodeChest(Transform parent)
    {
        var chest = new GameObject("FallenTruhe");
        chest.transform.SetParent(parent, false);
        var wood = DungeonCityVisuals.CreateMaterial(new Color(0.32f, 0.20f, 0.10f));
        var darkWood = DungeonCityVisuals.CreateMaterial(new Color(0.22f, 0.13f, 0.07f));
        var metal = DungeonCityVisuals.CreateMaterial(new Color(0.45f, 0.42f, 0.38f));
        var gold = DungeonCityVisuals.CreateMaterial(new Color(0.85f, 0.62f, 0.15f), true);
        Box(chest.transform, new Vector3(0f, 0.30f, 0f), new Vector3(1.15f, 0.60f, 0.80f), wood);
        Box(chest.transform, new Vector3(0f, 0.68f, 0f), new Vector3(1.20f, 0.18f, 0.85f), darkWood);
        Box(chest.transform, new Vector3(-0.38f, 0.42f, 0f), new Vector3(0.10f, 0.86f, 0.86f), metal);
        Box(chest.transform, new Vector3(0.38f, 0.42f, 0f), new Vector3(0.10f, 0.86f, 0.86f), metal);
        Box(chest.transform, new Vector3(0f, 0.55f, 0.43f), new Vector3(0.22f, 0.28f, 0.06f), gold);
        return chest;
    }

    static void Box(Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(b.GetComponent<Collider>());
        b.transform.SetParent(parent, false);
        b.transform.localPosition = pos;
        b.transform.localScale = scale;
        b.GetComponent<Renderer>().material = mat;
    }
}

// ----------------------------------------------------------------
// MonsterMutant-Animation: Der Pack-Controller hat keine Parameter
// und spielt eine Demo-Schleife (Angriffe/Tod im Kreis). Dieser
// Treiber spielt stattdessen gezielt Idle/Laufen/Angriff/GetHit
// über Animator.Play/CrossFade – die Exit-Time-Übergänge der Demo
// werden so jedes Mal überstimmt.
// ----------------------------------------------------------------
public class MutantAnimDriver : MonoBehaviour
{
    Animator animator;
    Health health;
    Vector3 lastPos;
    string current = "";
    float nextAttackAt;
    int lastHP = -1;
    float getHitUntil;

    public void Init(Animator anim)
    {
        animator = anim;
        health = GetComponentInParent<Health>();
        lastPos = transform.position;
        if (health != null) lastHP = health.currentHP;
    }

    void Update()
    {
        if (animator == null || !Application.isPlaying) return;
        Vector3 delta = transform.position - lastPos;
        delta.y = 0f;
        float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
        lastPos = transform.position;

        // Treffer-Reaktion (HP gefallen). Health hängt am Gegner-
        // Root und wird erst nach dem Spawn gesetzt – faul holen.
        if (health == null) health = GetComponentInParent<Health>();
        if (health != null)
        {
            if (lastHP > 0 && health.currentHP < lastHP)
                getHitUntil = Time.time + 0.45f;
            lastHP = health.currentHP;
        }

        var p = GameObject.FindGameObjectWithTag("Player");
        float dist = p != null
            ? Vector3.Distance(transform.position, p.transform.position)
            : 99f;

        string want;
        if (Time.time < getHitUntil) want = "gethit1";
        else if (dist < 2.3f && Time.time >= nextAttackAt)
        {
            want = "attack" + Random.Range(1, 6);
            nextAttackAt = Time.time + Random.Range(1.1f, 1.9f);
        }
        else if (speed > 0.25f) want = "walk3";
        else want = "idle1";

        // Animator-Geschwindigkeit an echte Bewegung koppeln,
        // damit die Beine nicht rutschen.
        animator.speed = want == "walk3" ? Mathf.Clamp(speed / 1.9f, 0.6f, 1.6f) : 1f;

        var info = animator.GetCurrentAnimatorStateInfo(0);
        bool inWant = info.IsName(want);
        if (want != current || !inWant)
        {
            // Angriff/GetHit nur neu starten, wenn er nicht schon
            // läuft; Laufen/Idle dürfen loopen.
            bool oneShot = want.StartsWith("attack") || want.StartsWith("gethit");
            if (!oneShot || !inWant)
            {
                animator.CrossFadeInFixedTime(want, 0.12f);
                current = want;
            }
        }
    }
}

// ----------------------------------------------------------------
// Ghoul-AnkleGrabber-Animation: Der Pack-Controller hat Bool-
// Parameter pro State (IdleOne/IdleAlert/Run/AnkleBite/Hit ...),
// das Demo-Skript schaltet sie per Tastendruck. Dieser Treiber
// setzt stattdessen genau den Bool, der zur Lage passt (Idle /
// Rennen / Beißen / Treffer), und crossfaded direkt in den State.
// ----------------------------------------------------------------
public class GhoulAnimDriver : MonoBehaviour
{
    Animator animator;
    Health health;
    Vector3 lastPos;
    string current = "";
    float nextBiteAt;
    int lastHP = -1;
    float hitUntil;

    static readonly string[] AllStates =
        { "IdleOne", "IdleAlert", "Sleeps", "AngryReaction", "Hit",
          "AnkleBite", "CrochBite", "Dies", "HushLittleBaby", "Run" };

    public void Init(Animator anim)
    {
        animator = anim;
        health = GetComponentInParent<Health>();
        lastPos = transform.position;
        if (health != null) lastHP = health.currentHP;
    }

    void Update()
    {
        if (animator == null || !Application.isPlaying) return;
        Vector3 delta = transform.position - lastPos;
        delta.y = 0f;
        float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
        lastPos = transform.position;

        if (health == null) health = GetComponentInParent<Health>();
        if (health != null)
        {
            if (lastHP > 0 && health.currentHP < lastHP)
                hitUntil = Time.time + 0.4f;
            lastHP = health.currentHP;
        }

        var p = GameObject.FindGameObjectWithTag("Player");
        float dist = p != null
            ? Vector3.Distance(transform.position, p.transform.position)
            : 99f;

        string want;
        if (Time.time < hitUntil) want = "Hit";
        else if (dist < 1.6f && Time.time >= nextBiteAt)
        {
            want = Random.value < 0.5f ? "AnkleBite" : "CrochBite";
            nextBiteAt = Time.time + Random.Range(0.9f, 1.5f);
        }
        else if (speed > 0.25f) want = "Run";
        else if (dist < 9f) want = "IdleAlert";
        else want = "IdleOne";

        // Lauf-Tempo an echte Bewegung koppeln (kein Bein-Rutschen).
        animator.speed = want == "Run" ? Mathf.Clamp(speed / 3.4f, 0.6f, 1.5f) : 1f;

        if (want == current && animator.GetCurrentAnimatorStateInfo(0).IsName(want))
            return;
        // Genau einen Bool setzen, damit die Controller-Übergänge
        // nicht gegen den CrossFade arbeiten.
        foreach (string s in AllStates)
            animator.SetBool(s, s == want);
        animator.CrossFadeInFixedTime(want, 0.12f);
        current = want;
    }
}

// ----------------------------------------------------------------
// Vogelschwarm: kreist langsam über der Halle, leichtes Auf und
// Ab. Reine Deko, keine Kollision.
// ----------------------------------------------------------------
public class BirdFlock : MonoBehaviour
{
    public Vector3 center;
    public float radius = 24f;
    public float height = 16f;
    public float angularSpeed = 0.055f; // rad/s, gemächlich
    public float phase;

    void Update()
    {
        if (!Application.isPlaying) return;
        float a = phase + Time.time * angularSpeed;
        Vector3 pos = center + new Vector3(
            Mathf.Cos(a) * radius,
            height + Mathf.Sin(Time.time * 0.35f + phase) * 1.4f,
            Mathf.Sin(a) * radius);
        Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
        if (angularSpeed < 0f) tangent = -tangent;
        // Lokal, weil die Ost-Halle als Ganzes +60 m verschoben
        // wird – der Schwarm gehört zu seiner Halle.
        transform.localPosition = pos;
        if (tangent.sqrMagnitude > 0.001f)
            transform.localRotation = Quaternion.LookRotation(tangent, Vector3.up);
    }
}

// ----------------------------------------------------------------
// Cyborg-Wächter mit RPG-Animationen (DoubleL): Humanoid-Clips
// brauchen einen Humanoid-Avatar. Der Cyborg hat ein UE-artiges
// Skelett (pelvis/spine/upperarm_l ...), daraus bauen wir im
// Editor einen Avatar (AvatarBuilder) und spielen Idle +
// gelegentliche Dialog-Gesten über die Playables-API. Klappt
// irgendwas nicht, bleibt der Pack-eigene Controller aktiv.
// ----------------------------------------------------------------
public class CyborgRpgIdle : MonoBehaviour
{
    public AnimationClip idleClip;
    public AnimationClip[] gestureClips;

    Animator animator;
    PlayableGraph graph;
    bool running;
    float nextGestureAt;
    float gestureEndsAt;
    bool inGesture;

    public void Init(Animator anim, AnimationClip idle, AnimationClip[] gestures)
    {
        animator = anim;
        idleClip = idle;
        gestureClips = gestures;
    }

    void Start()
    {
        if (!Application.isPlaying || animator == null || idleClip == null) return;
        try
        {
            if (animator.avatar == null || !animator.avatar.isHuman)
            {
                Avatar built = BuildHumanAvatar(transform);
                if (built == null || !built.isValid || !built.isHuman) return;
                animator.avatar = built;
            }
            Play(idleClip);
            running = true;
            nextGestureAt = Time.time + Random.Range(6f, 12f);
        }
        catch { running = false; }
    }

    void Update()
    {
        if (!running || gestureClips == null || gestureClips.Length == 0) return;
        if (!inGesture && Time.time >= nextGestureAt)
        {
            var clip = gestureClips[Random.Range(0, gestureClips.Length)];
            if (clip != null)
            {
                Play(clip);
                inGesture = true;
                gestureEndsAt = Time.time + clip.length;
            }
            nextGestureAt = Time.time + Random.Range(9f, 18f);
        }
        else if (inGesture && Time.time >= gestureEndsAt)
        {
            Play(idleClip);
            inGesture = false;
        }
    }

    void Play(AnimationClip clip)
    {
        if (graph.IsValid()) graph.Destroy();
        AnimationPlayableUtilities.PlayClip(animator, clip, out graph);
    }

    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }

    // UE-Bonennamen des Cyborg-Pawn auf Humanoid-Bones abbilden.
    static Avatar BuildHumanAvatar(Transform root)
    {
        var bones = new Dictionary<string, Transform>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (!bones.ContainsKey(t.name)) bones[t.name] = t;

        string[][] map =
        {
            new[] { "Hips", "pelvis" },
            new[] { "Spine", "spine_01" },
            new[] { "Chest", "spine_02" },
            new[] { "UpperChest", "spine_03" },
            new[] { "Neck", "neck_01" },
            new[] { "Head", "head" },
            new[] { "LeftShoulder", "clavicle_l" },
            new[] { "LeftUpperArm", "upperarm_l" },
            new[] { "LeftLowerArm", "lowerarm_l" },
            new[] { "LeftHand", "hand_l" },
            new[] { "RightShoulder", "clavicle_r" },
            new[] { "RightUpperArm", "upperarm_r" },
            new[] { "RightLowerArm", "lowerarm_r" },
            new[] { "RightHand", "hand_r" },
            new[] { "LeftUpperLeg", "thigh_l" },
            new[] { "LeftLowerLeg", "calf_l" },
            new[] { "LeftFoot", "foot_l" },
            new[] { "LeftToes", "ball_l" },
            new[] { "RightUpperLeg", "thigh_r" },
            new[] { "RightLowerLeg", "calf_r" },
            new[] { "RightFoot", "foot_r" },
            new[] { "RightToes", "ball_r" },
        };
        var skeleton = new List<SkeletonBone>();
        var human = new List<HumanBone>();
        foreach (var pair in map)
        {
            if (!bones.TryGetValue(pair[1], out var bone)) return null;
            skeleton.Add(new SkeletonBone
            {
                name = pair[1],
                position = bone.localPosition,
                rotation = bone.localRotation,
                scale = bone.localScale,
            });
            human.Add(new HumanBone
            {
                humanName = pair[0],
                boneName = pair[1],
                limit = new HumanLimit { useDefaultValues = true },
            });
        }
        var desc = new HumanDescription
        {
            skeleton = skeleton.ToArray(),
            human = human.ToArray(),
            upperArmTwist = 0.5f,
            lowerArmTwist = 0.5f,
            upperLegTwist = 0.5f,
            lowerLegTwist = 0.5f,
            armStretch = 0.05f,
            legStretch = 0.05f,
            feetSpacing = 0f,
            hasTranslationDoF = false,
        };
        return AvatarBuilder.BuildHumanAvatar(root.gameObject, desc);
    }
}

// ----------------------------------------------------------------
// Swamper-Animation (dritte Asset-Runde, 26.12. 19:55 Uhr):
// Sumpf-Monster mit Humanoid-Rig. Clips aus der Pack-FBX werden
// gezielt gespielt (Idle/Laufen/Angriff/Treffer über Playables).
// Hat die FBX keine passenden Clips, bewegt sich die Figur
// prozedural (Wippen + Neigen + Angriffs-Ausfall), damit sie
// nie als starre Statue durchs Level gleitet.
// ----------------------------------------------------------------
public class SwamperAnimDriver : MonoBehaviour
{
    Animator animator;
    AnimationClip idleClip, walkClip, attackClip, hitClip;
    PlayableGraph graph;
    AnimationClip current;
    Health health;
    Vector3 lastPos;
    Vector3 baseLocalPos;
    int lastHP = -1;
    float hitUntil;
    float nextAttackAt;
    float attackUntil;
    float phase;

    public void Init(Animator anim, AnimationClip idle, AnimationClip walk,
                     AnimationClip attack, AnimationClip hit)
    {
        animator = anim;
        idleClip = idle;
        walkClip = walk;
        attackClip = attack;
        hitClip = hit;
        health = GetComponentInParent<Health>();
        lastPos = transform.position;
        baseLocalPos = transform.localPosition;
        phase = Random.value * 10f;
        if (health != null) lastHP = health.currentHP;
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        Vector3 delta = transform.position - lastPos;
        delta.y = 0f;
        float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
        lastPos = transform.position;

        if (health == null) health = GetComponentInParent<Health>();
        if (health != null)
        {
            if (lastHP > 0 && health.currentHP < lastHP)
                hitUntil = Time.time + 0.4f;
            lastHP = health.currentHP;
        }

        var p = GameObject.FindGameObjectWithTag("Player");
        float dist = p != null
            ? Vector3.Distance(transform.position, p.transform.position)
            : 99f;
        if (dist < 2.2f && Time.time >= nextAttackAt)
        {
            attackUntil = Time.time + 0.55f;
            nextAttackAt = Time.time + Random.Range(1.2f, 2.0f);
        }

        AnimationClip want =
            Time.time < hitUntil && hitClip != null ? hitClip :
            Time.time < attackUntil && attackClip != null ? attackClip :
            speed > 0.25f && walkClip != null ? walkClip :
            idleClip;
        if (want != null && animator != null && want != current)
        {
            if (graph.IsValid()) graph.Destroy();
            AnimationPlayableUtilities.PlayClip(animator, want, out graph);
            current = want;
        }

        // Prozeduraler Anteil immer: schweres Wippen beim Laufen,
        // Ausfall beim Angriff – auch mit Clips lebendiger.
        float bob = speed > 0.25f
            ? Mathf.Abs(Mathf.Sin(Time.time * 5.2f + phase)) * 0.07f
            : Mathf.Sin(Time.time * 1.6f + phase) * 0.02f;
        float lunge = Time.time < attackUntil
            ? Mathf.Sin((attackUntil - Time.time) / 0.55f * Mathf.PI) * 0.28f
            : 0f;
        Vector3 lp = baseLocalPos;
        lp.y += bob;
        transform.localPosition = lp + new Vector3(0f, 0f, lunge);
        float lean = speed > 0.25f ? 4f : 0f;
        transform.localRotation = Quaternion.Euler(
            lean + (Time.time < attackUntil ? 10f : 0f), 0f,
            Mathf.Sin(Time.time * 2.6f + phase) * 2f);
    }

    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
