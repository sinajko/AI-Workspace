using System.Collections.Generic;
using UnityEngine;

public class WeaponMeleeX : MonoBehaviour
{
    public float baseCooldown = 0.42f;
    public int baseDamage = 16;
    public float range = 2f;
    public float arcDegrees = 100f;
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
        int damage = baseDamage
            + (inventory != null ? inventory.damageBonus : 0)
            + (gear != null ? gear.DamageBonusTotal() : 0);
        float critChance = gear != null ? gear.CritChanceTotal() : 0f;
        Vector3 center = transform.position + transform.forward * (range * 0.5f);
        HashSet<Health> hitTargets = new HashSet<Health>();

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
            if (Vector3.Angle(transform.forward, direction) <= arcDegrees * 0.5f &&
                direction.magnitude <= range + 0.5f)
            {
                CombatApply.Deal(targetHealth.gameObject, damage, damageType, critChance);
            }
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
        if (inventory == null || inventory.current != WeaponType.Gun) return;

        float attackSpeed = gear != null ? gear.AttackSpeedTotal() : 1f;
        float fireRate = Mathf.Max(0.5f, baseFireRate * Mathf.Max(0.1f, attackSpeed));
        if (Input.GetMouseButton(0) && Time.time >= nextTime)
        {
            if (inventory.ammo <= 0) return;
            nextTime = Time.time + 1f / fireRate;
            inventory.ammo--;
            Fire();
        }
    }

    private void Fire()
    {
        if (muzzle == null) muzzle = transform;

        int damage = baseDamage
            + (inventory != null ? inventory.damageBonus : 0)
            + (gear != null ? gear.DamageBonusTotal() : 0);
        float critChance = gear != null ? gear.CritChanceTotal() : 0f;

        Ray ray = new Ray(muzzle.position, transform.forward);
        RaycastHit[] hits = Physics.SphereCastAll(ray, 0.2f, 100f, ~0, QueryTriggerInteraction.Collide);
        float nearestDistance = float.PositiveInfinity;
        Health nearestTarget = null;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            Health targetHealth = hit.collider.GetComponentInParent<Health>();
            if (targetHealth == null || targetHealth.transform == transform ||
                targetHealth.transform.IsChildOf(transform))
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestTarget = targetHealth;
            }
        }

        if (nearestTarget != null)
            CombatApply.Deal(nearestTarget.gameObject, damage, damageType, critChance);
    }
}
