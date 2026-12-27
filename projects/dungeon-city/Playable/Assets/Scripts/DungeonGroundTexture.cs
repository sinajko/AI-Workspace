using UnityEngine;

// Eine große Boden-Textur für das ganze Level (Janis, 26.12.:
// „Müssen das alles einzelne Texturen sein, auch der Boden, oder
// kannst du da nicht eine Textur draus machen?" + „Wenn es Wiese
// sein soll, dann mach bitte Wiese draus").
//
// Statt 200 Boden-Kacheln + hunderten grünen Scheiben (die sahen
// aus wie aufgemalte Kreise) wird EINE prozedurale Textur für
// beide Hallen erzeugt (120 x 60 m, 2048 x 1024 px = ca. 17 px/m,
// mobile-ready) und auf die zwei Bodenflächen gelegt (West =
// linke Textur-Hälfte, Ost = rechte Hälfte, gleiche Textur).
// Eingemalt sind Wiese, Moos, Erde und Boden-Variation mit
// weichen Übergängen (Value-Noise in mehreren Oktaven):
// - West-Halle (Stadt): mehr Wiese, wärmeres Grün, trockene
//   Stellen; Ost-Halle (Wildnis): dunkleres Moos, kälter.
// - Um Steinwege, Flüsse, Häuser, Türme, Markt, Friedhof, Ruinen
//   und Lava herum ist Erde statt Wiese (Maske aus den echten
//   Weg-Segmenten und Flusslinien, weich auslaufend).
// Die Steinwege bleiben 3D-Platten darüber, die Flüsse bleiben
// Wasser darüber – darunter malt die Textur nur Erde/Ufer.
// 3D-Grasbüschel und Pack-Gras stehen zusätzlich auf der Wiese
// (ReturnalBiome), damit es von oben sofort als Wiese liest.
//
// Erzeugt wird beim Level-Build (Editor: „Level in Szene bauen",
// die Textur wird mit der Szene gespeichert; Laufzeit ohne
// Szenen-Level: FloorController ruft Apply nach dem Bau beider
// Hallen). Die Maske ist niedrig aufgelöst (512 x 256), die
// Farb-Noise läuft über die volle Textur – Erzeugung dauert
// deutlich unter einer Sekunde bis wenige Sekunden, kein Hänger.
public static class DungeonGroundTexture
{
    public const int TextureWidth = 2048;
    public const int TextureHeight = 2560; // 160x200 m
    // Welt-Bereich aller vier Hallen (Map doppelt so groß,
    // Janis 26.12. 19:41): x/z -3..117, eine Textur für alles,
    // jede Halle ein Quadrant (2048x2048 = ca. 17 px/m wie
    // vorher, mobile-ready).
    const float MinX = -4f, MaxX = 156f, MinZ = -5f, MaxZ = 195f; // 160x200
    const int MaskW = 512, MaskH = 640;
    // Weg-Abstandsfeld feiner (1024 = ca. 8,5 px/m), damit die
    // Wegkante sauber und weich wird statt chunky (Janis 00:18).
    const int PathMaskW = 1024, PathMaskH = 1280;

    static Texture2D cachedTexture;
    static int cachedSeed;
    static bool cachedEast;

    // Bodenflächen (DungeonGround unter westRoot/eastRoot) mit der
    // einen großen Textur versehen. eastRoot darf null sein
    // (Einzel-Halle / altes Level 2) – dann bekommt der Westen
    // trotzdem seine Hälfte. Wege müssen schon gebaut sein
    // (DungeonPaths.Segments), damit die Erde um die Wege stimmt.
    public static void Apply(Transform westRoot, Transform eastRoot,
        Transform northWestRoot, Transform northEastRoot, int seed)
    {
        Texture2D tex = GetOrCreateTexture(seed, eastRoot != null);
        if (tex == null) return;
        Material mat = CreateGroundMaterial(tex);
        ApplyToGround(westRoot, mat, 0f, 0f);
        if (eastRoot != null) ApplyToGround(eastRoot, mat, 0.5f, 0f);
        if (northWestRoot != null) ApplyToGround(northWestRoot, mat, 0f, 0.5f);
        if (northEastRoot != null) ApplyToGround(northEastRoot, mat, 0.5f, 0.5f);
    }

    static void ApplyToGround(Transform root, Material mat, float uOffset, float vOffset)
    {
        if (root == null || mat == null) return;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf == null || mf.gameObject.name != "DungeonGround") continue;
            Mesh mesh = mf.sharedMesh;
            if (mesh == null) continue;
            // UVs auf die passende Textur-Hälfte setzen (aus den
            // lokalen Vertex-Positionen, robust gegen Hand-Edits
            // an Position/Skalierung des Boden-Objekts).
            Vector3[] verts = mesh.vertices;
            Bounds b = mesh.bounds;
            var uvs = new Vector2[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                float u = b.size.x > 0.01f
                    ? (verts[i].x - b.min.x) / b.size.x : 0f;
                float v = b.size.z > 0.01f
                    ? (verts[i].z - b.min.z) / b.size.z : 0f;
                uvs[i] = new Vector2(uOffset + u * 0.5f, vOffset + v * 0.5f);
            }
            mesh.uv = uvs;
            var renderer = mf.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = mat;
                renderer.receiveShadows = true;
                renderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return;
        }
    }

    static Material CreateGroundMaterial(Texture2D tex)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;
        var mat = new Material(shader);
        mat.name = "DungeonGroundPainted";
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        return mat;
    }

    static Texture2D GetOrCreateTexture(int seed, bool east)
    {
        // Im Editor immer frisch erzeugen, damit die Textur sicher
        // mit der Szene gespeichert wird (kein Cache-Objekt aus
        // einer früheren Szene). Zur Laufzeit cachen.
        bool editorBuild = Application.isEditor && !Application.isPlaying;
        if (!editorBuild && cachedTexture != null &&
            cachedSeed == seed && cachedEast == east)
            return cachedTexture;
        float start = Time.realtimeSinceStartup;
        Texture2D tex = Generate(seed);
        if (tex != null)
            Debug.Log("Dungeon City: Boden-Textur " + TextureWidth + "x" +
                      TextureHeight + " für beide Hallen erzeugt (" +
                      Mathf.RoundToInt((Time.realtimeSinceStartup - start) * 1000f) +
                      " ms) – Wiese/Erde/Moos in einer Textur.");
        if (!editorBuild)
        {
            cachedTexture = tex;
            cachedSeed = seed;
            cachedEast = east;
        }
        return tex;
    }

    static Texture2D Generate(int seed)
    {
        float[] earthMask, wetMask, meadowBoost;
        BuildMasks(out earthMask, out wetMask, out meadowBoost);
        float[] pathDist = BuildPathDist();

        var pixels = new Color32[TextureWidth * TextureHeight];
        for (int py = 0; py < TextureHeight; py++)
        {
            float z = MinZ + (py + 0.5f) / TextureHeight * (MaxZ - MinZ);
            for (int px = 0; px < TextureWidth; px++)
            {
                float x = MinX + (px + 0.5f) / TextureWidth * (MaxX - MinX);
                pixels[py * TextureWidth + px] =
                    GroundColor(x, z, seed, earthMask, wetMask, meadowBoost, pathDist);
            }
        }
        var tex = new Texture2D(TextureWidth, TextureHeight,
                                TextureFormat.RGBA32, true, false);
        tex.name = "DungeonGroundPainted";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.SetPixels32(pixels);
        tex.Apply(true, false);
        return tex;
    }

    static Color32 GroundColor(float x, float z, int seed,
                               float[] earthMask, float[] wetMask,
                               float[] meadowBoost, float[] pathDist)
    {
        // Zonen-Charakter wie Returnal-Biome (Janis, 26.12.):
        // West = überwucherte Ruinen (sattes dunkles Grün),
        // Ost = rote Wüste (roter Sand/Erde, weniger Wiese,
        // trockene Pflanzen), Übergang an der Wand (x = 57).
        float east = Smooth01((x - 72f) / 8f);

        float macro = Noise(x * 0.055f, z * 0.055f, seed + 11);
        float medium = Noise(x * 0.16f, z * 0.16f, seed + 23);
        float detail = Noise(x * 0.55f, z * 0.55f, seed + 37);
        float micro = Noise(x * 2.3f, z * 2.3f, seed + 53);
        // Gestreckte Noise = Gras-Striche von oben (zwei Richtungen).
        float bladesA = Noise(x * 3.4f, z * 0.65f, seed + 71);
        float bladesB = Noise(x * 0.65f, z * 3.4f, seed + 83);
        float blades = Mathf.Max(bladesA, bladesB);

        float earth = SampleMask(earthMask, x, z);
        float wet = SampleMask(wetMask, x, z);
        float boost = SampleMask(meadowBoost, x, z);

        // Wie viel Wiese an dieser Stelle: Grundwert je Halle,
        // große Flecken über Macro/Medium, Park-Boost, Erde frisst
        // die Wiese an Wegen/Gebäuden weg.
        float meadow = Mathf.Lerp(0.72f, 0.62f, east)
                       + (macro - 0.5f) * 0.30f
                       + (medium - 0.5f) * 0.24f
                       + boost * 0.35f;
        meadow = Mathf.Clamp01(meadow) * (1f - earth);

        // Gras-Farben (dunkel, entsättigt – kein Neon-Grün).
        // Biom 1 einheitlich: Ost bleibt gruen ueberwuchert,
        // nur waermer/trockener - kein roter Wuesten-Boden mehr.
        // Biom-1-Transformation (Janis 22:18: "immernoch gleich"):
        // kein helles Wiesen-Gruen mehr, sondern dunkler
        // ueberwucherter Stein/Moos-Boden wie Overgrown Ruins.
        Color grassDark = Color.Lerp(
            new Color(0.010f, 0.052f, 0.022f),
            new Color(0.014f, 0.048f, 0.020f), east);
        Color grassMid = Color.Lerp(
            new Color(0.022f, 0.115f, 0.038f),
            new Color(0.028f, 0.098f, 0.034f), east);
        Color grassLight = Color.Lerp(
            new Color(0.045f, 0.200f, 0.060f),
            new Color(0.055f, 0.168f, 0.052f), east);
        Color dry = Color.Lerp(
            new Color(0.070f, 0.095f, 0.045f),
            new Color(0.082f, 0.082f, 0.040f), east);

        Color grass = Color.Lerp(grassDark, grassMid,
                                 Mathf.Clamp01(medium * 0.65f + detail * 0.45f));
        grass = Color.Lerp(grass, grassLight,
                           Mathf.Clamp01((blades - 0.58f) * 1.7f) * 0.75f);
        grass = Color.Lerp(grass, dry,
                           Mathf.Clamp01((macro - 0.62f) * 2.2f) * 0.55f);
        // Feine Halm-Spitzen / Schatten zwischen den Halmen.
        float grain = 0.82f + micro * 0.36f;
        grass = new Color(grass.r * grain, grass.g * grain, grass.b * grain);

        // Erde / Stadt-Boden.
        Color soilDark = Color.Lerp(
            new Color(0.028f, 0.034f, 0.028f),
            new Color(0.034f, 0.036f, 0.028f), east);
        Color soilMid = Color.Lerp(
            new Color(0.062f, 0.072f, 0.055f),
            new Color(0.074f, 0.074f, 0.054f), east);
        Color soil = Color.Lerp(soilDark, soilMid,
                                Mathf.Clamp01(detail * 0.6f + micro * 0.5f));
        // Steinige Stellen in der Erde.
        soil = Color.Lerp(soil, new Color(0.085f, 0.095f, 0.080f),
                          Mathf.Clamp01((detail - 0.52f) * 2.4f) * 0.75f);

        Color col = Color.Lerp(soil, grass, meadow);

        // Weg als sauberer Waldboden (Janis, 27.12. 00:18):
        // festgetretene Erde, Mitte heller, Kante weich ins
        // Moos auslaufend, feine Koernung, seltene matte
        // Blatt-/Stein-Sprenkler. Kein Band-Mesh, keine Stoesse.
        float dEdge = SampleMask(pathDist, x, z, PathMaskW, PathMaskH);
        // Wege intensiver (Janis, 27.12. 16:21): breiter
        // (+0,4 m je Seite, Mittellinien = seine Zeichnung),
        // Kante schaerfer (0,28 statt 0,6 m Auslauf), Farben
        // deutlich heller/warmer gegen den dunklen Boden.
        float pathAlpha = 1f - Smooth01((dEdge - 0.40f) / 0.28f);
        if (pathAlpha > 0.001f)
        {
            Color pathDark = new Color(0.205f, 0.145f, 0.082f);
            Color pathLight = new Color(0.425f, 0.305f, 0.172f);
            Color path = Color.Lerp(pathDark, pathLight,
                Mathf.Clamp01(detail * 0.55f + micro * 0.55f));
            // Mitte ausgetretener/heller als der Rand.
            float center = Smooth01((-dEdge - 0.15f) / 0.85f);
            path = Color.Lerp(path, new Color(0.560f, 0.410f, 0.235f),
                              center * 0.65f);
            // Schmaler dunklerer Saum an der Wegkante.
            float rim = 1f - Smooth01(Mathf.Abs(dEdge - 0.40f) / 0.30f);
            float rimShade = 1f - rim * 0.45f;
            path = new Color(path.r * rimShade, path.g * rimShade,
                             path.b * rimShade);
            // Feine Koernung + seltene matte Sprenkler (Blatt/Stein).
            float pgrain = 0.88f + micro * 0.24f;
            path = new Color(path.r * pgrain, path.g * pgrain,
                             path.b * pgrain);
            float speck = Hash01(Mathf.FloorToInt(x * 11f),
                                 Mathf.FloorToInt(z * 11f), seed + 149);
            if (speck > 0.94f)
                path = Color.Lerp(path, new Color(0.380f, 0.220f, 0.100f), 0.45f);
            else if (speck < 0.035f)
                path = Color.Lerp(path, new Color(0.300f, 0.305f, 0.275f), 0.5f);
            col = Color.Lerp(col, path, pathAlpha);
        }

        // Feuchte Ufer an den Flüssen: dunkel, leicht grün-braun.
        Color wetCol = new Color(0.045f, 0.068f, 0.042f);
        col = Color.Lerp(col, wetCol, wet * 0.85f);

        // Leucht-Adern im Boden (Returnal-Biolumineszenz):
        // schmale, verzweigte Linien aus Ridged-Noise, West
        // teal, Ost magenta – dezent, nur stellenweise, nicht
        // auf Wegen (earth-Maske frisst sie weg).
        float veinNoise = Noise(x * 0.22f, z * 0.22f, seed + 131);
        float vein = LevelPhase.GroundOnly ? 0f
            : Mathf.Clamp01(1f - Mathf.Abs(veinNoise - 0.5f) * 22f);
        vein *= Mathf.Clamp01((macro - 0.45f) * 3f) * (1f - earth) * (1f - pathAlpha);
        if (vein > 0.02f)
        {
            Color veinCol = Color.Lerp(
                new Color(0.05f, 0.48f, 0.46f),
                new Color(0.14f, 0.46f, 0.38f), east);
            col = Color.Lerp(col, veinCol, vein * 0.55f);
        }

        // Vereinzelte kleine Blüten in der West-Wiese (ein Pixel
        // ≈ 6 cm – nur Punkte, keine Farbkleckse).
        if (meadow > 0.55f)
        {
            float flower = Hash01(Mathf.FloorToInt(x * 17f),
                                  Mathf.FloorToInt(z * 17f), seed + 97);
            if (flower > 0.9985f)
                col = flower > 0.996f
                    ? new Color(0.75f, 0.72f, 0.55f)
                    : new Color(0.72f, 0.58f, 0.18f);
        }
        // Hoehen-Schattierung (Janis, 26.12. 21:29: Terrain
        // gleich eben): Licht/Schatten aus der Macro-Noise-
        // Steigung, damit der Boden wie Huegel/Senken liest,
        // obwohl das Spielfeld flach bleibt.
        float slope = Noise((x + 1.6f) * 0.055f, (z + 1.6f) * 0.055f, seed + 11)
                    - Noise((x - 1.6f) * 0.055f, (z - 1.6f) * 0.055f, seed + 11);
        float shade = Mathf.Clamp(1f + slope * 1.15f, 0.72f, 1.30f);
        col = new Color(col.r * shade, col.g * shade, col.b * shade);
        return new Color32(ToByte(col.r), ToByte(col.g), ToByte(col.b), 255);
    }

    static byte ToByte(float v)
    {
        return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
    }

    // Masken in niedriger Auflösung: Erde (Wege/Gebäude/Plätze),
    // Feuchtigkeit (Flussufer), Wiesen-Boost (Park). Abstände zu
    // den echten Weg-Segmenten und Flusslinien beider Hallen.
    static void BuildMasks(out float[] earth, out float[] wet,
                           out float[] boost)
    {
        earth = new float[MaskW * MaskH];
        wet = new float[MaskW * MaskH];
        boost = new float[MaskW * MaskH];
        var segments = DungeonPaths.Segments;
        Vector3[][] rivers = ReturnalBiome.RiverPolylines();

        for (int my = 0; my < MaskH; my++)
        {
            float z = MinZ + (my + 0.5f) / MaskH * (MaxZ - MinZ);
            for (int mx = 0; mx < MaskW; mx++)
            {
                float x = MinX + (mx + 0.5f) / MaskW * (MaxX - MinX);
                int i = my * MaskW + mx;
                float e = 0f, w = 0f, b = 0f;

                // Erde um die Steinwege (unter den Platten + Schulter).
                if (segments != null)
                {
                    foreach (var seg in segments)
                    {
                        if (x < Mathf.Min(seg.a.x, seg.b.x) - 3f ||
                            x > Mathf.Max(seg.a.x, seg.b.x) + 3f ||
                            z < Mathf.Min(seg.a.z, seg.b.z) - 3f ||
                            z > Mathf.Max(seg.a.z, seg.b.z) + 3f) continue;
                        float d = DistanceToSegment(x, z, seg.a, seg.b)
                                  - seg.width * 0.5f;
                        e = Mathf.Max(e, (1f - Smooth01((d - 0.05f) / 0.8f)) * 0.55f);
                        if (e >= 0.999f) break;
                    }
                }

                // Feuchte Ufer + Erde im Flussbett (unter dem Wasser).
                // Phase 1: kein Fluss, also keine Ufer-Flecken.
                for (int hall = 0; !LevelPhase.GroundOnly && hall < 4; hall++)
                {
                    float ox = (hall % 2) * FloorController.HalfWidth;
                    float oz = (hall / 2) * FloorController.HalfWidth;
                    if (x < ox - 6f || x > ox + 66f ||
                        z < oz - 6f || z > oz + 66f) continue;
                    foreach (var line in rivers)
                    {
                        for (int s = 0; s < line.Length - 1; s++)
                        {
                            float d = DistanceToSegment(
                                x - ox, z - oz, line[s], line[s + 1])
                                - ReturnalBiome.RiverBedWidth * 0.5f;
                            w = Mathf.Max(w, 1f - Smooth01((d + 0.4f) / 2.0f));
                            e = Mathf.Max(e, (1f - Smooth01((d + 0.2f) / 1.1f)) * 0.75f);
                        }
                    }
                    float basinD = Distance(x - ox, z - oz,
                        ReturnalBiome.BasinCenter.x, ReturnalBiome.BasinCenter.z)
                        - ReturnalBiome.BasinRadius;
                    w = Mathf.Max(w, 1f - Smooth01((basinD + 0.4f) / 2.0f));
                }

                // Feste Orte: Erde an Gebäuden/Plätzen, Wiese im Park.
                // Phase 1: keine Gebaeude/Plaetze, also keine Flecken
                // (Spawn-Erde bleibt ueber den Weg-Anschluss lesbar).
                for (int hall = 0; !LevelPhase.GroundOnly && hall < 4; hall++)
                {
                    float ox = (hall % 2) * FloorController.HalfWidth;
                    float oz = (hall / 2) * FloorController.HalfWidth;
                    float lx = x - ox;
                    float lz = z - oz;
                    if (lx < -6f || lx > 66f || lz < -6f || lz > 66f) continue;
                    bool isEast = hall % 2 == 1;
                    bool isMain = hall == 0;
                    // Türme (5 x 5 m) + Süd-Blöcke.
                    foreach (var t in ReturnalBiome.TowerSpots)
                        e = Mathf.Max(e, RectMask(lx, lz, t.x, t.z, 2.75f, 2.75f, 1.0f));
                    foreach (float sx in new[] { 9f, 18f, 36f, 45f })
                        e = Mathf.Max(e, RectMask(lx, lz, sx, 2f, 2.6f, 2.3f, 1.0f));
                    // Häuser: Süd-Haus in allen Hallen, Ost-Haus nur Ost.
                    e = Mathf.Max(e, RectMask(lx, lz, 27f, 5f, 3.9f, 2.9f, 1.2f));
                    if (isEast)
                        e = Mathf.Max(e, RectMask(lx, lz, 54f, 26f, 2.9f, 3.9f, 1.2f));
                    // Lava-Tümpel: verbrannte Erde.
                    e = Mathf.Max(e, CircleMask(lx, lz, 37.5f, 52f, 2.8f, 1.6f));
                    e = Mathf.Max(e, CircleMask(lx, lz, 46.5f, 54f, 2.8f, 1.6f));
                    e = Mathf.Max(e, CircleMask(lx, lz, 52f, 12.5f, 2.7f, 1.6f));
                    // Spawn: ausgetretene Erde (nur Haupt-Halle).
                    if (isMain)
                        e = Mathf.Max(e, CircleMask(lx, lz, 1f, 1f, 2.2f, 1.8f) * 0.8f);
                    if (!isEast)
                    {
                        // Markt + Lagerfeuer + Brunnen: Erde (beide
                        // Stadt-Hallen), Safe Room nur Haupt-Halle.
                        e = Mathf.Max(e, CircleMask(lx, lz, 27f, 26f, 4.4f, 2.0f));
                        if (isMain)
                            e = Mathf.Max(e, CircleMask(lx, lz, 30f, 34f, 3.8f, 1.8f) * 0.8f);
                        e = Mathf.Max(e, CircleMask(lx, lz, 16.5f, 6.5f, 2.1f, 1.6f));
                        e = Mathf.Max(e, CircleMask(lx, lz, 21.5f, 34f, 1.9f, 1.5f) * 0.7f);
                        // Park-Ecke: extra Wiese.
                        b = Mathf.Max(b, CircleMask(lx, lz, 17f, 46f, 5.5f, 3.5f));
                    }
                    else
                    {
                        // Friedhof + Ruinen + End-Platz: Erde/Moos statt Wiese.
                        e = Mathf.Max(e, CircleMask(lx, lz, 45.5f, 6.5f, 3.7f, 2.0f) * 0.8f);
                        e = Mathf.Max(e, CircleMask(lx, lz, 17f, 46f, 3.9f, 2.0f) * 0.75f);
                        e = Mathf.Max(e, CircleMask(lx, lz, 49.8f, 27.5f, 2.6f, 1.6f));
                    }
                }

                // Tor-Plätze in den gemeinsamen Wänden (alle vier).
                if (!LevelPhase.GroundOnly)
                e = Mathf.Max(e, CircleMask(x, z, 76f, 50f, 5f, 2.5f));
                e = Mathf.Max(e, CircleMask(x, z, 76f, 150f, 5f, 2.5f));
                e = Mathf.Max(e, CircleMask(x, z, 40f, 95f, 5f, 2.5f));
                e = Mathf.Max(e, CircleMask(x, z, 116f, 95f, 5f, 2.5f));

                // Erdstreifen an den Außenwänden (unter den Türmen/
                // Bäumen), aber nicht als harte Linie.
                float wallD = Mathf.Min(
                    Mathf.Min(x - MinX, MaxX - x),
                    Mathf.Min(z - MinZ, MaxZ - z));
                e = Mathf.Max(e, (1f - Smooth01((wallD - 0.4f) / 1.8f)) * 0.45f);

                earth[i] = Mathf.Clamp01(e);
                wet[i] = Mathf.Clamp01(w);
                boost[i] = Mathf.Clamp01(b);
            }
        }
    }

    static float SampleMask(float[] mask, float x, float z)
    {
        return SampleMask(mask, x, z, MaskW, MaskH);
    }

    static float SampleMask(float[] mask, float x, float z, int w, int h)
    {
        float fx = (x - MinX) / (MaxX - MinX) * w - 0.5f;
        float fz = (z - MinZ) / (MaxZ - MinZ) * h - 0.5f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, w - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, h - 1);
        int x1 = Mathf.Min(x0 + 1, w - 1);
        int z1 = Mathf.Min(z0 + 1, h - 1);
        float tx = Mathf.Clamp01(fx - x0);
        float tz = Mathf.Clamp01(fz - z0);
        float a = Mathf.Lerp(mask[z0 * w + x0], mask[z0 * w + x1], tx);
        float b = Mathf.Lerp(mask[z1 * w + x0], mask[z1 * w + x1], tx);
        return Mathf.Lerp(a, b, tz);
    }

    // Abstand zur Wegkante (negativ = auf dem Weg) fuer genau
    // Janis' Zeichnungs-Linien. Pro Segment nur seine Bounding-
    // Box rastern - schnell trotz 1024er Feld.
    static float[] BuildPathDist()
    {
        var dist = new float[PathMaskW * PathMaskH];
        for (int i = 0; i < dist.Length; i++) dist[i] = 10f;
        var segments = DungeonPaths.Segments;
        if (segments == null) return dist;
        float cellX = (MaxX - MinX) / PathMaskW;
        float cellZ = (MaxZ - MinZ) / PathMaskH;
        foreach (var seg in segments)
        {
            float pad = seg.width * 0.5f + 0.9f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(
                (Mathf.Min(seg.a.x, seg.b.x) - pad - MinX) / cellX), 0, PathMaskW - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(
                (Mathf.Max(seg.a.x, seg.b.x) + pad - MinX) / cellX), 0, PathMaskW - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(
                (Mathf.Min(seg.a.z, seg.b.z) - pad - MinZ) / cellZ), 0, PathMaskH - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt(
                (Mathf.Max(seg.a.z, seg.b.z) + pad - MinZ) / cellZ), 0, PathMaskH - 1);
            for (int mz = z0; mz <= z1; mz++)
            {
                float z = MinZ + (mz + 0.5f) * cellZ;
                for (int mx = x0; mx <= x1; mx++)
                {
                    float x = MinX + (mx + 0.5f) * cellX;
                    float d = DistanceToSegment(x, z, seg.a, seg.b)
                              - seg.width * 0.5f;
                    int i = mz * PathMaskW + mx;
                    if (d < dist[i]) dist[i] = d;
                }
            }
        }
        return dist;
    }

    static float CircleMask(float x, float z, float cx, float cz,
                            float radius, float feather)
    {
        float d = Distance(x, z, cx, cz) - radius;
        return 1f - Smooth01(d / feather);
    }

    static float RectMask(float x, float z, float cx, float cz,
                          float halfX, float halfZ, float feather)
    {
        float dx = Mathf.Max(Mathf.Abs(x - cx) - halfX, 0f);
        float dz = Mathf.Max(Mathf.Abs(z - cz) - halfZ, 0f);
        float d = Mathf.Sqrt(dx * dx + dz * dz);
        return 1f - Smooth01(d / feather);
    }

    static float Distance(float x, float z, float cx, float cz)
    {
        float dx = x - cx, dz = z - cz;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static float DistanceToSegment(float x, float z, Vector3 a, Vector3 b)
    {
        float abx = b.x - a.x, abz = b.z - a.z;
        float len2 = abx * abx + abz * abz;
        float t = len2 > 0.0001f
            ? Mathf.Clamp01(((x - a.x) * abx + (z - a.z) * abz) / len2)
            : 0f;
        return Distance(x, z, a.x + abx * t, a.z + abz * t);
    }

    static float Smooth01(float v)
    {
        v = Mathf.Clamp01(v);
        return v * v * (3f - 2f * v);
    }

    // Value-Noise mit glatter Interpolation, deterministisch per Seed.
    static float Noise(float x, float z, int seed)
    {
        int ix = Mathf.FloorToInt(x);
        int iz = Mathf.FloorToInt(z);
        float tx = x - ix, tz = z - iz;
        float sx = tx * tx * (3f - 2f * tx);
        float sz = tz * tz * (3f - 2f * tz);
        float a = Hash01(ix, iz, seed);
        float b = Hash01(ix + 1, iz, seed);
        float c = Hash01(ix, iz + 1, seed);
        float d = Hash01(ix + 1, iz + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sz);
    }

    static float Hash01(int x, int z, int seed)
    {
        unchecked
        {
            int h = seed * 374761393 + x * 668265263 + z * -1640531527;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xffffff) / 16777215f;
        }
    }
}
