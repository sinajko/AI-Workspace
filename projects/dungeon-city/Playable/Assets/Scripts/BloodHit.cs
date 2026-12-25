using UnityEngine;

// Blood hit effect: a real impact instead of the thin cyan slash line —
// a burst of blood droplets plus a dark splat left on the floor.
public static class BloodHit
{
    static Material bloodMat;

    static Material BloodMaterial()
    {
        if (bloodMat != null) return bloodMat;
        bloodMat = DungeonCityVisuals.CreateMaterial(new Color(0.55f, 0.02f, 0.03f), true);
        if (bloodMat != null) return bloodMat;
        var shader = Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
        if (shader == null) return null;
        bloodMat = new Material(shader);
        if (bloodMat.HasProperty("_Color")) bloodMat.SetColor("_Color", new Color(0.55f, 0.02f, 0.03f));
        return bloodMat;
    }

    public static void Spawn(Vector3 pos)
    {
        var mat = BloodMaterial();
        if (mat == null) return;
        // Bodenhöhe aus der Trefferposition (Trefferpunkt liegt ca. 1 m
        // über dem Boden, s. CombatApply.Deal): Hartcodiert y=0.03/0.05
        // landeten Splat und Tropfen in der Höhle/auf Level 2 (y=-8/-10)
        // 8-10 m über dem Boden auf der Oberflächen-Ebene.
        float groundY = pos.y - 1f;
        // Burst: 14 droplets fly out, fall with gravity, shrink away.
        for (int i = 0; i < 14; i++)
        {
            var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            drop.name = "BloodDrop";
            Object.Destroy(drop.GetComponent<Collider>());
            float s = 0.07f + Random.value * 0.09f;
            drop.transform.localScale = Vector3.one * s;
            drop.transform.position = pos + Random.insideUnitSphere * 0.15f;
            drop.GetComponent<Renderer>().material = mat;
            var p = drop.AddComponent<BloodDrop>();
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.9f + 0.3f;
            p.velocity = dir * (2f + Random.value * 3.5f);
            p.life = 0.45f + Random.value * 0.25f;
            p.groundY = groundY + 0.05f;
        }
        // Splat left on the floor, fades after a few seconds.
        var splat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        splat.name = "BloodSplat";
        Object.Destroy(splat.GetComponent<Collider>());
        float r = 0.45f + Random.value * 0.35f;
        splat.transform.localScale = new Vector3(r, 0.02f, r);
        splat.transform.position = new Vector3(pos.x, groundY + 0.03f, pos.z);
        splat.transform.rotation = Quaternion.Euler(0, Random.value * 180f, 0);
        splat.GetComponent<Renderer>().material = mat;
        splat.AddComponent<BloodSplat>();
    }
}

public class BloodDrop : MonoBehaviour
{
    public Vector3 velocity;
    public float life = 0.6f;
    public float groundY = 0.05f;
    float age;
    Vector3 startScale;

    void Awake() { startScale = transform.localScale; }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Object.Destroy(gameObject); return; }
        velocity.y -= 12f * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        if (transform.position.y < groundY)
        {
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
            velocity *= 0.3f;
        }
        transform.localScale = startScale * (1f - age / life);
    }
}

public class BloodSplat : MonoBehaviour
{
    float age;
    Vector3 startScale;

    void Awake() { startScale = transform.localScale; }

    void Update()
    {
        age += Time.deltaTime;
        if (age > 5f) { Object.Destroy(gameObject); return; }
        if (age > 3f)
        {
            float k = 1f - (age - 3f) / 2f * 0.5f;
            transform.localScale = new Vector3(startScale.x * k, 0.02f, startScale.z * k);
        }
    }
}
