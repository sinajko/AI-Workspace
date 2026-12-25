using UnityEngine;

// Alien kraken / octopus enemy, built from primitives (no assets): a round
// head with two glowing eyes and 8 hanging tentacles that sway while it
// floats. Used for the flying enemies and for the boss (bigger).
// Root at y=0, head sits on top, tentacles hang down to the ground.
public static class KrakenBuilder
{
    // Material that never falls back to Unity's default grey: if the
    // URP/Standard shader lookup fails, build a plain Standard material
    // with the colour instead of leaving the part untextured grey.
    static Material Mat(Color color, bool unlit)
    {
        var m = DungeonCityVisuals.CreateMaterial(color, unlit);
        if (m != null) return m;
        var shader = Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
        if (shader == null) return null;
        var fallback = new Material(shader);
        if (fallback.HasProperty("_Color")) fallback.SetColor("_Color", color);
        return fallback;
    }

    // spriteName: which billboard art to show (123456.png monsters).
    // null = random flying sprite; the boss passes "enemy_kraken2".
    public static GameObject Build(string name, float height, Color bodyColor, Color glowColor, string spriteName = null)
    {
        var root = new GameObject(name);
        // All visuals live under this child, so the sway animation never
        // fights the path follower, which rotates the root.
        var visual = new GameObject("KrakenVisual");
        visual.transform.SetParent(root.transform, false);
        float s = height / 1.8f;

        // The dark purple passed in reads as grey in the dim underground
        // light, so brighten it into a vivid violet that stays visible.
        Color vivid = new Color(
            Mathf.Clamp01(bodyColor.r * 1.9f + 0.10f),
            Mathf.Clamp01(bodyColor.g * 1.9f + 0.05f),
            Mathf.Clamp01(bodyColor.b * 1.9f + 0.12f));
        Color mantle = new Color(
            Mathf.Clamp01(vivid.r + 0.25f), Mathf.Clamp01(vivid.g + 0.15f),
            Mathf.Clamp01(vivid.b + 0.10f));

        // Head: big round dome.
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "KrakenHead";
        Object.Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(visual.transform, false);
        head.transform.localPosition = new Vector3(0, height * 0.72f, 0);
        head.transform.localScale = new Vector3(1.10f * s, 0.95f * s, 1.10f * s);
        head.GetComponent<Renderer>().material = Mat(vivid, false);

        // Lighter mantle ring around the base of the head, so the dome
        // reads as an octopus from the top-down camera too.
        var ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ring.name = "KrakenMantle";
        Object.Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(visual.transform, false);
        ring.transform.localPosition = new Vector3(0, height * 0.52f, 0);
        ring.transform.localScale = new Vector3(1.15f * s, 0.32f * s, 1.15f * s);
        ring.GetComponent<Renderer>().material = Mat(mantle, false);

        // Glowing eyes (front = +z), bigger so they read at a distance.
        for (int i = -1; i <= 1; i += 2)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "KrakenEye";
            Object.Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(visual.transform, false);
            eye.transform.localPosition = new Vector3(i * 0.26f * s, height * 0.76f, 0.48f * s);
            eye.transform.localScale = new Vector3(0.2f * s, 0.2f * s, 0.12f * s);
            eye.GetComponent<Renderer>().material = Mat(glowColor, true);
        }

        // 12 long tapered tentacles that sprawl far out across the floor,
        // well past the billboard sprite, so they read as a big octopus
        // from the top-down camera and not as short stubs under the head.
        // (Unity cylinders are 2 units tall, so scale.y is the half-height.)
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f;
            float rad = angle * Mathf.Deg2Rad;
            float dirX = Mathf.Sin(rad), dirZ = Mathf.Cos(rad);
            float r = 0.38f * s;

            var tent = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tent.name = "KrakenTentacle";
            Object.Destroy(tent.GetComponent<Collider>());
            tent.transform.SetParent(visual.transform, false);
            tent.transform.localPosition = new Vector3(dirX * r * 1.2f, height * 0.40f, dirZ * r * 1.2f);
            tent.transform.localScale = new Vector3(0.24f * s, height * 0.55f, 0.24f * s);
            tent.transform.localRotation = Quaternion.Euler(dirZ * 30f, 0, -dirX * 30f);
            tent.GetComponent<Renderer>().material = Mat(vivid, false);

            var lower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lower.name = "KrakenTentacleLow";
            Object.Destroy(lower.GetComponent<Collider>());
            lower.transform.SetParent(visual.transform, false);
            lower.transform.localPosition = new Vector3(dirX * r * 2.0f, height * 0.10f, dirZ * r * 2.0f);
            lower.transform.localScale = new Vector3(0.15f * s, height * 0.45f, 0.15f * s);
            lower.transform.localRotation = Quaternion.Euler(dirZ * 48f, 0, -dirX * 48f);
            lower.GetComponent<Renderer>().material = Mat(vivid, false);

            // Glowing tip, far out on the floor.
            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tip.name = "KrakenTip";
            Object.Destroy(tip.GetComponent<Collider>());
            tip.transform.SetParent(visual.transform, false);
            tip.transform.localPosition = new Vector3(dirX * r * 2.7f, height * 0.02f, dirZ * r * 2.7f);
            tip.transform.localScale = new Vector3(0.26f * s, 0.26f * s, 0.26f * s);
            tip.GetComponent<Renderer>().material = Mat(glowColor, true);
        }

        // Sway animation (tentacles + head bob) on the visual child only.
        var sway = visual.AddComponent<KrakenSway>();
        sway.amplitude = 0.12f * s;
        // Real monster art: one of the 123456.png sprites as a
        // camera-facing billboard (boss, flying enemies and cave krakens
        // all use this builder; null = random flying sprite).
        BillboardSprite.Add(root, spriteName ?? EnemySprites.PickFlying(), height * 1.15f, height * 0.55f);
        return root;
    }
}

// Gentle floating bob + tentacle sway so the kraken feels alive.
public class KrakenSway : MonoBehaviour
{
    public float amplitude = 0.12f;
    private float phase;
    private Vector3 basePos;

    void Start()
    {
        phase = Random.Range(0f, 10f);
        basePos = transform.localPosition;
    }

    void Update()
    {
        float t = Time.time + phase;
        transform.localPosition = basePos + new Vector3(0, Mathf.Sin(t * 2f) * amplitude, 0);
        transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f, 0, Mathf.Cos(t * 1.1f) * 4f);
    }
}
