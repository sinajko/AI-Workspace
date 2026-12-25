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

    // 16 s seamless dark ambient loop: A-minor drone (55/110/164.8/130.8 Hz)
    // with a slow 4-cycle tremolo, a soft pulse every 4 s and a slow
    // 8-note pluck pattern (2 s per note, envelope ends inside its slot).
    static float[] BuildMusic()
    {
        const float dur = 16f;
        int n = Mathf.RoundToInt(dur * SampleRate);
        var data = new float[n];
        float[] drone = { 55f, 110f, 164.81f, 130.81f };
        float[] droneAmp = { 0.5f, 0.3f, 0.16f, 0.14f };
        float[] pluckNotes = { 220f, 261.63f, 329.63f, 196f, 220f, 329.63f, 261.63f, 164.81f };
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            // 4 tremolo cycles in 16 s -> seamless.
            float tremolo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
            float s = 0f;
            for (int k = 0; k < drone.Length; k++)
                s += droneAmp[k] * Mathf.Sin(2f * Mathf.PI * drone[k] * t);
            s *= tremolo * 0.5f;
            // Soft pulse every 4 s (4 pulses, seamless).
            float pulsePhase = (t % 4f);
            if (pulsePhase < 0.4f)
                s += Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-pulsePhase * 9f) * 0.35f;
            // Pluck: one note per 2 s slot.
            int slot = (int)(t / 2f) % pluckNotes.Length;
            float slotT = t - Mathf.Floor(t / 2f) * 2f;
            float pluckEnv = Mathf.Exp(-slotT * 2.2f);
            s += Mathf.Sin(2f * Mathf.PI * pluckNotes[slot] * t) * pluckEnv * 0.12f;
            data[i] = s;
        }
        return data;
    }
}
