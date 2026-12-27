using System.Collections;
using UnityEngine;

public class BootstrapFull : MonoBehaviour
{
    [Header("Dungeon")]
    public int totalFloors = 8;
    public int seed = 1337;
    public FloorTheme startTheme = FloorTheme.Fire;
    public LayoutMode startLayout = LayoutMode.Open;

    [Header("Player")]
    public int playerHP = 130;
    public float moveSpeed = 6.6f;
    public int startAmmo = 80;

    bool worldBuilt;

    void Start()
    {
        // URP first: without an active pipeline all materials render pink.
        URPNeonSetupPlus.EnsurePipelineAsset();
        // Schatten der Sonne (ein Schatten-Licht, mobile-ready).
        URPNeonSetupPlus.TunePipeline();

        // Feedback sliders
        if (!GetComponent<FeedbackConfig>())
            gameObject.AddComponent<FeedbackConfig>();

        // Sound: procedural SFX + dark ambient music loop (plays on title).
        DungeonAudio.Ensure();

        // Camera FIRST: if anything in the player or floor build fails,
        // the Game view must still show the scene instead of going black.
        var camGo = BuildCamera(null);

        // Title screen first (key art + START GAME); the world is only
        // built after Start is pressed.
        var title = gameObject.AddComponent<TitleScreen>();
        title.OnStart = () => StartCoroutine(BuildWorldRoutine(camGo));
    }

    // Weltbau in Schritten mit Ladebalken (Janis, 26.12. 23:57):
    // Jeder Schritt meldet Fortschritt und gibt einen Frame ab,
    // damit der Ladebildschirm malt statt einzufrieren.
    IEnumerator BuildWorldRoutine(GameObject camGo)
    {
        if (worldBuilt) yield break;
        worldBuilt = true;
        yield return null; // Ladebildschirm erst malen lassen

        DungeonLoading.Set(0.04f, "Held wird gerufen ...");
        yield return null;
        var player = BuildPlayer();

        DungeonLoading.Set(0.07f, "Kamera und Ego-Modus ...");
        yield return null;

        // Now let the camera follow the player.
        var follow = camGo.GetComponent<SimpleFollow>() ?? camGo.AddComponent<SimpleFollow>();
        follow.target = player.transform;
        // Camera like the key art: closer and lower over the hero, so he
        // fills the frame instead of being a small dot in a big arena.
        follow.offset = new Vector3(0, 11, -12);
        follow.smooth = 10f;

        // Cinematic intro: the camera sweeps down from above at Play start.
        var director = camGo.GetComponent<CameraDirector>() ?? camGo.AddComponent<CameraDirector>();
        director.BeginIntro(follow);

        // Ego-Perspektive als Umschalter (Taste V, Janis 26.12.):
        // Start bleibt Diablo-Top-Down, V wechselt in Ego und zurueck.
        var ego = camGo.GetComponent<FirstPersonMode>() ?? camGo.AddComponent<FirstPersonMode>();
        Transform body = player.transform.Find("PlayerBody");
        ego.Configure(player.transform, body != null ? body.gameObject : null, follow, director);

        // Floor controller (Bau startet erst nach den
        // Bootstrap-Schritten, sonst kaemen sich die
        // Coroutinen in die Quere).
        var floor = new GameObject("Floor").AddComponent<FloorController>();
        floor.deferBuild = true;
        floor.totalFloors = totalFloors;
        floor.baseSeed = seed;
        floor.theme = startTheme;
        floor.layout = startLayout;

        // Runtime HUD: health, XP, floor, wave and gold.
        DungeonHUD hud = gameObject.AddComponent<DungeonHUD>();
        hud.player = player.transform;
        hud.floor = floor;

        DungeonLoading.Set(0.09f, LevelPhase.Full
            ? "Questgeber, Wetter und Auto ..."
            : "Phase 1: nur Boden ...");
        yield return null;
        // Phase 1-4: kein Questgeber/Wetter/Auto, nur Boden+Spieler.
        if (LevelPhase.Full)
        {
        // Quest giver near the safe room + rain and thunderstorm.
        QuestGiver.Ensure(new Vector3(24f,
            DungeonHeight.HeightAtWorld(24f, 30f), 30f));
        DungeonWeather.Ensure();
        // Visual-Polish (Janis 26.12. 20:20): Himmel (seine
        // Skybox), Mond, Sterne, schwebende Sporen.
        DungeonPolish.Ensure(player.transform);
        // Fahrbares Auto nahe Spawn, neben der Hauptstrasse
        // (Janis, 26.12.: einsteigen und rumfahren, E-Taste).
        DrivableCar.Ensure(player.transform, camGo);
        }

        // URP Volume (optional)
        if (!GetComponent<URPNeonSetupPlus>())
            gameObject.AddComponent<URPNeonSetupPlus>();

        // Pink-Fix als Sicherheitsnetz (Janis, 26.12.): Pack-
        // Materialien mit Built-in-Shadern rendern in URP lila.
        // Der Editor-Levelbau stellt sie schon um; hier fängt es
        // alte Szenen-Level ohne Neubau und alles andere ab.
        DungeonMaterialFix.FixScene();

        // Jetzt der eigentliche Levelbau (4 Hallen, Terrain,
        // Wege, Haeuser, Gegner) - meldet selbst Fortschritt
        // bis 100 % und blendet den Ladebildschirm aus.
        floor.BeginBuild();
    }

    GameObject BuildPlayer()
    {
        // Real humanoid figure (head, torso, arms with hands, legs with
        // feet, neon sword) instead of a capsule. Feet are at local y = 0,
        // so the visual sits one unit below the root at y = 1.
        var p = new GameObject("Player");
        p.tag = "Player";
        p.transform.position = new Vector3(4f, 1.05f, 4f); // Spawn auf skalierter Zeichnungs-Kurve 160x200
        // Hero look from the key art: dark armor with a long coat, pink
        // glowing neon axe, cyan visor glasses and a gun on the back.
        Color heroArmor = new Color(0.13f, 0.13f, 0.15f);
        Color heroPink = new Color(1f, 0.22f, 0.55f);
        Color heroVisor = new Color(0.15f, 0.85f, 1f);
        // Echtes Modell statt Polygon-Figur: Mann mit Ruestung
        // (Quaternius Warrior, CC0, Resources - auch Player-
        // Build), sonst Cyborg-Pawn im Editor, sonst Code-Held.
        var body = new GameObject("PlayerBody");
        body.transform.SetParent(p.transform, false);
        body.transform.localPosition = new Vector3(0, -1, 0);
        bool modelHero = DungeonExternalHero.TryBuild(
            body.transform, 2.0f, heroPink, heroVisor, true);
#if UNITY_EDITOR
        if (!modelHero)
            modelHero = DungeonAssetProps.TryBuildHeroModel(
                body.transform, 2.05f, heroPink, heroVisor);
#endif
        if (!modelHero)
        {
            var codeBody = HumanoidBuilder.Build("PlayerBodyCode", 2.2f, heroArmor, heroPink, 2, true, true, true, heroVisor);
            codeBody.transform.SetParent(body.transform, false);
            HumanoidBuilder.AddBackGun(codeBody, heroPink);
        }
        var cc = p.AddComponent<CharacterController>();
        cc.height = 2.2f; cc.radius = 0.45f;
        // Root steht 1 m ueber den Fuessen: Capsule-Boden muss
        // bei Root+0,1-1,1 = Fuessen liegen. Mit Center (0,0,0)
        // steckte er 0,1 m IM Boden (Janis, 26.12. 22:24:
        // "ich starte und falle durch den boden") - die duenne
        // Boden-Mesh konnte den eingeklemmten Controller dann
        // nach unten herausdruecken. Spawn 5 cm ueber Boden.
        cc.center = new Vector3(0f, 0.1f, 0f);
        cc.skinWidth = 0.08f;
        cc.stepOffset = 0.35f;
        cc.slopeLimit = 55f;
        var pc = p.AddComponent<PlayerController>(); pc.moveSpeed = moveSpeed;
        p.AddComponent<PlayerAim>();

        // Health
        var hp = p.AddComponent<Health>();
        hp.Initialize(playerHP);

        // Inventory
        var inv = p.AddComponent<Inventory>(); inv.ammo = startAmmo;

        // Gear/Inventory UI
        var gear = p.AddComponent<InventoryData>();
        var invUI = p.AddComponent<InventoryUI>(); invUI.data = gear;

        // Weapons
        var melee = p.AddComponent<WeaponMeleeX>();
        var muzzle = new GameObject("Muzzle"); muzzle.transform.SetParent(p.transform); muzzle.transform.localPosition = new Vector3(0,1.15f,0.8f);
        var ranged = p.AddComponent<WeaponRangedX>(); ranged.muzzle = muzzle.transform;

        // Skills & XP
        p.AddComponent<SkillDash>();
        p.AddComponent<SkillAOE>();
        p.AddComponent<SkillDoTBeam>();
        p.AddComponent<XPProgress>();

        // (no old capsule visuals any more: the humanoid carries its own materials)

        return p;
    }

    GameObject BuildCamera(Transform t)
    {
        // Reuse the scene camera if Create Sample Scene already added one.
        GameObject go;
        Camera cam;
        if (Camera.main != null)
        {
            go = Camera.main.gameObject;
            cam = Camera.main;
        }
        else
        {
            go = new GameObject("Main Camera");
            cam = go.AddComponent<Camera>();
            go.tag = "MainCamera";
        }
        cam.transform.position = new Vector3(0,11,-12);
        cam.transform.rotation = Quaternion.Euler(42.5f,0,0); // Held mittig: atan(11/12)
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
        // Without an AudioListener Unity plays no sound at all (the log
        // says "There are no audio listeners in the scene").
        if (go.GetComponent<AudioListener>() == null)
            go.AddComponent<AudioListener>();
        CameraShake2.Ensure();
        if (t != null)
        {
            var f = go.GetComponent<SimpleFollow>() ?? go.AddComponent<SimpleFollow>();
            f.target = t; f.offset = cam.transform.position - t.position; f.smooth = 10f;
        }
        return go;
    }
}