using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Elektrische Lichtbögen für Dungeon City (Janis, 26.12.:
// "diese Lichtbögen ... ein geiler Lichtbogen ... schönere
// Effekte"). Ersetzt die alten Gewitter-Würfel-Segmente und
// lässt zusätzlich kleine Entladungen zwischen den Torsäulen
// springen.
//
// Aufbau pro Effekt (alles gepoolt, maximal vier gleichzeitig):
// - fraktaler Hauptbogen per Midpoint-Displacement (33 Punkte,
//   bei jedem Einschlag und bei Restrikes neu gewürfelt),
// - bis zu fünf verjüngte Nebenäste (je 9 Punkte),
// - heller Kern + breiteres additives Glühen (HDR-Farben für
//   Bloom), schnelles Flackern statt gleichmässigem Fade,
// - ein gepooltes Punktlicht als Einschlag-Flash und
//   Funken-Partikel am Einschlagpunkt (beim Tor an beiden Enden).
// Keine Collider, kein Gameplay-Eingriff, nichts unter der
// übergebenen Mindesthöhe.
public class DungeonElectricArc : MonoBehaviour
{
    const int MaxBranches = 5;
    const int MaxPool = 4;

    static readonly List<DungeonElectricArc> Pool = new List<DungeonElectricArc>();
    static Transform poolRoot;
    static Material arcMaterial;
    static Material sparkMaterial;
    static Texture2D arcTexture;
    static Texture2D sparkTexture;

    LineRenderer mainGlow;
    LineRenderer mainCore;
    LineRenderer[] branchGlow;
    LineRenderer[] branchCore;
    Light flashLight;
    ParticleSystem startSparks;
    ParticleSystem endSparks;

    readonly Gradient coreGradient = new Gradient();
    readonly Gradient glowGradient = new Gradient();
    readonly Gradient branchCoreGradient = new Gradient();
    readonly Gradient branchGlowGradient = new Gradient();
    readonly GradientColorKey[] colorKeys = new GradientColorKey[2];
    readonly GradientAlphaKey[] mainCoreAlpha =
    {
        new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(1f, 0.08f),
        new GradientAlphaKey(0.95f, 0.88f), new GradientAlphaKey(0.35f, 1f),
    };
    readonly GradientAlphaKey[] mainGlowAlpha =
    {
        new GradientAlphaKey(0.10f, 0f), new GradientAlphaKey(0.38f, 0.10f),
        new GradientAlphaKey(0.34f, 0.88f), new GradientAlphaKey(0.06f, 1f),
    };
    readonly GradientAlphaKey[] branchCoreAlpha =
    {
        new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.55f, 0.55f),
        new GradientAlphaKey(0f, 1f),
    };
    readonly GradientAlphaKey[] branchGlowAlpha =
    {
        new GradientAlphaKey(0.30f, 0f), new GradientAlphaKey(0.16f, 0.55f),
        new GradientAlphaKey(0f, 1f),
    };
    readonly Vector3[] mainPointBuffer = new Vector3[33];
    readonly Vector3[] branchPointBuffer = new Vector3[9];

    bool active;
    bool busy;
    float deactivateAt;
    float age;
    float lifetime;
    float nextRegen;
    float nextFlicker;
    float intensity = 1f;

    Vector3 start;
    Vector3 end;
    float displacement;
    float coreWidth;
    float glowWidth;
    int branchCount;
    float branchLength;
    float lightIntensity;
    float minY;
    float maxY;
    int startSparkCount;
    int endSparkCount;
    Color coreColor;
    Color glowColor;

    // Gewitter: grosser Einschlag vom Himmel in den Boden.
    public static void SpawnLightning(Vector3 top, Vector3 ground)
    {
        Spawn(top, ground, ground + Vector3.up * 1.1f,
            Random.Range(0.34f, 0.46f), 2.35f, 0.15f, 0.58f,
            Random.Range(4, MaxBranches + 1), 5.2f,
            8f, 19f, 0, 42, 0.04f, top.y + 0.5f,
            new Color(2.6f, 3.0f, 3.2f, 1f),
            new Color(0.10f, 1.45f, 2.20f, 1f));
    }

    // Tor: kleinere, dezentere Entladung zwischen den Säulen.
    public static void SpawnGateArc(Vector3 from, Vector3 to)
    {
        Vector3 mid = (from + to) * 0.5f;
        Spawn(from, to, mid,
            Random.Range(0.18f, 0.30f), 0.55f, 0.045f, 0.18f,
            2, 1.25f,
            1.5f, 10f, 10, 10, 3.95f, 4.90f,
            new Color(1.6f, 2.6f, 3.0f, 1f),
            new Color(0.05f, 1.10f, 1.80f, 1f));
    }

    static void Spawn(Vector3 from, Vector3 to, Vector3 lightPos,
        float life, float rough, float coreW, float glowW,
        int branches, float branchLen, float lightPower, float lightRange,
        int sparksAtStart, int sparksAtEnd, float floorY, float ceilingY,
        Color core, Color glow)
    {
        DungeonElectricArc arc = GetPooled();
        if (arc == null) return;
        arc.Begin(from, to, lightPos, life, rough, coreW, glowW,
            branches, branchLen, lightPower, lightRange,
            sparksAtStart, sparksAtEnd, floorY, ceilingY, core, glow);
    }

    static DungeonElectricArc GetPooled()
    {
        for (int i = Pool.Count - 1; i >= 0; i--)
            if (Pool[i] == null) Pool.RemoveAt(i);

        foreach (var arc in Pool)
            if (!arc.busy) return arc;

        if (Pool.Count < MaxPool)
        {
            if (poolRoot == null)
            {
                var root = new GameObject("DungeonElectricArcPool");
                DontDestroyOnLoad(root);
                poolRoot = root.transform;
            }
            var go = new GameObject("DungeonElectricArc");
            go.transform.SetParent(poolRoot, false);
            var created = go.AddComponent<DungeonElectricArc>();
            created.BuildParts();
            Pool.Add(created);
            return created;
        }

        // Alle vier Effekte laufen: den ältesten wiederverwenden,
        // statt unbegrenzt neue Lichter/Renderer zu erzeugen.
        DungeonElectricArc oldest = Pool[0];
        float oldestAge = -1f;
        foreach (var arc in Pool)
        {
            float f = arc.lifetime > 0f ? arc.age / arc.lifetime : 1f;
            if (f > oldestAge)
            {
                oldestAge = f;
                oldest = arc;
            }
        }
        return oldest;
    }

    void BuildParts()
    {
        mainGlow = CreateLine("ArcGlow", false);
        mainCore = CreateLine("ArcCore", false);
        branchGlow = new LineRenderer[MaxBranches];
        branchCore = new LineRenderer[MaxBranches];
        for (int i = 0; i < MaxBranches; i++)
        {
            branchGlow[i] = CreateLine("ArcBranchGlow", true);
            branchCore[i] = CreateLine("ArcBranchCore", true);
        }

        var lightGo = new GameObject("ArcFlashLight");
        lightGo.transform.SetParent(transform, false);
        flashLight = lightGo.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = new Color(0.65f, 0.90f, 1f);
        flashLight.shadows = LightShadows.None;
        flashLight.enabled = false;

        startSparks = CreateSparks("ArcStartSparks");
        endSparks = CreateSparks("ArcEndSparks");
        gameObject.SetActive(false);
    }

    LineRenderer CreateLine(string lineName, bool branch)
    {
        var go = new GameObject(lineName);
        go.transform.SetParent(transform, false);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.numCornerVertices = 2;
        line.numCapVertices = 2;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        line.sortingOrder = 30;
        Material mat = ArcMaterial();
        if (mat != null) line.material = mat;
        line.widthCurve = branch
            ? new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.55f, 0.55f),
                new Keyframe(1f, 0f))
            : new AnimationCurve(
                new Keyframe(0f, 0.62f), new Keyframe(0.08f, 1f),
                new Keyframe(0.85f, 0.82f), new Keyframe(1f, 0.18f));
        line.enabled = false;
        return line;
    }

    ParticleSystem CreateSparks(string sparkName)
    {
        var go = new GameObject(sparkName);
        go.transform.SetParent(transform, false);
        // Kegel-Achse (+Z) nach oben drehen: Funken spritzen aus
        // dem Einschlagpunkt nach oben und fallen wieder runter.
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var sparks = go.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = sparks.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 6.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.10f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.8f, 2.2f, 2.4f, 1f),
            new Color(0.10f, 1.40f, 2.0f, 1f));
        main.gravityModifier = 0.55f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 90;

        var emission = sparks.emission;
        emission.rateOverTime = 0f;

        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 36f;
        shape.radius = 0.16f;

        var colorOverLifetime = sparks.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f),
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f),
            });
        colorOverLifetime.color = fade;

        var sizeOverLifetime = sparks.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));

        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingOrder = 31;
        Material mat = SparkMaterial();
        if (mat != null) renderer.material = mat;
        return sparks;
    }

    void Begin(Vector3 from, Vector3 to, Vector3 lightPos,
        float life, float rough, float coreW, float glowW,
        int branches, float branchLen, float lightPower, float lightRange,
        int sparksAtStart, int sparksAtEnd, float floorY, float ceilingY,
        Color core, Color glow)
    {
        start = from;
        end = to;
        lifetime = Mathf.Max(0.05f, life);
        displacement = rough;
        coreWidth = coreW;
        glowWidth = glowW;
        branchCount = Mathf.Clamp(branches, 0, MaxBranches);
        branchLength = branchLen;
        lightIntensity = lightPower;
        minY = floorY;
        maxY = ceilingY;
        startSparkCount = sparksAtStart;
        endSparkCount = sparksAtEnd;
        coreColor = core;
        glowColor = glow;

        age = 0f;
        intensity = 1f;
        nextFlicker = 0f;
        nextRegen = Random.Range(0.045f, 0.075f);
        active = true;
        busy = true;
        deactivateAt = lifetime + 0.35f;
        gameObject.SetActive(true);

        flashLight.transform.position = lightPos;
        flashLight.range = lightRange;
        flashLight.intensity = lightIntensity;
        flashLight.enabled = true;

        GenerateGeometry();
        ApplyVisuals(1f);
        EmitSparks(startSparks, start, startSparkCount, true);
        EmitSparks(endSparks, end, endSparkCount, true);
    }

    static void EmitSparks(ParticleSystem sparks, Vector3 pos, int count, bool clear)
    {
        if (sparks == null || count <= 0) return;
        sparks.transform.position = pos;
        if (clear) sparks.Clear(true);
        sparks.Play(true);
        sparks.Emit(count);
    }

    void Update()
    {
        if (!busy) return;
        age += Time.deltaTime;
        if (!active)
        {
            // Linien/Licht sind aus, Funken dürfen noch auslaufen.
            if (age >= deactivateAt)
            {
                busy = false;
                gameObject.SetActive(false);
            }
            return;
        }
        if (age >= lifetime)
        {
            Finish();
            return;
        }

        // Restrike: Der Bogen würfelt seine Form während der
        // kurzen Lebensdauer noch zwei- bis dreimal neu, wie ein
        // echter Lichtbogen statt einer starren Linie.
        if (age >= nextRegen && age < lifetime * 0.74f)
        {
            GenerateGeometry();
            nextRegen = age + Random.Range(0.045f, 0.075f);
            if (endSparkCount >= 20) EmitSparks(endSparks, end, 7, false);
        }

        if (Time.time >= nextFlicker)
        {
            intensity = age < 0.035f
                ? 1f
                : Random.Range(0.16f, 1f);
            nextFlicker = Time.time + Random.Range(0.025f, 0.050f);
        }

        float fade = 1f - Mathf.SmoothStep(0.58f, 1f, age / lifetime);
        ApplyVisuals(Mathf.Clamp01(intensity * fade));
    }

    void Finish()
    {
        active = false;
        if (flashLight != null) flashLight.enabled = false;
        if (mainGlow != null) mainGlow.enabled = false;
        if (mainCore != null) mainCore.enabled = false;
        if (branchGlow != null)
            foreach (var line in branchGlow)
                if (line != null) line.enabled = false;
        if (branchCore != null)
            foreach (var line in branchCore)
                if (line != null) line.enabled = false;
        // Objekt bleibt kurz aktiv, damit die Funken auslaufen;
        // erst danach wird der Pool-Platz wieder frei.
    }

    void GenerateGeometry()
    {
        List<Vector3> points = FractalPoints(start, end, 5, displacement);
        for (int i = 0; i < mainPointBuffer.Length; i++)
            mainPointBuffer[i] = points[Mathf.Min(i, points.Count - 1)];
        SetLine(mainGlow, mainPointBuffer);
        SetLine(mainCore, mainPointBuffer);

        Vector3 mainDir = (end - start).sqrMagnitude > 0.001f
            ? (end - start).normalized
            : Vector3.down;
        for (int i = 0; i < MaxBranches; i++)
        {
            if (i >= branchCount)
            {
                branchGlow[i].enabled = false;
                branchCore[i].enabled = false;
                continue;
            }

            int startIndex = Random.Range(5, 27);
            Vector3 branchStart = points[startIndex];
            Vector3 dir = RandomPerpendicular(mainDir) * Random.Range(0.55f, 1f)
                + Vector3.down * Random.Range(0.45f, 1f)
                + mainDir * Random.Range(-0.25f, 0.35f);
            if (branchStart.y - minY < 1f)
                dir.y = Mathf.Abs(dir.y) * 0.4f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.down;
            dir.Normalize();

            float len = branchLength * Random.Range(0.45f, 1f);
            Vector3 branchEnd = branchStart + dir * len;
            branchEnd.y = Mathf.Clamp(branchEnd.y, minY + 0.25f, maxY);

            List<Vector3> branchPoints = FractalPoints(
                branchStart, branchEnd, 3, len * 0.16f);
            for (int p = 0; p < branchPointBuffer.Length; p++)
                branchPointBuffer[p] = branchPoints[Mathf.Min(p, branchPoints.Count - 1)];
            SetLine(branchGlow[i], branchPointBuffer);
            SetLine(branchCore[i], branchPointBuffer);
        }
    }

    static void SetLine(LineRenderer line, Vector3[] points)
    {
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.enabled = true;
    }

    // Midpoint-Displacement: Endpunkte bleiben fix, jeder
    // Mittelpunkt springt zufällig seitlich weg, die Amplitude
    // halbiert sich pro Stufe. 5 Stufen = 33 Punkte, 3 = 9.
    List<Vector3> FractalPoints(Vector3 from, Vector3 to, int iterations, float amplitude)
    {
        var points = new List<Vector3> { from, to };
        float amp = amplitude;
        for (int step = 0; step < iterations; step++)
        {
            var next = new List<Vector3>(points.Count * 2 - 1);
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                next.Add(a);
                Vector3 dir = (b - a).sqrMagnitude > 0.0001f
                    ? (b - a).normalized
                    : Vector3.down;
                Vector3 mid = (a + b) * 0.5f
                    + RandomPerpendicular(dir) * Random.Range(-amp, amp);
                mid.y = Mathf.Clamp(mid.y, minY, maxY);
                next.Add(mid);
            }
            next.Add(points[points.Count - 1]);
            points = next;
            amp *= 0.52f;
        }
        points[0] = from;
        points[points.Count - 1] = to;
        return points;
    }

    static Vector3 RandomPerpendicular(Vector3 dir)
    {
        Vector3 random = Random.insideUnitSphere;
        Vector3 perp = random - dir * Vector3.Dot(random, dir);
        if (perp.sqrMagnitude < 0.001f)
            perp = Vector3.Cross(dir, Vector3.up);
        if (perp.sqrMagnitude < 0.001f)
            perp = Vector3.Cross(dir, Vector3.right);
        return perp.normalized;
    }

    void ApplyVisuals(float visual)
    {
        SetGradient(coreGradient, coreColor * visual, mainCoreAlpha);
        SetGradient(glowGradient, glowColor * visual, mainGlowAlpha);
        SetGradient(branchCoreGradient, coreColor * visual, branchCoreAlpha);
        SetGradient(branchGlowGradient, glowColor * visual, branchGlowAlpha);

        mainCore.colorGradient = coreGradient;
        mainGlow.colorGradient = glowGradient;
        float widthPulse = 0.72f + 0.50f * visual;
        mainCore.widthMultiplier = coreWidth * widthPulse;
        mainGlow.widthMultiplier = glowWidth * widthPulse;

        for (int i = 0; i < MaxBranches; i++)
        {
            branchCore[i].colorGradient = branchCoreGradient;
            branchGlow[i].colorGradient = branchGlowGradient;
            branchCore[i].widthMultiplier = coreWidth * 0.48f * widthPulse;
            branchGlow[i].widthMultiplier = glowWidth * 0.42f * widthPulse;
        }

        if (flashLight != null)
        {
            flashLight.intensity = lightIntensity * visual * (age < 0.04f ? 1.25f : 1f);
            flashLight.enabled = visual > 0.03f;
        }
    }

    void SetGradient(Gradient gradient, Color color, GradientAlphaKey[] alpha)
    {
        colorKeys[0] = new GradientColorKey(color, 0f);
        colorKeys[1] = new GradientColorKey(color, 1f);
        gradient.SetKeys(colorKeys, alpha);
    }

    // Additive, weiche Materialien für Linien und Funken. Die
    // Linien-Textur ist quer zur Linie weich ausgeblendet
    // (v-Achse), die Funken-Textur radial. HDR-Vertexfarben +
    // additives Blending lassen Bloom greifen.
    static Material ArcMaterial()
    {
        if (arcMaterial != null) return arcMaterial;
        if (arcTexture == null)
        {
            arcTexture = new Texture2D(64, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            {
                float v = y / 15f;
                float alpha = Mathf.Pow(Mathf.Sin(v * Mathf.PI), 1.6f);
                for (int x = 0; x < 64; x++)
                    arcTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            arcTexture.wrapMode = TextureWrapMode.Clamp;
            arcTexture.filterMode = FilterMode.Bilinear;
            arcTexture.Apply();
        }
        arcMaterial = CreateAdditiveMaterial(arcTexture, "DungeonElectricArc");
        return arcMaterial;
    }

    static Material SparkMaterial()
    {
        if (sparkMaterial != null) return sparkMaterial;
        if (sparkTexture == null)
        {
            sparkTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float dx = x / 31f * 2f - 1f;
                    float dy = y / 31f * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f);
                    sparkTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            sparkTexture.wrapMode = TextureWrapMode.Clamp;
            sparkTexture.filterMode = FilterMode.Bilinear;
            sparkTexture.Apply();
        }
        sparkMaterial = CreateAdditiveMaterial(sparkTexture, "DungeonElectricSparks");
        return sparkMaterial;
    }

    static Material CreateAdditiveMaterial(Texture2D texture, string materialName)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        if (shader == null) return null;

        var material = new Material(shader);
        material.name = materialName;
        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", texture);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f); // transparent
        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 2f); // additiv (URP)
        if (material.HasProperty("_Mode"))
            material.SetFloat("_Mode", 4f); // additiv (Standard Particles)
        if (material.HasProperty("_SrcBlend"))
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend"))
            material.SetFloat("_DstBlend", (float)BlendMode.One);
        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 0f);
        if (material.HasProperty("_AlphaClip"))
            material.SetFloat("_AlphaClip", 0f);
        if (material.HasProperty("_Cull"))
            material.SetFloat("_Cull", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent + 100;
        return material;
    }
}

// Ambienter Lichtbogen am Tor: Kleine Entladungen springen
// zwischen den beiden Glühkugeln auf den Torsäulen (Welt-
// Koordinaten aus DungeonWorld.BuildPassagePlaza). Meist der
// volle Bogen über die Öffnung, manchmal nur ein Teilstück von
// einer Säule Richtung Mitte – dezent, kein Dauerblenden.
// Läuft nur im Play Mode und nur, wenn der Spieler in der Nähe
// ist; kein Collider, die Öffnung bleibt frei begehbar.
public class GateElectricArc : MonoBehaviour
{
    Transform player;
    float nextArc;

    void Start()
    {
        nextArc = Time.time + Random.Range(0.4f, 1.2f);
        FindPlayer();
    }

    void FindPlayer()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (Time.time < nextArc) return;
        nextArc = Time.time + Random.Range(0.85f, 2.10f);

        if (player == null)
        {
            FindPlayer();
            if (player == null) return; // Titelbildschirm: noch kein Spieler
        }
        Vector3 center = transform.TransformPoint(new Vector3(57f, 4.35f, 30f));
        if ((player.position - center).sqrMagnitude > 42f * 42f)
            return;

        Vector3 south = transform.TransformPoint(new Vector3(57f, 4.35f, 23.35f));
        Vector3 north = transform.TransformPoint(new Vector3(57f, 4.35f, 36.65f));
        if (Random.value < 0.72f)
        {
            if (Random.value < 0.5f)
                DungeonElectricArc.SpawnGateArc(south, north);
            else
                DungeonElectricArc.SpawnGateArc(north, south);
        }
        else
        {
            Vector3 from = Random.value < 0.5f ? south : north;
            Vector3 to = transform.TransformPoint(
                new Vector3(57f, 3.50f, Random.Range(27f, 33f)));
            DungeonElectricArc.SpawnGateArc(from, to);
        }
    }
}
