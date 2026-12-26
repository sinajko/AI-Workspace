using UnityEngine;

public enum DamageType { Physical, Fire, Cold, Lightning }

public class Resistances : MonoBehaviour
{
    [Range(0f, 2f)] public float physical = 1f;
    [Range(0f, 2f)] public float fire = 1f;
    [Range(0f, 2f)] public float cold = 1f;
    [Range(0f, 2f)] public float lightning = 1f;

    public float GetMultiplier(DamageType type)
    {
        switch (type)
        {
            case DamageType.Fire: return fire;
            case DamageType.Cold: return cold;
            case DamageType.Lightning: return lightning;
            default: return physical;
        }
    }
}

public static class CombatApply
{
    public static void Deal(GameObject target, int baseDamage, DamageType type, float critChance = 0f, float critMult = 2f, Vector3 hitDirection = default)
    {
        if (target == null || !target.TryGetComponent<Health>(out var health) || baseDamage <= 0)
            return;

        float resistance = 1f;
        if (target.TryGetComponent<Resistances>(out var resistances))
            resistance = resistances.GetMultiplier(type);

        bool critical = Random.value < Mathf.Clamp01(critChance);
        int damage = Mathf.Max(0, Mathf.RoundToInt(baseDamage * resistance * (critical ? critMult : 1f)));
        if (damage <= 0)
            return;

        bool wasAlive = health.currentHP > 0;
        Vector3 hitPos = target.transform.position + Vector3.up * 1f;
        health.Take(damage);
        FirstPersonMode.NotifyHit(critical);
        // Blut in Trefferrichtung, mehr bei Krit/Tod (Janis:
        // "Das Blut soll auch aussehen wie Blut").
        bool died = wasAlive && health.currentHP <= 0;
        BloodHit.Spawn(hitPos, hitDirection, critical, died);
        DungeonAudio.PlayHit(critical);
        FloatingText.Spawn(
            target.transform.position + Vector3.up * 2.0f,
            critical ? $"CRIT {damage}" : damage.ToString(),
            critical ? Color.yellow : Color.white);

        FeedbackConfig feedback = FeedbackConfig.Instance;
        if (feedback != null)
        {
            CameraShake2.Shake(feedback.hitShakeAmp, feedback.shakeDuration);
            Hitstop2.Play(feedback.hitstopScale, feedback.hitstopDuration);
        }
    }
}