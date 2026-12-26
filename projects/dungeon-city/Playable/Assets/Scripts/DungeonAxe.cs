using UnityEngine;

// ============================================================
// DungeonAxe – die Neon-Axt als ein gemeinsamer Bau fuer Held
// (Top-Down), Ego-Viewmodel und Loot-Waffe.
//
// Janis, 26.12. 20:18: "kannst du der axt nen geiles design
// geben". Neu importiert waren nur Free_Rocks + Skybox (keine
// Waffe), also Code-Axt auf Trailer-Niveau statt Pack-Mesh:
// riesige Sichel-Doppelklinge in Schichten (dunkler Stahl
// hinten, Pink-Energie, Cyan-Schneide), Energie-Adern als
// Spirale um den Stiel, Kern-Orb in rotierendem Ring,
// schwebende Runen-Splitter um den Kopf, Klingen-Trails beim
// Schlagen und Pink/Cyan-Partikel. Griff am Ursprung, Kopf
// bei y = 0.54 (wie bisher, Animation unveraendert).
// ============================================================
public static class DungeonAxe
{
    public static readonly Color Pink = new Color(1f, 0.18f, 0.62f);
    public static readonly Color Cyan = new Color(0.15f, 0.85f, 1f);

    // parent: Pivot in der Hand / Viewmodel / Loot-Visual.
    // s: Massstab (Held ~1, Ego ~0.55, Loot ~0.85).
    // bladeColor: Seltenheitsfarbe fuer Loot, sonst Pink.
    public static GameObject Build(Transform parent, float s, Color bladeColor, bool trails = true, bool particles = true)
    {
        var root = new GameObject("NeonAxe");
        root.transform.SetParent(parent, false);

        Color steel = new Color(0.23f, 0.24f, 0.27f);
        Color steelDark = new Color(0.11f, 0.11f, 0.13f);
        Color leather = new Color(0.16f, 0.10f, 0.07f);
        Material pinkGlow = ShotFX.GlowMaterial(bladeColor, 2.3f, 0.97f);
        Material cyanGlow = ShotFX.GlowMaterial(Cyan, 2.9f, 0.97f);
        Material coreGlow = ShotFX.GlowMaterial(Cyan, 3.4f, 0.98f);

        // ---- Stiel: dunkler Kern, Stahlringe, Lederwicklung ----
        Part(root, PrimitiveType.Cylinder, "AxeHandle",
            new Vector3(0, -0.20f * s, 0), new Vector3(0.085f * s, 1.06f * s, 0.085f * s), steelDark);
        for (int i = 0; i < 7; i++)
        {
            float y = (-0.66f + i * 0.145f) * s;
            var wrap = Part(root, PrimitiveType.Cylinder, "AxeGripWrap",
                new Vector3(0, y, 0), new Vector3(0.108f * s, 0.062f * s, 0.108f * s),
                i % 2 == 0 ? leather : steel);
            if (i == 3 && pinkGlow != null)
                wrap.GetComponent<Renderer>().material = pinkGlow;
        }
        // Energie-Ader: Pink-Spirale um den Stiel, pulsiert mit.
        for (int i = 0; i < 22; i++)
        {
            float t = i / 21f;
            float a = t * Mathf.PI * 5f;
            var vein = Part(root, PrimitiveType.Sphere, "AxeVein",
                new Vector3(Mathf.Cos(a) * 0.052f * s, (-0.72f + t * 1.02f) * s, Mathf.Sin(a) * 0.052f * s),
                new Vector3(0.030f * s, 0.030f * s, 0.030f * s), bladeColor);
            if (pinkGlow != null) vein.GetComponent<Renderer>().material = pinkGlow;
        }
        // Knauf: Stahlklauen + Cyan-Kristall.
        Part(root, PrimitiveType.Sphere, "AxePommel",
            new Vector3(0, -0.80f * s, 0), new Vector3(0.14f * s, 0.14f * s, 0.14f * s), steel);
        var pommelCrystal = Part(root, PrimitiveType.Cube, "AxePommelCrystal",
            new Vector3(0, -0.88f * s, 0), new Vector3(0.075f * s, 0.16f * s, 0.075f * s), Cyan);
        pommelCrystal.transform.localRotation = Quaternion.Euler(0, 45f, 45f);
        if (coreGlow != null) pommelCrystal.GetComponent<Renderer>().material = coreGlow;
        pommelCrystal.AddComponent<AxeGlowPulse>();
        for (int side = -1; side <= 1; side += 2)
        {
            var claw = Part(root, PrimitiveType.Cube, "AxePommelClaw",
                new Vector3(side * 0.085f * s, -0.82f * s, 0),
                new Vector3(0.045f * s, 0.17f * s, 0.045f * s), steelDark);
            claw.transform.localRotation = Quaternion.Euler(0, 0, side * -28f);
        }

        // ---- Kopf: Stahlblock, Platten, Hoerner, Spitze ----
        Part(root, PrimitiveType.Sphere, "AxeHead",
            new Vector3(0, 0.54f * s, 0), new Vector3(0.27f * s, 0.38f * s, 0.24f * s), steel);
        Part(root, PrimitiveType.Cube, "AxeHeadBand",
            new Vector3(0, 0.54f * s, 0), new Vector3(0.30f * s, 0.13f * s, 0.27f * s), steelDark);
        var spike = Part(root, PrimitiveType.Cube, "AxeSpike",
            new Vector3(0, 0.96f * s, 0), new Vector3(0.095f * s, 0.34f * s, 0.095f * s), steel);
        spike.transform.localRotation = Quaternion.Euler(0, 45f, 45f);
        var spikeTip = Part(root, PrimitiveType.Sphere, "AxeSpikeTip",
            new Vector3(0, 1.10f * s, 0), new Vector3(0.05f * s, 0.05f * s, 0.05f * s), Cyan);
        if (cyanGlow != null) spikeTip.GetComponent<Renderer>().material = cyanGlow;
        for (int side = -1; side <= 1; side += 2)
        {
            // Geschichtete Panzerplatten vorne + hinten.
            for (int fb = -1; fb <= 1; fb += 2)
            {
                var plate = Part(root, PrimitiveType.Cube, "AxePlate",
                    new Vector3(side * 0.16f * s, 0.54f * s, fb * 0.105f * s),
                    new Vector3(0.22f * s, 0.38f * s, 0.045f * s), steelDark);
                plate.transform.localRotation = Quaternion.Euler(0, 0, side * 16f);
                var rune = Part(root, PrimitiveType.Cube, "AxeRune",
                    new Vector3(side * 0.16f * s, 0.54f * s, fb * 0.135f * s),
                    new Vector3(0.038f * s, 0.24f * s, 0.02f * s), Cyan);
                rune.transform.localRotation = Quaternion.Euler(0, 0, side * 34f);
                if (cyanGlow != null) rune.GetComponent<Renderer>().material = cyanGlow;
                for (int i = 0; i < 3; i++)
                    Part(root, PrimitiveType.Sphere, "AxeRivet",
                        new Vector3(side * 0.16f * s, (0.40f + i * 0.14f) * s, fb * 0.135f * s),
                        new Vector3(0.034f * s, 0.034f * s, 0.034f * s), bladeColor);
            }
            // Horn, das vom Kopf nach oben-aussen kurvt.
            for (int i = 0; i < 3; i++)
            {
                float t = i / 2f;
                var horn = Part(root, PrimitiveType.Cube, "AxeHorn",
                    new Vector3(side * (0.14f + t * 0.20f) * s, (0.72f + t * 0.22f) * s, 0),
                    new Vector3((0.10f - t * 0.045f) * s, 0.20f * s, 0.10f * s), steelDark);
                horn.transform.localRotation = Quaternion.Euler(0, 0, side * (-18f - t * 38f));
            }
        }

        // ---- Kern: Cyan-Orb in rotierendem Ring, Pink-Herz ----
        var core = Part(root, PrimitiveType.Sphere, "AxeCore",
            new Vector3(0, 0.54f * s, 0), new Vector3(0.17f * s, 0.17f * s, 0.17f * s), Cyan);
        if (coreGlow != null) core.GetComponent<Renderer>().material = coreGlow;
        core.AddComponent<AxeGlowPulse>();
        var heart = Part(root, PrimitiveType.Sphere, "AxeHeart",
            new Vector3(0, 0.54f * s, 0.085f * s), new Vector3(0.075f * s, 0.075f * s, 0.075f * s), bladeColor);
        if (pinkGlow != null) heart.GetComponent<Renderer>().material = pinkGlow;
        heart.AddComponent<AxeGlowPulse>();
        var ringPivot = new GameObject("AxeCoreRing");
        ringPivot.transform.SetParent(root.transform, false);
        ringPivot.transform.localPosition = new Vector3(0, 0.54f * s, 0);
        ringPivot.AddComponent<AxeRingSpin>();
        for (int i = 0; i < 18; i++)
        {
            float a = i * Mathf.PI * 2f / 18f;
            var seg = Part(ringPivot, PrimitiveType.Sphere, "AxeRingSeg",
                new Vector3(Mathf.Cos(a) * 0.21f * s, Mathf.Sin(a) * 0.21f * s, 0),
                new Vector3(0.042f * s, 0.042f * s, 0.042f * s), i % 3 == 0 ? bladeColor : Cyan);
            Material m = i % 3 == 0 ? pinkGlow : cyanGlow;
            if (m != null) seg.GetComponent<Renderer>().material = m;
        }

        // ---- Klingen: Sichel in 5 Segmenten, 3 Schichten ----
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f; // 0 oben .. 1 unten
                float bulge = Mathf.Sin(t * Mathf.PI);
                float bx = side * (0.30f + bulge * 0.30f) * s;
                float by = (0.94f - t * 0.82f) * s;
                float tilt = side * Mathf.Lerp(-38f, 38f, t);
                float h = (0.30f + bulge * 0.14f) * s;
                // Dunkle Stahl-Rueckplatte.
                var back = Part(root, PrimitiveType.Sphere, "AxeBladeBack",
                    new Vector3(bx - side * 0.07f * s, by, -0.012f * s),
                    new Vector3(0.34f * s, h, 0.075f * s), steelDark);
                back.transform.localRotation = Quaternion.Euler(0, 0, tilt);
                // Pink-Energieklinge.
                var blade = Part(root, PrimitiveType.Sphere, "AxeBlade",
                    new Vector3(bx, by, 0), new Vector3(0.38f * s, h, 0.062f * s), bladeColor);
                blade.transform.localRotation = Quaternion.Euler(0, 0, tilt);
                if (pinkGlow != null) blade.GetComponent<Renderer>().material = pinkGlow;
                // Cyan-Schneide aussen.
                var edge = Part(root, PrimitiveType.Sphere, "AxeEdge",
                    new Vector3(bx + side * 0.185f * s, by, 0),
                    new Vector3(0.11f * s, h * 0.96f, 0.07f * s), Cyan);
                edge.transform.localRotation = Quaternion.Euler(0, 0, tilt);
                if (cyanGlow != null) edge.GetComponent<Renderer>().material = cyanGlow;
                // Runen-Kerbe in der Klinge (dunkler Strich).
                if (i == 1 || i == 3)
                {
                    var notch = Part(root, PrimitiveType.Cube, "AxeBladeRune",
                        new Vector3(bx + side * 0.05f * s, by, 0.038f * s),
                        new Vector3(0.04f * s, 0.17f * s, 0.02f * s), steelDark);
                    notch.transform.localRotation = Quaternion.Euler(0, 0, tilt + side * 24f);
                }
            }
            // Klingenspitzen oben/unten als Energie-Zacken.
            for (int e = 0; e < 2; e++)
            {
                float ty = e == 0 ? 1.06f : 0.02f;
                var tip = Part(root, PrimitiveType.Cube, "AxeBladeTip",
                    new Vector3(side * 0.38f * s, ty * s, 0),
                    new Vector3(0.09f * s, 0.26f * s, 0.055f * s), bladeColor);
                tip.transform.localRotation = Quaternion.Euler(0, 0, side * (e == 0 ? -42f : 42f));
                if (pinkGlow != null) tip.GetComponent<Renderer>().material = pinkGlow;
            }
            if (trails) AddTrail(root.transform, side, s, bladeColor);
        }

        // ---- Schwebende Runen-Splitter um den Kopf ----
        var shards = new GameObject("AxeShards");
        shards.transform.SetParent(root.transform, false);
        shards.transform.localPosition = new Vector3(0, 0.54f * s, 0);
        var orbit = shards.AddComponent<AxeShardOrbit>();
        orbit.radius = 0.52f * s;
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI * 2f / 6f;
            var shard = Part(shards, PrimitiveType.Cube, "AxeShard",
                new Vector3(Mathf.Cos(a) * 0.52f * s, Mathf.Sin(a * 2f) * 0.10f * s, Mathf.Sin(a) * 0.52f * s),
                new Vector3(0.05f * s, 0.13f * s, 0.05f * s), i % 2 == 0 ? Cyan : bladeColor);
            shard.transform.localRotation = Quaternion.Euler(24f, i * 60f, 38f);
            Material m = i % 2 == 0 ? cyanGlow : pinkGlow;
            if (m != null) shard.GetComponent<Renderer>().material = m;
        }

        if (particles) AddParticles(root.transform, s, bladeColor);
        return root;
    }

    static void AddTrail(Transform root, int side, float s, Color bladeColor)
    {
        try
        {
            var go = new GameObject("AxeTrail");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(side * 0.72f * s, 0.54f * s, 0);
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.22f;
            tr.startWidth = 0.20f * s;
            tr.endWidth = 0.01f;
            tr.minVertexDistance = 0.03f;
            tr.autodestruct = false;
            Material mat = ShotFX.GlowMaterial(bladeColor, 1.6f, 0.55f);
            if (mat != null) tr.sharedMaterial = mat;
            tr.startColor = new Color(bladeColor.r, bladeColor.g, bladeColor.b, 0.75f);
            tr.endColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
        }
        catch { }
    }

    static void AddParticles(Transform root, float s, Color bladeColor)
    {
        try
        {
            var go = new GameObject("AxeParticles");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, 0.54f * s, 0);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 0.38f;
            main.startSize = 0.05f * s;
            main.maxParticles = 34;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(Cyan.r, Cyan.g, Cyan.b, 0.9f),
                new Color(bladeColor.r, bladeColor.g, bladeColor.b, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 18f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.46f * s;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Material mat = ShotFX.GlowMaterial(Cyan, 1.9f, 0.85f);
            if (mat != null) renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }
        catch { }
    }

    static GameObject Part(GameObject parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        Material m = DungeonCityVisuals.CreateMaterial(color);
        if (m != null) go.GetComponent<Renderer>().material = m;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }
}

// Kern-Ring dreht sich langsam um die Axt-Achse.
public class AxeRingSpin : MonoBehaviour
{
    void Update()
    {
        transform.Rotate(0f, 0f, 55f * Time.deltaTime, Space.Self);
    }
}

// Runen-Splitter kreisen um den Axtkopf und wippen.
public class AxeShardOrbit : MonoBehaviour
{
    public float radius = 0.5f;
    float baseY;
    void Awake() { baseY = transform.localPosition.y; }
    void Update()
    {
        transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.Self);
        Vector3 p = transform.localPosition;
        p.y = baseY + Mathf.Sin(Time.time * 2.6f) * radius * 0.12f;
        transform.localPosition = p;
    }
}
