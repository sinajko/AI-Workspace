using System.Collections.Generic;
using UnityEngine;

// Ego-Perspektive als Umschalter (Janis, 26.12.2026):
// Taste V wechselt zwischen Diablo-Top-Down (Standard) und Ego.
// Im Ego-Modus sitzt die Kamera auf Kopfhoehe, die Maus schaut
// (Cursor gefangen), WASD laeuft relativ zur Blickrichtung,
// Linksklick schiesst/schlaegt ins Fadenkreuz, Rechtsklick oder Q
// ist Dash, F AOE, R Beam, Leertaste Sprung, Shift Sprint.
// ESC oder V geht zurueck in die Diablo-Ansicht und gibt die Maus
// frei. Gegner, Wellen, Boss, Quest und Loot bleiben unveraendert;
// die Top-Down-Ansicht bleibt der Mobile-Standard.
[DefaultExecutionOrder(1000)]
public class FirstPersonMode : MonoBehaviour
{
    public static bool IsActive { get; private set; }
    public static Vector3 AimDirection { get; private set; } = Vector3.forward;
    public static Vector3 AimOrigin { get; private set; }
    public static Vector3 ViewMuzzlePosition { get; private set; }

    private static FirstPersonMode instance;

    private Transform player;
    private GameObject playerBody;
    private SimpleFollow follow;
    private CameraDirector director;
    private PlayerAim playerAim;
    private Inventory inventory;
    private SkillDash dash;
    private Camera cam;

    private bool active;
    private float yaw;
    private float pitch;
    private float bannerUntil;
    private string bannerText = "";
    private float hitmarkerUntil;
    private bool hitmarkerCrit;
    private float enteredAt;
    private float lockLostSince = -1f;

    // Gespeicherter Top-Down-Zustand fuer die Rueckkehr.
    private Quaternion savedCameraRotation;
    private float savedFov;
    private float savedNearClip;
    private float savedFarClip;
    private Color savedBackground;
    private float savedFogDensity;
    private bool savedFollowEnabled = true;
    private bool savedDirectorEnabled = true;
    private bool savedAimEnabled = true;
    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();

    // Viewmodel (Waffe unten rechts im Bild).
    private GameObject viewmodel;
    private GameObject gunModel;
    private GameObject axeModel;
    private float attackT = 1f;
    private bool attackWasGun;
    private Vector3 lastPlayerPos;
    private float bobPhase;
    private float bobAmount;

    private GUIStyle bannerStyle;
    private GUIStyle hintStyle;
    private bool stylesReady;

    public void Configure(Transform playerTransform, GameObject body,
        SimpleFollow followComponent, CameraDirector directorComponent)
    {
        player = playerTransform;
        playerBody = body;
        follow = followComponent;
        director = directorComponent;
        if (player != null)
        {
            playerAim = player.GetComponent<PlayerAim>();
            inventory = player.GetComponent<Inventory>();
            dash = player.GetComponent<SkillDash>();
            lastPlayerPos = player.position;
        }
    }

    private void Awake()
    {
        instance = this;
        cam = GetComponent<Camera>();
        IsActive = false;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        IsActive = false;
        if (active)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public static void NotifyAttack(bool gun)
    {
        if (instance != null && instance.active)
        {
            instance.attackT = 0f;
            instance.attackWasGun = gun;
        }
    }

    public static void NotifyHit(bool critical)
    {
        if (instance != null && instance.active)
        {
            instance.hitmarkerUntil = Time.time + 0.16f;
            instance.hitmarkerCrit = critical;
        }
    }

    private void Update()
    {
        if (player == null || cam == null) return;

        if (Input.GetKeyDown(KeyCode.V))
        {
            if (active) ExitFirstPerson();
            else EnterFirstPerson();
            return;
        }

        if (!active) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ExitFirstPerson();
            return;
        }

        // ESC gibt die Maus im Editor/Build frei, ohne dass das Spiel
        // den Tastendruck immer sieht: verlorener Cursor-Lock heisst
        // zurueck in die Diablo-Ansicht. Kleine Schonfrist nach dem
        // Umschalten, damit der Lock erst greifen kann.
        if (Time.time > enteredAt + 0.6f && Cursor.lockState != CursorLockMode.Locked)
        {
            if (lockLostSince < 0f) lockLostSince = Time.time;
            else if (Time.time - lockLostSince > 0.25f)
            {
                ExitFirstPerson();
                return;
            }
        }
        else lockLostSince = -1f;

        // Maus schauen: Yaw frei, Pitch begrenzt (nicht ueber Kopf).
        yaw += Input.GetAxis("Mouse X") * 2.4f;
        pitch -= Input.GetAxis("Mouse Y") * 2.4f;
        pitch = Mathf.Clamp(pitch, -72f, 72f);

        // Spieler dreht mit der Blickrichtung, damit Laufen, Dash,
        // Nahkampf und Skills in Blickrichtung gehen.
        if (!DrivableCar.IsDriving)
            player.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Rechtsklick = Dash (Q geht wie bisher auch).
        if (!DrivableCar.IsDriving && Input.GetMouseButtonDown(1) && dash != null)
            dash.TryDash();

        if (attackT < 1f)
            attackT = Mathf.Min(1f, attackT + Time.deltaTime / 0.32f);

        UpdateViewmodel();
    }

    private void LateUpdate()
    {
        if (!active || player == null || cam == null) return;

        // Im Auto: Verfolger-Kamera hinter dem Auto statt Ego
        // (kein Kopf im Bild, Auto + Strasse sichtbar). Maus
        // darf leicht seitlich schauen, Blick bleibt am Auto.
        if (DrivableCar.IsDriving && DrivableCar.CurrentTransform != null)
        {
            Transform car = DrivableCar.CurrentTransform;
            if (viewmodel != null) viewmodel.SetActive(false);
            Quaternion carRot = Quaternion.Euler(0f, car.eulerAngles.y, 0f);
            Vector3 behind = car.position - carRot * Vector3.forward * 8.2f + Vector3.up * 3.4f;
            cam.transform.position = Vector3.Lerp(cam.transform.position, behind,
                1f - Mathf.Exp(-7f * Time.deltaTime)) + CameraShake2.CurrentOffset;
            Vector3 lookAt = car.position + carRot * Vector3.forward * 7f + Vector3.up * 1.1f;
            cam.transform.rotation = Quaternion.LookRotation(lookAt - cam.transform.position, Vector3.up);
            AimDirection = carRot * Vector3.forward;
            AimOrigin = car.position + Vector3.up * 1.4f;
            ViewMuzzlePosition = AimOrigin;
            lastPlayerPos = player.position;
            return;
        }
        if (viewmodel != null && !viewmodel.activeSelf) viewmodel.SetActive(true);

        // Kopf-Wippen beim Laufen, dezent.
        float speed = (player.position - lastPlayerPos).magnitude /
            Mathf.Max(Time.deltaTime, 0.001f);
        lastPlayerPos = player.position;
        float targetBob = Mathf.Clamp01(speed / 6.6f);
        bobAmount = Mathf.Lerp(bobAmount, targetBob, Time.deltaTime * 7f);
        bobPhase += Time.deltaTime * (4f + speed * 1.15f);
        float bobY = Mathf.Sin(bobPhase * 2f) * 0.035f * bobAmount;
        float bobX = Mathf.Cos(bobPhase) * 0.022f * bobAmount;

        // Spieler-Root steht 1 m ueber den Fuessen, also +1,00 m =
        // 2,00 m Augenhoehe ueber dem Boden (Janis, 26.12.2026:
        // Kamera war zu weit unten, Held ist gross). Viewmodel
        // haengt an der Kamera und steigt automatisch mit.
        Vector3 eye = player.position + Vector3.up * 1.00f;
        Quaternion look = Quaternion.Euler(pitch, yaw, 0f);
        eye += look * new Vector3(bobX, bobY, 0f);
        cam.transform.position = eye + CameraShake2.CurrentOffset;
        cam.transform.rotation = look;

        AimDirection = look * Vector3.forward;
        AimOrigin = eye;
        // Auf der Sichtlinie zur Viewmodel-Muendung, aber naeher an
        // der Kamera: Bolzen/Blitz wirken an der Waffe, starten aber
        // nicht hinter einer nahen Wand.
        ViewMuzzlePosition = eye + look * new Vector3(0.26f, -0.21f, 0.80f);
    }

    private void EnterFirstPerson()
    {
        if (active || player == null || cam == null) return;
        active = true;
        IsActive = true;
        enteredAt = Time.time;
        lockLostSince = -1f;

        savedCameraRotation = cam.transform.rotation;
        savedFov = cam.fieldOfView;
        savedNearClip = cam.nearClipPlane;
        savedFarClip = cam.farClipPlane;
        savedBackground = cam.backgroundColor;
        savedFogDensity = RenderSettings.fogDensity;
        savedFollowEnabled = follow == null || follow.enabled;
        savedDirectorEnabled = director == null || director.enabled;
        savedAimEnabled = playerAim == null || playerAim.enabled;

        if (follow != null) follow.enabled = false;
        if (director != null) director.enabled = false;
        if (playerAim != null) playerAim.enabled = false;

        // Blickrichtung vom Helden uebernehmen, leicht nach unten
        // geneigt, damit Boden und Gegner sofort im Bild sind.
        Vector3 fwd = player.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
        pitch = 4f;
        lastPlayerPos = player.position;

        // Held-Koerper ausblenden (kein Kopf im Bild), Viewmodel an.
        hiddenRenderers.Clear();
        if (playerBody != null)
        {
            foreach (Renderer r in playerBody.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && r.enabled)
                {
                    r.enabled = false;
                    hiddenRenderers.Add(r);
                }
            }
        }
        EnsureViewmodel();
        if (viewmodel != null) viewmodel.SetActive(true);
        UpdateViewmodel();

        cam.fieldOfView = 72f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = Mathf.Max(savedFarClip, 650f);
        // Himmel statt Schwarz, weniger Nebel: Berge und Felsen
        // sollen von Kopfhoehe sichtbar bleiben.
        cam.backgroundColor = new Color(0.035f, 0.065f, 0.11f);
        RenderSettings.fogDensity = Mathf.Min(savedFogDensity, 0.0075f);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ShowBanner(DrivableCar.IsDriving ? "Auto-Kamera" : "Ego-Perspektive");
        LateUpdate();
    }

    private void ExitFirstPerson()
    {
        if (!active) return;
        active = false;
        IsActive = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        foreach (Renderer r in hiddenRenderers)
            if (r != null) r.enabled = true;
        hiddenRenderers.Clear();
        if (viewmodel != null) viewmodel.SetActive(false);

        if (cam != null)
        {
            cam.transform.rotation = savedCameraRotation;
            cam.fieldOfView = savedFov;
            cam.nearClipPlane = savedNearClip;
            cam.farClipPlane = savedFarClip;
            cam.backgroundColor = savedBackground;
        }
        RenderSettings.fogDensity = savedFogDensity;

        if (follow != null) follow.enabled = savedFollowEnabled;
        if (director != null) director.enabled = savedDirectorEnabled;
        if (playerAim != null) playerAim.enabled = savedAimEnabled;
        ShowBanner("Diablo-Ansicht");
    }

    private void ShowBanner(string text)
    {
        bannerText = text;
        bannerUntil = Time.time + 1.6f;
    }

    private void EnsureViewmodel()
    {
        if (viewmodel != null) return;
        viewmodel = new GameObject("EgoViewmodel");
        viewmodel.transform.SetParent(cam.transform, false);
        viewmodel.transform.localPosition = new Vector3(0.34f, -0.34f, 0.72f);
        viewmodel.transform.localRotation = Quaternion.Euler(4f, -6f, 0f);

        Color gunmetal = new Color(0.10f, 0.11f, 0.13f);
        Color dark = new Color(0.05f, 0.05f, 0.07f);
        Color pink = new Color(1f, 0.22f, 0.55f);
        Color cyan = new Color(0.15f, 0.85f, 1f);

        // --- Gun (Waffe 2): Lauf, Gehaeuse, Griff, Neon-Kern ---
        gunModel = new GameObject("EgoGun");
        gunModel.transform.SetParent(viewmodel.transform, false);
        Part(gunModel, PrimitiveType.Cube, "Receiver",
            new Vector3(0f, 0f, 0.05f), new Vector3(0.09f, 0.13f, 0.46f), gunmetal);
        Part(gunModel, PrimitiveType.Cylinder, "Barrel",
            new Vector3(0f, 0.035f, 0.38f), new Vector3(0.045f, 0.22f, 0.045f), dark)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(gunModel, PrimitiveType.Cube, "Grip",
            new Vector3(0f, -0.13f, -0.10f), new Vector3(0.075f, 0.20f, 0.09f), dark)
            .transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
        Part(gunModel, PrimitiveType.Cube, "Magazine",
            new Vector3(0f, -0.13f, 0.10f), new Vector3(0.065f, 0.18f, 0.08f), gunmetal)
            .transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
        GameObject core = Part(gunModel, PrimitiveType.Cube, "NeonCore",
            new Vector3(0f, 0.01f, 0.10f), new Vector3(0.10f, 0.035f, 0.30f), cyan);
        Material coreGlow = ShotFX.GlowMaterial(cyan, 2.2f, 0.95f);
        if (coreGlow != null) core.GetComponent<Renderer>().material = coreGlow;
        GameObject tip = Part(gunModel, PrimitiveType.Sphere, "MuzzleTip",
            new Vector3(0f, 0.035f, 0.60f), new Vector3(0.055f, 0.055f, 0.055f), pink);
        Material tipGlow = ShotFX.GlowMaterial(pink, 2.6f, 0.95f);
        if (tipGlow != null) tip.GetComponent<Renderer>().material = tipGlow;

        // --- Neon-Axt (Waffe 1, Janis: "geiler machen") ---
        // Grosse doppelschneidige Klinge, Griffwicklung,
        // Metallplatten + Runen, pulsierender Kern. Von unten
        // fett, ohne das Fadenkreuz zu verdecken.
        axeModel = new GameObject("EgoAxe");
        axeModel.transform.SetParent(viewmodel.transform, false);
        axeModel.transform.localPosition = new Vector3(0.05f, -0.10f, 0.08f);
        axeModel.transform.localRotation = Quaternion.Euler(-18f, 0f, -24f);
        Part(axeModel, PrimitiveType.Cylinder, "Handle",
            new Vector3(0f, -0.02f, 0f), new Vector3(0.042f, 0.46f, 0.042f), dark);
        for (int i = 0; i < 5; i++)
        {
            GameObject wrap = Part(axeModel, PrimitiveType.Cylinder, "GripWrap",
                new Vector3(0f, -0.30f + i * 0.075f, 0f),
                new Vector3(0.052f, 0.034f, 0.052f), i % 2 == 0 ? gunmetal : pink);
            if (i % 2 == 1)
            {
                Material wrapGlow = ShotFX.GlowMaterial(pink, 1.7f, 0.95f);
                if (wrapGlow != null) wrap.GetComponent<Renderer>().material = wrapGlow;
            }
        }
        Part(axeModel, PrimitiveType.Sphere, "Pommel",
            new Vector3(0f, -0.42f, 0f), new Vector3(0.065f, 0.065f, 0.065f), gunmetal);
        GameObject spike = Part(axeModel, PrimitiveType.Cube, "Spike",
            new Vector3(0f, 0.52f, 0f), new Vector3(0.045f, 0.16f, 0.045f), gunmetal);
        spike.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Part(axeModel, PrimitiveType.Sphere, "Head",
            new Vector3(0f, 0.34f, 0f), new Vector3(0.13f, 0.19f, 0.12f), gunmetal);
        Material bladeGlow = ShotFX.GlowMaterial(pink, 2.1f, 0.96f);
        Material edgeGlow = ShotFX.GlowMaterial(cyan, 2.8f, 0.96f);
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject plate = Part(axeModel, PrimitiveType.Cube, "Plate",
                new Vector3(side * 0.075f, 0.34f, 0.045f),
                new Vector3(0.11f, 0.20f, 0.028f), dark);
            plate.transform.localRotation = Quaternion.Euler(0f, 0f, side * 14f);
            GameObject rune = Part(axeModel, PrimitiveType.Cube, "Rune",
                new Vector3(side * 0.075f, 0.34f, 0.065f),
                new Vector3(0.018f, 0.11f, 0.012f), cyan);
            rune.transform.localRotation = Quaternion.Euler(0f, 0f, side * 32f);
            if (edgeGlow != null) rune.GetComponent<Renderer>().material = edgeGlow;
            for (int i = 0; i < 3; i++)
            {
                float t = i / 2f;
                float bx = side * (0.16f + Mathf.Sin(t * Mathf.PI) * 0.075f);
                float by = 0.50f - t * 0.34f;
                GameObject blade = Part(axeModel, PrimitiveType.Sphere, "Blade",
                    new Vector3(bx, by, 0f), new Vector3(0.20f, 0.24f, 0.038f), pink);
                if (bladeGlow != null) blade.GetComponent<Renderer>().material = bladeGlow;
                GameObject edge = Part(axeModel, PrimitiveType.Sphere, "Edge",
                    new Vector3(bx + side * 0.085f, by, 0f),
                    new Vector3(0.055f, 0.22f, 0.042f), cyan);
                if (edgeGlow != null) edge.GetComponent<Renderer>().material = edgeGlow;
            }
        }
        GameObject axeCore = Part(axeModel, PrimitiveType.Sphere, "AxeCore",
            new Vector3(0f, 0.34f, 0.055f), new Vector3(0.062f, 0.062f, 0.062f), cyan);
        Material axeCoreGlow = ShotFX.GlowMaterial(cyan, 2.7f, 0.96f);
        if (axeCoreGlow != null) axeCore.GetComponent<Renderer>().material = axeCoreGlow;
        axeCore.AddComponent<AxeGlowPulse>();
    }

    private GameObject Part(GameObject parent, PrimitiveType type, string partName,
        Vector3 pos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = partName;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        Material m = DungeonCityVisuals.CreateMaterial(color);
        if (m != null) go.GetComponent<Renderer>().material = m;
        return go;
    }

    private void UpdateViewmodel()
    {
        if (viewmodel == null) return;
        bool gun = inventory != null && inventory.current == WeaponType.Gun;
        if (gunModel != null) gunModel.SetActive(gun);
        if (axeModel != null) axeModel.SetActive(!gun);

        // Lauf-Wippen + Angriff: Gun rueckstosst, Axt schwingt.
        float swayX = Mathf.Cos(bobPhase) * 0.012f * bobAmount;
        float swayY = Mathf.Sin(bobPhase * 2f) * 0.014f * bobAmount;
        float recoil = 0f;
        float swing = 0f;
        if (attackT < 1f)
        {
            float t = attackT;
            if (attackWasGun)
                recoil = Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI) * 0.055f;
            else
                swing = t < 0.3f
                    ? Mathf.Lerp(0f, -38f, t / 0.3f)
                    : Mathf.Lerp(-38f, 62f, Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f));
            if (!attackWasGun && t > 0.85f)
                swing = Mathf.Lerp(swing, 0f, (t - 0.85f) / 0.15f);
        }
        viewmodel.transform.localPosition = new Vector3(
            0.34f + swayX, -0.34f + swayY, 0.72f - recoil);
        viewmodel.transform.localRotation = Quaternion.Euler(
            4f + swing + recoil * 90f, -6f, swing * 0.35f);
    }

    private void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;
        bannerStyle = new GUIStyle(GUI.skin.label);
        bannerStyle.fontSize = 30;
        bannerStyle.fontStyle = FontStyle.Bold;
        bannerStyle.alignment = TextAnchor.MiddleCenter;
        bannerStyle.normal.textColor = Color.white;
        hintStyle = new GUIStyle(GUI.skin.label);
        hintStyle.fontSize = 15;
        hintStyle.alignment = TextAnchor.MiddleCenter;
        hintStyle.normal.textColor = new Color(0.85f, 0.9f, 0.95f);
    }

    private void OnGUI()
    {
        if (Time.time < bannerUntil)
        {
            EnsureStyles();
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.Box(new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.12f, 440f, 76f),
                GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.12f + 6f, 440f, 40f),
                bannerText, bannerStyle);
            if (active)
                GUI.Label(new Rect(Screen.width * 0.5f - 320f, Screen.height * 0.12f + 46f, 640f, 24f),
                    "WASD laufen  •  Maus schauen  •  Klick angreifen  •  Rechtsklick Dash  •  V / ESC zurück",
                    hintStyle);
        }

        if (!active || DrivableCar.IsDriving) return;

        // Fadenkreuz in der Bildmitte.
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        GUI.color = new Color(0.35f, 0.95f, 1f, 0.95f);
        GUI.DrawTexture(new Rect(cx - 11f, cy - 1f, 8f, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx + 3f, cy - 1f, 8f, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy - 11f, 2f, 8f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy + 3f, 2f, 8f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy - 1f, 2f, 2f), Texture2D.whiteTexture);

        // Treffer-Marker: vier Striche diagonal ums Fadenkreuz,
        // bei Krit gelb und groesser.
        if (Time.time < hitmarkerUntil)
        {
            float d = hitmarkerCrit ? 15f : 11f;
            float len = hitmarkerCrit ? 9f : 7f;
            GUI.color = hitmarkerCrit
                ? new Color(1f, 0.85f, 0.2f, 1f)
                : new Color(1f, 1f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(cx - d - len, cy - d - 1f, len, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + d, cy - d - 1f, len, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - d - len, cy + d - 1f, len, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + d, cy + d - 1f, len, 2f), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;
    }
}
