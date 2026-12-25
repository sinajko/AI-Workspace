using UnityEngine;

// Alien kraken / octopus enemy, built from primitives (no assets): a round
// head with two glowing eyes and 8 hanging tentacles that sway while it
// floats. Used for the flying enemies and for the boss (bigger).
// Root at y=0, head sits on top, tentacles hang down to the ground.
public static class KrakenBuilder
{
    public static GameObject Build(string name, float height, Color bodyColor, Color glowColor)
    {
        var root = new GameObject(name);
        // All visuals live under this child, so the sway animation never
        // fights the path follower, which rotates the root.
        var visual = new GameObject("KrakenVisual");
        visual.transform.SetParent(root.transform, false);
        float s = height / 1.8f;

        // Head: big round dome.
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "KrakenHead";
        Object.Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(visual.transform, false);
        head.transform.localPosition = new Vector3(0, height * 0.72f, 0);
        head.transform.localScale = new Vector3(0.95f * s, 0.8f * s, 0.95f * s);
        var hm = DungeonCityVisuals.CreateMaterial(bodyColor, false);
        if (hm != null) head.GetComponent<Renderer>().material = hm;

        // Glowing eyes (front = +z).
        for (int i = -1; i <= 1; i += 2)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "KrakenEye";
            Object.Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(visual.transform, false);
            eye.transform.localPosition = new Vector3(i * 0.22f * s, height * 0.75f, 0.42f * s);
            eye.transform.localScale = new Vector3(0.14f * s, 0.14f * s, 0.1f * s);
            var em = DungeonCityVisuals.CreateMaterial(glowColor, true);
            if (em != null) eye.GetComponent<Renderer>().material = em;
        }

        // 8 tentacles hanging down around the head, slightly tilted outwards.
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            var tent = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tent.name = "KrakenTentacle";
            Object.Destroy(tent.GetComponent<Collider>());
            tent.transform.SetParent(visual.transform, false);
            float rad = angle * Mathf.Deg2Rad;
            float r = 0.34f * s;
            tent.transform.localPosition = new Vector3(Mathf.Sin(rad) * r, height * 0.32f, Mathf.Cos(rad) * r);
            tent.transform.localScale = new Vector3(0.13f * s, height * 0.55f, 0.13f * s);
            tent.transform.localRotation = Quaternion.Euler(Mathf.Cos(rad) * 14f, 0, -Mathf.Sin(rad) * 14f);
            var tm = DungeonCityVisuals.CreateMaterial(bodyColor, false);
            if (tm != null) tent.GetComponent<Renderer>().material = tm;

            // Glowing tip.
            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tip.name = "KrakenTip";
            Object.Destroy(tip.GetComponent<Collider>());
            tip.transform.SetParent(visual.transform, false);
            tip.transform.localPosition = new Vector3(Mathf.Sin(rad) * r * 1.25f, height * 0.06f, Mathf.Cos(rad) * r * 1.25f);
            tip.transform.localScale = new Vector3(0.12f * s, 0.12f * s, 0.12f * s);
            var gm = DungeonCityVisuals.CreateMaterial(glowColor, true);
            if (gm != null) tip.GetComponent<Renderer>().material = gm;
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
