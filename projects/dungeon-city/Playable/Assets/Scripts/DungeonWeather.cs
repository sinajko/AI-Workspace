using UnityEngine;

// Rain + thunderstorm, built entirely in code, no assets: rain streaks
// as a particle system that follows the player. Every 12-25 seconds a
// fractal electric arc (DungeonElectricArc: jagged main bolt with
// branches, additive glow, flicker, impact flash + sparks) strikes the
// ground near the player; thunder follows a beat later, scaled by the
// strike distance, plus a scorch mark where it hit.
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
    float pendingThunderAt = -1f;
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
        // Regen auch hören (Janis, 26.12.): leiser Ambient-Loop.
        DungeonAudio.StartRainLoop();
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
        // URP zuerst: „Particles/Standard Unlit" ist Built-in und
        // rendert in URP pink (Janis, 26.12.: lilane Sachen).
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        var mat = new Material(shader);
        mat.mainTexture = tex;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        // Transparent schalten (URP Particles/Unlit), sonst sind die
        // Regenstriche deckende Balken statt durchscheinender Tropfen.
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f); // Alpha
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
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
        // Donner kurz nach dem sichtbaren Einschlag, nicht exakt
        // gleichzeitig: naeher = schneller, weiter = spaeter.
        if (pendingThunderAt > 0f && Time.time >= pendingThunderAt)
        {
            pendingThunderAt = -1f;
            DungeonAudio.PlayThunder();
        }
        if (flash > 0f)
        {
            flash = Mathf.Max(0f, flash - Time.deltaTime * 4f);
            if (sun != null) sun.intensity = baseSunIntensity + flash * 2.2f;
        }
    }

    void Strike()
    {
        if (player == null) return;
        flash = 1f;

        Vector3 ground = StrikeGroundPoint();
        Vector3 top = ground + new Vector3(
            Random.Range(-1.5f, 1.5f), 18f, Random.Range(-1.5f, 1.5f));
        DungeonElectricArc.SpawnLightning(top, ground);
        SpawnScorch(ground);

        float distance = Vector3.Distance(
            new Vector3(player.position.x, 0f, player.position.z), ground);
        pendingThunderAt = Time.time + Mathf.Clamp(distance * 0.018f, 0.09f, 0.28f);
    }

    // Einschlagpunkt 6-15 m vom Spieler, aber immer im Level
    // (x=-1..115, z=1..55) und auf dem Boden (y=0.05) – der
    // Spieler-Root steht bei y=1, der alte Blitz endete deshalb
    // einen Meter über dem Boden.
    Vector3 StrikeGroundPoint()
    {
        Vector3 origin = new Vector3(player.position.x, 0f, player.position.z);
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 off = Random.insideUnitCircle.normalized * Random.Range(6f, 15f);
            Vector3 candidate = origin + new Vector3(off.x, 0f, off.y);
            if (candidate.x >= -1f && candidate.x <= 115f &&
                candidate.z >= 1f && candidate.z <= 55f)
                return new Vector3(candidate.x, 0.05f, candidate.z);
        }
        Vector3 fallback = origin + new Vector3(8f, 0f, 0f);
        return new Vector3(
            Mathf.Clamp(fallback.x, -1f, 115f), 0.05f,
            Mathf.Clamp(fallback.z, 1f, 55f));
    }

    void SpawnScorch(Vector3 ground)
    {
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
        GUI.color = new Color(0.9f, 0.95f, 1f, flash * 0.18f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
