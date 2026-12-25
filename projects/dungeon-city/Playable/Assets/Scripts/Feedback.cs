using System.Collections;
using UnityEngine;

public class FeedbackConfig : MonoBehaviour
{
    [Header("Screen Shake")]
    [Range(0f, 1f)] public float killShakeAmp = 0.25f;
    [Range(0f, 1f)] public float hitShakeAmp = 0.12f;
    [Range(0.02f, 0.5f)] public float shakeDuration = 0.12f;

    [Header("Hitstop")]
    [Range(0.01f, 1f)] public float hitstopScale = 0.5f;
    [Range(0.01f, 0.3f)] public float hitstopDuration = 0.03f;

    public static FeedbackConfig Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}

public class CameraShake2 : MonoBehaviour
{
    // The shake is an offset that SimpleFollow adds on top of the followed
    // position. It never writes the camera transform itself: the old
    // version stored the camera position at the first hit and snapped the
    // camera back to that stale spot when the shake ended, so every hit
    // yanked the camera back to the bottom-left corner.
    public static Vector3 CurrentOffset { get; private set; }

    private static CameraShake2 instance;
    private float amplitude;
    private float remainingTime;

    private void Awake()
    {
        instance = this;
    }

    private void Update()
    {
        if (remainingTime <= 0f)
        {
            CurrentOffset = Vector3.zero;
            return;
        }

        remainingTime -= Time.unscaledDeltaTime;
        Vector3 offset = Random.insideUnitSphere * amplitude;
        offset.y = 0f;
        CurrentOffset = offset;
        if (remainingTime <= 0f) CurrentOffset = Vector3.zero;
    }

    public static void Ensure()
    {
        Camera camera = Camera.main;
        if (camera == null) return;

        if (camera.GetComponent<CameraShake2>() == null)
            camera.gameObject.AddComponent<CameraShake2>();
    }

    public static void Shake(float shakeAmplitude, float duration)
    {
        Ensure();
        if (instance == null) return;

        instance.amplitude = shakeAmplitude;
        instance.remainingTime = Mathf.Max(instance.remainingTime, duration);
    }
}

/// <summary>
/// Runs hitstop on a persistent host so destroying the hit target cannot
/// interrupt the coroutine and leave Time.timeScale at the slow-motion value.
/// Overlapping hitstops share one restore point.
/// </summary>
public static class Hitstop2
{
    private static HitstopRunner runner;
    private static int activeEffects;
    private static float previousTimeScale = 1f;
    private static float activeScale = 1f;

    public static void Play(float scale, float duration)
    {
        if (duration <= 0f) return;
        EnsureRunner();
        runner.StartCoroutine(Run(scale, duration));
    }

    private static void EnsureRunner()
    {
        if (runner != null) return;

        GameObject host = new GameObject("DungeonCity_HitstopRunner");
        Object.DontDestroyOnLoad(host);
        runner = host.AddComponent<HitstopRunner>();
    }

    private static IEnumerator Run(float scale, float duration)
    {
        if (activeEffects == 0)
        {
            previousTimeScale = Time.timeScale;
            activeScale = Mathf.Clamp(scale, 0.01f, 1f);
        }
        else
        {
            activeScale = Mathf.Min(activeScale, Mathf.Clamp(scale, 0.01f, 1f));
        }

        activeEffects++;
        Time.timeScale = activeScale;

        yield return new WaitForSecondsRealtime(duration);

        activeEffects = Mathf.Max(0, activeEffects - 1);
        if (activeEffects == 0)
        {
            Time.timeScale = previousTimeScale;
            activeScale = 1f;
        }
        else
        {
            Time.timeScale = activeScale;
        }
    }

    internal static void ResetRunner(HitstopRunner value)
    {
        if (runner == value) runner = null;
        if (activeEffects > 0)
        {
            activeEffects = 0;
            activeScale = 1f;
            Time.timeScale = previousTimeScale;
        }
    }
}

public class HitstopRunner : MonoBehaviour
{
    private void OnDestroy()
    {
        Hitstop2.ResetRunner(this);
    }
}

public class FloatingText : MonoBehaviour
{
    public static void Spawn(Vector3 worldPosition, string message, Color color)
    {
        GameObject go = new GameObject("FloatingText");
        go.transform.position = worldPosition + Vector3.up * 0.3f;
        TextMesh textMesh = go.AddComponent<TextMesh>();
        textMesh.text = message;
        textMesh.color = color;
        textMesh.characterSize = 0.12f;
        textMesh.fontSize = 40;
        go.AddComponent<FTMover>();
        Object.Destroy(go, 1.2f);
    }
}

// Red screen flash when the player takes damage, so a hit is visible
// at once instead of only showing up in the HP bar.
public static class DamageFlash
{
    private static DamageFlashUI ui;

    public static void Show()
    {
        if (ui == null)
        {
            var host = new GameObject("DungeonCity_DamageFlash");
            Object.DontDestroyOnLoad(host);
            ui = host.AddComponent<DamageFlashUI>();
        }
        ui.Flash();
    }
}

public class DamageFlashUI : MonoBehaviour
{
    private float strength;

    public void Flash() { strength = 1f; }

    private void Update()
    {
        if (strength > 0f) strength = Mathf.Max(0f, strength - Time.unscaledDeltaTime * 2.5f);
    }

    private void OnGUI()
    {
        if (strength <= 0f) return;
        // Full-screen red overlay, fading out; edges darker than the
        // middle so it reads as a hit vignette, not a flat red screen.
        Color c = new Color(0.8f, 0.05f, 0.05f, strength * 0.35f);
        GUI.color = c;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}

public class FTMover : MonoBehaviour
{
    private void Update()
    {
        transform.position += Vector3.up * Time.deltaTime;
    }
}