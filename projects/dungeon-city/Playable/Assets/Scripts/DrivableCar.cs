using System.Collections.Generic;
using UnityEngine;

// Fahrbares Auto (Janis, 26.12.: "Kann ich auch in das Auto
// einsteigen und damit rumfahren? ... Ja.").
// Ein intaktes Neon-Auto steht neben der Hauptstrasse nahe dem
// Spawn (nicht auf dem Weg). E = ein-/aussteigen, WASD fahren,
// Shift schneller, Leertaste Handbremse. Top-Down-Kamera folgt
// dem Auto, Ego-Modus (V) = Verfolger-Kamera (FirstPersonMode).
// Kollision mit Felsen/Haeusern/Baeumen: Auto bleibt stehen.
// Gegner werden bei Fahrt weggeschubst/ueberfahren (fair,
// gedeckelt, Boss nur wenig). Spieler im Auto nicht
// unverwundbar: Health.Take halbiert den Schaden (Karosserie).
public class DrivableCar : MonoBehaviour
{
    public static bool IsDriving { get; private set; }
    public static Transform CurrentTransform { get; private set; }
    public static float CurrentSpeed { get; private set; }

    static DrivableCar instance;

    Transform player;
    GameObject playerBody;
    CharacterController playerController;
    SimpleFollow follow;
    Transform savedFollowTarget;

    bool driving;
    float speed;          // m/s, vorwaerts positiv
    float steerVisual;
    float wheelSpin;      // akkumulierter Radwinkel (Grad)
    float bodyRoll, bodyPitch;
    float carYaw = 28f;
    float enterCooldownUntil;
    readonly List<Renderer> hiddenBody = new List<Renderer>();
    readonly Dictionary<Health, float> runOverCooldown = new Dictionary<Health, float>();
    Transform wheelFL, wheelFR, wheelRL, wheelRR;
    Light headlight;
    GUIStyle promptStyle;

    public static void Ensure(Transform playerTransform, GameObject cameraObject)
    {
        if (instance != null) return;
        var go = new GameObject("DrivableCar");
        instance = go.AddComponent<DrivableCar>();
        instance.player = playerTransform;
        if (playerTransform != null)
        {
            Transform body = playerTransform.Find("PlayerBody");
            instance.playerBody = body != null ? body.gameObject : null;
            instance.playerController = playerTransform.GetComponent<CharacterController>();
        }
        if (cameraObject != null)
            instance.follow = cameraObject.GetComponent<SimpleFollow>();
        instance.Build();
    }

    void Build()
    {
        // Neben der Hauptstrasse beim Spawn, Front Richtung
        // Strassenverlauf (Nordost). Abstand zur Wegmitte
        // ca. 3 m - der Weg bleibt komplett frei.
        transform.position = new Vector3(5.2f,
            DungeonHeight.HeightAtWorld(5.2f, 1.8f), 1.8f);
        transform.rotation = Quaternion.Euler(0f, 28f, 0f);

        Color paint = new Color(0.08f, 0.32f, 0.38f);
        Color dark = new Color(0.05f, 0.05f, 0.07f);
        Color glass = new Color(0.10f, 0.22f, 0.30f);
        Color cyan = new Color(0.15f, 0.85f, 1f);
        Color pink = new Color(1f, 0.22f, 0.55f);

        // Karosserie (Laenge entlang +Z = Fahrtrichtung).
        Part(PrimitiveType.Cube, "CarBody", new Vector3(0f, 0.58f, 0f),
            new Vector3(1.9f, 0.72f, 4.2f), paint, true);
        Part(PrimitiveType.Cube, "CarNose", new Vector3(0f, 0.48f, 2.05f),
            new Vector3(1.78f, 0.5f, 0.55f), paint, false);
        Part(PrimitiveType.Cube, "CarCabin", new Vector3(0f, 1.22f, -0.25f),
            new Vector3(1.68f, 0.68f, 2.15f), glass, false);
        Part(PrimitiveType.Cube, "CarRoof", new Vector3(0f, 1.60f, -0.25f),
            new Vector3(1.78f, 0.10f, 2.3f), paint, false);
        // Neon-Streifen + Unterboden-Glow (klar erkennbar:
        // dieses Auto faehrt, die Wracks nicht).
        GameObject stripeL = Part(PrimitiveType.Cube, "CarStripeL",
            new Vector3(-0.97f, 0.72f, 0f), new Vector3(0.05f, 0.12f, 4.0f), cyan, false);
        GameObject stripeR = Part(PrimitiveType.Cube, "CarStripeR",
            new Vector3(0.97f, 0.72f, 0f), new Vector3(0.05f, 0.12f, 4.0f), cyan, false);
        Material cyanGlow = ShotFX.GlowMaterial(cyan, 2.2f, 0.95f);
        if (cyanGlow != null)
        {
            stripeL.GetComponent<Renderer>().sharedMaterial = cyanGlow;
            stripeR.GetComponent<Renderer>().sharedMaterial = cyanGlow;
        }
        GameObject under = Part(PrimitiveType.Cube, "CarUnderglow",
            new Vector3(0f, 0.10f, 0f), new Vector3(2.15f, 0.06f, 4.45f), pink, false);
        Material pinkGlow = ShotFX.GlowMaterial(pink, 1.5f, 0.55f);
        if (pinkGlow != null) under.GetComponent<Renderer>().sharedMaterial = pinkGlow;
        // Scheinwerfer + Ruecklicht.
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject lamp = Part(PrimitiveType.Sphere, "Headlamp",
                new Vector3(side * 0.62f, 0.62f, 2.32f),
                new Vector3(0.30f, 0.24f, 0.14f), new Color(1f, 0.95f, 0.75f), false);
            Material lampGlow = ShotFX.GlowMaterial(new Color(1f, 0.92f, 0.65f), 2.6f, 0.96f);
            if (lampGlow != null) lamp.GetComponent<Renderer>().sharedMaterial = lampGlow;
        }
        GameObject tail = Part(PrimitiveType.Cube, "TailLight",
            new Vector3(0f, 0.72f, -2.12f), new Vector3(1.5f, 0.16f, 0.08f),
            new Color(1f, 0.15f, 0.2f), false);
        Material tailGlow = ShotFX.GlowMaterial(new Color(1f, 0.15f, 0.2f), 2.2f, 0.95f);
        if (tailGlow != null) tail.GetComponent<Renderer>().sharedMaterial = tailGlow;
        // Spoiler.
        Part(PrimitiveType.Cube, "Spoiler", new Vector3(0f, 1.18f, -2.0f),
            new Vector3(1.85f, 0.09f, 0.42f), dark, false);
        Part(PrimitiveType.Cube, "SpoilerLegL", new Vector3(-0.7f, 0.98f, -2.0f),
            new Vector3(0.10f, 0.34f, 0.10f), dark, false);
        Part(PrimitiveType.Cube, "SpoilerLegR", new Vector3(0.7f, 0.98f, -2.0f),
            new Vector3(0.10f, 0.34f, 0.10f), dark, false);

        wheelFL = Wheel(new Vector3(-0.92f, 0.42f, 1.42f), "WheelFL");
        wheelFR = Wheel(new Vector3(0.92f, 0.42f, 1.42f), "WheelFR");
        wheelRL = Wheel(new Vector3(-0.92f, 0.42f, -1.42f), "WheelRL");
        wheelRR = Wheel(new Vector3(0.92f, 0.42f, -1.42f), "WheelRR");

        // Ein echtes Scheinwerfer-Licht, nur beim Fahren an.
        var lightGo = new GameObject("CarHeadlight");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.85f, 2.25f);
        lightGo.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
        headlight = lightGo.AddComponent<Light>();
        headlight.type = LightType.Spot;
        headlight.color = new Color(1f, 0.92f, 0.72f);
        headlight.intensity = 0f;
        headlight.range = 26f;
        headlight.spotAngle = 52f;
        headlight.shadows = LightShadows.None;

        // Solider Koerper: Spieler/Gegner laufen nicht durchs
        // geparkte Auto. Beim Fahren prueft die Bewegung selbst.
        var box = gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.75f, 0f);
        box.size = new Vector3(1.9f, 1.5f, 4.2f);
    }

    Transform Wheel(Vector3 pos, string wheelName)
    {
        var pivot = new GameObject(wheelName);
        pivot.transform.SetParent(transform, false);
        pivot.transform.localPosition = pos;
        GameObject tire = Part(PrimitiveType.Cylinder, "Tire", Vector3.zero,
            new Vector3(0.84f, 0.30f, 0.84f), new Color(0.04f, 0.04f, 0.05f), false);
        tire.transform.SetParent(pivot.transform, false);
        tire.transform.localPosition = Vector3.zero;
        tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        GameObject hub = Part(PrimitiveType.Cylinder, "Hub", Vector3.zero,
            new Vector3(0.42f, 0.34f, 0.42f), new Color(0.35f, 0.38f, 0.42f), false);
        hub.transform.SetParent(pivot.transform, false);
        hub.transform.localPosition = Vector3.zero;
        hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        return pivot.transform;
    }

    GameObject Part(PrimitiveType type, string partName, Vector3 pos,
        Vector3 scale, Color color, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = partName;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
        Material mat = DungeonCityVisuals.CreateMaterial(color);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    float FlatDistanceToPlayer()
    {
        if (player == null) return float.PositiveInfinity;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                player = p.transform;
                Transform body = player.Find("PlayerBody");
                playerBody = body != null ? body.gameObject : null;
                playerController = player.GetComponent<CharacterController>();
            }
            return;
        }

        if (!driving)
        {
            DungeonAudio.SetMotor(false, 0f);
            // Questgeber hat Vorrang bei E (Dialog), Truhen auch
            // nur, wenn man nicht am Auto steht - Auto-Radius
            // ist eng, Quest ist weit weg vom Parkplatz.
            if (Time.time >= enterCooldownUntil &&
                FlatDistanceToPlayer() <= 3.4f &&
                !QuestGiver.IsPlayerNear &&
                Input.GetKeyDown(KeyCode.E))
                Enter();
            return;
        }

        if (Input.GetKeyDown(KeyCode.E) && Time.time >= enterCooldownUntil)
        {
            Exit();
            return;
        }
        Drive();
    }

    void Enter()
    {
        driving = true;
        IsDriving = true;
        CurrentTransform = transform;
        enterCooldownUntil = Time.time + 0.35f;
        speed = 0f;
        // Held ins Auto: Koerper ausblenden (kein Kopf durchs
        // Dach), Controller aus, Root folgt dem Auto. Gegner
        // zielen weiter auf den Spieler im Auto.
        hiddenBody.Clear();
        if (playerBody != null)
            foreach (Renderer r in playerBody.GetComponentsInChildren<Renderer>(true))
                if (r != null && r.enabled) { r.enabled = false; hiddenBody.Add(r); }
        if (playerController != null) playerController.enabled = false;
        if (follow != null)
        {
            savedFollowTarget = follow.target;
            follow.target = transform;
        }
        if (headlight != null) headlight.intensity = 55f;
        DungeonAudio.PlayClick();
        FloatingText.Spawn(transform.position + Vector3.up * 2.4f,
            "WASD fahren • Shift schnell • E aussteigen",
            new Color(0.35f, 0.95f, 1f));
        SyncPlayerToCar();
    }

    void Exit()
    {
        driving = false;
        IsDriving = false;
        CurrentTransform = null;
        CurrentSpeed = 0f;
        enterCooldownUntil = Time.time + 0.35f;
        speed = 0f;
        DungeonAudio.SetMotor(false, 0f);
        if (headlight != null) headlight.intensity = 0f;
        if (follow != null && savedFollowTarget != null)
            follow.target = savedFollowTarget;
        // Neben dem Auto aussteigen (Fahrerseite), falls frei,
        // sonst andere Seite, sonst hinter dem Auto.
        Vector3[] spots =
        {
            transform.position - transform.right * 2.1f,
            transform.position + transform.right * 2.1f,
            transform.position - transform.forward * 3.2f,
            transform.position + transform.forward * 3.2f,
        };
        Vector3 spot = spots[0];
        foreach (Vector3 candidate in spots)
            if (SpotFree(candidate)) { spot = candidate; break; }
        float ground = DungeonGrounding.GroundY(spot, transform.position.y, transform.position.y);
        player.position = new Vector3(spot.x, ground + 1f, spot.z);
        player.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        if (playerController != null) playerController.enabled = true;
        foreach (Renderer r in hiddenBody)
            if (r != null) r.enabled = true;
        hiddenBody.Clear();
        DungeonAudio.PlayClick();
    }

    bool SpotFree(Vector3 pos)
    {
        Vector3 center = pos + Vector3.up * 1f;
        foreach (Collider hit in Physics.OverlapSphere(center, 0.55f, ~0,
                     QueryTriggerInteraction.Ignore))
        {
            if (hit == null) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (player != null && (hit.transform == player || hit.transform.IsChildOf(player))) continue;
            if (hit.GetComponentInParent<Health>() != null) continue;
            // Boden/Bruecke unter den Fuessen ist ok.
            if (hit.bounds.max.y < pos.y + 0.45f) continue;
            return false;
        }
        return true;
    }

    void SyncPlayerToCar()
    {
        if (player == null) return;
        player.position = transform.position + Vector3.up * 1.05f;
        player.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
    }

    void Drive()
    {
        float throttle = Input.GetAxisRaw("Vertical");
        float steer = Input.GetAxisRaw("Horizontal");
        bool boost = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool handbrake = Input.GetKey(KeyCode.Space);

        float maxForward = boost ? 21f : 13.5f;
        float maxReverse = 6.5f;
        float accel = boost ? 15f : 10.5f;
        if (throttle > 0.01f)
            speed = Mathf.MoveTowards(speed, maxForward, accel * Time.deltaTime);
        else if (throttle < -0.01f)
            speed = Mathf.MoveTowards(speed, -maxReverse,
                (speed > 0f ? 20f : 8f) * Time.deltaTime);
        else
            speed = Mathf.MoveTowards(speed, 0f, 5.5f * Time.deltaTime);
        if (handbrake)
            speed = Mathf.MoveTowards(speed, 0f, 26f * Time.deltaTime);
        CurrentSpeed = speed;

        // Lenken nur in Fahrt, Richtung kehrt im Rueckwaertsgang um.
        float steerAmount = steer * Mathf.Clamp01(Mathf.Abs(speed) / 5f) *
            (handbrake ? 78f : 52f) * Time.deltaTime;
        if (speed < -0.05f) steerAmount = -steerAmount;
        float newYaw = carYaw + steerAmount;
        carYaw = newYaw;
        steerVisual = Mathf.Lerp(steerVisual, steer * 26f, Time.deltaTime * 8f);

        Vector3 forward = Quaternion.Euler(0f, newYaw, 0f) * Vector3.forward;
        Vector3 next = transform.position + forward * speed * Time.deltaTime;
        float ground = DungeonGrounding.GroundY(next, transform.position.y, transform.position.y);
        // Nicht in den Fluss / von der Bruecke fallen: Boden
        // darf sich nur sanft aendern (Rampe/Deck).
        next.y = Mathf.Clamp(ground, transform.position.y - 0.22f,
            transform.position.y + 0.22f);

        if (Mathf.Abs(speed) > 0.01f && Blocked(next, newYaw))
        {
            // Aufprall: stehen bleiben statt durchfahren.
            if (Mathf.Abs(speed) > 6f)
            {
                DungeonAudio.PlayHit(false);
                CameraShake2.Shake(0.16f, 0.18f);
            }
            speed = 0f;
            CurrentSpeed = 0f;
            // Drehen am Hindernis trotzdem erlauben (freirangieren).
            transform.rotation = Quaternion.Euler(0f, newYaw, 0f);
        }
        else
        {
            transform.position = next;
            transform.rotation = Quaternion.Euler(0f, newYaw, 0f);
        }

        // Raeder drehen + Vorderraeder einschlagen. Winkel wird
        // akkumuliert (20:10): Vorher ueberschrieb das Lenken den
        // Spin ueber localEulerAngles (Wrap-Fehler, Raeder
        // sprangen). Jetzt: hinten reiner Spin, vorne Spin+Lenkung.
        wheelSpin = (wheelSpin + speed * Time.deltaTime * 135f) % 360f;
        if (wheelRL != null) wheelRL.localRotation = Quaternion.Euler(wheelSpin, 0f, 0f);
        if (wheelRR != null) wheelRR.localRotation = Quaternion.Euler(wheelSpin, 0f, 0f);
        if (wheelFL != null) wheelFL.localRotation = Quaternion.Euler(wheelSpin, steerVisual, 0f);
        if (wheelFR != null) wheelFR.localRotation = Quaternion.Euler(wheelSpin, steerVisual, 0f);
        // Karosserie neigt sich in Kurven / nickt beim Gas/Bremsen
        // (nur Optik am Root, Kollision unveraendert).
        float rollTarget = -steer * Mathf.Clamp01(Mathf.Abs(speed) / 13f) * 2.6f;
        float pitchTarget = throttle > 0.01f ? -1.1f
            : throttle < -0.01f || handbrake ? 1.4f : 0f;
        bodyRoll = Mathf.Lerp(bodyRoll, rollTarget, Time.deltaTime * 5f);
        bodyPitch = Mathf.Lerp(bodyPitch, pitchTarget, Time.deltaTime * 5f);
        transform.rotation = Quaternion.Euler(bodyPitch, carYaw, bodyRoll);

        float rpm = Mathf.Clamp01(Mathf.Abs(speed) / 21f) +
            (Mathf.Abs(throttle) > 0.01f ? 0.22f : 0f);
        DungeonAudio.SetMotor(true, rpm);
        SyncPlayerToCar();
        RunOverEnemies();
    }

    // Box an der naechsten Pose gegen massive Collider pruefen
    // (Felsen, Haeuser, Baeume, Fluss-Blocker, Wracks). Boden/
    // Brueckendeck unter der Karosserie blockiert nicht.
    bool Blocked(Vector3 nextPos, float yaw)
    {
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 center = nextPos + Vector3.up * 0.85f;
        Vector3 half = new Vector3(0.88f, 0.62f, 2.02f);
        foreach (Collider hit in Physics.OverlapBox(center, half, rot, ~0,
                     QueryTriggerInteraction.Ignore))
        {
            if (hit == null) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (player != null && (hit.transform == player || hit.transform.IsChildOf(player))) continue;
            if (hit.GetComponentInParent<Health>() != null) continue;
            if (hit.GetComponentInParent<QuestGiver>() != null) continue;
            // Boden, Wegplatten, Brueckendeck/Rampe: Oberkante
            // unter der Karosserie-Mitte = befahrbar.
            if (hit.bounds.max.y < nextPos.y + 0.42f) continue;
            return true;
        }
        return false;
    }

    void RunOverEnemies()
    {
        if (Mathf.Abs(speed) < 3.2f) return;
        Vector3 center = transform.position + Vector3.up * 0.8f;
        foreach (Collider hit in Physics.OverlapBox(center,
                     new Vector3(1.05f, 0.9f, 2.25f), transform.rotation, ~0,
                     QueryTriggerInteraction.Collide))
        {
            if (hit == null) continue;
            Health health = hit.GetComponentInParent<Health>();
            if (health == null || health.transform == player) continue;
            if (runOverCooldown.TryGetValue(health, out float until) && Time.time < until)
                continue;
            runOverCooldown[health] = Time.time + 0.85f;
            bool boss = health.GetComponent<BossController>() != null;
            int damage = boss
                ? Mathf.RoundToInt(Mathf.Clamp(Mathf.Abs(speed) * 0.8f, 4f, 14f))
                : Mathf.RoundToInt(Mathf.Clamp(Mathf.Abs(speed) * 2.4f, 10f, 42f));
            Vector3 dir = health.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
            dir.Normalize();
            // Wegschubsen (Boss kaum), dann Schaden + Blut.
            if (!boss)
            {
                Vector3 pushed = health.transform.position + dir * 1.6f +
                    transform.forward * Mathf.Sign(speed) * 0.8f;
                pushed.y = DungeonGrounding.GroundY(pushed,
                    health.transform.position.y, health.transform.position.y);
                health.transform.position = pushed;
            }
            CombatApply.Deal(health.gameObject, damage, DamageType.Physical, 0f, 2f,
                transform.forward * Mathf.Sign(speed));
            CameraShake2.Shake(0.10f, 0.14f);
            if (!boss) speed *= 0.94f;
        }
    }

    void OnGUI()
    {
        if (player == null) return;
        string text = null;
        if (driving) text = "E – Aussteigen";
        else if (FlatDistanceToPlayer() <= 3.4f && !QuestGiver.IsPlayerNear)
            text = "E – Einsteigen";
        if (text == null) return;
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
            };
            promptStyle.normal.textColor = Color.white;
        }
        GUI.color = new Color(0f, 0f, 0f, 0.62f);
        GUI.Box(new Rect(Screen.width / 2f - 150f, Screen.height - 96f, 300f, 42f),
            GUIContent.none);
        GUI.color = Color.white;
        GUI.Label(new Rect(Screen.width / 2f - 150f, Screen.height - 90f, 300f, 32f),
            text, promptStyle);
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            IsDriving = false;
            CurrentTransform = null;
            CurrentSpeed = 0f;
        }
        DungeonAudio.SetMotor(false, 0f);
    }
}
