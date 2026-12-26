using UnityEngine;

// Real lights for the dungeon (dark Returnal/Diablo mood, NOT festive):
// flickering orange torch lights, a cyan glow at the portal and a purple
// glow in the boss arena. Only a handful of real-time point lights, so
// the URP forward renderer stays fast.
public static class DungeonLights
{
    public static Light AddGlowLight(Transform parent, Vector3 pos, Color color, float range, float intensity)
    {
        var go = new GameObject("GlowLight");
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        return light;
    }

    public static Light AddFlickerLight(Transform parent, Vector3 pos, Color color, float range, float intensity)
    {
        var light = AddGlowLight(parent, pos, color, range, intensity);
        var flicker = light.gameObject.AddComponent<LightFlicker>();
        flicker.baseIntensity = intensity;
        return light;
    }

    // Warm light shining down from above (skylight / ceiling lamp).
    // name lets each hall keep its own overhead spot (west warm,
    // east cold) without stacking duplicates on rebuild.
    public static Light AddSpotLight(Vector3 pos, Color color, float range, float intensity, float angle, string name = "OverheadLight")
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var light = go.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.spotAngle = angle;
        // Definierter Lichtpool mit weichem Rand statt vollem
        // Verlauf über den ganzen Kegel (Licht-Pass 26.12.).
        light.innerSpotAngle = angle * 0.55f;
        light.shadows = LightShadows.None;
        return light;
    }
}

// Uneven candle/torch flicker: slow breathing plus fast random jitter.
public class LightFlicker : MonoBehaviour
{
    public float baseIntensity = 1.6f;
    // Named pointLight (not "light") so it does not hide Component.light.
    private Light pointLight;
    private float seed;

    void Start()
    {
        pointLight = GetComponent<Light>();
        seed = Random.Range(0f, 100f);
    }

    void Update()
    {
        if (pointLight == null) return;
        float t = Time.time * 7f + seed;
        float flicker = Mathf.Sin(t) * 0.12f + Mathf.Sin(t * 2.7f) * 0.08f + Random.Range(-0.05f, 0.05f);
        pointLight.intensity = baseIntensity * (1f + flicker);
    }
}
