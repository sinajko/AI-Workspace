using System.Collections.Generic;
using UnityEngine;

public class SkillDash : MonoBehaviour
{
    public KeyCode key = KeyCode.Q;
    public float distance = 6f;
    public float duration = 0.15f;
    public float cooldown = 2.2f;
    private float cooldownRemaining;

    private void Update()
    {
        if (cooldownRemaining > 0f) cooldownRemaining -= Time.deltaTime;
        if (Input.GetKeyDown(key) && cooldownRemaining <= 0f)
        {
            cooldownRemaining = Mathf.Max(0f, cooldown);
            DungeonAudio.PlayDash();
            StartCoroutine(Dash());
        }
    }

    private System.Collections.IEnumerator Dash()
    {
        CharacterController controller = GetComponent<CharacterController>();
        if (controller == null || duration <= 0f) yield break;

        Vector3 direction = transform.forward;
        float elapsed = 0f;
        while (elapsed < duration && controller != null)
        {
            controller.Move(direction * (distance / duration) * Time.deltaTime);
            elapsed += Time.deltaTime;
            yield return null;
        }
    }
}

public class SkillAOE : MonoBehaviour
{
    public KeyCode key = KeyCode.F;
    public float radius = 3.5f;
    public int damage = 20;
    public float cooldown = 4f;
    private float cooldownRemaining;

    private void Update()
    {
        if (cooldownRemaining > 0f) cooldownRemaining -= Time.deltaTime;
        if (Input.GetKeyDown(key) && cooldownRemaining <= 0f)
        {
            cooldownRemaining = Mathf.Max(0f, cooldown);
            DungeonAudio.PlayAOE();
            Vector3 point = GetPoint();
            ShotFX.Shockwave(point, radius, ShotFX.PlayerAccent);
            ShotFX.Impact(point + Vector3.up * 0.6f, ShotFX.PlayerAccent, true);
            HashSet<Health> hitTargets = new HashSet<Health>();

            foreach (Collider hit in Physics.OverlapSphere(point, radius, ~0, QueryTriggerInteraction.Collide))
            {
                if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;

                Health targetHealth = hit.GetComponentInParent<Health>();
                if (targetHealth == null || targetHealth.transform == transform ||
                    targetHealth.transform.IsChildOf(transform) || !hitTargets.Add(targetHealth))
                    continue;

                targetHealth.Take(damage);
            }
        }
    }

    private Vector3 GetPoint()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 2000f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point;
        }

        return transform.position + transform.forward * 2f;
    }
}

public class StatusDoT : MonoBehaviour
{
    public int tick = 3;
    public float interval = 0.4f;
    public float duration = 4f;
    private bool running;

    private void OnEnable()
    {
        if (!running) StartCoroutine(Run());
    }

    private System.Collections.IEnumerator Run()
    {
        running = true;
        float safeInterval = Mathf.Max(0.05f, interval);
        float elapsed = 0f;
        while (elapsed < Mathf.Max(0f, duration))
        {
            Health health = GetComponent<Health>();
            if (health == null) break;
            health.Take(tick);

            yield return new WaitForSeconds(safeInterval);
            elapsed += safeInterval;
        }

        if (this != null) Destroy(this);
    }
}

public class SkillDoTBeam : MonoBehaviour
{
    public KeyCode key = KeyCode.R;
    public float range = 12f;
    public float width = 0.6f;
    public float duration = 2.2f;
    public float cooldown = 6f;
    private float cooldownRemaining;

    private void Update()
    {
        if (cooldownRemaining > 0f) cooldownRemaining -= Time.deltaTime;
        if (Input.GetKeyDown(key) && cooldownRemaining <= 0f)
        {
            cooldownRemaining = Mathf.Max(0f, cooldown);
            DungeonAudio.PlayBeam();
            ShotFX.Beam(transform, range, duration);
            StartCoroutine(Beam());
        }
    }

    private System.Collections.IEnumerator Beam()
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            Vector3 end = transform.position + transform.forward * range;
            foreach (Collider hit in Physics.OverlapCapsule(
                transform.position, end, Mathf.Max(0.05f, width), ~0, QueryTriggerInteraction.Collide))
            {
                if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;

                Health targetHealth = hit.GetComponentInParent<Health>();
                if (targetHealth == null || targetHealth.transform == transform ||
                    targetHealth.transform.IsChildOf(transform) ||
                    targetHealth.GetComponent<StatusDoT>() != null)
                    continue;

                targetHealth.gameObject.AddComponent<StatusDoT>();
            }

            elapsed += 0.2f;
            yield return new WaitForSeconds(0.2f);
        }
    }
}
