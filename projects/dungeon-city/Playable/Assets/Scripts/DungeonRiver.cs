// Fluss nach Janis' Bild (27.12. 16:36): See oben links auf
// erhoehtem Terrain, Bach runter, quer durch die Mitte, hoch
// rechts, runter und unten raus. Wasser fliesst (UV-Scroll in
// Fliessrichtung), Flussbett-Textur CC0 Poly Haven
// river_small_rocks (QUELLEN-FLUSS.txt). Bruecken ueberall,
// wo der Fluss Janis' Wege kreuzt.
using UnityEngine;
using System.Collections.Generic;

public class RiverFlow : MonoBehaviour
{
    public Material waterMat;
    void Update()
    {
        if (waterMat == null) return;
        float t = Time.time * 0.45f;
        waterMat.mainTextureOffset = new Vector2(0f, -t);
        if (waterMat.HasProperty("_BumpMap"))
            waterMat.SetTextureOffset("_BumpMap", new Vector2(0.03f * t, -t * 1.4f));
    }
}

public static class DungeonRiver
{
    // Welt-Polylinie (x,z), See Nordwest -> Ausgang Sueden.
    static readonly Vector2[] Line =
    {
        // Start IM See (Janis 17:05: Fluss muss am See sein,
        // Wasser laeuft vom See da lang) - kein Abstand
        // zwischen See-Zunge und Flussband.
        new Vector2(19.6f,158f), new Vector2(19.6f,150f),
        new Vector2(18f,120f),
        new Vector2(19f,92f), new Vector2(23f,62f),
        new Vector2(35f,54f), new Vector2(55f,58f),
        new Vector2(79f,73f), new Vector2(99f,76f),
        new Vector2(104f,92f), new Vector2(103f,122f),
        new Vector2(105f,152f), new Vector2(111f,167f),
        new Vector2(127f,170f), new Vector2(140f,166f),
        new Vector2(142f,140f), new Vector2(141f,95f),
        new Vector2(142f,50f), new Vector2(135f,22f),
        new Vector2(117f,14f), new Vector2(99f,13f),
        new Vector2(95f,2f), new Vector2(96f,-8f),
    };

    // See-Form exakt aus Janis' Bild (27.12. 16:36, Overlay-
    // Check): grosse Flaeche Nordwest bis an West-/Nordrand,
    // Ostufer schraeg zur Suedost-Spitze (39,3/153,2), gerade
    // Suedkante z=153, Bach-Zunge bei x=18..21 nach Sueden.
    // Janis 17:05: "der see ist nichtmal so wie ich ihn
    // gezeichnet habe" - vorher Ellipse (Mitte 8/178, 42x38).
    static readonly Vector2[] LakeShape =
    {
        new Vector2(-4f,195f), new Vector2(18f,194.5f),
        new Vector2(31f,193f), new Vector2(33.5f,188f),
        new Vector2(33.5f,180f), new Vector2(34.8f,170f),
        new Vector2(36.5f,163f), new Vector2(38.5f,156f),
        new Vector2(39.3f,153.2f), new Vector2(22f,153.2f),
        new Vector2(21.2f,149.5f), new Vector2(18f,149.5f),
        new Vector2(17.5f,153.2f), new Vector2(8f,153.5f),
        new Vector2(2f,153.3f), new Vector2(-1f,155f),
        new Vector2(-3f,160f), new Vector2(-3.5f,172f),
        new Vector2(-4f,185f),
    };

    // Im Editor (Bearbeiten-Modus) muss sofort geloescht
    // werden, sonst bleiben Collider in der Szene.
    static void DestroyObject(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }

    static float DistToLine(float x, float z)
    {
        return DistToLine(x, z, out _);
    }

    // Abstand + Fortschritt (0 am See, 1 am Ausgang) des
    // naechsten Linienpunkts - Gemini-Fix 27.12.: Flussbett
    // muss der Wasserhoehe am jeweiligen Punkt folgen.
    static float DistToLine(float x, float z, out float progress)
    {
        float best = 1e9f;
        progress = 0f;
        float total = 0f;
        for (int i = 0; i < Line.Length - 1; i++)
            total += Vector2.Distance(Line[i], Line[i + 1]);
        float acc = 0f;
        for (int i = 0; i < Line.Length - 1; i++)
        {
            Vector2 a = Line[i], b = Line[i + 1];
            Vector2 ab = b - a;
            float len = ab.magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(
                new Vector2(x, z) - a, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(new Vector2(x, z), a + ab * t);
            if (d < best)
            {
                best = d;
                progress = total > 0f
                    ? (acc + len * t) / total : 0f;
            }
            acc += len;
        }
        return best;
    }

    static float Smooth(float a, float b, float v)
    {
        float t = Mathf.Clamp01((v - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    // Abstand zur See-Form, negativ = im See.
    static float LakeSignedDist(float x, float z)
    {
        var pt = new Vector2(x, z);
        float best = 1e9f;
        bool inside = false;
        for (int i = 0, j = LakeShape.Length - 1;
             i < LakeShape.Length; j = i++)
        {
            Vector2 a = LakeShape[j], b = LakeShape[i];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pt - a, ab)
                                    / ab.sqrMagnitude);
            best = Mathf.Min(best, Vector2.Distance(pt, a + ab * t));
            if ((a.y > z) != (b.y > z)
                && x < (b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside ? -best : best;
    }

    // Terrain: Erhebung unter/um den See (Ufer +2,4 m, Becken
    // 1,55 m, Wasser 2,02 m - Wasser kann zum Bach fliessen),
    // Flussbett -0,8 m eingeschnitten, Rest eben.
    public static float HeightAtWorld(float x, float z)
    {
        float sd = LakeSignedDist(x, z);
        float lake;
        if (sd < 0f)
            lake = 1.55f + 0.85f * Smooth(-6f, 0f, sd);
        else
            lake = 2.4f * (1f - Smooth(0f, 14f, sd));
        float d = DistToLine(x, z, out float prog);
        // Gemini-Fix 27.12.: Bett 0,55 m unter der Wasserhoehe
        // am Punkt (vorher fest -0,8 m, Wasser schwebte in der
        // Mitte ~1,7 m ueber dem Bett). Nur absenken, nie
        // Ufer anheben.
        float bedY = WaterY(prog) - 0.55f;
        float h = lake;
        float blended = Mathf.Lerp(bedY, h, Smooth(2.2f, 6.5f, d));
        h = Mathf.Min(h, blended);
        // Bach-Auslauf: Kerbe durchs Suedufer bei x=18..21,
        // damit See und Flussband nahtlos ineinander laufen.
        if (z < 157f && z > 138f)
        {
            float od = Mathf.Abs(x - 19.6f);
            float cut = 1f - Smooth(2.2f, 5.5f, od);
            float bed = Mathf.Lerp(1.45f, 0.4f,
                                   Smooth(154f, 140f, z));
            h = Mathf.Lerp(h, Mathf.Min(h, bed), cut);
        }
        return h;
    }

    // See-Wasserhoehe, eine Quelle fuer See + Fluss-Auslauf.
    public const float LakeWaterY = 2.02f;

    static float WaterY(float progress)
    {
        // Gemini-Fix 27.12.: am See-Auslauf exakt auf
        // LakeWaterY (2,02 m) angekoppelt, erste Strecke flach
        // wie der See, dann stetig runter zum Ausgang.
        float t = Mathf.Clamp01((progress - 0.02f) / 0.98f);
        return Mathf.Lerp(LakeWaterY, -0.25f,
            t * t * (3f - 2f * t));
    }

    // Einheitliche Bodenabfrage (Gemini-Fix 27.12.): Boden-
    // Mesh folgt dieser Hoehe, also fragen Failsafe + Co.
    // hier statt DungeonHeight (Huegel-Funktion).
    public static float GroundHeightAtWorld(float x, float z)
    {
        return HeightAtWorld(x, z);
    }

    public static void Build(Transform parent)
    {
        var root = new GameObject("Fluss");
        root.transform.SetParent(parent, false);

        var bedTex = Resources.Load<Texture2D>("DungeonCity/riverbed_diff");
        var norTex = Resources.Load<Texture2D>("DungeonCity/riverbed_nor");
        if (bedTex != null) bedTex.wrapMode = TextureWrapMode.Repeat;
        if (norTex != null) norTex.wrapMode = TextureWrapMode.Repeat;

        var bedMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (bedTex != null) bedMat.mainTexture = bedTex;
        bedMat.color = new Color(0.55f, 0.60f, 0.58f);
        bedMat.SetFloat("_Smoothness", 0.35f);
        // Janis 27.12. 17:01: "fluesse sehe ich keine" - Band
        // war von oben wegge-cullt. Doppelseitig als Sicherung.
        bedMat.SetFloat("_Cull", 0f);

        var waterMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        waterMat.color = new Color(0.05f, 0.42f, 0.62f, 0.82f);
        waterMat.SetFloat("_Cull", 0f);
        if (norTex != null)
        {
            waterMat.SetTexture("_BumpMap", norTex);
            waterMat.EnableKeyword("_NORMALMAP");
        }
        waterMat.SetFloat("_Smoothness", 0.92f);
        waterMat.SetFloat("_Surface", 1f);
        waterMat.SetFloat("_Blend", 0f);
        waterMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        waterMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        waterMat.SetInt("_ZWrite", 0);
        waterMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        waterMat.renderQueue = 3000;
        var flow = root.AddComponent<RiverFlow>();
        flow.waterMat = waterMat;

        // Punkte verdichten (alle ~3 m), Fortschritt fuer Hoehe.
        var pts = new List<Vector2>();
        float total = 0f;
        for (int i = 0; i < Line.Length - 1; i++)
            total += Vector2.Distance(Line[i], Line[i + 1]);
        float acc = 0f;
        var prog = new List<float>();
        for (int i = 0; i < Line.Length - 1; i++)
        {
            float len = Vector2.Distance(Line[i], Line[i + 1]);
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / 3f));
            for (int k = 0; k < steps; k++)
            {
                pts.Add(Vector2.Lerp(Line[i], Line[i + 1], (float)k / steps));
                prog.Add((acc + len * k / steps) / total);
            }
            acc += len;
        }
        pts.Add(Line[Line.Length - 1]); prog.Add(1f);

        BuildRibbon(root.transform, pts, prog, 6.2f, -0.45f, bedMat, "Flussbett");
        BuildRibbon(root.transform, pts, prog, 4.4f, 0f, waterMat, "FlussWasser");

        // See Nordwest: Polygon exakt wie gezeichnet statt
        // Ellipse, Wasser auf 2,02 m ueber dem Becken.
        BuildLake(root.transform, waterMat);

        BuildWaterObstacles(root.transform);
        int bridges = BuildBridges(root.transform);
        Debug.Log("Dungeon City: Fluss gebaut (See NW, fliesst, "
            + bridges + " Bruecken an Weg-Kreuzungen).");
    }

    // See als flaches Polygon-Mesh (Ear-Clipping), UV in
    // Weltkoordinaten, damit die Fliess-Textur passt.
    static void BuildLake(Transform parent, Material mat)
    {
        int n = LakeShape.Length;
        var verts = new Vector3[n];
        var uvs = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            verts[i] = new Vector3(LakeShape[i].x, LakeWaterY,
                                   LakeShape[i].y);
            uvs[i] = LakeShape[i] / 4f;
        }
        var idx = new List<int>();
        for (int i = 0; i < n; i++) idx.Add(i);
        var tris = new List<int>();
        int guard = 0;
        while (idx.Count > 3 && guard++ < 1000)
        {
            bool clipped = false;
            for (int i = 0; i < idx.Count; i++)
            {
                int a = idx[(i + idx.Count - 1) % idx.Count];
                int b = idx[i];
                int c = idx[(i + 1) % idx.Count];
                Vector2 pa = LakeShape[a], pb = LakeShape[b],
                        pc = LakeShape[c];
                // Polygon ist im Uhrzeigersinn (x rechts, z hoch
                // gesehen gegen den Uhrzeiger im XZ-Plan) -
                // konvex, wenn Kreuzprodukt negativ.
                float cross = (pb.x - pa.x) * (pc.y - pa.y)
                            - (pb.y - pa.y) * (pc.x - pa.x);
                if (cross >= 0f) continue;
                bool ear = true;
                foreach (int k in idx)
                {
                    if (k == a || k == b || k == c) continue;
                    if (PointInTri(LakeShape[k], pa, pb, pc))
                    { ear = false; break; }
                }
                if (!ear) continue;
                tris.Add(a); tris.Add(b); tris.Add(c);
                idx.RemoveAt(i);
                clipped = true;
                break;
            }
            if (!clipped) break;
        }
        if (idx.Count == 3)
        { tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]); }
        var mesh = new Mesh { name = "SeeWasser" };
        mesh.vertices = verts; mesh.uv = uvs;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("SeeWasser");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var rend = go.AddComponent<MeshRenderer>();
        rend.sharedMaterial = mat;
        rend.receiveShadows = true;
    }

    static bool PointInTri(Vector2 p, Vector2 a, Vector2 b,
                           Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y)
                 - (a.x - b.x) * (p.y - b.y);
        float d2 = (p.x - c.x) * (b.y - c.y)
                 - (b.x - c.x) * (p.y - c.y);
        float d3 = (p.x - a.x) * (c.y - a.y)
                 - (c.x - a.x) * (p.y - a.y);
        bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
        bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(neg && pos);
    }

    static void BuildRibbon(Transform parent, List<Vector2> pts,
        List<float> prog, float width, float yOff, Material mat, string name)
    {
        int n = pts.Count;
        var verts = new Vector3[n * 2];
        var uvs = new Vector2[n * 2];
        var tris = new List<int>();
        float dist = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector2 dir = (i < n - 1 ? pts[i + 1] - pts[i]
                                     : pts[i] - pts[i - 1]).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            if (i > 0) dist += Vector2.Distance(pts[i], pts[i - 1]);
            float y = WaterY(prog[i]) + yOff;
            Vector2 l = pts[i] - side * width * 0.5f;
            Vector2 r = pts[i] + side * width * 0.5f;
            verts[i * 2] = new Vector3(l.x, y, l.y);
            verts[i * 2 + 1] = new Vector3(r.x, y, r.y);
            uvs[i * 2] = new Vector2(0f, dist / 4f);
            uvs[i * 2 + 1] = new Vector2(1f, dist / 4f);
            if (i < n - 1)
            {
                int a = i * 2;
                // Reihenfolge so, dass die Flaeche nach OBEN zeigt
                // (vorher Normalen nach unten = unsichtbar).
                tris.Add(a); tris.Add(a + 1); tris.Add(a + 2);
                tris.Add(a + 1); tris.Add(a + 3); tris.Add(a + 2);
            }
        }
        var mesh = new Mesh { name = name };
        mesh.vertices = verts; mesh.uv = uvs;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var rend = go.AddComponent<MeshRenderer>();
        rend.sharedMaterial = mat;
        rend.receiveShadows = true;
    }

    static bool SegIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d,
        out Vector2 hit)
    {
        hit = Vector2.zero;
        Vector2 r = b - a, s = d - c;
        float den = r.x * s.y - r.y * s.x;
        if (Mathf.Abs(den) < 0.0001f) return false;
        float t = ((c.x - a.x) * s.y - (c.y - a.y) * s.x) / den;
        float u = ((c.x - a.x) * r.y - (c.y - a.y) * r.x) / den;
        if (t < 0f || t > 1f || u < 0f || u > 1f) return false;
        hit = a + r * t;
        return true;
    }

    // Wasser als Hindernis (Gemini-Fix 27.12.): NavMesh-
    // Obstacles entlang Fluss + See, damit Gegner-Wegfindung
    // Wasser meidet und Bruecken nutzt. Eigenes Grid bleibt
    // unberuehrt, Obstacles wirken aufs NavMesh.
    static void BuildWaterObstacles(Transform parent)
    {
        for (int i = 0; i < Line.Length - 1; i++)
        {
            Vector2 a = Line[i], b = Line[i + 1];
            Vector2 mid = (a + b) * 0.5f;
            Vector2 dir = (b - a).normalized;
            var go = new GameObject("WasserObstacle");
            go.transform.SetParent(parent, false);
            float prog = (float)i / (Line.Length - 1);
            go.transform.position = new Vector3(mid.x,
                WaterY(prog) - 0.5f, mid.y);
            go.transform.rotation = Quaternion.Euler(0f,
                Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0f);
            var obs = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obs.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obs.size = new Vector3(4.4f, 2f,
                Vector2.Distance(a, b) + 1f);
            obs.carving = true;
        }
        var lake = new GameObject("SeeObstacle");
        lake.transform.SetParent(parent, false);
        lake.transform.position = new Vector3(15f,
            LakeWaterY - 0.5f, 175f);
        var lakeObs =
            lake.AddComponent<UnityEngine.AI.NavMeshObstacle>();
        lakeObs.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
        lakeObs.size = new Vector3(30f, 2f, 32f);
        lakeObs.carving = true;
    }

    static int BuildBridges(Transform parent)
    {
        var wood = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        wood.color = new Color(0.42f, 0.28f, 0.16f);
        var dark = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        dark.color = new Color(0.30f, 0.19f, 0.11f);
        var placed = new List<Vector2>();
        int count = 0;
        foreach (var path in DungeonPaths.DrawingLines)
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 pa = new Vector2(LevelPhase.ScaleX(path[i].x),
                                         LevelPhase.ScaleZ(path[i].y));
                Vector2 pb = new Vector2(LevelPhase.ScaleX(path[i + 1].x),
                                         LevelPhase.ScaleZ(path[i + 1].y));
                for (int j = 0; j < Line.Length - 1; j++)
                {
                    if (!SegIntersect(pa, pb, Line[j], Line[j + 1],
                            out Vector2 hit)) continue;
                    bool near = false;
                    foreach (var q in placed)
                        if (Vector2.Distance(q, hit) < 9f) near = true;
                    if (near) continue;
                    placed.Add(hit);
                    Vector2 dir = (pb - pa).normalized;
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    // Gemini-Fix 27.12.: Deck buendig zu beiden
                    // Ufern (Hoehe an den Enden messen, leichte
                    // Neigung), statt fest +0,85 m ueber Bett.
                    Vector2 endA = hit - dir * 4.2f;
                    Vector2 endB = hit + dir * 4.2f;
                    float bankA = HeightAtWorld(endA.x, endA.y);
                    float bankB = HeightAtWorld(endB.x, endB.y);
                    float deckY = (bankA + bankB) * 0.5f + 0.12f;
                    float pitch = -Mathf.Atan2(bankB - bankA, 8.4f)
                        * Mathf.Rad2Deg;
                    var bridge = new GameObject("Bruecke");
                    bridge.transform.SetParent(parent, false);
                    bridge.transform.position = new Vector3(
                        hit.x, deckY - 0.09f, hit.y);
                    bridge.transform.rotation =
                        Quaternion.Euler(pitch, yaw, 0f);
                    // EIN durchgehender Geh-Collider pro Bruecke
                    // (vorher 7 Planken-Collider mit Luecken).
                    var deck = bridge.AddComponent<BoxCollider>();
                    deck.center = Vector3.zero;
                    deck.size = new Vector3(3.4f, 0.18f, 8.4f);
                    // Seiten-Stopper unsichtbar, damit niemand
                    // seitlich von der Bruecke faellt.
                    foreach (float sx in new[] { -1.65f, 1.65f })
                    {
                        var stop = new GameObject("SeitenStopper");
                        stop.transform.SetParent(bridge.transform, false);
                        stop.transform.localPosition =
                            new Vector3(sx, 0.5f, 0f);
                        var sc = stop.AddComponent<BoxCollider>();
                        sc.size = new Vector3(0.15f, 1.0f, 8.4f);
                    }
                    // Deck aus Planken quer zum Fluss, entlang Weg,
                    // nur Optik ohne eigene Collider.
                    for (int p = -3; p <= 3; p++)
                    {
                        var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        plank.name = "Planke";
                        plank.transform.SetParent(bridge.transform, false);
                        plank.transform.localPosition = new Vector3(0f, 0f, p * 1.05f);
                        plank.transform.localScale = new Vector3(3.4f, 0.18f, 0.95f);
                        plank.GetComponent<Renderer>().sharedMaterial =
                            p % 2 == 0 ? wood : dark;
                        DestroyObject(plank.GetComponent<Collider>());
                    }
                    // Gelaender + Pfosten.
                    foreach (float sx in new[] { -1.6f, 1.6f })
                    {
                        var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        rail.name = "Gelaender";
                        rail.transform.SetParent(bridge.transform, false);
                        rail.transform.localPosition = new Vector3(sx, 0.85f, 0f);
                        rail.transform.localScale = new Vector3(0.12f, 0.12f, 7.4f);
                        rail.GetComponent<Renderer>().sharedMaterial = dark;
                        DestroyObject(rail.GetComponent<Collider>());
                        foreach (float pz in new[] { -3.4f, 0f, 3.4f })
                        {
                            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            post.name = "Pfosten";
                            post.transform.SetParent(bridge.transform, false);
                            post.transform.localPosition =
                                new Vector3(sx, 0.4f, pz);
                            post.transform.localScale =
                                new Vector3(0.16f, 0.9f, 0.16f);
                            post.GetComponent<Renderer>().sharedMaterial = dark;
                            DestroyObject(post.GetComponent<Collider>());
                        }
                    }
                    count++;
                }
            }
        return count;
    }
}
