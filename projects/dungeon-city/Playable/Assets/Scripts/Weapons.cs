using System.Collections.Generic;
using UnityEngine;

public class WeaponMeleeX : MonoBehaviour
{
    public float baseCooldown = 0.42f;
    public int baseDamage = 16;
    public float range = 3.2f;
    public float arcDegrees = 150f;
    public DamageType damageType = DamageType.Physical;

    private float nextTime;
    private Inventory inventory;
    private InventoryData gear;

    private void Start()
    {
        inventory = GetComponent<Inventory>();
        gear = GetComponent<InventoryData>();
    }

    private void Update()
    {
        if (DrivableCar.IsDriving) return;
        if (inventory != null && inventory.current != WeaponType.Sword) return;

        float attackSpeed = gear != null ? gear.AttackSpeedTotal() : 1f;
        float cooldown = Mathf.Max(0.1f, baseCooldown / Mathf.Max(0.1f, attackSpeed));
        if (Input.GetMouseButton(0) && Time.time >= nextTime)
        {
            nextTime = Time.time + cooldown;
            Swing();
        }
    }

    private void Swing()
    {
        DungeonAudio.PlaySwing();
        FirstPersonMode.NotifyAttack(false);
        ShowSlash(); // sichtbarer Schwertbogen (Janis, 26.12.)
        int damage = baseDamage
            + (inventory != null ? inventory.damageBonus : 0)
            + (gear != null ? gear.DamageBonusTotal() : 0);
        float critChance = gear != null ? gear.CritChanceTotal() : 0f;
        Vector3 center = transform.position + transform.forward * (range * 0.5f);
        HashSet<Health> hitTargets = new HashSet<Health>();
        Health nearestInRange = null;
        float nearestDist = float.PositiveInfinity;

        foreach (Collider hit in Physics.OverlapSphere(center, range, ~0, QueryTriggerInteraction.Collide))
        {
            if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            Health targetHealth = hit.GetComponentInParent<Health>();
            if (targetHealth == null || targetHealth.transform == transform ||
                targetHealth.transform.IsChildOf(transform) || !hitTargets.Add(targetHealth))
                continue;

            Vector3 direction = targetHealth.transform.position - transform.position;
            direction.y = 0f;
            if (direction.magnitude > range + 0.5f) continue;
            if (direction.magnitude < nearestDist)
            {
                nearestDist = direction.magnitude;
                nearestInRange = targetHealth;
            }
            if (Vector3.Angle(transform.forward, direction) <= arcDegrees * 0.5f)
            {
                CombatApply.Deal(targetHealth.gameObject, damage, damageType, critChance, 2f, transform.forward);
                nearestInRange = null; // already hit in the arc, no assist needed
            }
        }

        // Aim assist: if nothing was inside the swing arc, hit the nearest
        // enemy in range anyway, so a click never feels dead.
        if (nearestInRange != null)
            CombatApply.Deal(nearestInRange.gameObject, damage, damageType, critChance, 2f, transform.forward);
    }

    private void ShowSlash()
    {
        // Dicker Energiebogen statt Strich (Janis, 26.12.: "Da
        // kommt wieder dieser Strich"). Vorher rotierte ein
        // duenner, gerader Wuerfel (0,22 x 0,10 x 3,0) vor dem
        // Helden - das war woertlich ein Strich, im Ego-Modus
        // quer durchs Bild. Jetzt ein flaches Ringsegment
        // (Pink, Cyan-Aussenkante) in Schwungrichtung, das
        // kurz aufblitzt und ausfadet. Im Ego-Modus haengt der
        // Bogen vor der Kamera entlang der Axt, nicht durchs
        // Bild; Top-Down liegt er vor dem Helden.
        var slash = new GameObject("SlashFX");
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 origin = transform.position;
        origin.y = DungeonGrounding.GroundY(transform.position, transform.position.y - 1f, transform.position.y - 1f) + 1.15f;
        if (FirstPersonMode.IsActive && Camera.main != null)
        {
            Vector3 camForward = Camera.main.transform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude > 0.001f) forward = camForward.normalized;
            origin = Camera.main.transform.position + forward * 0.55f;
            origin.y = Camera.main.transform.position.y - 0.55f;
        }
        slash.transform.position = origin;
        slash.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        var fx = slash.AddComponent<SlashFX>();
        fx.Build(FirstPersonMode.IsActive ? 0.82f : 1f);
    }
}

// Energiebogen des Axtschwungs: Ringsegment-Mesh (kein Strich),
// Pink mit Cyan-Schneide, dreht kurz mit dem Schwung und fadet
// in 0,22 s aus. Mesh wird einmal gebaut und geteilt.
public class SlashFX : MonoBehaviour
{
    static Mesh arcMesh;
    static Mesh edgeMesh;
    Material pinkMat;
    Material cyanMat;
    float life;
    const float Duration = 0.22f;

    public void Build(float scale)
    {
        transform.localScale = Vector3.one * scale;
        if (arcMesh == null)
        {
            arcMesh = SectorMesh(0.72f, 2.25f, -72f, 72f, 0f);
            edgeMesh = SectorMesh(2.05f, 2.38f, -68f, 68f, 0.012f);
        }
        pinkMat = ShotFX.GlowMaterial(new Color(1f, 0.22f, 0.55f), 2.6f, 0.82f);
        cyanMat = ShotFX.GlowMaterial(new Color(0.15f, 0.85f, 1f), 3.0f, 0.9f);
        AddLayer("SlashArc", arcMesh, pinkMat);
        AddLayer("SlashEdge", edgeMesh, cyanMat);
        transform.Rotate(0f, -34f, 0f);
    }

    void AddLayer(string layerName, Mesh mesh, Material mat)
    {
        var go = new GameObject(layerName);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        if (mat != null) renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static Mesh SectorMesh(float inner, float outer, float fromDeg, float toDeg, float y)
    {
        const int steps = 28;
        var verts = new Vector3[(steps + 1) * 2];
        var tris = new int[steps * 6];
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Lerp(fromDeg, toDeg, i / (float)steps) * Mathf.Deg2Rad;
            // Leicht ansteigend zur Schneide, damit der Bogen von
            // oben und von unten Volumen hat statt Papier zu sein.
            float lift = Mathf.Sin(i / (float)steps * Mathf.PI) * 0.16f;
            verts[i * 2] = new Vector3(Mathf.Sin(a) * inner, y + lift * 0.4f, Mathf.Cos(a) * inner);
            verts[i * 2 + 1] = new Vector3(Mathf.Sin(a) * outer, y + lift, Mathf.Cos(a) * outer);
            if (i < steps)
            {
                int v = i * 2, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 1; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
        }
        var mesh = new Mesh { name = "SlashArcMesh" };
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    void Update()
    {
        life += Time.deltaTime;
        float t = Mathf.Clamp01(life / Duration);
        transform.Rotate(0f, 310f * Time.deltaTime, 0f);
        float fade = 1f - t * t;
        SetAlpha(pinkMat, 0.82f * fade);
        SetAlpha(cyanMat, 0.9f * fade);
        if (life >= Duration) Destroy(gameObject);
    }

    static void SetAlpha(Material mat, float alpha)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor"))
        {
            Color c = mat.GetColor("_BaseColor"); c.a = alpha; mat.SetColor("_BaseColor", c);
        }
        if (mat.HasProperty("_Color"))
        {
            Color c = mat.GetColor("_Color"); c.a = alpha; mat.SetColor("_Color", c);
        }
    }
}

public class WeaponRangedX : MonoBehaviour
{
    public float baseFireRate = 7.5f;
    public int baseDamage = 12;
    public Transform muzzle;
    public DamageType damageType = DamageType.Lightning;

    private float nextTime;
    private Inventory inventory;
    private InventoryData gear;

    private void Start()
    {
        inventory = GetComponent<Inventory>();
        gear = GetComponent<InventoryData>();
    }

    private void Update()
    {
        if (DrivableCar.IsDriving) return;
        if (inventory == null || inventory.current != WeaponType.Gun) return;

        float attackSpeed = gear != null ? gear.AttackSpeedTotal() : 1f;
        float fireRate = Mathf.Max(0.5f, baseFireRate * Mathf.Max(0.1f, attackSpeed));
        // No ammo left: fall back to the sword instead of dead clicks.
        if (inventory.ammo <= 0)
        {
            inventory.current = WeaponType.Sword;
            return;
        }
        if (Input.GetMouseButton(0) && Time.time >= nextTime)
        {
            nextTime = Time.time + 1f / fireRate;
            inventory.ammo--;
            Fire();
        }
    }

    private void Fire()
    {
        DungeonAudio.PlayShot();
        FirstPersonMode.NotifyAttack(true);
        if (muzzle == null) muzzle = transform;

        int damage = baseDamage
            + (inventory != null ? inventory.damageBonus : 0)
            + (gear != null ? gear.DamageBonusTotal() : 0);
        float critChance = gear != null ? gear.CritChanceTotal() : 0f;

        // Ego-Modus: Schuss geht ins Fadenkreuz (Blickrichtung mit
        // Pitch), Top-Down wie bisher geradeaus vom Helden.
        bool ego = FirstPersonMode.IsActive;
        Ray ray = ego
            ? new Ray(FirstPersonMode.AimOrigin, FirstPersonMode.AimDirection)
            : new Ray(muzzle.position, transform.forward);
        RaycastHit[] hits = Physics.SphereCastAll(ray, 0.2f, 100f, ~0, QueryTriggerInteraction.Collide);
        float nearestDistance = float.PositiveInfinity;
        Health nearestTarget = null;
        Vector3 nearestTargetPoint = Vector3.zero;
        Vector3 nearestBlockerPoint = Vector3.zero;
        // Nächste massive Wand ohne Health: Schüsse gingen bisher durch
        // Wände, weil nur Treffer mit Health gezählt wurden.
        float nearestBlocker = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            Health targetHealth = hit.collider.GetComponentInParent<Health>();
            if (targetHealth == null || targetHealth.transform == transform ||
                targetHealth.transform.IsChildOf(transform))
            {
                // Solider Collider ohne Health (Wand, Truhe, Tisch) blockt
                // den Schuss. Trigger (Portale, Pickups) blocken nicht.
                if (targetHealth == null && !hit.collider.isTrigger && hit.distance < nearestBlocker)
                {
                    nearestBlocker = hit.distance;
                    nearestBlockerPoint = hit.point;
                }
                continue;
            }

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestTarget = targetHealth;
                nearestTargetPoint = hit.point;
            }
        }

        // Sichtbarer Energie-Bolzen statt unsichtbarem Hitscan
        // (Janis, 26.12.): Schaden landet, wenn der Bolzen ankommt.
        Vector3 origin = ego
            ? FirstPersonMode.ViewMuzzlePosition
            : transform.position + Vector3.up * 1.25f + transform.forward * 0.55f;
        Vector3 direction = transform.forward;
        direction.y = 0f;
        direction.Normalize();
        if (nearestTarget != null && nearestDistance < nearestBlocker)
        {
            Health target = nearestTarget;
            // Ego: Bolzen fliegt exakt auf den Fadenkreuz-Trefferpunkt,
            // Top-Down wie bisher auf die Gegner-Mitte.
            Vector3 targetPoint = ego
                ? nearestTargetPoint
                : target.transform.position + Vector3.up * 1.0f;
            Vector3 toTarget = targetPoint - origin;
            float distance = Mathf.Max(0.5f, toTarget.magnitude);
            Vector3 boltDirection = distance > 0.01f ? toTarget / distance : direction;
            Vector3 hitDirection = boltDirection;
            ShotFX.FirePlayer(origin, boltDirection, distance, _ =>
            {
                if (target != null)
                    CombatApply.Deal(target.gameObject, damage, damageType, critChance, 2f, hitDirection);
            });
        }
        else if (ego)
        {
            Vector3 endPoint = nearestBlocker < float.PositiveInfinity
                ? nearestBlockerPoint
                : FirstPersonMode.AimOrigin + FirstPersonMode.AimDirection * 60f;
            Vector3 toEnd = endPoint - origin;
            float distance = Mathf.Max(0.5f, toEnd.magnitude);
            ShotFX.FirePlayer(origin, toEnd / distance, distance, null);
        }
        else
        {
            float distance = nearestBlocker < float.PositiveInfinity
                ? Mathf.Max(1f, nearestBlocker) : 34f;
            ShotFX.FirePlayer(origin, direction, distance, null);
        }
    }
}
