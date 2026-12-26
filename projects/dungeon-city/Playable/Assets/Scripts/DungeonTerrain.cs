using UnityEngine;

// Terrain-Look (Janis, 26.12.: „Ich würde gerne, dass das Terrain
// halt geil aussieht ... dass nicht eine Mauer eine Wand ist,
// sondern dass Felsen da sind" + „Gibt's nicht irgendein Asset,
// dass man das Terrain so erstellen kann, auch mit Bergen?").
//
// Echtes Höhen-Terrain IM Level (Unity Terrain / MapMagic) würde
// Bewegung, Pfadfinder, Spawns und Brücken brechen – alles ist
// flach auf y=0 gebaut. Stattdessen:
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
            AddTriangle(verts, tris, ring[i], ring[j], mid[i]);
            AddTriangle(verts, tris, ring[j], mid[j], mid[i]);
            AddTriangle(verts, tris, mid[i], mid[j], apex);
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
