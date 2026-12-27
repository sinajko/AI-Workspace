using UnityEngine;

public class Health : MonoBehaviour
{
    public int maxHP = 100;
    public int currentHP;
    public System.Action OnDeath;
    private bool isDead;
    private float invulnerableUntil;

    private void Awake()
    {
        currentHP = Mathf.Max(1, maxHP);
    }

    // Call after AddComponent when the caller assigns a runtime max HP.
    public void Initialize(int maximumHealth)
    {
        maxHP = Mathf.Max(1, maximumHealth);
        currentHP = maxHP;
        isDead = false;
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;
        currentHP = Mathf.Min(maxHP, currentHP + amount);
    }

    public void Take(int damage)
    {
        if (isDead || damage <= 0) return;
        if (Time.time < invulnerableUntil) return;
        // Im Auto schuetzt die Karosserie teilweise (Janis:
        // nicht unverwundbar, aber geschuetzt).
        if (CompareTag("Player") && DrivableCar.IsDriving)
            damage = Mathf.Max(1, Mathf.RoundToInt(damage * 0.45f));
        currentHP -= damage;
        // Player damage must be visible: red screen flash + red number
        // above the hero. Enemy damage already shows via the blood burst.
        if (CompareTag("Player"))
        {
            DamageFlash.Show();
            DungeonAudio.PlayPlayerHurt();
            FloatingText.Spawn(transform.position + Vector3.up * 2.2f, "-" + damage, Color.red);
        }
        if (currentHP <= 0)
        {
            currentHP = 0;
            if (CompareTag("Player"))
            {
                // Kein Game-Over-Screen vorhanden: Würde der Spieler hier
                // zerstört, verlieren Kamera und HUD ihr Target und das
                // Spiel hängt im Soft-Lock (nur Play-Stopp hilft). Statt-
                // dessen: vor Ort mit vollem Leben wiederbeleben, 2 s
                // unverwundbar. Ein richtiger Game-Over-Screen ist offen.
                currentHP = maxHP;
                invulnerableUntil = Time.time + 2f;
                DungeonAudio.PlayRevive();
                FloatingText.Spawn(transform.position + Vector3.up * 2.2f, "Wiederbelebt!", Color.green);
                return;
            }
            isDead = true;
            OnDeath?.Invoke();
            Destroy(gameObject);
        }
    }
}


public static class DungeonCityVisuals
{
    // Destroy that also works in the Editor (Object.Destroy is deferred
    // there, so colliders removed at edit-build time would stay saved in
    // the scene). At Play it behaves like Object.Destroy.
    public static void DestroyObject(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }

    public static Shader FindLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        return shader != null ? shader : Shader.Find("Standard");
    }

    public static Shader FindUnlitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        return shader != null ? shader : Shader.Find("Unlit/Color");
    }

    public static Material CreateMaterial(Color color, bool unlit = false)
    {
        Shader shader = unlit ? FindUnlitShader() : FindLitShader();
        if (shader == null)
        {
            Debug.LogWarning("Dungeon City: Kein passender Shader gefunden.");
            return null;
        }

        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    // Textures from the user's own texture sheet live in
    // Assets/Resources/DungeonCity/ (floor_stone, wall_metal, neon_veins,
    // floor_blood). If a texture is missing, this falls back to plain colour.
    public static Texture2D LoadTexture(string textureName)
    {
        return Resources.Load<Texture2D>("DungeonCity/" + textureName);
    }

    public static Material CreateTexturedMaterial(string textureName)
    {
        return CreateTexturedMaterial(textureName, Vector2.one);
    }


    // Same, but with UV tiling: repeat the texture (e.g. every 3 m along
    // a long stone wall) instead of stretching one copy over the whole face.
    public static Material CreateTexturedMaterial(string textureName, Vector2 tiling)
    {
        Material material = CreateMaterial(Color.white);
        if (material == null) return null;
        Texture2D tex = LoadTexture(textureName);
        if (tex == null)
        {
            Debug.LogWarning("Dungeon City: Textur nicht gefunden: DungeonCity/" + textureName);
            // Dunkler Fallback statt Weiss: Eine fehlende Textur soll wie
            // Schatten aussehen, nicht wie ein weisser/grauer Fleck im
            // Level. (Hier kam nie null zurück, deshalb waren alle
            // `if (mat != null)`-Checks der Aufrufer tot.)
            Color dark = new Color(0.05f, 0.05f, 0.06f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", dark);
            if (material.HasProperty("_Color")) material.SetColor("_Color", dark);
            return material;
        }
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", tex);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", tex);
        material.mainTextureScale = tiling;
        return material;
    }
}

public enum WeaponType { Sword, Gun }
public class Inventory : MonoBehaviour
{
    public WeaponType current = WeaponType.Sword;
    public int ammo = 60; public int gold = 0; public int damageBonus = 0;
    void Update(){ if (Input.GetKeyDown(KeyCode.Alpha1)) current=WeaponType.Sword; if (Input.GetKeyDown(KeyCode.Alpha2)) current=WeaponType.Gun; }
}

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6.6f;
    public float gravity = -20f;
    public float jumpSpeed = 8f;
    CharacterController cc; Vector3 v;
    float stepTimer; bool wasGrounded = true;
    // Sicherer Spawn (Fuesse auf y=0, Root 1,05 m darueber).
    static readonly Vector3 SafeSpawn = new Vector3(0f, 1.05f, 0f);
    void Awake(){ cc = GetComponent<CharacterController>(); }
    void Update(){
        if (DrivableCar.IsDriving) return;
        // Failsafe (Janis, 26.12. 22:24; Gemini-Fix 27.12.):
        // Einheitliche Bodenabfrage DungeonRiver (Boden-Mesh
        // folgt ihr, nicht DungeonHeight). Erst eingreifen,
        // wenn Root 2,5 m unter Boden oder unter y=-5 ist -
        // Wasser/See/Bett sind legitime Hoehen, kein Teleport
        // beim Waten oder auf Bruecken. Nur grosse Ebene.
        float groundY = DungeonRiver.GroundHeightAtWorld(
            transform.position.x, transform.position.z);
        if (FloorController.OneBigLevel &&
            (transform.position.y < groundY - 2.5f ||
             transform.position.y < -5f))
        {
            cc.enabled = false;
            transform.position = SafeSpawn;
            v = Vector3.zero;
            cc.enabled = true;
            wasGrounded = true;
            return;
        }
        float h = Input.GetAxisRaw("Horizontal"), t = Input.GetAxisRaw("Vertical");
        Vector3 i = new Vector3(h,0,t); if (i.sqrMagnitude>1f) i.Normalize();
        Vector3 f = Camera.main? Vector3.Scale(Camera.main.transform.forward,new Vector3(1,0,1)).normalized : Vector3.forward;
        Vector3 r = Camera.main? Camera.main.transform.right : Vector3.right; r.y=0; r.Normalize();
        // Sprint nur im Ego-Modus (Shift), Top-Down unveraendert.
        float speed = moveSpeed;
        if (FirstPersonMode.IsActive &&
            (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            speed *= 1.45f;
        Vector3 m = (f*i.z + r*i.x) * speed;
        if (cc.isGrounded)
        {
            if (v.y < 0) v.y = -2f;
            if (Input.GetKeyDown(KeyCode.Space)) { v.y = jumpSpeed; DungeonAudio.PlayJump(); }
            // Schritte nur beim Laufen auf dem Boden (Janis, 26.12.).
            if (m.sqrMagnitude > 1f)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = speed > moveSpeed + 0.1f ? 0.24f : 0.34f;
                    DungeonAudio.PlayStep();
                }
            }
            else stepTimer = 0.1f;
            if (!wasGrounded) DungeonAudio.PlayLand();
        }
        wasGrounded = cc.isGrounded;
        v.y += gravity * Time.deltaTime;
        // Fallgeschwindigkeit deckeln, damit ein langer Frame
        // den Controller nicht durch den 1 m dicken Boden zieht.
        if (v.y < -16f) v.y = -16f;
        cc.Move((m + new Vector3(0,v.y,0)) * Time.deltaTime);
    }
}

public class PlayerAim : MonoBehaviour
{
    void Update(){
        // Im Ego-Modus zielt die Maus ueber die Kamera (FirstPersonMode).
        if (DrivableCar.IsDriving || FirstPersonMode.IsActive || !Camera.main) return;
        var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out var hit, 1500f))
        { var d = hit.point - transform.position; d.y = 0; if (d.sqrMagnitude>1e-4f) transform.rotation = Quaternion.LookRotation(d); }
    }
}

public class SimpleFollow : MonoBehaviour
{
    public Transform target; public Vector3 offset; public float smooth = 10f;
    // Enemy tracking: the camera shifts towards the nearest living enemy
    // so the fight stays in frame (the camera stays "behind" the enemy
    // the player is fighting). No enemy nearby = plain player follow.
    public float enemyTrackRange = 22f;
    // Spielfigur in der Mitte (Janis, 26.12. 21:25): Gegner-
    // Tracking nur noch dezenter Vorlauf, Held bleibt zentriert.
    public float enemyTrackWeight = 0.06f;
    public float enemyTrackMaxShift = 1.0f;
    Transform trackedEnemy;
    float nextScan;
    Vector3 smoothFocus;
    bool focusInit;

    void LateUpdate()
    {
        if (!target) return;
        if (Time.time >= nextScan) { nextScan = Time.time + 0.5f; trackedEnemy = FindNearestEnemy(); }
        // Focus stays on the player; the nearest enemy only nudges it
        // a little, so the camera never jumps between enemies.
        Vector3 focus = target.position;
        if (trackedEnemy != null)
        {
            Vector3 toEnemy = trackedEnemy.position - target.position;
            toEnemy.y = 0f;
            float d = toEnemy.magnitude;
            if (d > 0.5f)
                focus += toEnemy.normalized * Mathf.Min(d * enemyTrackWeight, enemyTrackMaxShift);
        }
        // Smooth the focus itself, so the camera glides instead of jumping.
        if (!focusInit) { smoothFocus = focus; focusInit = true; }
        smoothFocus = Vector3.Lerp(smoothFocus, focus, Time.deltaTime * 8f);
        // CameraDirector.Zoom pulls the camera back during boss waves.
        Vector3 off = offset * CameraDirector.Zoom;
        transform.position = Vector3.Lerp(transform.position, smoothFocus + off, Time.deltaTime * smooth);
        // Spielfigur exakt in der Bildmitte (Janis, 26.12. 21:25):
        // Kamera schaut immer auf den Fokus (Held). Vorher war die
        // Rotation fest 55 Grad, der Offset (0,11,-12) zeigt aber
        // mit 42,5 Grad auf den Helden – er stand ueber der Mitte.
        transform.LookAt(smoothFocus);
        // Screen shake is a temporary offset on top, never a position snap.
        transform.position += CameraShake2.CurrentOffset;
    }

    // Nearest living enemy (normal enemy or boss), tag-independent: the
    // enemies carry no "Enemy" tag, so scan by component instead.
    Transform FindNearestEnemy()
    {
        Transform best = null;
        float bestD = enemyTrackRange;
        Vector3 p = target.position;
        foreach (var ai in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
        {
            if (ai == null) continue;
            var hp = ai.GetComponent<Health>();
            if (hp != null && hp.currentHP <= 0) continue;
            float d = Vector3.Distance(p, ai.transform.position);
            if (d < bestD) { bestD = d; best = ai.transform; }
        }
        foreach (var boss in Object.FindObjectsByType<BossController>(FindObjectsSortMode.None))
        {
            if (boss == null) continue;
            var hp = boss.GetComponent<Health>();
            if (hp != null && hp.currentHP <= 0) continue;
            float d = Vector3.Distance(p, boss.transform.position);
            if (d < bestD) { bestD = d; best = boss.transform; }
        }
        // Hysteresis: keep the current enemy until another is clearly
        // nearer, so the camera does not flicker between two enemies.
        if (trackedEnemy != null)
        {
            var thp = trackedEnemy.GetComponent<Health>();
            if (thp != null && thp.currentHP > 0)
            {
                float td = Vector3.Distance(p, trackedEnemy.position);
                if (td <= enemyTrackRange && (best == null || td <= bestD + 2f)) return trackedEnemy;
            }
        }
        return best;
    }
}