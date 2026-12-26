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
                CombatApply.Deal(targetHealth.gameObject, damage, damageType, critChance);
                nearestInRange = null; // already hit in the arc, no assist needed
            }
        }

        // Aim assist: if nothing was inside the swing arc, hit the nearest
        // enemy in range anyway, so a click never feels dead.
        if (nearestInRange != null)
            CombatApply.Deal(nearestInRange.gameObject, damage, damageType, critChance);
    }

    private void ShowSlash()
    {
        var slash = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(slash.GetComponent<Collider>());
        slash.name = "SlashFX";
        slash.transform.position = transform.position + transform.forward * 1.4f + Vector3.up * 1.1f;
        slash.transform.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
        slash.transform.localScale = new Vector3(0.22f, 0.10f, 3.0f);
        var m = ShotFX.GlowMaterial(ShotFX.PlayerColor, 2.4f, 0.85f);
        if (m != null) slash.GetComponent<Renderer>().material = m;
        slash.AddComponent<SlashFX>();
    }
}

// Short visible sword arc: spins across in front of the player, then gone.
public class SlashFX : MonoBehaviour
{
    private float life;
    void Update()
    {
        life += Time.deltaTime;
        transform.Rotate(0f, 500f * Time.deltaTime, 0f);
        if (life > 0.18f) Destroy(gameObject);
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
            ShotFX.FirePlayer(origin, boltDirection, distance, _ =>
            {
                if (target != null)
                    CombatApply.Deal(target.gameObject, damage, damageType, critChance);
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
