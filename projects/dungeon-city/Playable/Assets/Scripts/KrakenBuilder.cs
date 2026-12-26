using UnityEngine;
using System.Collections.Generic;

// Mech-Krake nach Konzept (kraken.jpg / „Neon Overlord"), Janis,
// 26.12.: großer gepanzerter Gunmetal-Dom mit Platten, Nieten und
// Hazard-Streifen, breites Cyan-Visor mit zwei großen runden Augen
// (Cyan-Ring, Pink-Pupille), lila Fleisch darunter, 8 dicke
// Tentakel als Segment-Ketten mit leuchtenden Saugnapf-Ringen an
// der Unterseite und eingerollten Spitzen. Von oben sofort als
// Krake erkennbar. Tentakel wellen sich, die vorderen schlagen
// periodisch zu, der Körper pulsiert. Kampfwerte/Logik unverändert
// (BossController in Enemies.cs), hier nur Aussehen + Animation.
// Kein 2D-Bild am Körper. Root bei y=0, nichts unter y=0.
public static class KrakenBuilder
{
    // Material that never falls back to Unity's default grey: if the
    // URP shader lookup fails, build a plain material with the
    // colour instead of leaving the part untextured grey. URP
    // first – „Standard" wäre in URP pink.
    static Material Mat(Color color, bool unlit)
    {
        var m = DungeonCityVisuals.CreateMaterial(color, unlit);
        if (m != null) return m;
        var shader = unlit ? DungeonCityVisuals.FindUnlitShader()
                           : DungeonCityVisuals.FindLitShader();
        if (shader == null) return null;
        var fallback = new Material(shader);
        if (fallback.HasProperty("_BaseColor")) fallback.SetColor("_BaseColor", color);
        if (fallback.HasProperty("_Color")) fallback.SetColor("_Color", color);
        return fallback;
    }

    // Geteilte Materialien (viele Teile, ein Material pro Sorte).
    static Material gunmetal, gunmetalDark, hazard, fleshFallback, cyanGlow, pinkGlow;
    static void EnsureMaterials(Color bodyColor, Color glowColor)
    {
        if (gunmetal == null) gunmetal = Mat(new Color(0.26f, 0.27f, 0.30f), false);
        if (gunmetalDark == null) gunmetalDark = Mat(new Color(0.14f, 0.14f, 0.16f), false);
        if (hazard == null) hazard = Mat(new Color(0.95f, 0.75f, 0.10f), false);
        if (fleshFallback == null) fleshFallback = Mat(bodyColor, false);
        if (cyanGlow == null) cyanGlow = Mat(new Color(0.15f, 0.85f, 1f), true);
        if (pinkGlow == null) pinkGlow = Mat(glowColor, true);
    }

    // bodyMaterial: prozedurale Krake-Haut (EnemySkinTextures) für
    // Fleisch-Teile (Mantel, Tentakel-Unterseite). Null = flache
    // Lila-Farbe als Fallback.
    public static GameObject Build(string name, float height, Color bodyColor, Color glowColor, Material bodyMaterial = null)
    {
        EnsureMaterials(bodyColor, glowColor);
        Material flesh = bodyMaterial != null ? bodyMaterial : fleshFallback;
        bool boss = height > 2f;
        float s = height / 3.4f; // Boss = Referenzgröße 1
        var root = new GameObject(name);
        // All visuals live under this child, so the animation never
        // fights the path follower, which rotates the root.
        var visual = new GameObject("KrakenVisual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0, 0.06f * s, 0);

        float domeY = height * 0.64f;
        float domeR = 0.95f * s;

        // --- Gepanzerter Dom (Kopf) ---
        Part(visual, PrimitiveType.Sphere, "Dome", new Vector3(0, domeY, 0),
            new Vector3(domeR * 2f, domeR * 1.72f, domeR * 2f), gunmetal);
        // Platten-Segmente oben drauf (abwechselnd hell/dunkel).
        int plates = boss ? 6 : 4;
        for (int i = 0; i < plates; i++)
        {
            float a = i * Mathf.PI * 2f / plates;
            var plate = Part(visual, PrimitiveType.Sphere, "DomePlate",
                new Vector3(Mathf.Cos(a) * domeR * 0.52f, domeY + domeR * 0.62f, Mathf.Sin(a) * domeR * 0.52f),
                new Vector3(domeR * 0.95f, domeR * 0.42f, domeR * 0.95f),
                i % 2 == 0 ? gunmetalDark : gunmetal);
            plate.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 24f, 0, -Mathf.Cos(a) * 24f);
        }
        // Luke oben mit Cyan-Licht.
        Part(visual, PrimitiveType.Cylinder, "Hatch", new Vector3(0, domeY + domeR * 0.86f, 0),
            new Vector3(0.42f * s, 0.14f * s, 0.42f * s), gunmetalDark);
        Part(visual, PrimitiveType.Sphere, "HatchLight", new Vector3(0, domeY + domeR * 0.95f, 0),
            new Vector3(0.13f * s, 0.13f * s, 0.13f * s), pinkGlow);
        // Hazard-Streifen-Band um den Dom-Äquator (Konzept).
        int stripes = boss ? 16 : 10;
        for (int i = 0; i < stripes; i++)
        {
            float a = i * Mathf.PI * 2f / stripes;
            var stripe = Part(visual, PrimitiveType.Cube, "HazardStripe",
                new Vector3(Mathf.Cos(a) * domeR * 0.99f, domeY - domeR * 0.18f, Mathf.Sin(a) * domeR * 0.99f),
                new Vector3(0.20f * s, 0.16f * s, 0.06f * s),
                i % 2 == 0 ? hazard : gunmetalDark);
            stripe.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 18f);
        }
        // Nieten entlang der Platten-Naht (nur Boss, Performance).
        if (boss)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                Part(visual, PrimitiveType.Sphere, "Rivet",
                    new Vector3(Mathf.Cos(a) * domeR * 0.88f, domeY + domeR * 0.30f, Mathf.Sin(a) * domeR * 0.88f),
                    new Vector3(0.07f * s, 0.07f * s, 0.07f * s), gunmetalDark);
            }
        }

        // --- Gesicht: Visor + große runde Augen ---
        Part(visual, PrimitiveType.Sphere, "Visor", new Vector3(0, domeY - domeR * 0.05f, domeR * 0.78f),
            new Vector3(domeR * 1.45f, domeR * 0.52f, domeR * 0.55f), cyanGlow);
        var pupils = new List<Transform>();
        for (int side = -1; side <= 1; side += 2)
        {
            Part(visual, PrimitiveType.Sphere, "EyeRing",
                new Vector3(side * domeR * 0.42f, domeY - domeR * 0.02f, domeR * 0.92f),
                new Vector3(0.34f * s, 0.34f * s, 0.18f * s), cyanGlow);
            var pupil = Part(visual, PrimitiveType.Sphere, "Pupil",
                new Vector3(side * domeR * 0.42f, domeY - domeR * 0.02f, domeR * 1.0f),
                new Vector3(0.17f * s, 0.17f * s, 0.12f * s), pinkGlow);
            pupils.Add(pupil.transform);
            // Ohr-Scheiben an den Seiten (Konzept).
            var ear = Part(visual, PrimitiveType.Cylinder, "EarDisc",
                new Vector3(side * domeR * 1.02f, domeY - domeR * 0.10f, 0),
                new Vector3(0.36f * s, 0.10f * s, 0.36f * s), gunmetalDark);
            ear.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            Part(visual, PrimitiveType.Sphere, "EarLight",
                new Vector3(side * domeR * 1.08f, domeY - domeR * 0.10f, 0),
                new Vector3(0.11f * s, 0.11f * s, 0.11f * s), cyanGlow);
        }
        // Mund-/Kieferplatte unter dem Visor, lila Fleisch.
        Part(visual, PrimitiveType.Sphere, "Jaw", new Vector3(0, domeY - domeR * 0.55f, domeR * 0.45f),
            new Vector3(domeR * 1.15f, domeR * 0.55f, domeR * 0.9f), flesh);

        // --- Mantel-Rock über den Tentakel-Ansätzen ---
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f + Mathf.PI / 8f;
            var skirt = Part(visual, PrimitiveType.Sphere, "MantleSkirt",
                new Vector3(Mathf.Cos(a) * domeR * 0.78f, domeY - domeR * 0.78f, Mathf.Sin(a) * domeR * 0.78f),
                new Vector3(0.62f * s, 0.30f * s, 0.62f * s), flesh);
            skirt.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 30f, 0, -Mathf.Cos(a) * 30f);
        }

        // --- 8 Tentakel als Segment-Ketten mit Saugnäpfen ---
        var anim = root.AddComponent<KrakenAnim>();
        anim.visual = visual.transform;
        anim.pupils = pupils.ToArray();
        anim.scaleRef = s;
        int segs = boss ? 7 : 5;
        for (int t = 0; t < 8; t++)
        {
            float a = t * Mathf.PI * 2f / 8f + Mathf.PI / 8f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var pivot = new GameObject("Tentacle" + t);
            pivot.transform.SetParent(visual.transform, false);
            pivot.transform.localPosition = dir * domeR * 0.72f + new Vector3(0, domeY - domeR * 0.85f, 0);
            pivot.transform.localRotation = Quaternion.LookRotation(dir);

            var segTransforms = new List<Transform>();
            var segBase = new List<Vector3>();
            for (int i = 0; i < segs; i++)
            {
                float f = (float)i / (segs - 1); // 0 Ansatz .. 1 Spitze
                // Kurve: erst raus, dann runter, Spitze rollt hoch.
                float outDist = f * 1.55f * s;
                float down = -Mathf.Sin(Mathf.Min(f * 1.25f, 1f) * Mathf.PI * 0.5f) * (domeY - domeR * 0.85f - 0.22f * s)
                             + Mathf.Pow(Mathf.Max(0f, f - 0.75f) / 0.25f, 2f) * 0.30f * s;
                float r = Mathf.Lerp(0.40f, 0.13f, f) * s;
                Vector3 pos = new Vector3(0, down, outDist);
                // Oben gepanzert (Gunmetal), unten lila Fleisch.
                Material segMat = f < 0.35f ? gunmetalDark : flesh;
                var seg = Part(pivot, PrimitiveType.Sphere, "Seg" + i, pos,
                    new Vector3(r * 2f, r * 1.8f, r * 2.3f), segMat);
                segTransforms.Add(seg.transform);
                segBase.Add(pos);
                // Saugnapf-Ringe an der Unterseite (leuchtend).
                if (i >= 1 && (boss || i % 2 == 1))
                {
                    var sucker = Part(seg, PrimitiveType.Cylinder, "Sucker",
                        new Vector3(0, -0.42f, 0.10f), new Vector3(0.55f, 0.16f, 0.55f),
                        i % 2 == 0 ? cyanGlow : pinkGlow);
                    sucker.transform.localRotation = Quaternion.Euler(18f, 0, 0);
                }
            }
            // Leuchtende Spitze.
            var tip = Part(pivot, PrimitiveType.Sphere, "Tip",
                segBase[segs - 1] + new Vector3(0, 0.10f * s, 0.16f * s),
                new Vector3(0.14f * s, 0.14f * s, 0.14f * s), pinkGlow);
            segTransforms.Add(tip.transform);
            segBase.Add(tip.transform.localPosition);

            anim.tentacles.Add(new KrakenAnim.Tentacle
            {
                pivot = pivot.transform,
                segs = segTransforms.ToArray(),
                basePos = segBase.ToArray(),
                angle = a
            });
        }
        return root;
    }

    static GameObject Part(GameObject parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());
        if (mat != null) go.GetComponent<Renderer>().material = mat;
        return go;
    }
}

// Tentakel-Wellen, Körper-Puls, Zuschlagen der vorderen Tentakel.
// Liest nur die Root-Bewegung (Dash = Geschwindigkeitsspitze) und
// die Spieler-Nähe – Kampf-Logik bleibt unangetastet.
public class KrakenAnim : MonoBehaviour
{
    public class Tentacle
    {
        public Transform pivot;
        public Transform[] segs;
        public Vector3[] basePos;
        public float angle;
    }

    public Transform visual;
    public Transform[] pupils;
    public float scaleRef = 1f;
    public readonly List<Tentacle> tentacles = new List<Tentacle>();

    Vector3 lastPos;
    Vector3 smoothVel;
    float phase;
    float slamTimer = 2f;
    float slamT = 1f; // 1 = kein Schlag läuft
    Transform player;

    void Start()
    {
        lastPos = transform.position;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        Vector3 rawVel = (transform.position - lastPos) / dt;
        lastPos = transform.position;
        // Geglättet (20:10): Neigung/Pupillen zittern nicht mehr
        // bei jedem Frame-Sprung, Dash bleibt lesbar.
        smoothVel = Vector3.Lerp(smoothVel, rawVel, dt * 6f);
        Vector3 vel = smoothVel;
        float speed = vel.magnitude;
        phase += dt * (1.6f + speed * 0.55f);

        // Körper: Atmen/Pulsieren + Schwebe-Wippen, Neigung in
        // Bewegungsrichtung (lokal, Root dreht sich zum Ziel).
        if (visual != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 2.1f) * 0.02f;
            visual.localScale = new Vector3(pulse, 1f + Mathf.Sin(Time.time * 2.1f) * 0.03f, pulse);
            visual.localPosition = new Vector3(0,
                0.06f * scaleRef + Mathf.Sin(Time.time * 1.7f) * 0.05f * scaleRef, 0);
            Vector3 localVel = transform.InverseTransformDirection(vel);
            visual.localRotation = Quaternion.Euler(
                Mathf.Clamp(localVel.z * 1.6f, -9f, 9f), 0,
                Mathf.Clamp(-localVel.x * 1.6f, -9f, 9f));
        }
        // Pupillen pulsieren; beim Dash (schnell) größer = wütend.
        if (pupils != null)
        {
            float angry = Mathf.Clamp01((speed - 4f) / 6f);
            float ps = 1f + Mathf.Sin(Time.time * 3.2f) * 0.12f + angry * 0.45f;
            foreach (var pupil in pupils)
                if (pupil != null) pupil.localScale = new Vector3(0.17f * scaleRef * ps, 0.17f * scaleRef * ps, 0.12f * scaleRef);
        }

        // Zuschlagen: vordere Tentakel heben und knallen runter,
        // wenn der Spieler nah ist. Nur Optik.
        float playerDist = player != null ? Vector3.Distance(player.position, transform.position) : 999f;
        slamTimer -= dt;
        if (slamTimer <= 0f && playerDist < 10f && slamT >= 1f)
        {
            slamT = 0f;
            slamTimer = Random.Range(2.2f, 3.6f);
        }
        float slamLift = 0f;
        if (slamT < 1f)
        {
            slamT = Mathf.Min(1f, slamT + dt / 0.55f);
            // Hoch (0..0.45), runterknallen (0.45..0.65), erholen.
            if (slamT < 0.45f) slamLift = Mathf.SmoothStep(0f, 1f, slamT / 0.45f);
            else if (slamT < 0.65f) slamLift = 1f - Mathf.SmoothStep(0f, 1f, (slamT - 0.45f) / 0.2f) * 1.25f;
            else slamLift = -0.25f * (1f - (slamT - 0.65f) / 0.35f);
        }

        // Tentakel-Wellen: Sinus läuft vom Ansatz zur Spitze,
        // Amplitude wächst zur Spitze. Beim Dash ziehen sie nach.
        float trail = Mathf.Clamp01(speed / 10f) * 0.35f * scaleRef;
        for (int t = 0; t < tentacles.Count; t++)
        {
            var tent = tentacles[t];
            // Vordere Tentakel = Richtung +Z lokal (Spieler-Seite).
            bool front = Mathf.Sin(tent.angle) > 0.55f;
            for (int i = 0; i < tent.segs.Length; i++)
            {
                if (tent.segs[i] == null) continue;
                float f = (float)i / Mathf.Max(1, tent.segs.Length - 1);
                float wave = Mathf.Sin(phase * 2.2f - i * 0.85f + t * 1.7f);
                float amp = f * f * 0.16f * scaleRef;
                Vector3 pos = tent.basePos[i];
                pos.x += wave * amp;
                pos.y += Mathf.Cos(phase * 1.9f - i * 0.7f + t) * amp * 0.55f;
                pos.z -= trail * f;
                if (front && slamLift != 0f)
                    pos.y += slamLift * f * 0.85f * scaleRef;
                // Tentakel-Spitzen nie unter den Boden (20:10).
                pos.y = Mathf.Max(pos.y, 0.10f * scaleRef);
                tent.segs[i].localPosition = pos;
            }
        }
    }
}
