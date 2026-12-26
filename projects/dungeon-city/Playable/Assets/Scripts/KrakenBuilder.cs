using UnityEngine;

// Alien kraken / octopus enemy, built from primitives (no assets): a round
// head with two glowing eyes and 8 hanging tentacles that sway while it
// floats. Used for the flying enemies and for the boss (bigger).
// Root at y=0, head sits on top, tentacles hang down to the ground.
public static class KrakenBuilder
{
    // Material that never falls back to Unity's default grey: if the
    // URP shader lookup fails, build a plain material with the
    // colour instead of leaving the part untextured grey. URP
    // first – „Standard" wäre in URP pink.
    static Material Mat(Color color, bool unlit)
    {
        var m = DungeonCityVisuals.CreateMaterial(color, unlit);
        if (m != null) return m;
        var shader = unlit ? DungeonCityVisuals.FindUnlitShader()
                           : DungeonCityVisuals.FindLitShader();
        if (shader == null) return null;
        var fallback = new Material(shader);
        if (fallback.HasProperty("_BaseColor")) fallback.SetColor("_BaseColor", color);
        if (fallback.HasProperty("_Color")) fallback.SetColor("_Color", color);
        return fallback;
    }

    // spriteName: which billboard art to show (123456.png monsters).
    // null = random flying sprite; the boss passes "enemy_kraken2".
    // Real 3D kraken only: no billboard picture on top. Janis said the
    // enemies are "nur Bilder" — the sprite hid the real body, and the
    // sprawling tentacles looked like sticks. The body is the enemy now.
    // bodyMaterial: prozedurale Krake-Haut (EnemySkinTextures) – wenn
    // gesetzt, tragen Kopf, Mantelring und Tentakel diese Textur statt
    // der flachen Farbe. Augen und Spitzen bleiben Glühen. Null =
    // bisheriges Verhalten (Fallback bei fehlender Haut).
    public static GameObject Build(string name, float height, Color bodyColor, Color glowColor, Material bodyMaterial = null)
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
        // Geteilte Haut für alle Körperteile (ein Material, kein
        // flaches Lila mehr); null = bisheriges Verhalten.
        Material skin = bodyMaterial != null ? bodyMaterial : Mat(vivid, false);

        // Head: big round dome.
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "KrakenHead";
        Object.Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(visual.transform, false);
        head.transform.localPosition = new Vector3(0, height * 0.72f, 0);
        head.transform.localScale = new Vector3(1.10f * s, 0.95f * s, 1.10f * s);
        head.GetComponent<Renderer>().material = skin;

        // Lighter mantle ring around the base of the head, so the dome
        // reads as an octopus from the top-down camera too.
        var ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ring.name = "KrakenMantle";
        Object.Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(visual.transform, false);
        ring.transform.localPosition = new Vector3(0, height * 0.52f, 0);
        ring.transform.localScale = new Vector3(1.15f * s, 0.32f * s, 1.15f * s);
        ring.GetComponent<Renderer>().material = skin;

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

        // 8 thick tentacles hanging down under the head like a real
        // octopus skirt — close to the body, tips on the floor, not
        // sprawling spokes across the arena.
        // (Unity cylinders are 2 units tall, so scale.y is the half-height.)
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            float rad = angle * Mathf.Deg2Rad;
            float dirX = Mathf.Sin(rad), dirZ = Mathf.Cos(rad);
            float r = 0.38f * s;

            var tent = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tent.name = "KrakenTentacle";
            Object.Destroy(tent.GetComponent<Collider>());
            tent.transform.SetParent(visual.transform, false);
            tent.transform.localPosition = new Vector3(dirX * r * 0.8f, height * 0.45f, dirZ * r * 0.8f);
            tent.transform.localScale = new Vector3(0.28f * s, height * 0.5f, 0.28f * s);
            tent.transform.localRotation = Quaternion.Euler(dirZ * 15f, 0, -dirX * 15f);
            tent.GetComponent<Renderer>().material = skin;

            var lower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lower.name = "KrakenTentacleLow";
            Object.Destroy(lower.GetComponent<Collider>());
            lower.transform.SetParent(visual.transform, false);
            lower.transform.localPosition = new Vector3(dirX * r * 1.1f, height * 0.12f, dirZ * r * 1.1f);
            lower.transform.localScale = new Vector3(0.18f * s, height * 0.42f, 0.18f * s);
            lower.transform.localRotation = Quaternion.Euler(dirZ * 30f, 0, -dirX * 30f);
            lower.GetComponent<Renderer>().material = skin;

            // Glowing tip on the floor, just outside the head.
            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tip.name = "KrakenTip";
            Object.Destroy(tip.GetComponent<Collider>());
            tip.transform.SetParent(visual.transform, false);
            tip.transform.localPosition = new Vector3(dirX * r * 1.35f, height * 0.03f, dirZ * r * 1.35f);
            tip.transform.localScale = new Vector3(0.24f * s, 0.24f * s, 0.24f * s);
            tip.GetComponent<Renderer>().material = Mat(glowColor, true);
        }

        // Sway animation (tentacles + head bob) on the visual child only.
        var sway = visual.AddComponent<KrakenSway>();
        sway.amplitude = 0.12f * s;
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
