using System.Collections.Generic;
using UnityEngine;

// Blut (Janis, 26.12.: "Und das Blut soll auch aussehen wie
// Blut"). Vorher: 14 helle Kugeln + perfekter Kreis am Boden,
// bei jedem Treffer 15 neue GameObjects. Jetzt: dunkelrote,
// laengliche Spritzer in Trefferrichtung (gepoolt, gedeckelt),
// unregelmaessige Lachen aus mehreren ueberlappenden Flecken,
// die langsam verblassen (gedeckelt, aelteste werden
// wiederverwendet). Krit/Tod = mehr. Kein Collider, kein Licht.
public static class BloodHit
{
    const int MaxDrops = 260;
    const int MaxPools = 56;
    static readonly List<BloodDrop> drops = new List<BloodDrop>();
    static readonly List<BloodPool> pools = new List<BloodPool>();
    static int dropCursor;
    static int poolCursor;
    static Material dropMat;

    static Material DropMaterial()
    {
        if (dropMat != null) return dropMat;
        dropMat = DungeonCityVisuals.CreateMaterial(new Color(0.30f, 0.012f, 0.018f));
        if (dropMat != null)
        {
            if (dropMat.HasProperty("_Smoothness")) dropMat.SetFloat("_Smoothness", 0.72f);
            if (dropMat.HasProperty("_Metallic")) dropMat.SetFloat("_Metallic", 0.05f);
        }
        return dropMat;
    }

    public static void Spawn(Vector3 pos)
    {
        Spawn(pos, Vector3.zero, false, false);
    }

    public static void Spawn(Vector3 pos, Vector3 hitDirection, bool critical, bool died)
    {
        Material mat = DropMaterial();
        if (mat == null) return;
        float groundY = DungeonGrounding.GroundY(pos, pos.y - 1f, pos.y - 1f);
        Vector3 dir = hitDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
        {
            float a = Random.value * Mathf.PI * 2f;
            dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }
        dir.Normalize();
        int count = died ? 46 : critical ? 30 : 17;
        for (int i = 0; i < count; i++)
        {
            BloodDrop drop = GetDrop(mat);
            if (drop == null) break;
            // Kegel in Trefferrichtung + etwas Rueckspritzer.
            float spread = Random.Range(-0.85f, 0.85f);
            Vector3 spray = Quaternion.Euler(0f, spread * 57.3f, 0f) * dir;
            if (Random.value < 0.18f) spray = -spray * 0.55f;
            float speed = Random.Range(1.6f, died ? 6.2f : critical ? 5.2f : 4.1f);
            Vector3 velocity = spray * speed + Vector3.up * Random.Range(0.7f, 2.7f);
            float size = Random.Range(0.035f, died ? 0.105f : 0.085f);
            drop.Launch(pos + Random.insideUnitSphere * 0.16f, velocity,
                Random.Range(0.38f, 0.78f), groundY + 0.035f, size);
        }
        SpawnPool(new Vector3(pos.x, groundY, pos.z), dir, critical, died);
        if (died)
            SpawnPool(new Vector3(pos.x, groundY, pos.z) + dir * 0.55f, dir, true, true);
    }

    static BloodDrop GetDrop(Material mat)
    {
        drops.RemoveAll(d => d == null);
        foreach (BloodDrop d in drops)
            if (!d.gameObject.activeSelf) return d;
        if (drops.Count < MaxDrops)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BloodDrop";
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            BloodDrop drop = go.AddComponent<BloodDrop>();
            drops.Add(drop);
            return drop;
        }
        BloodDrop oldest = drops[dropCursor % drops.Count];
        dropCursor++;
        return oldest;
    }

    static void SpawnPool(Vector3 groundPos, Vector3 dir, bool critical, bool died)
    {
        pools.RemoveAll(p => p == null);
        BloodPool pool = null;
        foreach (BloodPool p in pools)
            if (!p.gameObject.activeSelf) { pool = p; break; }
        if (pool == null && pools.Count < MaxPools)
        {
            var go = new GameObject("BloodPool");
            pool = go.AddComponent<BloodPool>();
            pool.Build();
            pools.Add(pool);
        }
        if (pool == null)
        {
            pool = pools[poolCursor % pools.Count];
            poolCursor++;
        }
        float radius = died ? Random.Range(0.95f, 1.35f)
            : critical ? Random.Range(0.72f, 1.0f)
            : Random.Range(0.48f, 0.78f);
        pool.Show(groundPos + dir * Random.Range(0.1f, 0.45f), radius,
            died ? 14f : critical ? 10f : 7.5f);
    }
}

public class BloodDrop : MonoBehaviour
{
    Vector3 velocity;
    float life;
    float age;
    float groundY;
    float size;

    public void Launch(Vector3 pos, Vector3 vel, float duration, float floorY, float dropSize)
    {
        gameObject.SetActive(true);
        transform.position = pos;
        velocity = vel;
        life = duration;
        age = 0f;
        groundY = floorY;
        size = dropSize;
        Orient();
    }

    void Orient()
    {
        if (velocity.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
        float stretch = 1f + Mathf.Clamp01(velocity.magnitude / 6f) * 2.2f;
        transform.localScale = new Vector3(size, size * 0.72f, size * stretch);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { gameObject.SetActive(false); return; }
        velocity.y -= 13.5f * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        if (transform.position.y <= groundY)
        {
            // Aufprall: flach werden und kurz liegen bleiben,
            // statt als Kugel weiterzurollen.
            Vector3 p = transform.position;
            p.y = groundY;
            transform.position = p;
            velocity = Vector3.zero;
            transform.rotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
            transform.localScale = new Vector3(size * 2.4f, size * 0.22f, size * 1.7f);
            life = Mathf.Min(life, age + 0.22f);
        }
        else Orient();
    }
}

// Unregelmaessige Lache: mehrere dunkle, glanzige Ellipsen,
// leicht versetzt/rotiert, Alpha-Fade am Ende. Eigenes
// Material pro Pool-Lache, damit das Faden unabhaengig ist.
public class BloodPool : MonoBehaviour
{
    Material mat;
    float age;
    float life;
    Vector3 baseScale = Vector3.one;

    public void Build()
    {
        mat = DungeonCityVisuals.CreateMaterial(new Color(0.24f, 0.008f, 0.014f, 0.88f));
        if (mat != null)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend"))
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend"))
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.82f);
            mat.renderQueue = 3050;
        }
        var rng = new System.Random(GetInstanceID());
        for (int i = 0; i < 6; i++)
        {
            var blob = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            blob.name = "BloodBlob";
            Object.Destroy(blob.GetComponent<Collider>());
            blob.transform.SetParent(transform, false);
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float d = i == 0 ? 0f : 0.28f + (float)rng.NextDouble() * 0.42f;
            blob.transform.localPosition = new Vector3(
                Mathf.Cos(a) * d, 0.012f + i * 0.0015f, Mathf.Sin(a) * d);
            float r = i == 0 ? 1.15f : 0.45f + (float)rng.NextDouble() * 0.55f;
            blob.transform.localScale = new Vector3(r, 0.018f, r * (0.62f + (float)rng.NextDouble() * 0.5f));
            blob.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            Renderer renderer = blob.GetComponent<Renderer>();
            if (mat != null) renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        gameObject.SetActive(false);
    }

    public void Show(Vector3 groundPos, float radius, float duration)
    {
        gameObject.SetActive(true);
        transform.position = groundPos + Vector3.up * 0.035f;
        transform.rotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
        baseScale = new Vector3(radius, 1f, radius);
        transform.localScale = baseScale * 0.55f;
        age = 0f;
        life = duration;
        SetAlpha(0.88f);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { gameObject.SetActive(false); return; }
        // Erst ausbreiten, dann langsam verblassen.
        float grow = Mathf.Clamp01(age / 0.55f);
        transform.localScale = baseScale * Mathf.Lerp(0.55f, 1f, grow);
        float fadeStart = life * 0.55f;
        if (age > fadeStart)
            SetAlpha(0.88f * (1f - (age - fadeStart) / (life - fadeStart)));
    }

    void SetAlpha(float alpha)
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
