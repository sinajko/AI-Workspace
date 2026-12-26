using System.Collections.Generic;
using UnityEngine;

// ============================================================
// DungeonAxe – klassische Streitaxt, sofort als Axt lesbar.
//
// Janis, 26.12. 20:43: "die axt ist richtiger muell sieht
// nichma aus wie ne axt". Die Sichel-Doppelklinge mit Orbit-
// Splittern war ueberdesignt. Jetzt echte Axt-Form: langer
// gerader Holzstiel mit Leder-Griffwicklung, oben ein klarer
// Axtkopf mit EINER grossen breiten Klinge (geschwungene
// Schneide), Hammer auf der Rueckseite, Auge/Keil wo der
// Stiel durch den Kopf geht. Neon nur als Akzent: leuchtende
// Cyan-Schneide, Pink-Energie-Linie in der Klinge, kleiner
// Kern im Kopf. Keine Splitter, Spiralen, Hoerner, Klauen.
// Griff am Ursprung, Kopf bei y = 0.54 (Animation wie bisher).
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

        Color wood = new Color(0.32f, 0.20f, 0.11f);
        Color woodDark = new Color(0.20f, 0.12f, 0.07f);
        Color leather = new Color(0.13f, 0.09f, 0.06f);
        Color steel = new Color(0.42f, 0.45f, 0.50f);
        Color steelDark = new Color(0.16f, 0.17f, 0.20f);
        Material pinkGlow = ShotFX.GlowMaterial(bladeColor, 2.0f, 0.97f);
        Material cyanGlow = ShotFX.GlowMaterial(Cyan, 2.6f, 0.97f);

        // ---- Stiel: lang, gerade, Holz. Von y=-0.75 bis 0.81,
        // ragt oben durch den Kopf (Auge) heraus. ----
        Part(root, PrimitiveType.Cylinder, "AxeHandle",
            new Vector3(0, 0.03f * s, 0), new Vector3(0.075f * s, 0.78f * s, 0.075f * s), wood);
        // Holzmaserung: zwei dunkle Ringe am oberen Stiel.
        for (int i = 0; i < 2; i++)
            Part(root, PrimitiveType.Cylinder, "AxeHandleRing",
                new Vector3(0, (-0.02f + i * 0.22f) * s, 0),
                new Vector3(0.082f * s, 0.016f * s, 0.082f * s), woodDark);
        // Leder-Griffwicklung im unteren Drittel.
        for (int i = 0; i < 5; i++)
            Part(root, PrimitiveType.Cylinder, "AxeGripWrap",
                new Vector3(0, (-0.66f + i * 0.105f) * s, 0),
                new Vector3(0.092f * s, 0.048f * s, 0.092f * s),
                i % 2 == 0 ? leather : woodDark);
        // Knaufkappe aus Stahl am Stielende.
        Part(root, PrimitiveType.Cylinder, "AxePommel",
            new Vector3(0, -0.78f * s, 0), new Vector3(0.10f * s, 0.045f * s, 0.10f * s), steelDark);

        // ---- Axtkopf: Auge (Stahlhuelse um den Stiel) + Keil ----
        Part(root, PrimitiveType.Cylinder, "AxeEye",
            new Vector3(0, 0.54f * s, 0), new Vector3(0.17f * s, 0.19f * s, 0.17f * s), steelDark);
        Part(root, PrimitiveType.Cube, "AxeWedge",
            new Vector3(0, 0.83f * s, 0), new Vector3(0.10f * s, 0.05f * s, 0.045f * s), steel);
        // Kleiner leuchtender Kern im Kopf, vorne + hinten.
        for (int fb = -1; fb <= 1; fb += 2)
        {
            var core = Part(root, PrimitiveType.Sphere, "AxeCore",
                new Vector3(0, 0.54f * s, fb * 0.085f * s),
                new Vector3(0.075f * s, 0.075f * s, 0.04f * s), bladeColor);
            if (pinkGlow != null) core.GetComponent<Renderer>().material = pinkGlow;
            core.AddComponent<AxeGlowPulse>();
        }

        // ---- Klinge: eine grosse breite Klinge auf +X, als
        // extrudiertes Profil mit geschwungener Schneide. ----
        Vector2[] bladeProfile =
        {
            new Vector2(0.02f, 0.84f),  // oben innen am Auge
            new Vector2(0.34f, 0.90f),  // Oberkante
            new Vector2(0.56f, 0.86f),  // obere Spitze (Toe)
            new Vector2(0.64f, 0.68f),  // Schneide woelbt sich raus
            new Vector2(0.65f, 0.50f),  // Schneide Mitte
            new Vector2(0.60f, 0.30f),
            new Vector2(0.50f, 0.16f),  // untere Spitze (Heel/Bart)
            new Vector2(0.30f, 0.24f),  // Unterkante
            new Vector2(0.04f, 0.30f),  // unten innen am Auge
        };
        Extruded(root, "AxeBlade", bladeProfile, 0.070f, s, steel);

        // Leuchtende Cyan-Schneide: schmaler Streifen entlang
        // der aeusseren Kante, minimal dicker als die Klinge.
        Vector2[] edgeProfile =
        {
            new Vector2(0.56f, 0.86f),
            new Vector2(0.64f, 0.68f),
            new Vector2(0.65f, 0.50f),
            new Vector2(0.60f, 0.30f),
            new Vector2(0.50f, 0.16f),
            new Vector2(0.44f, 0.22f),
            new Vector2(0.53f, 0.34f),
            new Vector2(0.57f, 0.50f),
            new Vector2(0.56f, 0.66f),
            new Vector2(0.49f, 0.80f),
        };
        GameObject edge = Extruded(root, "AxeEdge", edgeProfile, 0.082f, s, Cyan);
        if (cyanGlow != null) edge.GetComponent<Renderer>().material = cyanGlow;

        // Pink-Energie-Linie in der Klinge, parallel zur Schneide,
        // auf beiden Klingenseiten.
        Vector2[] lineOuter =
        {
            new Vector2(0.42f, 0.78f), new Vector2(0.49f, 0.64f),
            new Vector2(0.50f, 0.50f), new Vector2(0.46f, 0.36f),
            new Vector2(0.39f, 0.26f),
        };
        for (int fb = -1; fb <= 1; fb += 2)
        {
            for (int i = 0; i < lineOuter.Length - 1; i++)
            {
                Vector2 a = lineOuter[i], b = lineOuter[i + 1];
                Vector2 mid = (a + b) * 0.5f;
                float len = Vector2.Distance(a, b);
                float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                var seg = Part(root, PrimitiveType.Cube, "AxeEnergyLine",
                    new Vector3(mid.x * s, mid.y * s, fb * 0.040f * s),
                    new Vector3(len * s, 0.028f * s, 0.012f * s), bladeColor);
                seg.transform.localRotation = Quaternion.Euler(0, 0, ang);
                if (pinkGlow != null) seg.GetComponent<Renderer>().material = pinkGlow;
            }
        }

        // ---- Hammer auf der Rueckseite (-X) ----
        Part(root, PrimitiveType.Cube, "AxeHammerNeck",
            new Vector3(-0.14f * s, 0.54f * s, 0),
            new Vector3(0.16f * s, 0.20f * s, 0.15f * s), steel);
        Part(root, PrimitiveType.Cube, "AxeHammerFace",
            new Vector3(-0.26f * s, 0.54f * s, 0),
            new Vector3(0.09f * s, 0.30f * s, 0.19f * s), steelDark);

        if (trails) AddTrail(root.transform, s, bladeColor);
        if (particles) AddParticles(root.transform, s, bladeColor);
        return root;
    }

    // Flaches Profil (XY) in Z extrudieren: Vorder-/Rueckseite
    // als Faecher, Seitenwaende als Streifen. Kein Collider.
    static GameObject Extruded(GameObject parent, string name, Vector2[] profile, float thickness, float s, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        int n = profile.Length;
        float hz = thickness * 0.5f * s;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        // Vorderseite (+Z), Rueckseite (-Z), jeweils eigener
        // Vertex-Satz, damit die Kanten hart bleiben.
        for (int side = 0; side < 2; side++)
        {
            float z = side == 0 ? hz : -hz;
            int baseIdx = verts.Count;
            for (int i = 0; i < n; i++)
                verts.Add(new Vector3(profile[i].x * s, profile[i].y * s, z));
            // Profil laeuft im Uhrzeigersinn, daher Front (+Z)
            // umgekehrt wickeln, damit die Normale nach aussen zeigt.
            for (int i = 1; i < n - 1; i++)
            {
                if (side == 0) { tris.Add(baseIdx); tris.Add(baseIdx + i + 1); tris.Add(baseIdx + i); }
                else { tris.Add(baseIdx); tris.Add(baseIdx + i); tris.Add(baseIdx + i + 1); }
            }
        }
        // Seitenwaende.
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            int baseIdx = verts.Count;
            verts.Add(new Vector3(profile[i].x * s, profile[i].y * s, hz));
            verts.Add(new Vector3(profile[j].x * s, profile[j].y * s, hz));
            verts.Add(new Vector3(profile[j].x * s, profile[j].y * s, -hz));
            verts.Add(new Vector3(profile[i].x * s, profile[i].y * s, -hz));
            tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
            tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
        }
        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        Material m = DungeonCityVisuals.CreateMaterial(color);
        if (m != null) renderer.material = m;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static void AddTrail(Transform root, float s, Color bladeColor)
    {
        try
        {
            var go = new GameObject("AxeTrail");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0.62f * s, 0.52f * s, 0);
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.18f;
            tr.startWidth = 0.42f * s;
            tr.endWidth = 0.01f;
            tr.minVertexDistance = 0.03f;
            tr.autodestruct = false;
            Material mat = ShotFX.GlowMaterial(bladeColor, 1.4f, 0.45f);
            if (mat != null) tr.sharedMaterial = mat;
            tr.startColor = new Color(bladeColor.r, bladeColor.g, bladeColor.b, 0.55f);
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
            go.transform.localPosition = new Vector3(0.45f * s, 0.52f * s, 0);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.7f;
            main.startSpeed = 0.22f;
            main.startSize = 0.035f * s;
            main.maxParticles = 16;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(Cyan.r, Cyan.g, Cyan.b, 0.85f),
                new Color(bladeColor.r, bladeColor.g, bladeColor.b, 0.85f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.30f * s;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Material mat = ShotFX.GlowMaterial(Cyan, 1.7f, 0.8f);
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
