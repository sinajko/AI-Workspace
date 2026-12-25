using UnityEngine;

// Rain + thunderstorm, built entirely in code, no assets: rain streaks
// as a particle system that follows the player, lightning flashes with
// a synthesized thunder rumble every 12-25 seconds.
public class DungeonWeather : MonoBehaviour
{
    public static void Ensure()
    {
        if (FindObjectOfType<DungeonWeather>() != null) return;
        var go = new GameObject("DungeonWeather");
        go.AddComponent<DungeonWeather>();
    }

    ParticleSystem rain;
    Transform player;
    Light sun;
    float baseSunIntensity = 1f;
    float nextStrike;
    float flash; // 0..1, decays fast; drawn as a white overlay

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        var sunGo = GameObject.Find("Sun");
        if (sunGo != null)
        {
            sun = sunGo.GetComponent<Light>();
            if (sun != null) baseSunIntensity = sun.intensity;
        }
        BuildRain();
        nextStrike = Time.time + Random.Range(8f, 15f);
    }

    void BuildRain()
    {
        rain = gameObject.AddComponent<ParticleSystem>();
        // A fresh ParticleSystem starts playing immediately, and Unity
        // refuses to change duration while it plays - stop it first.
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = rain.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = 0.7f;
        main.startSpeed = 22f;
        main.startSize = 0.09f;
        main.startColor = new Color(0.7f, 0.8f, 1f, 0.55f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1200;
        var emission = rain.emission;
        emission.rateOverTime = 700f;
        var shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(34f, 1f, 34f);
        var renderer = rain.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 0.05f;
        renderer.material = RainMaterial();
        rain.Play();
    }

    // Thin vertical streak texture, generated in code.
    static Material RainMaterial()
    {
        Texture2D tex = new Texture2D(8, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 8; x++)
            {
                float edge = 1f - Mathf.Abs(x - 3.5f) / 3.5f;
                float vert = Mathf.Sin((float)y / 31f * Mathf.PI);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, edge * vert));
            }
        tex.Apply();
        Shader shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        var mat = new Material(shader);
        mat.mainTexture = tex;
        return mat;
    }

    void Update()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        // The rain cloud follows the player, so it rains wherever he is.
        if (player != null) transform.position = player.position + Vector3.up * 12f;
        if (Time.time >= nextStrike)
        {
            nextStrike = Time.time + Random.Range(12f, 25f);
            Strike();
        }
        if (flash > 0f)
        {
            flash = Mathf.Max(0f, flash - Time.deltaTime * 4f);
            if (sun != null) sun.intensity = baseSunIntensity + flash * 2.5f;
        }
    }

    void Strike()
    {
        flash = 1f;
        SpawnBolt();
        DungeonAudio.PlayThunder();
    }

    // A visible lightning bolt that strikes the ground 6-15 m from the
    // player: jagged segments from the sky + a scorch mark where it hit.
    void SpawnBolt()
    {
        if (player == null) return;
        Vector2 off = Random.insideUnitCircle.normalized * Random.Range(6f, 15f);
        Vector3 ground = player.position + new Vector3(off.x, 0f, off.y);
        Vector3 top = ground + Vector3.up * 18f;
        var bolt = new GameObject("LightningBolt");
        Vector3 prev = top;
        int segments = 7;
        for (int i = 1; i <= segments; i++)
        {
            float f = (float)i / segments;
            Vector3 p = Vector3.Lerp(top, ground, f);
            if (i < segments)
            {
                p.x += Random.Range(-1.2f, 1.2f);
                p.z += Random.Range(-1.2f, 1.2f);
            }
            Vector3 mid = (prev + p) * 0.5f;
            float len = Vector3.Distance(prev, p);
            var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seg.transform.SetParent(bolt.transform, false);
            seg.transform.position = mid;
            seg.transform.localScale = new Vector3(0.1f, len, 0.1f);
            seg.transform.rotation = Quaternion.FromToRotation(Vector3.up, (p - prev).normalized);
            seg.GetComponent<Renderer>().material = DungeonCityVisuals.CreateMaterial(new Color(0.85f, 0.95f, 1f), true);
            Object.Destroy(seg.GetComponent<Collider>());
            prev = p;
        }
        Object.Destroy(bolt, 0.22f);
        var scorch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        scorch.name = "LightningScorch";
        scorch.transform.position = ground + Vector3.up * 0.03f;
        scorch.transform.localScale = new Vector3(1.6f, 0.04f, 1.6f);
        scorch.GetComponent<Renderer>().material = DungeonCityVisuals.CreateMaterial(new Color(0.01f, 0.01f, 0.01f));
        Object.Destroy(scorch.GetComponent<Collider>());
        Object.Destroy(scorch, 6f);
    }

    void OnGUI()
    {
        if (flash <= 0f) return;
        GUI.color = new Color(0.9f, 0.95f, 1f, flash * 0.25f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
