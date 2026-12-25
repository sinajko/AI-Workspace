using UnityEngine;
using System.Collections.Generic;

// Procedural sound for Dungeon City: no audio files needed, everything is
// synthesized in code (sine/noise envelopes) - sword whoosh, hit, death,
// gun, pickup chimes, level-up, portal, plus a dark ambient music loop
// (Returnal/Stray mood: low drone in A minor with a slow pulse).
// Call DungeonAudio.Ensure() once at startup (BootstrapFull does it);
// all Play* methods are safe to call any time after that.
public class DungeonAudio : MonoBehaviour
{
    const int SampleRate = 22050;
    static DungeonAudio instance;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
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

    public static void PlaySwing() { PlayClip(GetOrBuild("swing", () => Noise(0.18f, 0.9f))); }
    public static void PlayShot() { PlayClip(GetOrBuild("shot", () => Shot())); }
    public static void PlayHit(bool critical) { PlayClip(GetOrBuild(critical ? "hitCrit" : "hit", () => Hit(critical))); }
    public static void PlayDeath(bool boss) { PlayClip(GetOrBuild(boss ? "deathBoss" : "death", () => Death(boss))); }
    public static void PlayLevelUp() { PlayClip(GetOrBuild("levelup", () => Arpeggio(new float[] { 523f, 659f, 784f, 1046f }, 0.13f))); }
    public static void PlayPortal() { PlayClip(GetOrBuild("portal", () => Shimmer())); }
    public static void PlayThunder() { PlayClip(GetOrBuild("thunder", () => Thunder())); }

    public static void PlayPickup(PickupKind kind)
    {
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
        const float dur = 32f;
        int n = Mathf.RoundToInt(dur * SampleRate);
        var data = new float[n];
        // Drone: C2 + detuned C2 (slow beating) + C3 + Db3 + Gb2.
        float[] drone = { 65.41f, 65.41f * 1.006f, 130.81f, 138.59f, 92.5f };
        float[] droneAmp = { 0.5f, 0.3f, 0.2f, 0.1f, 0.07f };
        float[] pluckNotes = { 523.25f, 622.25f, 739.99f, 466.16f };
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            // One slow swell per loop + 4 tremolo cycles.
            float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 32f - Mathf.PI * 0.5f);
            float tremolo = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.125f * t);
            float s = 0f;
            for (int k = 0; k < drone.Length; k++)
                s += droneAmp[k] * Mathf.Sin(2f * Mathf.PI * drone[k] * t);
            s *= swell * tremolo * 0.55f;
            // Heartbeat: two low thumps (lub-dub) every 4 s.
            float beatPhase = t % 4f;
            if (beatPhase < 0.35f)
                s += Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-beatPhase * 14f) * 0.5f;
            else if (beatPhase >= 0.5f && beatPhase < 0.8f)
                s += Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-(beatPhase - 0.5f) * 14f) * 0.32f;
            // Sparse pluck: one note per 8 s slot, long decay + echo.
            int slot = (int)(t / 8f) % pluckNotes.Length;
            float slotT = t - Mathf.Floor(t / 8f) * 8f;
            float pluckEnv = Mathf.Exp(-slotT * 0.9f);
            s += Mathf.Sin(2f * Mathf.PI * pluckNotes[slot] * t) * pluckEnv * 0.11f;
            // Echo repeat 0.45 s later, half as loud.
            float echoT = slotT - 0.45f;
            if (echoT > 0f)
                s += Mathf.Sin(2f * Mathf.PI * pluckNotes[slot] * t) * Mathf.Exp(-echoT * 0.9f) * 0.05f;
            // Dissonant swell around 16 s: C + Db + Gb cluster, 8 s long.
            float swellPhase = (t - 12f) / 8f;
            if (swellPhase > 0f && swellPhase < 1f)
            {
                float env = Mathf.Sin(Mathf.PI * swellPhase);
                env *= env;
                s += (Mathf.Sin(2f * Mathf.PI * 65.41f * t)
                    + Mathf.Sin(2f * Mathf.PI * 138.59f * t) * 0.8f
                    + Mathf.Sin(2f * Mathf.PI * 92.5f * t) * 0.6f) * env * 0.09f;
            }
            data[i] = s;
        }
        return data;
    }
}
