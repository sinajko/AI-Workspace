using UnityEngine;

// ============================================================
// DungeonPolish – Visual-Polish-Pass (Janis, 26.12. 20:20:
// "überarbeite alles das alles geil aussieht").
//
// Himmel: Janis' hochgeladene Skybox (Assets/Skybox, Sunset)
// wird im Editor verwendet und dunkel getönt; im Player-Build
// (ohne Pack) prozeduraler Nachthimmel Indigo -> Magenta-
// Horizont. Dazu Mond mit Halo, Sternen-Kuppel und schwebende
// Sporen/Staub um den Spieler (Returnal-Atmosphäre).
// Alles ohne neue Lichter, gepoolt/gedeckelt, mobile-ready.
// ============================================================
public class DungeonPolish : MonoBehaviour
{
    static DungeonPolish instance;
    Transform followTarget;
    Transform skyGroup;
    ParticleSystem dust;

    public static void Ensure(Transform player)
    {
        if (instance != null) { instance.followTarget = player; return; }
        var go = new GameObject("DungeonPolish");
        instance = go.AddComponent<DungeonPolish>();
        instance.followTarget = player;
        instance.BuildSky();
        instance.BuildDust();
    }

    void BuildSky()
    {
        try
        {
            Material sky = null;
#if UNITY_EDITOR
            // Janis' Skybox-Upload (20:12 Uhr): Sunset-Cubemap,
            // dunkel getönt, damit die Nachtstadt Nacht bleibt.
            var pack = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Skybox/Materials/Skybox_Sunset.mat");
            if (pack != null)
            {
                sky = new Material(pack);
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", BiomeMoodZone.FogEnabled ? 0.32f : 0.29f);
                if (sky.HasProperty("_Tint")) sky.SetColor("_Tint", new Color(0.38f, 0.44f, 0.52f));
                if (sky.HasProperty("_Rotation")) sky.SetFloat("_Rotation", 140f);
            }
#endif
            if (sky == null)
            {
                Shader sh = Shader.Find("Skybox/Procedural");
                if (sh != null)
                {
                    sky = new Material(sh);
                    sky.SetColor("_SkyTint", new Color(0.045f, 0.065f, 0.095f));
                    sky.SetColor("_GroundColor", new Color(0.025f, 0.032f, 0.040f));
                    sky.SetFloat("_Exposure", BiomeMoodZone.FogEnabled ? 0.55f : 0.50f);
                    sky.SetFloat("_AtmosphereThickness", 1.35f);
                    sky.SetFloat("_SunSize", 0.035f);
                    sky.SetFloat("_SunSizeConvergence", 6f);
                }
            }
            if (sky != null)
            {
                RenderSettings.skybox = sky;
                Camera cam = Camera.main;
                if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Dungeon City: Himmel übersprungen: " + e.Message);
        }

        // Mond + Halo + Sterne als Gruppe, folgt der Kamera in XZ.
        skyGroup = new GameObject("SkyGroup").transform;
        skyGroup.SetParent(transform, false);
        Color moonCol = new Color(0.72f, 0.84f, 0.80f);
        var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        moon.name = "Moon";
        moon.transform.SetParent(skyGroup, false);
        moon.transform.localPosition = new Vector3(-150f, 165f, 260f);
        moon.transform.localScale = Vector3.one * 26f;
        Object.Destroy(moon.GetComponent<Collider>());
        Material moonMat = ShotFX.GlowMaterial(moonCol, 1.35f, 1f);
        if (moonMat != null) moon.GetComponent<Renderer>().material = moonMat;
        moon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        halo.name = "MoonHalo";
        halo.transform.SetParent(skyGroup, false);
        halo.transform.localPosition = moon.transform.localPosition;
        halo.transform.localScale = Vector3.one * 52f;
        Object.Destroy(halo.GetComponent<Collider>());
        Material haloMat = ShotFX.GlowMaterial(new Color(0.22f, 0.48f, 0.50f), 0.55f, 0.16f);
        if (haloMat != null) halo.GetComponent<Renderer>().material = haloMat;
        halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Sterne: ein Partikelsystem, statische Punkte in der Kuppel.
        try
        {
            var starGo = new GameObject("Stars");
            starGo.transform.SetParent(skyGroup, false);
            var ps = starGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1000f;
            main.startSpeed = 0f;
            main.startSize = 1.6f;
            main.maxParticles = 420;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.70f, 0.84f, 0.82f, 0.9f),
                new Color(0.85f, 0.88f, 0.78f, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 420) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 380f;
            shape.radiusThickness = 0.05f;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Material mat = ShotFX.GlowMaterial(Color.white, 1.5f, 0.9f);
            if (mat != null) renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }
        catch { }
    }

    // Schwebende Sporen/Staub um den Spieler (Returnal-Luft).
    void BuildDust()
    {
        try
        {
            var go = new GameObject("AmbientDust");
            go.transform.SetParent(transform, false);
            dust = go.AddComponent<ParticleSystem>();
            var main = dust.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0.22f;
            main.startSize = 0.045f;
            main.maxParticles = 220;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.08f, 0.40f, 0.44f, 0.35f),
                new Color(0.16f, 0.52f, 0.36f, 0.45f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = dust.emission;
            emission.rateOverTime = 26f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 7f, 34f);
            var velocity = dust.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.16f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            Material mat = ShotFX.GlowMaterial(Color.white, 1.4f, 0.7f);
            if (mat != null) renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dust.Play();
        }
        catch { }
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (skyGroup != null && cam != null)
        {
            Vector3 p = cam.transform.position;
            skyGroup.position = new Vector3(p.x, 0f, p.z);
        }
        if (dust != null && followTarget != null)
        {
            Vector3 p = followTarget.position;
            dust.transform.position = new Vector3(p.x, 2.2f, p.z);
        }
    }
}
