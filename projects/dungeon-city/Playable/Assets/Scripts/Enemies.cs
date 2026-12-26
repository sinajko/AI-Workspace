using UnityEngine;

[RequireComponent(typeof(EnemyPathFollower3D))]
[RequireComponent(typeof(Rigidbody))]
public class EnemyAI : MonoBehaviour
{
    public float moveSpeed = 2.6f;
    // Diablo-style proximity aggro: enemies idle and wander until the
    // player comes close, then they charge. Range bewusst gross (18 m):
    // Nach dem Asset-Umbau standen die Gegner in fremden Räumen nur rum
    // und kamen nie zu Janis – mit 11 m hat er sie nie gesehen und sie
    // haben ihn nie angegriffen. Aggro bleibt bis 26 m bestehen.
    public float detectRange = 18f;
    public float loseAggroRange = 26f;
    public int touchDamage = 10;
    public float touchCooldown = 0.7f;
    private bool aggroed;

    // Room this enemy is locked into (x/z bounds). It wanders around in
    // its room, but it chases the player wherever he is once he is close
    // enough - enemies must attack, not just stand around.
    public Vector2 roomMin, roomMax;
    public bool hasRoom;

    // Cave enemies steer straight at the player: the pathfinding grid
    // does not reach down into the cave level.
    public bool directSteering;
    private Rigidbody directBody;

    private Transform player;
    private EnemyPathFollower3D pathFollower;
    private float nextTouchDamageTime;
    private Transform wanderPoint;
    private float nextWanderTime;
    private float nextGrowlTime;

    private void Awake()
    {
        pathFollower = GetComponent<EnemyPathFollower3D>();
        // Growl-Timer gestaffelt starten, sonst knurren alle
        // Gegner der Welle im selben Frame los (Janis, 26.12.
        // 22:24: "man hoert alle Monster auf einmal").
        nextGrowlTime = Time.time + Random.Range(2.5f, 9f);
    }

    private float nextPlayerSearchTime;

    private void Start()
    {
        FindPlayer();
        directBody = GetComponent<Rigidbody>();
    }

    // The player is built at runtime (after START GAME), so he may not
    // exist yet when this enemy spawns. Keep looking until he is there,
    // otherwise the enemy never chases at all.
    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;
    }

    private void Update()
    {
        if (player == null)
        {
            if (Time.time >= nextPlayerSearchTime)
            {
                nextPlayerSearchTime = Time.time + 0.5f;
                FindPlayer();
            }
            if (player == null)
            {
                if (pathFollower != null) pathFollower.StopFollowing();
                return;
            }
        }

        Vector3 delta = player.position - transform.position;
        delta.y = 0f;
        float distSq = delta.sqrMagnitude;

        // Enemies growl every few seconds when the player is near.
        if (Time.time >= nextGrowlTime)
        {
            nextGrowlTime = Time.time + Random.Range(5f, 10f);
            if (distSq < 16f * 16f)
                DungeonAudio.PlayGrowl(transform.position + Vector3.up * 1f);
        }

        // Aggro only when the player comes close; stay aggroed until he
        // gets far away again. Not aggroed: wander in the room, ignore him.
        if (!aggroed && distSq <= detectRange * detectRange) aggroed = true;
        else if (aggroed && distSq > loseAggroRange * loseAggroRange) aggroed = false;

        if (aggroed)
        {
            if (directSteering) SteerDirect(player.position, moveSpeed);
            else if (pathFollower != null) pathFollower.SetTarget(player, moveSpeed);
            return;
        }

        if (hasRoom) Wander();
        else if (pathFollower != null) pathFollower.StopFollowing();
    }

    // Straight-line steering, no pathfinding (cave level).
    private void SteerDirect(Vector3 targetPos, float speed)
    {
        if (directBody == null) return;
        if (pathFollower != null) pathFollower.StopFollowing();
        Vector3 delta = targetPos - transform.position;
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.01f) return;
        Vector3 dir = delta.normalized;
        Vector3 next = transform.position + dir * speed * Time.deltaTime;
        next.y = DungeonGrounding.GroundY(next, transform.position.y, transform.position.y);
        directBody.MovePosition(next);
        directBody.MoveRotation(Quaternion.LookRotation(dir, Vector3.up));
    }

    private void Wander()
    {
        if (wanderPoint == null)
        {
            wanderPoint = new GameObject(name + "_Wander").transform;
            nextWanderTime = 0f;
        }
        if (Time.time >= nextWanderTime ||
            Vector3.Distance(transform.position, wanderPoint.position) < 1.2f)
        {
            wanderPoint.position = new Vector3(
                Random.Range(roomMin.x, roomMax.x), 0f,
                Random.Range(roomMin.y, roomMax.y));
            nextWanderTime = Time.time + 6f;
        }
        pathFollower.SetTarget(wanderPoint, moveSpeed * 0.6f);
    }

    private void OnDestroy()
    {
        if (wanderPoint != null) Destroy(wanderPoint.gameObject);
    }

    private void OnTriggerStay(Collider other)
    {
        if (player == null || Time.time < nextTouchDamageTime) return;
        if (other.transform != player && !other.transform.IsChildOf(player)) return;

        Health playerHealth = other.GetComponentInParent<Health>();
        if (playerHealth == null || playerHealth.transform != player) return;

        playerHealth.Take(touchDamage);
        nextTouchDamageTime = Time.time + touchCooldown;
    }
}

public enum EliteAura { None, Fire, Frost, Shock }

public class EnemyElite : MonoBehaviour
{
    public EliteAura aura = EliteAura.None;

    private void Start()
    {
        Health health = GetComponent<Health>();
        if (health != null)
            health.Initialize(Mathf.RoundToInt(health.maxHP * 1.6f));

        Resistances resistances = GetComponent<Resistances>();
        if (resistances == null)
            resistances = gameObject.AddComponent<Resistances>();

        if (aura == EliteAura.Fire)
        {
            resistances.fire = 0.6f;
            resistances.cold = 1.3f;
            Tint(new Color(1f, 0.4f, 0.2f));
        }
        else if (aura == EliteAura.Frost)
        {
            resistances.cold = 0.6f;
            resistances.lightning = 1.3f;
            Tint(new Color(0.6f, 0.8f, 1f));
        }
        else if (aura == EliteAura.Shock)
        {
            resistances.lightning = 0.6f;
            resistances.fire = 1.3f;
            Tint(new Color(1f, 1f, 0.4f));
        }

        FloatingText.Spawn(transform.position + Vector3.up * 1.6f, aura + " ELITE", Color.yellow);
    }

    private void Tint(Color color)
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer == null) return;

        Material material = DungeonCityVisuals.CreateMaterial(color);
        if (material != null) renderer.material = material;
    }
}

[RequireComponent(typeof(EnemyPathFollower3D))]
public class BossController : MonoBehaviour
{
    public int maxHP = 400;
    public float detect = 40f;
    public float dashSpeed = 10f;
    public float aoeRadius = 4f;

    private Transform player;
    private EnemyPathFollower3D pathFollower;
    private bool dashing;
    private float nextAoeTime;
    private float nextDashTime;
    private float nextSpitTime;

    private void Awake()
    {
        pathFollower = GetComponent<EnemyPathFollower3D>();
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;

        Resistances resistances = GetComponent<Resistances>();
        if (resistances == null) resistances = gameObject.AddComponent<Resistances>();
        resistances.physical = 0.8f;

        // Keep the primitive's existing trigger collider. Adding a second
        // trigger here caused duplicate OnTriggerEnter damage events.
        Collider[] colliders = GetComponents<Collider>();
        if (colliders.Length == 0)
        {
            SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
        }
        else
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].isTrigger = true;
                colliders[i].enabled = i == 0;
            }
        }
    }

    private void Update()
    {
        if (player == null || pathFollower == null) return;

        Vector3 flatDelta = player.position - transform.position;
        flatDelta.y = 0f;
        float distance = flatDelta.magnitude;
        if (distance < detect && !dashing)
            pathFollower.SetTarget(player, 1.8f);
        else if (distance >= detect)
            pathFollower.StopFollowing();

        if (distance < detect && !dashing)
        {
            if (Time.time >= nextAoeTime && Random.value < 0.01f)
            {
                nextAoeTime = Time.time + 5f;
                StartCoroutine(AOE());
            }
            if (Time.time >= nextDashTime && Random.value < 0.01f)
            {
                nextDashTime = Time.time + 8f;
                StartCoroutine(Dash());
            }
            // Sichtbarer Energie-Bolzen (Janis, 26.12.): Gegner-Schüsse
            // gab es vorher gar nicht. Rot/Orange, langsam genug zum
            // Ausweichen, mit Ankündigung (Glow) vor dem Schuss.
            if (Time.time >= nextSpitTime && distance > 6f && distance < 24f)
            {
                nextSpitTime = Time.time + 3.6f;
                StartCoroutine(Spit());
            }
        }
    }

    private System.Collections.IEnumerator AOE()
    {
        DungeonAudio.PlayBossRoar(transform.position + Vector3.up * 1.6f);
        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(indicator.GetComponent<Collider>());
        indicator.transform.position = transform.position + Vector3.up * 0.06f;
        indicator.transform.localScale = new Vector3(aoeRadius * 2f, 0.05f, aoeRadius * 2f);

        Renderer renderer = indicator.GetComponent<Renderer>();
        Material material = DungeonCityVisuals.CreateMaterial(new Color(1f, 0f, 0f, 0.5f), true);
        if (renderer != null && material != null) renderer.material = material;

        indicator.transform.SetParent(transform, true);
        yield return new WaitForSeconds(0.8f);

        Vector3 aoeDelta = player != null ? player.position - transform.position : Vector3.zero;
        aoeDelta.y = 0f;
        if (player != null && aoeDelta.magnitude <= aoeRadius &&
            player.GetComponentInParent<Health>() is Health health)
            health.Take(20);

        Object.Destroy(indicator);
    }

    private System.Collections.IEnumerator Spit()
    {
        Vector3 mouth = transform.position + Vector3.up * 1.6f;
        ShotFX.MuzzleFlash(mouth, ShotFX.EnemyColor); // Ankündigung
        yield return new WaitForSeconds(0.4f);
        if (player == null) yield break;
        mouth = transform.position + Vector3.up * 1.6f;
        Vector3 direction = player.position + Vector3.up * 1.0f - mouth;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) yield break;
        ShotFX.FireEnemy(mouth, direction.normalized, 10);
    }

    private System.Collections.IEnumerator Dash()
    {
        if (player == null || dashing) yield break;

        dashing = true;
        DungeonAudio.PlayBossRoar(transform.position + Vector3.up * 1.6f);
        pathFollower.StopFollowing();
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            dashing = false;
            yield break;
        }
        direction.Normalize();

        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(indicator.GetComponent<Collider>());
        indicator.transform.SetParent(transform, true);
        indicator.transform.position = transform.position + direction * 2f + Vector3.up * 0.06f;
        indicator.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        indicator.transform.localScale = new Vector3(0.5f, 0.05f, 5f);

        Renderer renderer = indicator.GetComponent<Renderer>();
        Material material = DungeonCityVisuals.CreateMaterial(new Color(1f, 1f, 0f, 0.6f), true);
        if (renderer != null && material != null) renderer.material = material;

        yield return new WaitForSeconds(0.5f);
        Object.Destroy(indicator);

        float elapsed = 0f;
        while (elapsed < 0.5f)
        {
            float step = dashSpeed * Time.deltaTime;
            // Nicht durch Wände dashen: vor jedem Schritt prüfen, ob ein
            // massiver Collider (Wand, ohne Health) direkt voraus liegt.
            Vector3 origin = transform.position + Vector3.up * 1f + direction * 0.8f;
            if (Physics.Raycast(origin, direction, out RaycastHit wallHit, step + 0.6f) &&
                wallHit.collider.GetComponentInParent<Health>() == null)
                break;
            Vector3 next = transform.position + direction * step;
            next.y = DungeonGrounding.GroundY(next, transform.position.y, transform.position.y);
            transform.position = next;
            elapsed += Time.deltaTime;
            yield return null;
        }

        dashing = false;
        if (player != null)
            pathFollower.SetTarget(player, 1.8f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (player != null && (other.transform == player || other.transform.IsChildOf(player)))
        {
            Health health = player.GetComponent<Health>();
            if (health != null) health.Take(12);
        }
    }

    public void Take(int damage)
    {
        Health health = GetComponent<Health>();
        if (health != null) health.Take(damage);
    }
}