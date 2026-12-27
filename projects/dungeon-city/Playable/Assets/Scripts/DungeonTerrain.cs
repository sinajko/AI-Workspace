using UnityEngine;

// Terrain-Look (Janis, 26.12.: „Ich würde gerne, dass das Terrain
// halt geil aussieht ... dass nicht eine Mauer eine Wand ist,
// sondern dass Felsen da sind" + „Gibt's nicht irgendein Asset,
// dass man das Terrain so erstellen kann, auch mit Bergen?").
//
// Echtes Hoehen-Terrain IM Level: DungeonHeight unten
// (Janis, 26.12. 23:00: „das terrain ist immernoch eben
// gleich"). Die Deko-Huegel + das eine Plateau von 21:29
// waren zu subtil – jetzt ist der Boden selbst ein
// Hoehen-Mesh (Relief ca. -0,9..+2,7 m in jeder Halle),
// Props/Haeuser werden auf Terrainhoehe gehoben, Wege
// folgen dem Gelaende, Fluesse/Spawn/Safe Room bleiben
// flach. Dazu:
// - Felsring statt Mauer entlang der Außenwände
//   (DungeonAssetProps.PlaceRockRing, Pack-Felsen im Editor;
//   BuildRockRingCode hier als Fallback ohne Packs).
// - Berg-Kulisse rund ums Level (diese Datei): große Fels-/
//   Berg-Silhouetten außerhalb der Außenwände in zwei Ringen,
//   nah dunkler, fern durch den Nebel aufgehellt. Man sieht über
//   die Felswand hinweg Berge – das Level steht in einer
//   Landschaft statt in einer Box. Keine Collider (außerhalb),
//   wenige große Objekte, gleiche Materialien, keine Lichter.
public static class DungeonTerrain
{
    // Berg-Kulisse um beide Hallen (Welt-Koordinaten, parent ist
    // der West-Root bzw. das Laufzeit-Content-Root auf y=0).
    public static void BuildMountainBackdrop(Transform parent, int seed)
    {
        if (parent == null) return;
        var old = parent.Find("MountainBackdrop");
        if (old != null) DungeonCityVisuals.DestroyObject(old.gameObject);
        var root = new GameObject("MountainBackdrop");
        root.transform.SetParent(parent, false);
        var rng = new System.Random(seed + 31337);

        Material nearMat = MountainMaterial(
            new Color(0.30f, 0.32f, 0.36f), "MountainNear");
        Material farMat = MountainMaterial(
            new Color(0.42f, 0.48f, 0.58f), "MountainFar");
        Mesh[] variants = new Mesh[5];
        for (int i = 0; i < variants.Length; i++)
            variants[i] = MountainMesh(rng, i);

        // Naher Ring: dunkle Berge direkt hinter der Felswand.
        // Südseite ausgelassen (Kamera schaut von Süden, Berge
        // dort würden die Sicht versperren).
        // Map doppelt so groß (120x120): Ringe um die neue
        // Mitte (57,57), Radien entsprechend größer.
        BuildRing(root.transform, rng, variants, nearMat,
                  34, 82f, 82f, 17f, 34f, true, seed);
        // Ferner Ring: höhere, durch Nebel aufgehellte Silhouetten,
        // im Süden nur niedrige Hügel hinter der Kamera.
        BuildRing(root.transform, rng, variants, farMat,
                  24, 102f, 102f, 28f, 54f, false, seed + 7);
        // Pink-Fix auch fuer Backdrop-Pack-Felsen (grosse pinke
        // Flaeche oben links in Janis' Bild 23:05).
        DungeonMaterialFix.FixUnder(root);
    }

    static void BuildRing(Transform parent, System.Random rng, Mesh[] variants,
                          Material mat, int count, float radiusX, float radiusZ,
                          float minHeight, float maxHeight, bool near, int seed)
    {
        Vector3 center = new Vector3(57f, 0f, 57f); // Map-Mitte (2x2 Hallen)
        for (int i = 0; i < count; i++)
        {
            float angle = (i + (float)rng.NextDouble() * 0.7f) / count
                          * Mathf.PI * 2f;
            float sin = Mathf.Sin(angle);
            if (near && sin < -0.45f) continue; // Südseite offen
            Vector3 pos = center + new Vector3(
                Mathf.Cos(angle) * radiusX, 0f, sin * radiusZ);
            float height = minHeight
                + (float)rng.NextDouble() * (maxHeight - minHeight);
            if (!near && sin < -0.45f) height *= 0.42f; // Süd-Hügel
            float radius = height * (0.55f + (float)rng.NextDouble() * 0.3f);

            var mountain = new GameObject(near ? "MountainNear" : "MountainFar");
            mountain.transform.SetParent(parent, false);
            mountain.transform.localPosition = pos;
            mountain.transform.localRotation =
                Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            mountain.transform.localScale = new Vector3(radius, height, radius);
            mountain.AddComponent<MeshFilter>().sharedMesh =
                variants[rng.Next(variants.Length)];
            var renderer = mountain.AddComponent<MeshRenderer>();
            if (mat != null) renderer.sharedMaterial = mat;
            renderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

#if UNITY_EDITOR
            // Pack-Felsen am Fuß der nahen Berge (jeder zweite),
            // stark hochskaliert – echte Fels-Struktur vor den
            // prozeduralen Silhouetten.
            if (near && i % 2 == 0)
            {
                Vector3 foot = Vector3.Lerp(pos, center, 0.09f); // Fuß-Felsen weiter draußen (20:10)
                DungeonAssetProps.TryPlaceBackdropRock(parent, foot, rng,
                    6f + (float)rng.NextDouble() * 6f);
            }
#endif
        }
    }

    // Facettierter Berg-Kegel: 9 Seiten, Radius/Spitze mit Noise,
    // flache Normalen – liest sich als Fels, nicht als Kegel.
    // Einheit: Radius 1, Höhe 1, Basis auf y=0.
    static Mesh MountainMesh(System.Random rng, int variant)
    {
        const int sides = 9;
        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        Vector3 apex = new Vector3(
            (float)rng.NextDouble() * 0.24f - 0.12f, 1f,
            (float)rng.NextDouble() * 0.24f - 0.12f);
        var ring = new Vector3[sides];
        var mid = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = i / (float)sides * Mathf.PI * 2f;
            float r = 0.82f + (float)rng.NextDouble() * 0.36f;
            ring[i] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            float mr = r * (0.48f + (float)rng.NextDouble() * 0.18f);
            mid[i] = new Vector3(Mathf.Cos(a + 0.18f) * mr,
                                 0.42f + (float)rng.NextDouble() * 0.2f,
                                 Mathf.Sin(a + 0.18f) * mr);
        }
        for (int i = 0; i < sides; i++)
        {
            int j = (i + 1) % sides;
            // Wicklung nach aussen (Janis' Bild 23:05: schwarze
            // Zacken aussen = nach innen gewickelte Dreiecke,
            // Vorderseiten weggekuerzt, man sah schwarze
            // Innenseiten als flache Splitter).
            AddTriangle(verts, tris, ring[i], mid[i], ring[j]);
            AddTriangle(verts, tris, ring[j], mid[i], mid[j]);
            AddTriangle(verts, tris, mid[i], apex, mid[j]);
        }
        var mesh = new Mesh();
        mesh.name = "MountainVariant" + variant;
        mesh.SetVertices(verts);
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddTriangle(System.Collections.Generic.List<Vector3> verts,
                            System.Collections.Generic.List<int> tris,
                            Vector3 a, Vector3 b, Vector3 c)
    {
        int start = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
    }

    static Material MountainMaterial(Color tint, string name)
    {
        var mat = DungeonCityVisuals.CreateTexturedMaterial(
            "ground_dark", new Vector2(3f, 2f));
        if (mat == null) mat = DungeonCityVisuals.CreateMaterial(tint);
        if (mat == null) return null;
        mat.name = name;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
        // Doppelseitig: nie wieder schwarze Zacken/Locher an
        // der Kulisse, egal aus welchem Winkel man schaut.
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        return mat;
    }

    // Felsring-Fallback ohne Asset-Packs (Player-Build): Code-
    // Felsen entlang der Außenwände, gleiche Regeln wie der
    // Pack-Ring (Durchgang/Fluss/Fackeln frei). Im Editor läuft
    // stattdessen DungeonAssetProps.PlaceRockRing mit echten
    // Pack-Felsen.
    public static void BuildRockRingCode(Transform parent, int seed,
                                         bool openEast, bool openWest,
                                         bool openNorth = false, bool openSouth = false)
    {
        // Rock-Wall entfernt (Janis, 26.12. 22:32): kein Code-
        // Felsring mehr. Grenze = unsichtbare Collider in
        // ArenaRooms.Wall. Methode bleibt als No-Op fuer
        // Aufrufer/Player-Build.
        return;
#pragma warning disable CS0162
        if (parent == null) return;
        var rng = new System.Random(seed + 90210);
        Material mat = MountainMaterial(
            new Color(0.34f, 0.33f, 0.30f), "RockWallCode");
        Vector3[] torches =
        {
            new Vector3(6f, 0f, -3f), new Vector3(27f, 0f, -3f),
            new Vector3(50f, 0f, -3f), new Vector3(20f, 0f, 57f),
            new Vector3(34f, 0f, 57f), new Vector3(50f, 0f, 57f),
            new Vector3(-3f, 0f, 15f), new Vector3(-3f, 0f, 30f),
            new Vector3(-3f, 0f, 45f), new Vector3(57f, 0f, 15f),
            new Vector3(57f, 0f, 30f), new Vector3(57f, 0f, 45f),
        };
        for (int side = 0; side < 4; side++)
        {
            Vector3 outward = side == 0 ? new Vector3(0f, 0f, -1f)
                : side == 1 ? new Vector3(0f, 0f, 1f)
                : side == 2 ? new Vector3(-1f, 0f, 0f)
                : new Vector3(1f, 0f, 0f);
            for (float t = -1f; t <= 55.5f; t += 4.2f)
            {
                float along = t + (float)rng.NextDouble() * 0.9f - 0.45f;
                Vector3 pos = side == 0 ? new Vector3(along, 0f, -3.35f)
                    : side == 1 ? new Vector3(along, 0f, 57.35f)
                    : side == 2 ? new Vector3(-3.35f, 0f, along)
                    : new Vector3(57.35f, 0f, along);
                // Tor-Schneise großzügig frei (wie Pack-Ring,
                // Janis 26.12. 20:05): kein Zentrum 17,5..42,5.
                bool gateSide = (openEast && side == 3) ||
                                (openWest && side == 2) ||
                                (openNorth && side == 1) ||
                                (openSouth && side == 0);
                if (gateSide && along > 17.5f && along < 42.5f)
                    continue;
                if (side == 0 && (Mathf.Abs(along - 13.5f) < 2.9f ||
                                  Mathf.Abs(along - 41f) < 2.9f)) continue;
                if (side == 1 && Mathf.Abs(along - 9f) < 2.9f) continue;
                // Wie Pack-Ring (20:10): Außen-Seiten Klippe
                // 2,6 m hinter der Wandlinie + höher, Tor-Seiten
                // niedriger an der Wandlinie.
                float setback = gateSide ? 0f : 2.6f;
                float height = gateSide
                    ? 2.9f + (float)rng.NextDouble() * 1.4f
                    : 4.6f + (float)rng.NextDouble() * 3.2f;
                if (along < 2f || along > 52f) height += 0.7f;
                foreach (var torch in torches)
                {
                    if (!gateSide) break;
                    if (Vector3.Distance(pos, torch) >= 2.4f) continue;
                    pos += outward * 1.15f;
                    height = Mathf.Min(height, 3.0f);
                }
                float width0 = 4.4f + (float)rng.NextDouble() * 1.6f;
                // Nachbar-Felsen aus der Schneise 21..39 rücken
                // (Breite bekannt, kein Messen nötig).
                if (gateSide)
                {
                    float halfW = width0 * 0.5f;
                    if (along + halfW > 21f && along - halfW < 39f)
                    {
                        along = along < 30f ? 21f - halfW : 39f + halfW;
                        if (side < 2) pos.x = along; else pos.z = along;
                    }
                }
                var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = "RockWallCode";
                DungeonCityVisuals.DestroyObject(rock.GetComponent<Collider>());
                rock.transform.SetParent(parent, false);
                float width = width0;
                // Fuß an die Wandlinie statt Mitte auf der Wand
                // (Janis, 26.12.: Felsen an die Ecken/Ränder, Spawn
                // und Bäume frei, kein Durchlaufen): Mitte um die
                // halbe Tiefe (1,6 m) + Kipp-Zugabe nach außen, die
                // Innenkante bleibt hinter der Wand-Innenfläche
                // (Arena x/z = -3..57, pos liegt bei -3,35/57,35).
                rock.transform.localPosition =
                    pos + outward * (1.5f + setback)
                    + new Vector3(0f, height * 0.5f, 0f);
                rock.transform.localScale = side < 2
                    ? new Vector3(width, height, 3.2f)
                    : new Vector3(3.2f, height, width);
                rock.transform.localRotation = Quaternion.Euler(
                    (float)rng.NextDouble() * 16f - 8f,
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 16f - 8f);
                var renderer = rock.GetComponent<Renderer>();
                if (mat != null) renderer.sharedMaterial = mat;
                renderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                // Fester Blocker an der sichtbaren Felsfront
                // (Janis: nicht durch Felsen laufen). Innenkante
                // an der Wandlinie, Box dahinter.
                var blocker = new GameObject("RockWallCodeCollider");
                blocker.transform.SetParent(parent, false);
                Vector3 inner = side == 0 ? new Vector3(pos.x, 0f, -3f)
                    : side == 1 ? new Vector3(pos.x, 0f, 57f)
                    : side == 2 ? new Vector3(-3f, 0f, pos.z)
                    : new Vector3(57f, 0f, pos.z);
                blocker.transform.localPosition =
                    inner + outward * (1.1f + setback)
                    + new Vector3(0f, height * 0.5f, 0f);
                var box = blocker.AddComponent<BoxCollider>();
                box.size = side < 2
                    ? new Vector3(width, height, 2.2f)
                    : new Vector3(2.2f, height, width);
            }
        }
    }
#pragma warning restore CS0162
}

// ============================================================
// DungeonHeight – echtes, begehbares Hoehen-Terrain
// (Janis, 26.12. 23:00: „das terrain ist immernoch eben
// gleich :("). Vorher: Boden flach y=0, nur Deko-Huegel und
// ein 0,9-m-Plateau je Halle – zu wenig, zu subtil.
//
// Jetzt: Eine Hoehenfunktion fuer die ganze 120x120-Map.
// Sie ist periodisch pro Halle (60 m), dadurch an allen
// Toren/Naehten stetig – kein Schritt an den Hallengrenzen.
// Relief ca. -0,9..+2,7 m in JEDER Halle: rollende Huegel
// (Sinus-Wellen + Kuppen), Senken an Fluessen/Spawn/Safe
// Room, Plateau-Flecke unter den Avenue-Haeusern.
// - Boden: DungeonGround wird ein 1-m-Gitter-Mesh mit
//   MeshCollider (statt flacher Flaeche + Box).
// - Alles Gebaute (Haeuser, Baeume, Felsen, Wege-Platten,
//   Laternen, Ruinen ...) wird auf Terrainhoehe gehoben.
// - Wege folgen dem Gelaende (Platten einzeln gehoben),
//   Hauptstrasse steigt auf ca. 1-1,5 m und faellt zu den
//   Bruecken ab – Auto kommt die Rampen hoch (Steigung
//   max. ca. 0,73 m/m an einer Randstelle, sonst < 0,5).
// - Fluesse bleiben auf y=0 (Ufer steigen an), Spawn und
//   Safe Room sind flache Senken, Tore liegen auf
//   durchgehendem Gelaende.
// - Spieler: CharacterController + Gravitation laufen
//   Huegel hoch/runter, Kamera folgt der Hoehe (SimpleFollow
//   nutzt target.position inkl. y). Gegner: Pfadfinder
//   kennt Bodenhoehen + Steigungsgrenze, Grounding zieht
//   Fuesse aufs Terrain. Loot/Truhen: Grounding misst das
//   Terrain-Mesh (DungeonGrounding).
// Janis_Level wird nie angefasst (liegt nicht unter den
// Level-Roots, Apply laeuft nur ueber gebaute Roots).
public static class DungeonHeight
{
    // Hoehe an einer Weltposition. Lokal pro Halle gerechnet
    // (lx/lz -3..57), periodisch = nahtlos an allen Toren.
    public static float HeightAtWorld(float x, float z)
    {
        // Phase 1/2: flacher Boden, Huegel kommen in Phase 3.
        if (!LevelPhase.Hills) return 0f;
        float lx = x - Mathf.Floor((x + 3f) / 60f) * 60f;
        float lz = z - Mathf.Floor((z + 3f) / 60f) * 60f;
        float h = BaseHeight(lx, lz);

        // Fluesse bleiben unten (Wasser y=0), Ufer steigen an.
        float riverDist = RiverDistance(lx, lz);
        float riverW = 1f - SmoothStep(1.8f, 8.5f, riverDist);
        h *= 1f - riverW;

        // Flache Flecke nacheinander einblenden (glatt, keine
        // Klippen an den Uebergaengen): Avenue-Haeuser auf
        // Plateau-Hoehe (Ziel = Basishoehe am Haus), Lava/
        // Becken unten, zuletzt Spawn + Safe Room flach.
        for (int i = 0; i < FlatSpots.Length; i++)
        {
            var s = FlatSpots[i];
            float w = 1f - SmoothStep(s.a, s.b,
                WrappedDistance(lx, lz, s.x, s.z));
            if (w <= 0f) continue;
            float target = s.toBase ? BaseHeight(s.x, s.z) : 0f;
            h = h * (1f - w) + target * w;
        }
        return h;
    }

    public static float HeightAtWorld(Vector3 pos)
    {
        return HeightAtWorld(pos.x, pos.z);
    }

    // Rollende Huegel: Sinus-Wellen (periodisch) + Kuppen.
    static float BaseHeight(float lx, float lz)
    {
        float u = (lx + 3f) / 60f * Mathf.PI * 2f;
        float v = (lz + 3f) / 60f * Mathf.PI * 2f;
        float h = 1.20f
            + 0.95f * Mathf.Sin(v - 0.6f)
            + 0.70f * Mathf.Sin(u + 0.4f)
            + 0.55f * Mathf.Sin(u + v + 0.8f)
            + 0.38f * Mathf.Sin(2f * v + 1.3f)
            + 0.30f * Mathf.Sin(2f * u - 0.7f)
            + 0.25f * Mathf.Sin(3f * v + u + 2.0f);
        // Kuppen auf den Hoehenzuegen (Nordwest, Suedmitte,
        // Nordost, West, Nordmitte, Suedost).
        h += Bump(lx, lz, 20f, 47f, 10f, 0.9f);
        h += Bump(lx, lz, 27f, 8f, 9f, 0.7f);
        h += Bump(lx, lz, 46f, 38f, 9f, 0.7f);
        h += Bump(lx, lz, 10f, 20f, 8f, 0.6f);
        h += Bump(lx, lz, 34f, 46f, 9f, 0.8f);
        h += Bump(lx, lz, 46f, 10f, 9f, 0.8f);
        return Mathf.Clamp(h, -0.9f, 3.9f);
    }

    static float Bump(float lx, float lz, float cx, float cz,
        float radius, float height)
    {
        float d = WrappedDistance(lx, lz, cx, cz);
        if (d >= radius) return 0f;
        return height * (1f - SmoothStep(0.30f, 1f, d / radius));
    }

    struct FlatSpot
    {
        public float x, z, a, b;
        public bool toBase;
        public FlatSpot(float x, float z, float a, float b, bool toBase)
        { this.x = x; this.z = z; this.a = a; this.b = b; this.toBase = toBase; }
    }

    // Reihenfolge zaehlt: Haeuser/Lava zuerst, Spawn + Safe
    // Room zuletzt (sie gewinnen in ihrer Mitte).
    static readonly FlatSpot[] FlatSpots =
    {
        // Endplatz + Avenue-Haeuser: Plateau auf Basishoehe.
        new FlatSpot(49.5f, 27.5f, 4f, 10f, true),
        new FlatSpot(22f, 5.1f, 4f, 9.5f, true),
        new FlatSpot(28.5f, 5.1f, 4f, 9.5f, true),
        new FlatSpot(35f, 5.1f, 4f, 9.5f, true),
        new FlatSpot(22f, 18.9f, 4f, 9.5f, true),
        new FlatSpot(36f, 18.9f, 4f, 9.5f, true),
        new FlatSpot(41f, 18.9f, 4f, 9.5f, true),
        // Nord-Tor-Route: Plateau statt Senke.
        new FlatSpot(28f, 47f, 3.5f, 9f, true),
        // Lava-Tuempel + Quell-Becken: unten flach.
        new FlatSpot(37.5f, 52f, 3.5f, 8.5f, false),
        new FlatSpot(46.5f, 54f, 3.5f, 8.5f, false),
        new FlatSpot(52f, 12.5f, 3.5f, 8.5f, false),
        new FlatSpot(43f, 45f, 3.5f, 8.5f, false),
        // Spawn + Safe Room/Markt: flache Senken.
        new FlatSpot(0f, 0f, 4.5f, 12f, false),
        new FlatSpot(30f, 32f, 5f, 14f, false),
    };

    // Flusslinien wie ReturnalBiome.Rivers (lokal pro Halle).
    static readonly Vector2[][] RiverLines =
    {
        new[]
        {
            new Vector2(13.5f, -3.5f), new Vector2(12.5f, 14f),
            new Vector2(14f, 26f), new Vector2(13.5f, 40f),
            new Vector2(9f, 57.5f),
        },
        new[]
        {
            new Vector2(41f, -3.5f), new Vector2(41f, 14f),
            new Vector2(40f, 27f), new Vector2(45f, 40f),
            new Vector2(43f, 45f),
        },
    };

    static float RiverDistance(float lx, float lz)
    {
        float best = float.MaxValue;
        // z-Kopien +-60: Fluss laeuft ueber die Hallennaht.
        for (int shift = -60; shift <= 60; shift += 60)
            foreach (var line in RiverLines)
                for (int i = 0; i < line.Length - 1; i++)
                {
                    Vector2 a = line[i] + new Vector2(0f, shift);
                    Vector2 b = line[i + 1] + new Vector2(0f, shift);
                    float d = SegmentDistance(lx, lz, a, b);
                    if (d < best) best = d;
                }
        return best;
    }

    static float SegmentDistance(float px, float pz, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float len2 = ab.sqrMagnitude;
        float t = len2 > 0.0001f
            ? Mathf.Clamp01(((px - a.x) * ab.x + (pz - a.y) * ab.y) / len2)
            : 0f;
        float dx = px - (a.x + ab.x * t);
        float dz = pz - (a.y + ab.y * t);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Abstand mit Hallen-Wrap (periodisch, nahtlos).
    static float WrappedDistance(float lx, float lz, float cx, float cz)
    {
        float dx = Mathf.Abs(lx - cx);
        dx = Mathf.Min(dx, 60f - dx);
        float dz = Mathf.Abs(lz - cz);
        dz = Mathf.Min(dz, 60f - dz);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static float SmoothStep(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    // Terrain auf einen gebauten Level-Root anwenden: Boden-
    // Mesh durch Hoehen-Gitter ersetzen + alles Gebaute auf
    // Terrainhoehe heben. Aufruf nach dem Bau aller Hallen
    // (FloorController + LevelBuilderEditor), vor der Boden-
    // Textur. Janis_Level liegt nie unter diesen Roots.
    public static void Apply(Transform root)
    {
        if (root == null) return;
        ReplaceGroundMeshes(root);
        LiftChildren(root);
        Debug.Log("Dungeon City: Hoehen-Terrain aktiv " +
            "(Relief ca. -0,9..+2,7 m je Halle, Wege folgen " +
            "dem Gelaende, Fluesse/Spawn/Safe Room flach).");
    }

    static void ReplaceGroundMeshes(Transform root)
    {
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf == null || mf.gameObject.name != "DungeonGround")
                continue;
            // Welt-Offset der Halle (Boden-Objekt steht lokal
            // auf 0 unter dem Hallen-Root).
            Vector3 offset = mf.transform.position;
            const int cells = 60; // 1-m-Gitter, 61x61 Verts
            var verts = new Vector3[(cells + 1) * (cells + 1)];
            var uvs = new Vector2[verts.Length];
            for (int iz = 0; iz <= cells; iz++)
                for (int ix = 0; ix <= cells; ix++)
                {
                    float lx = -3f + ix;
                    float lz = -3f + iz;
                    int i = iz * (cells + 1) + ix;
                    verts[i] = new Vector3(lx,
                        HeightAtWorld(offset.x + lx, offset.z + lz), lz);
                    uvs[i] = new Vector2(ix / (float)cells,
                        iz / (float)cells);
                }
            var tris = new int[cells * cells * 6];
            int t = 0;
            for (int iz = 0; iz < cells; iz++)
                for (int ix = 0; ix < cells; ix++)
                {
                    int a = iz * (cells + 1) + ix;
                    int b = a + 1;
                    int c = a + cells + 1;
                    int d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var mesh = new Mesh();
            mesh.name = "DungeonGround";
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;

            // MeshCollider statt flacher Box: Spieler/Gegner/
            // Auto laufen auf dem echten Gelaende.
            var box = mf.GetComponent<BoxCollider>();
            if (box != null) DungeonCityVisuals.DestroyObject(box);
            var meshCollider = mf.GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = mf.gameObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = mesh;
        }
    }

    // Alles Gebaute auf Terrainhoehe heben. Gruppen mit
    // absoluten Kind-Koordinaten (Hallen-Roots, WeltDeko,
    // Dungeon) werden durchstiegen, platzierte Objekte
    // (Haus-Root, Baum, Wegplatte, Laterne ...) als Ganzes
    // gehoben – ihre Kinder erben die Hoehe.
    static void LiftChildren(Transform node)
    {
        var children = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in node) children.Add(child);
        foreach (var child in children)
        {
            if (child == null) continue;
            string name = child.gameObject.name;
            if (name == "DungeonGround" || name == "MountainBackdrop" ||
                name == "Janis_Level")
                continue;
            if (name == "BoundaryCollider")
            {
                // Unsichtbare Grenze tiefer/hoeher machen, damit
                // man auf hohem Gelaende nicht drueber springt
                // und an tiefen Stellen nicht drunter laeuft.
                Vector3 s = child.localScale;
                child.localScale = new Vector3(s.x, 7f, s.z);
                Vector3 p = child.position;
                child.position = new Vector3(p.x, 1.5f, p.z);
                continue;
            }
            // Fluss bleibt auf y=0 (Wasser/Bett/Blocker/Bruecke).
            if (name.StartsWith("River")) continue;
            // Alte Deko-Huegel sind raus (BuildHills wird nicht
            // mehr gerufen), Reste aus alten Szenen nicht heben.
            if (name == "TerrainHill" || name == "TerrainPlateau" ||
                name == "TerrainRamp" || name == "HillRock")
                continue;
            if (name == "MeadowGrassBladesDark" ||
                name == "MeadowGrassBladesLight" ||
                name == "ForestPath")
            {
                // Gras + Waldboden-Wege: Vertices stehen in
                // Hallen-Koordinaten, jeder Vertex einzeln
                // aufs Terrain (Band folgt Huegeln statt als
                // Ganzes zu schweben/versinken).
                LiftGrassMesh(child);
                continue;
            }
            if (IsAbsoluteGroup(child))
            {
                LiftChildren(child);
                continue;
            }
            Vector3 wp = child.position;
            float h = HeightAtWorld(wp.x, wp.z);
            if (Mathf.Abs(h) > 0.001f)
                child.position = wp + Vector3.up * h;
        }
    }

    // Gruppe ohne eigenes Aussehen, deren Kinder in absoluten
    // (Hallen-/Welt-)Koordinaten stehen: nicht als Ganzes
    // heben, sondern Kinder einzeln.
    static bool IsAbsoluteGroup(Transform node)
    {
        if (node.childCount == 0) return false;
        if (node.GetComponent<Renderer>() != null) return false;
        if (node.GetComponent<Collider>() != null) return false;
        if (node.GetComponent<Light>() != null) return false;
        // Kinder weit weg vom Gruppen-Ursprung = absolute
        // Koordinaten (Haus-Kinder liegen < 7 m um den Root).
        foreach (Transform child in node)
        {
            Vector3 lp = child.localPosition;
            if (lp.x * lp.x + lp.z * lp.z > 144f) return true;
        }
        // Gruppe am Ursprung mit Kindern = Sammel-Root.
        return Mathf.Abs(node.localPosition.x) < 0.01f &&
               Mathf.Abs(node.localPosition.z) < 0.01f;
    }

    // Kombiniertes Gras-Mesh: Vertices stehen in Hallen-
    // Koordinaten, jeder Halm wird einzeln aufs Terrain
    // gehoben (sonst versinkt die Wiese in den Huegeln).
    static void LiftGrassMesh(Transform node)
    {
        var mf = node.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;
        Mesh mesh = mf.sharedMesh;
        Vector3[] verts = mesh.vertices;
        Vector3 offset = node.position;
        for (int i = 0; i < verts.Length; i++)
            verts[i].y += HeightAtWorld(
                offset.x + verts[i].x, offset.z + verts[i].z);
        mesh.vertices = verts;
        mesh.RecalculateBounds();
    }
}
