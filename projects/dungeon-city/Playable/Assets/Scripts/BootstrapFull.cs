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

    void Start()
    {
        // Feedback sliders
        if (!GetComponent<FeedbackConfig>())
            gameObject.AddComponent<FeedbackConfig>();

        // Player
        var player = BuildPlayer();

        // Camera
        BuildCamera(player.transform);

        // Floor controller
        var floor = new GameObject("Floor").AddComponent<FloorController>();
        floor.totalFloors = totalFloors;
        floor.baseSeed = seed;
        floor.theme = startTheme;
        floor.layout = startLayout;

        // Runtime HUD: health, XP, floor, wave and gold.
        DungeonHUD hud = gameObject.AddComponent<DungeonHUD>();
        hud.player = player.transform;
        hud.floor = floor;

        // URP Volume (optional)
        if (!GetComponent<URPNeonSetupPlus>())
            gameObject.AddComponent<URPNeonSetupPlus>();
    }

    GameObject BuildPlayer()
    {
        var p = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        p.name="Player"; p.tag="Player";
        Object.Destroy(p.GetComponent<Collider>());
        p.transform.position = new Vector3(0,1,0);
        p.AddComponent<CharacterController>();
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
        var muzzle = new GameObject("Muzzle"); muzzle.transform.SetParent(p.transform); muzzle.transform.localPosition = new Vector3(0,0.9f,0.7f);
        var ranged = p.AddComponent<WeaponRangedX>(); ranged.muzzle = muzzle.transform;

        // Skills & XP
        p.AddComponent<SkillDash>();
        p.AddComponent<SkillAOE>();
        p.AddComponent<SkillDoTBeam>();
        p.AddComponent<XPProgress>();

        // visuals
        var body = p.GetComponent<Renderer>(); var mat = DungeonCityVisuals.CreateMaterial(new Color(0.7f,0.9f,1f)); if (body != null && mat != null) body.material = mat;

        return p;
    }

    void BuildCamera(Transform t)
    {
        var go = new GameObject("Main Camera");
        var cam = go.AddComponent<Camera>(); go.tag = "MainCamera";
        cam.transform.position = new Vector3(0,16,-16);
        cam.transform.rotation = Quaternion.Euler(55,0,0);
        CameraShake2.Ensure();
        var f = cam.gameObject.AddComponent<SimpleFollow>(); f.target=t; f.offset = cam.transform.position - t.position; f.smooth=10f;
    }
}