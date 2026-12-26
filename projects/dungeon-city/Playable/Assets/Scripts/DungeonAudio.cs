using UnityEngine;
using System.Collections.Generic;

// Sound für Dungeon City: echte SFX aus Dateien, wo vorhanden –
// sonst der bisherige synthetisierte Sound als Fallback.
// Echte Clips liegen unter Assets/Resources/DungeonCitySFX/ (OGG),
// alle CC0 1.0 (kenney.nl, opengameart.org) – Quellen in
// SFX-QUELLEN.txt im selben Ordner. Fehlt eine Datei, spielt still
// der synthetisierte Sound (kein Fehler, kein Log-Spam).
//
// Janis, 26.12. (SFX-Check): Wiedergabe über einen Pool von
// AudioSources, damit jeder Sound eigene Lautstärke + leichte
// Pitch-Variation bekommt (kein Maschinengewehr-Effekt bei
// Treffern/Schritten). Neue Sounds: Schritte, Dash, AOE, Beam,
// Spieler-Treffer, Wiederbelebung, UI-Klick, Boss-Gebrüll,
// Wellen-Start, Sprung/Landung, Regen-Ambient-Loop. Musik bleibt
// der dunkle 48-s-Synth-Loop, jetzt ohne Klick an der Loop-Naht.
// Call DungeonAudio.Ensure() once at startup (BootstrapFull does
// it); all Play* methods are safe to call any time after that.
public class DungeonAudio : MonoBehaviour
{
    const int SampleRate = 22050;
    static DungeonAudio instance;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    // Echte Clips aus Resources/DungeonCitySFX/ (ohne Dateiendung).
    // Einmal als fehlend gemerkte Namen werden nicht erneut gesucht.
    const string SfxFolder = "DungeonCitySFX/";
    static readonly Dictionary<string, AudioClip> realCache = new Dictionary<string, AudioClip>();
    static readonly HashSet<string> realMissing = new HashSet<string>();

    // Pool statt einer einzigen Quelle: PlayOneShot erbt Pitch und
    // Lautstärke der Quelle, also bekommt jeder Sound eine eigene
    // Quelle aus dem Pool (Round-Robin).
    AudioSource[] pool;
    int poolNext;
    // Monster-Sounds laufen ueber einen eigenen 3D-Pool an der
    // Position des Monsters (Janis, 26.12. 22:24: "doof auch
    // das man alle Monster auf einmal hoert"). Vorher spielte
    // alles 2D/global aus dem Pool am Ursprung - jedes Knurren
    // der ganzen Welle war am Spawn gleich laut.
    AudioSource[] positionalPool;
    int positionalNext;
    Transform playerTransform;
    static float lastGrowlAt = -10f;
    static readonly List<float> growlEnds = new List<float>();
    AudioSource music;
    AudioSource rainLoop;
    AudioSource motorLoop;

    // Drosseln, damit Dauerfeuer-Treffer nicht zu Brei werden.
    static float lastHurtAt = -10f;
    static float lastRoarAt = -10f;
    static float lastStepAt = -10f;
    static int stepAlt;
    static int swingAlt;
    static int shotAlt;
    static int hitAlt;

    public static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("DungeonAudio");
        instance = go.AddComponent<DungeonAudio>();
        instance.pool = new AudioSource[10];
        for (int i = 0; i < instance.pool.Length; i++)
        {
            instance.pool[i] = go.AddComponent<AudioSource>();
            instance.pool[i].playOnAwake = false;
            instance.pool[i].spatialBlend = 0f; // UI/Spieler: 2D
        }
        instance.positionalPool = new AudioSource[8];
        for (int i = 0; i < instance.positionalPool.Length; i++)
        {
            var voice = new GameObject("MonsterAudio" + i);
            voice.transform.SetParent(go.transform, false);
            var src = voice.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0.9f; // 3D: Richtung + Distanz
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.dopplerLevel = 0f;
            instance.positionalPool[i] = src;
        }
        instance.music = go.AddComponent<AudioSource>();
        instance.music.loop = true;
        instance.music.volume = 0.2f;
        instance.music.clip = GetOrBuild("music", BuildMusic);
        instance.music.Play();
    }

    static void PlayClip(AudioClip clip, float volume = 0.55f, float pitch = 1f)
    {
        if (clip == null) return;
        Ensure();
        if (instance == null || instance.pool == null) return;
        AudioSource src = instance.pool[instance.poolNext];
        instance.poolNext = (instance.poolNext + 1) % instance.pool.Length;
        src.pitch = pitch;
        src.PlayOneShot(clip, volume);
    }

    // Spielt einen echten Clip aus Resources/DungeonCitySFX/, wenn er
    // da ist. Gibt true zurück bei Erfolg, sonst false (dann greift
    // der synthetisierte Fallback). Resources.Load meldet fehlende
    // Dateien nicht im Log.
    static AudioClip TryGetRealClip(string name)
    {
        if (realMissing.Contains(name)) return null;
        if (!realCache.TryGetValue(name, out var clip) || clip == null)
        {
            clip = Resources.Load<AudioClip>(SfxFolder + name);
            if (clip == null) { realMissing.Add(name); return null; }
            realCache[name] = clip;
        }
        return clip;
    }

    static bool PlayReal(string name, float volume, float pitchMin = 1f, float pitchMax = 1f)
    {
        AudioClip clip = TryGetRealClip(name);
        if (clip == null) return false;
        PlayClip(clip, volume, Random.Range(pitchMin, pitchMax));
        return true;
    }

    static void PlaySynth(string key, System.Func<float[]> build, float volume, float pitchMin = 1f, float pitchMax = 1f)
    {
        PlayClip(GetOrBuild(key, build), volume, Random.Range(pitchMin, pitchMax));
    }

    // Lautstaerke-Faktor nach Spieler-Distanz: 1 bis minDistance,
    // weich auf 0 bei maxDistance, darueber unhoerbar (-1).
    // Zusaetzlich zur 3D-Abschwaechung der Quelle, weil der
    // AudioListener an der Top-Down-Kamera haengt (ca. 16 m
    // vom Helden) und die Reichweite zum Helden zaehlen soll.
    static float DistanceFactor(Vector3 position, float minDistance, float maxDistance)
    {
        Ensure();
        if (instance == null) return -1f;
        if (instance.playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) instance.playerTransform = player.transform;
        }
        Vector3 reference = instance.playerTransform != null
            ? instance.playerTransform.position
            : (Camera.main != null ? Camera.main.transform.position : position);
        float distance = Vector3.Distance(reference, position);
        if (distance >= maxDistance) return -1f;
        if (distance <= minDistance) return 1f;
        float t = 1f - (distance - minDistance) / (maxDistance - minDistance);
        return t * t * (3f - 2f * t);
    }

    // Monster-Sound an seiner Position spielen. Hoechstens 8
    // gleichzeitig (Pool-Groesse); ist alles belegt, faellt der
    // Sound aus statt sich zu stapeln (Boss darf verdraengen).
    static bool PlayClipAt(AudioClip clip, Vector3 position, float volume,
        float pitch, float minDistance, float maxDistance, float factor,
        bool priority = false)
    {
        if (clip == null || factor <= 0f) return false;
        Ensure();
        if (instance == null || instance.positionalPool == null) return false;
        AudioSource chosen = null;
        for (int i = 0; i < instance.positionalPool.Length; i++)
        {
            int index = (instance.positionalNext + i) % instance.positionalPool.Length;
            if (!instance.positionalPool[index].isPlaying)
            {
                chosen = instance.positionalPool[index];
                instance.positionalNext = (index + 1) % instance.positionalPool.Length;
                break;
            }
        }
        if (chosen == null)
        {
            if (!priority) return false;
            chosen = instance.positionalPool[instance.positionalNext];
            instance.positionalNext =
                (instance.positionalNext + 1) % instance.positionalPool.Length;
            chosen.Stop();
        }
        chosen.transform.position = position;
        chosen.pitch = pitch;
        // min/max der Quelle auf Kamera-Distanz abgestimmt,
        // die harte Reichweite macht DistanceFactor oben.
        chosen.minDistance = Mathf.Max(6f, minDistance + 6f);
        chosen.maxDistance = maxDistance + 18f;
        chosen.PlayOneShot(clip, volume * factor);
        return true;
    }

    static AudioClip MonsterClip(string realName, string synthKey,
        System.Func<float[]> build, out bool isReal)
    {
        AudioClip clip = TryGetRealClip(realName);
        isReal = clip != null;
        return isReal ? clip : GetOrBuild(synthKey, build);
    }

    // ---- Kampf ----
    public static void PlaySwing()
    {
        // Zwei Swish-Varianten im Wechsel + Pitch, sonst nervt es.
        string name = (swingAlt++ % 2 == 0) ? "swing" : "swing2";
        if (!PlayReal(name, 0.42f, 0.92f, 1.1f))
            PlaySynth("swing", () => Noise(0.18f, 0.9f), 0.42f, 0.92f, 1.1f);
    }

    public static void PlayShot()
    {
        string name = (shotAlt++ % 2 == 0) ? "shot" : "shot2";
        if (!PlayReal(name, 0.5f, 0.95f, 1.06f))
            PlaySynth("shot", () => Shot(), 0.5f, 0.95f, 1.06f);
    }

    public static void PlayHit(bool critical)
    {
        if (critical)
        {
            if (!PlayReal("hitCrit", 0.66f, 0.95f, 1.05f))
                PlaySynth("hitCrit", () => Hit(true), 0.62f, 0.95f, 1.05f);
            return;
        }
        // Drei fleischige Varianten im Wechsel (26.12.: die alten
        // Metall-„Pling"-Clips klangen komisch, jetzt satt + Sub).
        string name = new[] { "hit", "hit2", "hit3" }[hitAlt++ % 3];
        if (!PlayReal(name, 0.52f, 0.92f, 1.08f))
            PlaySynth("hit", () => Hit(false), 0.52f, 0.92f, 1.08f);
    }

    // Gegner-Bolzen: tiefer, dreckiger als der Spieler-Schuss.
    // Nur in der Naehe hoerbar (max. 24 m zum Helden).
    public static void PlayEnemyShot(Vector3 position)
    {
        float factor = DistanceFactor(position, 4f, 24f);
        if (factor <= 0f) return;
        AudioClip clip = MonsterClip("enemyShot", "shot", () => Shot(), out bool isReal);
        float pitch = isReal ? Random.Range(0.94f, 1.05f) : Random.Range(0.62f, 0.7f);
        PlayClipAt(clip, position, 0.5f, pitch,
            4f, 24f, factor);
    }

    public static void PlayDeath(bool boss, Vector3 position)
    {
        float maxDistance = boss ? 36f : 22f;
        float factor = DistanceFactor(position, 5f, maxDistance);
        if (factor <= 0f) return;
        string name = boss ? "deathBoss" : "death";
        AudioClip clip = MonsterClip(name, name, () => Death(boss), out bool _);
        PlayClipAt(clip, position, boss ? 0.85f : 0.5f,
            Random.Range(0.94f, 1.04f), 5f, maxDistance, factor, boss);
    }

    // Knurren nur nah (max. 16 m), hoechstens 2 gleichzeitig
    // und mit Abstand - sonst hoert man die ganze Welle auf
    // einmal (Janis, 26.12. 22:24).
    public static void PlayGrowl(Vector3 position)
    {
        float factor = DistanceFactor(position, 4f, 16f);
        if (factor <= 0f) return;
        growlEnds.RemoveAll(end => end <= Time.time);
        if (growlEnds.Count >= 2 || Time.time - lastGrowlAt < 0.9f) return;
        int v = Random.Range(0, 3);
        AudioClip clip = MonsterClip("growl" + v, "growl" + v, () => Growl(v), out bool _);
        float pitch = Random.Range(0.85f, 1.05f);
        if (!PlayClipAt(clip, position, 0.5f, pitch, 4f, 16f, factor)) return;
        lastGrowlAt = Time.time;
        growlEnds.Add(Time.time + Mathf.Min(2.5f, clip.length / pitch));
    }

    // Boss-Gebrüll beim Spawn/Dash/AOE (Krake): langer
    // Zombie-Groan, tief gepitcht, positionsgenau und nur
    // bis 36 m hoerbar. Gedrosselt, damit es ein Ereignis bleibt.
    public static void PlayBossRoar(Vector3 position)
    {
        float factor = DistanceFactor(position, 8f, 36f);
        if (factor <= 0f) return;
        if (Time.time - lastRoarAt < 3f) return;
        AudioClip clip = MonsterClip("bossRoar", "growl0", () => Growl(0), out bool isReal);
        float pitch = isReal ? Random.Range(0.92f, 1.0f) : Random.Range(0.55f, 0.65f);
        if (PlayClipAt(clip, position, 0.82f, pitch, 8f, 36f, factor, true))
            lastRoarAt = Time.time;
    }

    // ---- Spieler ----
    public static void PlayStep()
    {
        if (Time.time - lastStepAt < 0.16f) return;
        lastStepAt = Time.time;
        string name = (stepAlt++ % 2 == 0) ? "step0" : "step1";
        if (!PlayReal(name, 0.34f, 0.92f, 1.08f))
            PlaySynth("step", () => Noise(0.07f, 0.5f), 0.16f, 0.9f, 1.1f);
    }

    public static void PlayJump()
    {
        if (!PlayReal("dash", 0.2f, 1.25f, 1.4f))
            PlaySynth("jump", () => Sweep(300f, 620f, 0.14f), 0.2f);
    }

    public static void PlayLand()
    {
        if (!PlayReal("step1", 0.34f, 0.7f, 0.8f))
            PlaySynth("land", () => Noise(0.1f, 0.7f), 0.3f, 0.7f, 0.85f);
    }

    public static void PlayDash()
    {
        if (!PlayReal("dash", 0.45f, 0.95f, 1.08f))
            PlaySynth("dash", () => Sweep(900f, 240f, 0.22f), 0.4f);
    }

    public static void PlayAOE()
    {
        if (!PlayReal("aoe", 0.72f, 0.92f, 1.02f))
            PlaySynth("aoe", () => Death(true), 0.7f, 0.7f, 0.8f);
    }

    public static void PlayBeam()
    {
        if (!PlayReal("beam", 0.42f, 0.95f, 1.05f))
            PlaySynth("beam", () => Shimmer(), 0.42f, 0.8f, 0.9f);
    }

    // Treffer am Spieler: dumpfer Schlag, gedrosselt (sonst Brei
    // bei vielen Gegnern gleichzeitig).
    public static void PlayPlayerHurt()
    {
        if (Time.time - lastHurtAt < 0.25f) return;
        lastHurtAt = Time.time;
        if (!PlayReal("hurt", 0.58f, 0.94f, 1.05f))
            PlaySynth("hurt", () => Hit(false), 0.6f, 0.65f, 0.75f);
    }

    public static void PlayRevive()
    {
        if (!PlayReal("levelup", 0.55f, 0.8f, 0.85f))
            PlaySynth("levelup", () => Arpeggio(new float[] { 523f, 659f, 784f, 1046f }, 0.13f), 0.55f, 0.8f, 0.85f);
    }

    // ---- Welt / UI ----
    public static void PlayLevelUp()
    {
        if (!PlayReal("levelup", 0.55f))
            PlaySynth("levelup", () => Arpeggio(new float[] { 523f, 659f, 784f, 1046f }, 0.13f), 0.55f);
    }

    public static void PlayPortal()
    {
        if (!PlayReal("portal", 0.45f, 0.95f, 1.05f))
            PlaySynth("portal", () => Shimmer(), 0.45f, 0.95f, 1.05f);
    }

    public static void PlayThunder()
    {
        if (!PlayReal("thunder", 0.68f, 0.94f, 1.03f))
            PlaySynth("thunder", () => Thunder(), 0.75f, 0.9f, 1.05f);
    }

    public static void PlayWaveStart()
    {
        if (!PlayReal("wave", 0.55f))
            PlaySynth("wave", () => Arpeggio(new float[] { 220f, 233f, 311f }, 0.22f), 0.55f);
    }

    public static void PlayClick()
    {
        if (!PlayReal("click", 0.5f, 0.97f, 1.03f))
            PlaySynth("click", () => Sweep(900f, 700f, 0.05f), 0.4f);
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
        if (PlayReal(real, 0.46f, 0.97f, 1.06f)) return;
        switch (kind)
        {
            case PickupKind.Gold:
                PlaySynth("pickGold", () => Arpeggio(new float[] { 880f, 1318f }, 0.09f), 0.4f, 0.96f, 1.08f);
                break;
            case PickupKind.Experience:
                PlaySynth("pickXP", () => Sweep(660f, 990f, 0.15f), 0.4f, 0.96f, 1.08f);
                break;
            case PickupKind.Heal:
                PlaySynth("pickHeal", () => Arpeggio(new float[] { 523f, 784f }, 0.14f), 0.4f, 0.96f, 1.08f);
                break;
            default:
                PlaySynth("pickItem", () => Arpeggio(new float[] { 1046f, 1318f, 1568f }, 0.09f), 0.4f, 0.96f, 1.08f);
                break;
        }
    }

    // Regen-Ambient: leiser, nahtloser Rausch-Loop unter Musik und
    // SFX, damit das Gewitter-Wetter auch zu hören ist. Wird vom
    // DungeonWeather gestartet, läuft dann durch.
    public static void StartRainLoop()
    {
        Ensure();
        if (instance == null || instance.rainLoop != null) return;
        instance.rainLoop = instance.gameObject.AddComponent<AudioSource>();
        instance.rainLoop.loop = true;
        instance.rainLoop.volume = 0.1f;
        instance.rainLoop.clip = GetOrBuild("rain", BuildRain);
        instance.rainLoop.Play();
    }

    // Motor-Sound fuer das fahrbare Auto (Janis, 26.12.):
    // synthetisierter Loop, Pitch folgt der Drehzahl.
    // rpm01: 0 = Leerlauf, 1 = Vollgas. An/Aus ueber driving.
    public static void SetMotor(bool driving, float rpm01)
    {
        Ensure();
        if (instance == null) return;
        if (instance.motorLoop == null)
        {
            if (!driving) return;
            instance.motorLoop = instance.gameObject.AddComponent<AudioSource>();
            instance.motorLoop.loop = true;
            instance.motorLoop.volume = 0f;
            instance.motorLoop.clip = GetOrBuild("motor", BuildMotor);
        }
        if (driving)
        {
            if (!instance.motorLoop.isPlaying) instance.motorLoop.Play();
            float targetPitch = 0.72f + Mathf.Clamp01(rpm01) * 1.05f;
            instance.motorLoop.pitch = Mathf.Lerp(instance.motorLoop.pitch, targetPitch, 0.18f);
            instance.motorLoop.volume = Mathf.Lerp(instance.motorLoop.volume, 0.30f, 0.15f);
        }
        else
        {
            instance.motorLoop.volume = Mathf.Lerp(instance.motorLoop.volume, 0f, 0.25f);
            if (instance.motorLoop.volume < 0.01f && instance.motorLoop.isPlaying)
                instance.motorLoop.Stop();
        }
    }

    static float[] BuildMotor()
    {
        // 1 s nahtloser Loop: Grundton + Obertoene + Rauschen,
        // ganzzahlige Zyklen gegen Klicks an der Naht.
        int n = SampleRate;
        var data = new float[n];
        var rng = new System.Random(4242);
        double noise = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SampleRate;
            double ph = 2.0 * System.Math.PI * 55.0 * t;
            noise = noise * 0.82 + (rng.NextDouble() * 2.0 - 1.0) * 0.18;
            double v = System.Math.Sin(ph) * 0.55
                + System.Math.Sin(ph * 2.0) * 0.28
                + System.Math.Sin(ph * 3.0) * 0.16
                + System.Math.Sin(ph * 4.0) * 0.08
                + noise * 0.22;
            // Leises Pulsieren wie ein Viertakter.
            v *= 0.82 + 0.18 * System.Math.Sin(ph * 0.5);
            data[i] = (float)(v * 0.5);
        }
        return data;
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

    // Thunder rumble: 3 s of smoothed noise with a slow decay,
    // plus a low 50 Hz sine underneath.
    static float[] Thunder()
    {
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
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.9f
                + Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t * 20f) * 0.7f;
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

    // Regen: 6 s gefiltertes Rauschen, Enden per Crossfade
    // verschmolzen, damit der Loop nahtlos läuft. Zwei
    // Rausch-Schichten (tiefes Prasseln + helles Zischen).
    static float[] BuildRain()
    {
        const float dur = 6f;
        int n = Mathf.RoundToInt(dur * SampleRate);
        var data = new float[n];
        var rng = new System.Random(4242);
        float low = 0f, high = 0f;
        for (int i = 0; i < n; i++)
        {
            float white = (float)rng.NextDouble() * 2f - 1f;
            low += (white - low) * 0.06f;
            high += (white - high) * 0.45f;
            data[i] = low * 0.75f + (high - low) * 0.35f;
        }
        // Crossfade der letzten 0,5 s in den Anfang (Loop-Naht).
        int fade = Mathf.RoundToInt(0.5f * SampleRate);
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            data[i] = data[i] * w + data[n - fade + i] * (1f - w);
        }
        return data;
    }

    // Dark and nasty: 48 s loop. Deep A1 drone + tritone Eb2 + sub
    // bass, cold wind, a slow heavy heartbeat, sparse dark bells
    // (minor 2nd + tritone) and a dissonant cluster swell.
    // Janis, 26.12.: alle LFOs auf ganze Zyklen in 48 s gebracht
    // (Tremolo 4, Wind 3, Herzschlag alle 4,8 s = 10 Schläge) und
    // die Loop-Naht per Crossfade verschmolzen – vorher klickte
    // es alle 48 s, weil Tremolo/Wind/Herz nicht aufgingen.
    static float[] BuildMusic()
    {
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
            // One slow swell per loop + slow tremolo (4 whole cycles).
            float swell = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / 48f - Mathf.PI * 0.5f);
            float tremolo = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 4f * t / 48f);
            float s = 0f;
            for (int k = 0; k < drone.Length; k++)
                s += droneAmp[k] * Mathf.Sin(2f * Mathf.PI * drone[k] * t);
            s *= swell * tremolo * 0.55f;
            // Cold wind: smoothed noise, very quiet (3 whole cycles).
            wind += (((float)rng.NextDouble() * 2f - 1f) - wind) * 0.02f;
            s += wind * 0.05f * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 3f * t / 48f));
            // Heartbeat: two deep thumps every 4.8 s (10 per loop).
            float beatPhase = t % 4.8f;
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
            data[i] = Mathf.Clamp(s * 0.9f, -1f, 1f);
        }
        // Loop-Naht: letzte 0,75 s in den Anfang crossfaden
        // (Rauschen und Glocken-Echos sind nicht periodisch).
        int fade = Mathf.RoundToInt(0.75f * SampleRate);
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            data[i] = data[i] * w + data[n - fade + i] * (1f - w);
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
