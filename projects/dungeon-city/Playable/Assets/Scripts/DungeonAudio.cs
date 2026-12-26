using UnityEngine;
using System.Collections.Generic;

// Sound für Dungeon City: echte SFX aus Dateien, wo vorhanden –
// sonst der bisherige synthetisierte Sound als Fallback.
// Echte Clips liegen unter Assets/Resources/DungeonCitySFX/ (OGG):
// swing (Kenney RPG Audio: knifeSlice), shot (Kenney Sci-fi Sounds:
// laserSmall_000), hit/hitCrit (Kenney Impact Sounds: impactMetal_light_001
// / impactPlate_heavy_000), death (impactSoft_heavy_001), deathBoss
// (lowFrequency_explosion_000), levelup (Kenney Digital Audio: powerUp12),
// portal (phaserUp2), thunder (explosionCrunch_004), growl0-2 (OpenGameArt
// Zombies Sound Pack: zombie-1/-10/-16, CC0), pickGold (handleCoins),
// pickXP/pickHeal/pickItem (Kenney Interface Sounds: confirmation_001/002/003).
// Alle CC0 1.0 (kenney.nl, opengameart.org) – keine Attribution nötig.
// Fehlt eine Datei, spielt still der synthetisierte Sound (kein Fehler,
// kein Log-Spam). Die dunkle Hintergrundmusik bleibt synthetisiert
// (BuildMusic, 48-s-Loop). Call DungeonAudio.Ensure() once at startup
// (BootstrapFull does it); all Play* methods are safe to call any time
// after that.
public class DungeonAudio : MonoBehaviour
{
    const int SampleRate = 22050;
    static DungeonAudio instance;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    // Echte Clips aus Resources/DungeonCitySFX/ (ohne Dateiendung).
    // Einmal als fehlend gemerkte Namen werden nicht erneut gesucht.
    const string SfxFolder = "DungeonCitySFX/";
    static readonly Dictionary<string, AudioClip> realCache = new Dictionary<string, AudioClip>();
    static readonly System.Collections.Generic.HashSet<string> realMissing = new System.Collections.Generic.HashSet<string>();
    AudioSource sfx;
    AudioSource music;

    public static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("DungeonAudio");
        instance = go.AddComponent<DungeonAudio>();
        instance.sfx = go.AddComponent<AudioSource>();
        instance.sfx.volume = 0.55f;
        instance.music = go.AddComponent<AudioSource>();
        instance.music.loop = true;
        instance.music.volume = 0.2f;
        instance.music.clip = GetOrBuild("music", BuildMusic);
        instance.music.Play();
    }

    static void PlayClip(AudioClip clip)
    {
        if (clip == null) return;
        Ensure();
        if (instance != null && instance.sfx != null)
            instance.sfx.PlayOneShot(clip);
    }

    // Spielt einen echten Clip aus Resources/DungeonCitySFX/, wenn er da
    // ist. Gibt true zurück bei Erfolg, sonst false (dann greift der
    // synthetisierte Fallback). Resources.Load meldet fehlende Dateien
    // nicht im Log.
    static bool PlayReal(string name)
    {
        if (realMissing.Contains(name)) return false;
        if (!realCache.TryGetValue(name, out var clip) || clip == null)
        {
            clip = Resources.Load<AudioClip>(SfxFolder + name);
            if (clip == null) { realMissing.Add(name); return false; }
            realCache[name] = clip;
        }
        PlayClip(clip);
        return true;
    }

    public static void PlaySwing() { if (!PlayReal("swing")) PlayClip(GetOrBuild("swing", () => Noise(0.18f, 0.9f))); }
    public static void PlayShot() { if (!PlayReal("shot")) PlayClip(GetOrBuild("shot", () => Shot())); }
    public static void PlayHit(bool critical) { if (!PlayReal(critical ? "hitCrit" : "hit")) PlayClip(GetOrBuild(critical ? "hitCrit" : "hit", () => Hit(critical))); }
    public static void PlayDeath(bool boss) { if (!PlayReal(boss ? "deathBoss" : "death")) PlayClip(GetOrBuild(boss ? "deathBoss" : "death", () => Death(boss))); }
    public static void PlayLevelUp() { if (!PlayReal("levelup")) PlayClip(GetOrBuild("levelup", () => Arpeggio(new float[] { 523f, 659f, 784f, 1046f }, 0.13f))); }
    public static void PlayPortal() { if (!PlayReal("portal")) PlayClip(GetOrBuild("portal", () => Shimmer())); }
    public static void PlayThunder() { if (!PlayReal("thunder")) PlayClip(GetOrBuild("thunder", () => Thunder())); }
    public static void PlayGrowl()
    {
        int v = Random.Range(0, 3);
        if (!PlayReal("growl" + v)) PlayClip(GetOrBuild("growl" + v, () => Growl(v)));
    }

    public static void PlayPickup(PickupKind kind)
    {
        string real;
        switch (kind)
        {
            case PickupKind.Gold: real = "pickGold"; break;
            case PickupKind.Experience: real = "pickXP"; break;
            case PickupKind.Heal: real = "pickHeal"; break;
            default: real = "pickItem"; break;
        }
        if (PlayReal(real)) return;
        switch (kind)
        {
            case PickupKind.Gold:
                PlayClip(GetOrBuild("pickGold", () => Arpeggio(new float[] { 880f, 1318f }, 0.09f)));
                break;
            case PickupKind.Experience:
                PlayClip(GetOrBuild("pickXP", () => Sweep(660f, 990f, 0.15f)));
                break;
            case PickupKind.Heal:
                PlayClip(GetOrBuild("pickHeal", () => Arpeggio(new float[] { 523f, 784f }, 0.14f)));
                break;
            default:
                PlayClip(GetOrBuild("pickItem", () => Arpeggio(new float[] { 1046f, 1318f, 1568f }, 0.09f)));
                break;
        }
    }

    static AudioClip GetOrBuild(string key, System.Func<float[]> build)
    {
        if (cache.TryGetValue(key, out var clip) && clip != null) return clip;
        float[] data = build();
        clip = AudioClip.Create("DungeonCity_" + key, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        cache[key] = clip;
        return clip;
    }

    // White noise with a whoosh envelope (fast attack, decay).
    static float[] Noise(float duration, float volume)
    {
        int n = Mathf.RoundToInt(duration * SampleRate);
        var data = new float[n];
        var rng = new System.Random(12345);
        float smooth = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float white = (float)rng.NextDouble() * 2f - 1f;
            smooth += 0.25f * (white - smooth); // cheap lowpass
            float env = Mathf.Sin(Mathf.PI * t);
            data[i] = smooth * env * volume;
        }
        return data;
    }

    // Sine with a falling pitch + decay (impact).
    static float[] Thunder()
    {
        // Thunder rumble: 3 s of smoothed noise with a slow decay,
        // plus a low 50 Hz sine underneath.
        int n = Mathf.RoundToInt(3f * SampleRate);
        float[] data = new float[n];
        float smooth = 0f;
        System.Random rng = new System.Random(1234);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float white = (float)rng.NextDouble() * 2f - 1f;
            smooth += (white - smooth) * 0.08f; // low-pass: rumble, no hiss
            float env = Mathf.Exp(-t * 1.1f) * (t < 0.05f ? t / 0.05f : 1f);
            data[i] = (smooth * 0.9f + Mathf.Sin(t * Mathf.PI * 2f * 50f) * 0.25f) * env * 0.8f;
        }
        return data;
    }

    static float[] Hit(bool critical)
    {
        int n = Mathf.RoundToInt(0.14f * SampleRate);
        var data = new float[n];
        float f0 = critical ? 260f : 180f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float f = f0 + (90f - f0) * (i / (float)n);
            float env = Mathf.Exp(-t * 28f);
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.9f;
        }
        return data;
    }

    static float[] Death(bool boss)
    {
        float dur = boss ? 0.8f : 0.5f;
        int n = Mathf.RoundToInt(dur * SampleRate);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float f = 300f + (55f - 300f) * (i / (float)n);
            float env = Mathf.Exp(-t * (boss ? 4f : 6f));
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.8f;
        }
        return data;
    }

    static float[] Shot()
    {
        int n = Mathf.RoundToInt(0.15f * SampleRate);
        var data = new float[n];
        var rng = new System.Random(777);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 45f);
            float noise = (float)rng.NextDouble() * 2f - 1f;
            float blip = Mathf.Sin(2f * Mathf.PI * 800f * t);
            data[i] = (noise * 0.7f + blip * 0.4f) * env;
        }
        return data;
    }

    // Short sine notes in a row (chime / arpeggio).
    static float[] Arpeggio(float[] freqs, float noteDur)
    {
        int per = Mathf.RoundToInt(noteDur * SampleRate);
        var data = new float[per * freqs.Length];
        for (int k = 0; k < freqs.Length; k++)
        {
            for (int i = 0; i < per; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 12f);
                data[k * per + i] = Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * env * 0.6f;
            }
        }
        return data;
    }

    static float[] Sweep(float f0, float f1, float duration)
    {
        int n = Mathf.RoundToInt(duration * SampleRate);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float f = f0 + (f1 - f0) * (i / (float)n);
            float env = Mathf.Sin(Mathf.PI * i / n);
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.6f;
        }
        return data;
    }

    static float[] Shimmer()
    {
        int n = Mathf.RoundToInt(0.5f * SampleRate);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float tremolo = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 9f * t);
            float env = Mathf.Exp(-t * 5f);
            data[i] = Mathf.Sin(2f * Mathf.PI * 1180f * t) * tremolo * env * 0.5f;
        }
        return data;
    }

    // 32 s seamless Returnal-style loop (Bobby Krlic / Haxan Cloak mood):
    // low detuned C drone with dissonant minor 2nd (Db) and tritone (Gb),
    // a slow 32 s swell, a heartbeat sub pulse every 4 s, sparse echoing
    // plucks (one per 8 s) and a dissonant string-like swell at 16 s.
    // Every LFO completes whole cycles in 32 s, so the loop is seamless.
    static float[] BuildMusic()
    {
        // Dark and nasty: 48 s loop. Deep A1 drone + tritone Eb2 + sub
        // bass, cold wind, a slow heavy heartbeat, sparse dark bells
        // (minor 2nd + tritone) and a dissonant cluster swell.
        const float dur = 48f;
        int n = Mathf.RoundToInt(dur * SampleRate);
        var data = new float[n];
        float[] drone = { 55f, 55f * 1.007f, 77.78f, 82.41f, 27.5f };
        float[] droneAmp = { 0.55f, 0.32f, 0.24f, 0.12f, 0.4f };
        float[] bellNotes = { 440f, 466.16f, 622.25f, 415.3f };
        System.Random rng = new System.Random(777);
        float wind = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            // One slow swell per loop + slow tremolo.
            float swell = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / 48f - Mathf.PI * 0.5f);
            float tremolo = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.09f * t);
            float s = 0f;
            for (int k = 0; k < drone.Length; k++)
                s += droneAmp[k] * Mathf.Sin(2f * Mathf.PI * drone[k] * t);
            s *= swell * tremolo * 0.55f;
            // Cold wind: smoothed noise, very quiet.
            wind += (((float)rng.NextDouble() * 2f - 1f) - wind) * 0.02f;
            s += wind * 0.05f * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * t / 17f));
            // Heartbeat: two deep thumps every 5 s.
            float beatPhase = t % 5f;
            if (beatPhase < 0.4f)
                s += Mathf.Sin(2f * Mathf.PI * 48f * t) * Mathf.Exp(-beatPhase * 12f) * 0.55f;
            else if (beatPhase >= 0.6f && beatPhase < 0.95f)
                s += Mathf.Sin(2f * Mathf.PI * 48f * t) * Mathf.Exp(-(beatPhase - 0.6f) * 12f) * 0.35f;
            // Dark bell: one note per 12 s slot, long decay + echo.
            int slot = (int)(t / 12f) % bellNotes.Length;
            float slotT = t - Mathf.Floor(t / 12f) * 12f;
            float bellEnv = Mathf.Exp(-slotT * 0.7f);
            s += Mathf.Sin(2f * Mathf.PI * bellNotes[slot] * t) * bellEnv * 0.1f;
            float echoT = slotT - 0.6f;
            if (echoT > 0f)
                s += Mathf.Sin(2f * Mathf.PI * bellNotes[slot] * t) * Mathf.Exp(-echoT * 0.7f) * 0.045f;
            // Dissonant cluster swell around 24 s: A1 + Bb1 + Eb2, 12 s long.
            float swellPhase = (t - 18f) / 12f;
            if (swellPhase > 0f && swellPhase < 1f)
            {
                float env = Mathf.Sin(Mathf.PI * swellPhase);
                env *= env;
                s += (Mathf.Sin(2f * Mathf.PI * 55f * t)
                    + Mathf.Sin(2f * Mathf.PI * 58.27f * t) * 0.9f
                    + Mathf.Sin(2f * Mathf.PI * 77.78f * t) * 0.7f) * env * 0.12f;
            }
            // High eerie shimmer, barely audible, fading in and out.
            float shimmerEnv = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 24f);
            s += (Mathf.Sin(2f * Mathf.PI * 1760f * t) + Mathf.Sin(2f * Mathf.PI * 1864f * t))
                * shimmerEnv * 0.012f;
            data[i] = s;
        }
        return data;
    }

    // Enemy growl: low falling saw-ish rumble with tremolo + noise.
    // 3 variants so it does not sound the same every time.
    static float[] Growl(int variant)
    {
        float baseFreq = 60f + variant * 15f;
        int n = Mathf.RoundToInt(0.9f * SampleRate);
        float[] data = new float[n];
        System.Random rng = new System.Random(900 + variant);
        float noise = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float f = baseFreq * (1f - 0.35f * t / 0.9f);
            float trem = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 9f * t);
            float env = Mathf.Exp(-t * 2.2f) * (t < 0.08f ? t / 0.08f : 1f);
            noise += (((float)rng.NextDouble() * 2f - 1f) - noise) * 0.15f;
            float s = Mathf.Sin(2f * Mathf.PI * f * t) * 0.6f
                + Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) * 0.35f
                + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.2f
                + noise * 0.5f;
            data[i] = s * trem * env * 0.7f;
        }
        return data;
    }
}
