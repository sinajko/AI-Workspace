using UnityEngine;
using System.Collections.Generic;

// Richtige, begehbare Wege durch das Level: ein Steinweg-Ring durch
// alle 6 Zonen (Hauptroute, kein Raum isoliert, keine Sackgasse)
// plus Abzweige zum Spawn, zum Safe Room und zum Level-2-Bogen.
// Gebaut in ArenaRooms.Build – dadurch automatisch im Laufzeit-Level
// und im Editor-Level ("Level in Szene bauen"). Eine große Ebene
// (Janis, 26.12.): Die Ost-Halle hat ihren eigenen Ring, ein
// Verbinder-Steinweg läuft durch den Durchgang in der gemeinsamen
// Wand (AddSegment unten, Segmente beider Hallen werden gemerged).
// Schöne Welt + Hauptweg (Janis, 26.12.: "Ein Weg, der von vorne
// bis hinten durchgeht"): Eine breitere Hauptstraße (MainRoadWidth)
// läuft vom Spawn durch die West-Halle, durch den Durchgang bis ans
// hintere Ende der Ost-Halle. Sie nutzt zwei vorhandene Segmente
// (Spawn-Abzweig + erstes Ring-Segment) in Hauptweg-Breite und legt
// den Rest als eigene Avenue daneben – Ring und Abzweige sind die
// Nebenwege, die von ihr abzweigen. Jedes Segment kennt seine
// Breite (Segment.width), damit IsOnPath, Bordsteine und Brücken
// (Hauptweg-Brücken sind breiter) stimmen.
// Die Wege sind aus den Asset-Packs gebaut, nicht aus Code-Primitiven:
// Im Editor legt DungeonAssetProps.TryBuildPath echte EMBERHOLD-
// Bodenplatten (Flagstone, mit Worn/Cracked/Cobble als Abwechslung)
// und PavingBorderCourse-Bordsteine entlang der Strecke; zweite Wahl
// ist das Gridness-Floor_Flat. Fehlt ein Pack, fällt der Code still
// auf den bisherigen Plane-Streifen mit Code-Bordsteinen zurück –
// kein Fehler, kein Log-Spam. Im Player-Build (ohne Editor) gilt
// immer der Plane-Fallback, weil AssetDatabase dort nicht existiert.
// Die Segmente stehen in einer statischen Liste, damit Bäume, Props
// und Spawns den Weg frei halten (IsOnPath). Beim Play mit Szenen-
// Level werden sie aus LevelData wieder eingetragen (SetSegments),
// weil ArenaRooms.Build dort nicht läuft.
// Die Wege liegen auf y = 0,03 (über den Bodentiles auf y = 0 und den
// Sonderraum-Planes auf y = 0,02, kein Z-Fighting) und haben keine
// Collider – Spieler und Gegner laufen einfach drüber, der
// Pfadfinder-Grid merkt sie nicht. Wo ein Weg einen Fluss kreuzt,
// baut ReturnalBiome eine Holzbrücke darüber (BuildBridge) – der
// Wegstreifen läuft unter der Brücke weiter, die Brücke ist der
// einzige begehbare Übergang über das Wasser.
public static class DungeonPaths
{
    public const float PathWidth = 2.4f;
    // Hauptstraße: sichtbar breiter als die Nebenwege (2,4 m),
    // damit man sie als durchgehende Hauptroute erkennt.
    public const float MainRoadWidth = 3.4f;
    // Ost-Halle (Crimson): Runen-Linien Magenta statt Cyan.
    // ArenaRooms.Build setzt das vor dem Wegbau.
    public static bool EastHallPaths;

    public struct Segment
    {
        public Vector3 a, b;
        public float width;
        public Segment(Vector3 from, Vector3 to) { a = from; b = to; width = PathWidth; }
        public Segment(Vector3 from, Vector3 to, float w) { a = from; b = to; width = w; }
    }

    // Alle Weg-Segmente des aktuellen Levels (x/z, y ist egal).
    public static readonly List<Segment> Segments = new List<Segment>();

    // Wege bauen: loopWaypoints ist ein geschlossener Ring (letzter
    // Punkt schliesst wieder zum ersten), jede Spur in spurs ist eine
    // offene Linie. y der Wegpunkte wird ignoriert (Wege liegen auf
    // 0,03). Alte Segmente werden ersetzt.
    public static void BuildPaths(Transform parent, Vector3[] loopWaypoints, params Vector3[][] spurs)
    {
        var segs = new List<Segment>();
        if (loopWaypoints != null && loopWaypoints.Length >= 2)
            for (int i = 0; i < loopWaypoints.Length; i++)
                segs.Add(new Segment(loopWaypoints[i], loopWaypoints[(i + 1) % loopWaypoints.Length]));
        if (spurs != null)
            foreach (var spur in spurs)
            {
                if (spur == null || spur.Length < 2) continue;
                for (int i = 0; i < spur.Length - 1; i++)
                    segs.Add(new Segment(spur[i], spur[i + 1]));
            }
        BuildSegmentList(parent, segs);
    }

    // Segmente mit eigener Breite bauen (Hauptstraße + Nebenwege in
    // einem Rutsch, ArenaRooms.BuildPaths). Alte Segmente werden
    // ersetzt.
    public static void BuildSegmentList(Transform parent, List<Segment> segs)
    {
        Segments.Clear();
        if (parent == null || segs == null) return;
        Material curbMat = DungeonCityVisuals.CreateMaterial(new Color(0.16f, 0.15f, 0.14f));
        foreach (var seg in segs)
            BuildSegment(parent, seg.a, seg.b, seg.width, curbMat);
    }

    // Segmente von aussen setzen (LevelData beim Play mit Szenen-Level).
    // widths darf null sein (altes Szenen-Level ohne Breiten) – dann
    // gilt überall die normale Wegbreite.
    public static void SetSegments(Vector3[] a, Vector3[] b, float[] widths = null)
    {
        Segments.Clear();
        if (a == null || b == null) return;
        int n = Mathf.Min(a.Length, b.Length);
        for (int i = 0; i < n; i++)
        {
            float w = widths != null && i < widths.Length && widths[i] > 0.1f ? widths[i] : PathWidth;
            Segments.Add(new Segment(a[i], b[i], w));
        }
    }

    // Einzelnes Weg-Segment nachträglich bauen und eintragen, ohne
    // die vorhandenen Segmente zu löschen – für den Verbinder
    // zwischen West- und Ost-Halle (eine große Ebene). parent muss
    // auf (0,0,0) stehen, a/b sind Welt-Koordinaten.
    public static void AddSegment(Transform parent, Vector3 a, Vector3 b, float width = PathWidth)
    {
        if (parent == null) return;
        Material curbMat = DungeonCityVisuals.CreateMaterial(new Color(0.16f, 0.15f, 0.14f));
        BuildSegment(parent, a, b, width, curbMat);
        // Auch eintragen, damit Spawns/Props den Verbinder meiden
        // (fehlte früher – der Ost-Verbinder war unsichtbar).
        Segments.Add(new Segment(a, b, width));
    }

    // Janis' Wege EXAKT nach seiner Zeichnung (26.12. 23:45:
    // "du hast die wege nicht so eingezeichnet wie ich sie
    // will"). Die roten Linien auf dem Editor-Screenshot
    // (wege.png, ganze 120x120-Map, isometrisch) wurden
    // vermessen: Map-Ecken im Bild SW(600,1025) SE(1745,585)
    // NW(105,465) NE(1250,25), affine Umrechnung Bild->Welt,
    // Linien als Welt-Polylinien digitalisiert (Overlay-Check
    // gegen die Zeichnung, Abweichung ca. 1-2 m). Der grosse
    // Bogen oben war ausserhalb der Map gezeichnet und ist
    // auf den Nordrand (z=114) geklemmt; Linienenden an den
    // Raendern enden am Map-Rand. KEINE zusaetzlichen Wege,
    // keine regelmaessigen Achsen, keine Verbinder mehr.
    public static readonly Vector2[][] DrawingLines =
    {
        // West-Aussenlinie + Nordrand + Ost-Vertikale bis Sueden.
        new[] { V(22,65), V(13,62), V(7,63), V(5,72), V(5,88), V(6,102), V(8,113), V(14,115), V(24,116), V(32,115), V(42,114), V(55,114), V(66,114), V(71,111), V(72,103), V(80,103), V(87,104), V(89,98), V(89,86), V(89,70), V(89,58), V(89,50), V(89,38), V(90,24), V(90,12) },
        // D-Schleife Osten.
        new[] { V(90,32), V(96,33), V(102,30), V(103,22), V(100,14), V(94,11), V(90,12) },
        // Mittlere Nord-Linie.
        new[] { V(22,65), V(21,76), V(21,85), V(26,88), V(36,90), V(46,93), V(53,96), V(54,86), V(54,74), V(54,67) },
        // Diagonale + Vertikale x=22 zum Suedrand.
        new[] { V(54,67), V(44,62), V(34,58), V(25,55), V(22,55), V(22,44), V(22,32), V(22,18), V(22,6), V(22,-1) },
        // Vertikale x=32 am Nordrand.
        new[] { V(32,114), V(32,102), V(32,89) },
        // Suedwest-Kurve (Spawn/Auto) + Mittel-Vertikale.
        new[] { V(3,-1), V(3,8), V(4,16), V(8,21), V(15,24), V(24,27), V(34,29), V(40,32), V(47,34), V(54,36), V(56,38), V(55,48), V(54,60), V(54,67) },
        // Sued-Mitte + Bodenlinie nach Osten.
        new[] { V(40,32), V(40,20), V(40,8), V(41,1), V(47,2), V(55,4), V(63,4), V(68,6), V(76,9), V(84,11), V(90,12) },
        // Abzweig zum Suedrand.
        new[] { V(68,6), V(68,-1) },
        // Ost-Aussenlinie.
        new[] { V(89,50), V(98,55), V(108,57), V(112,58), V(112,44), V(112,28), V(112,14), V(111,4), V(104,1), V(95,-1), V(88,-1) },
        // Stummel Mitte-Ost.
        new[] { V(71,59), V(79,61), V(86,64), V(89,65) },
        // Grosser Bogen oben, auf die Map geklemmt.
        new[] { V(65,114), V(78,114), V(92,112), V(101,104), V(98,93), V(92,87), V(89,85) },
    };
    static Vector2 V(float x, float z) { return new Vector2(x, z); }

    // Zeichnungs-Wege fuer eine Halle bauen: Polylinien auf
    // das Hallen-Rechteck (Welt offset-3..offset+57) clippen,
    // in Stuecke <= 4 m teilen (Terrain-Hoehen, Kurven) und
    // in lokalen Hallen-Koordinaten bauen. Segmente stehen
    // danach lokal in Segments (IsOnPath/ClearPaths/Bruecken
    // im Hallenbau), MergePathSegments macht Welt daraus.
    public static void BuildDrawingPathsForHall(Transform parent, float offsetX, float offsetZ)
    {
        var segs = new List<Segment>();
        float minX = offsetX - 3f, maxX = offsetX + 57f;
        float minZ = offsetZ - 3f, maxZ = offsetZ + 57f;
        foreach (var line in DrawingLines)
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector2 a = line[i], b = line[i + 1];
                if (!ClipToRect(ref a, ref b, minX, minZ, maxX, maxZ)) continue;
                float len = Vector2.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
                for (int k = 0; k < steps; k++)
                {
                    Vector2 p0 = Vector2.Lerp(a, b, (float)k / steps);
                    Vector2 p1 = Vector2.Lerp(a, b, (float)(k + 1) / steps);
                    segs.Add(new Segment(
                        new Vector3(p0.x - offsetX, 0f, p0.y - offsetZ),
                        new Vector3(p1.x - offsetX, 0f, p1.y - offsetZ)));
                }
            }
        BuildSegmentList(parent, segs);
        Debug.Log("Dungeon City: Zeichnungs-Wege Halle (" + offsetX + "," + offsetZ + "): " + segs.Count + " Stuecke.");
    }

    static bool ClipToRect(ref Vector2 a, ref Vector2 b,
        float minX, float minZ, float maxX, float maxZ)
    {
        Vector2 d = b - a;
        float t0 = 0f, t1 = 1f;
        float[] p = { -d.x, d.x, -d.y, d.y };
        float[] q = { a.x - minX, maxX - a.x, a.y - minZ, maxZ - a.y };
        for (int i = 0; i < 4; i++)
        {
            if (Mathf.Abs(p[i]) < 0.00001f) { if (q[i] < 0f) return false; }
            else
            {
                float t = q[i] / p[i];
                if (p[i] < 0f) t0 = Mathf.Max(t0, t);
                else t1 = Mathf.Min(t1, t);
                if (t0 > t1) return false;
            }
        }
        Vector2 na = a + d * t0, nb = a + d * t1;
        a = na; b = nb;
        return Vector2.Distance(a, b) > 0.05f;
    }

    // Wand-Oeffnungen, wo Janis' Linien eine Hallen-Naht
    // kreuzen (sonst laeuft der Weg in die unsichtbare Wand):
    // seamX=true: Naht x=57, Rueckgabe z-Werte; sonst Naht
    // z=57, Rueckgabe x-Werte. Nur Kreuzungen im Bereich
    // lo..hi (Hallen-Haelfte der Naht).
    public static List<float> DrawingSeamCrossings(bool seamX, float lo, float hi)
    {
        var result = new List<float>();
        foreach (var line in DrawingLines)
            for (int i = 0; i < line.Length - 1; i++)
            {
                float a = seamX ? line[i].x : line[i].y;
                float b = seamX ? line[i + 1].x : line[i + 1].y;
                if ((a - 57f) * (b - 57f) >= 0f) continue;
                float t = (57f - a) / (b - a);
                float at = seamX
                    ? Mathf.Lerp(line[i].y, line[i + 1].y, t)
                    : Mathf.Lerp(line[i].x, line[i + 1].x, t);
                if (at >= lo && at <= hi) result.Add(at);
            }
        return result;
    }

    // Raeum-Sweep nach dem Bau (Janis, 26.12. 23:39: nichts
    // mitten im Weg): Gruppen direkt unter root, deren Mitte
    // auf einem Weg liegt, werden seitlich vom Weg geschoben.
    // Wege/Bruecken/Haeuser/Tore/Waende/Markt bleiben stehen.
    static readonly string[] SweepKeep =
    {
        "StonePath", "MainRoad", "Path", "DungeonGround", "Wall",
        "Bridge", "River", "Water", "House", "External", "Veridian",
        "Village", "Safe", "Market", "WorldGate", "WorldNorthGate",
        "Gate", "Arch", "AlienArch", "Janis", "Player", "Quest",
        "Vendor", "Mimic", "Chest", "Spawn", "Signpost", "WorldSign",
        "Torch", "Fountain", "Brunnen", "Campfire", "Lagerfeuer",
        "MountainBackdrop", "DrivableCar", "MeadowGrass", "BoundaryCollider",
    };
    // reground=true nur fuer den finalen Sweep NACH
    // DungeonHeight.Apply (Sachen stehen schon auf Terrain-
    // hoehe, y wird um die Hoehendifferenz korrigiert).
    // Beim Hallenbau (vor Apply) bleibt y unveraendert,
    // sonst wuerde Apply doppelt heben.
    public static int ClearPaths(Transform root, bool reground = false)
    {
        if (root == null || Segments.Count == 0) return 0;
        int moved = 0;
        var children = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in root) children.Add(c);
        // Drei Durchlaeufe: Geschobenes darf nicht auf dem
        // naechsten Wegstueck landen (Kurven/Kreuzungen der
        // Zeichnungs-Wege).
        for (int pass = 0; pass < 3; pass++)
        foreach (var c in children)
        {
            bool keep = false;
            foreach (var k in SweepKeep)
                if (c.name.StartsWith(k)) { keep = true; break; }
            if (keep) continue;
            var rends = c.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) continue;
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            if (b.size.x > 7f || b.size.z > 7f) continue; // Gruppen/Haeuser
            Vector3 center = b.center;
            // Naechstes Segment + Abstand zur Wegkante.
            float bestDist = float.MaxValue; Vector3 bestPoint = center; float bestHalf = 1.2f;
            foreach (var seg in Segments)
            {
                Vector2 a = new Vector2(seg.a.x, seg.a.z);
                Vector2 bb = new Vector2(seg.b.x, seg.b.z);
                Vector2 p = new Vector2(center.x, center.z);
                Vector2 ab = bb - a;
                float t = ab.sqrMagnitude > 0.0001f
                    ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                Vector2 q = a + ab * t;
                float d = Vector2.Distance(p, q);
                if (d < bestDist)
                {
                    bestDist = d; bestHalf = seg.width * 0.5f;
                    bestPoint = new Vector3(q.x, center.y, q.y);
                }
            }
            float radius = Mathf.Max(b.extents.x, b.extents.z);
            if (bestDist >= bestHalf + radius + 0.35f) continue;
            Vector3 away = center - bestPoint; away.y = 0f;
            if (away.sqrMagnitude < 0.001f) away = Vector3.right;
            away.Normalize();
            float push = bestHalf + radius + 0.7f - bestDist;
            Vector3 before = c.position;
            c.position += away * push;
            if (reground)
            {
                Vector3 after = c.position;
                float dy = DungeonHeight.HeightAtWorld(after.x, after.z)
                         - DungeonHeight.HeightAtWorld(before.x, before.z);
                c.position = after + Vector3.up * dy;
            }
            if (pass == 0) moved++;
        }
        if (moved > 0)
            Debug.Log("Dungeon City: " + moved + " Sachen vom Weg gerauemt.");
        return moved;
    }

    static bool NearSegment(Vector2 p, Segment s, float extraMargin)
    {
        float half = s.width * 0.5f + extraMargin;
        Vector2 a = new Vector2(s.a.x, s.a.z);
        Vector2 b = new Vector2(s.b.x, s.b.z);
        Vector2 ab = b - a;
        float len2 = ab.sqrMagnitude;
        float t = len2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
        return (p - (a + ab * t)).sqrMagnitude < half * half;
    }

    // Liegt diese Position auf einem Weg (2D, x/z)? extraMargin gibt
    // zusätzlich Platz (z.B. Baumstamm-Radius). Die Hauptstraße ist
    // breiter – ihre Segmente bringen ihre eigene Breite mit. Ohne
    // Segmente (noch kein Level gebaut) gilt alles als frei.
    public static bool IsOnPath(Vector3 worldPos, float extraMargin = 0f)
    {
        // Grosszuegiger Abstand (Janis, 26.12. 23:39: Sachen
        // mitten im Weg): alles mit Margin >= 0 haelt zusaetzlich
        // 0,9 m Abstand zur Wegkante. Negative Margins (bewusst
        // am Wegrand) bleiben unveraendert.
        if (extraMargin >= 0f) extraMargin += 0.9f;
        Vector2 p = new Vector2(worldPos.x, worldPos.z);
        foreach (var s in Segments)
            if (NearSegment(p, s, extraMargin)) return true;
        return false;
    }

    static void BuildSegment(Transform parent, Vector3 a, Vector3 b, float width, Material curbMat)
    {
        Vector3 dir = b - a;
        dir.y = 0f;
        float len = dir.magnitude;
        if (len < 0.1f) return;
        dir /= len;
        Vector3 mid = (a + b) * 0.5f;
        mid.y = 0.03f;
        float angleY = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, angleY, 0f);
        Vector3 perp = new Vector3(dir.z, 0f, -dir.x);

#if UNITY_EDITOR
        // Pack-Wege zuerst: echte EMBERHOLD-Platten + Bordsteine.
        // Gibt false zurück, wenn kein Pack da ist – dann der
        // bisherige Plane-Streifen (siehe unten).
        if (DungeonAssetProps.TryBuildPath(parent, a, b, mid, rot, dir, perp, len, width, curbMat))
        {
            BuildPathPolish(parent, a, b, mid, rot, dir, perp, len, width);
            Segments.Add(new Segment(a, b, width));
            return;
        }
#endif

        // Fallback (kein Pack / Player-Build): Steinplatten-Streifen
        // als Plane mit floor_stone-Textur, alle 2 m wiederholt
        // (pro Segment eigenes Material wegen Tiling).
        var strip = GameObject.CreatePrimitive(PrimitiveType.Plane);
        strip.name = width > PathWidth + 0.1f ? "MainRoad" : "StonePath";
        DungeonCityVisuals.DestroyObject(strip.GetComponent<Collider>());
        strip.transform.SetParent(parent, false);
        strip.transform.position = mid;
        strip.transform.rotation = rot;
        strip.transform.localScale = new Vector3(width / 10f, 1f, len / 10f);
        // Pflaster-Variante je Segment (Yughues 01..13), sonst
        // floor_stone wie bisher (Player-Build ohne Editor).
        int segSeed = (int)(a.x * 31f + a.z * 7f + b.x * 3f + b.z);
        var stripMat = DungeonAssetProps.CobbleMaterial(segSeed,
            new Vector2(width / PathWidth, Mathf.Max(1f, len / 2f)),
            new Color(0.80f, 0.78f, 0.75f));
        if (stripMat == null)
            stripMat = DungeonCityVisuals.CreateTexturedMaterial("floor_stone",
                new Vector2(width / PathWidth, Mathf.Max(1f, len / 2f)));
        if (stripMat != null)
        {
            if (stripMat.HasProperty("_BaseColor")) stripMat.SetColor("_BaseColor", new Color(0.75f, 0.75f, 0.75f));
            if (stripMat.HasProperty("_Color")) stripMat.SetColor("_Color", new Color(0.75f, 0.75f, 0.75f));
            strip.GetComponent<Renderer>().material = stripMat;
        }

        Material curbCobble = DungeonAssetProps.CobbleMaterial(segSeed + 4,
            new Vector2(1f, Mathf.Max(1f, len / 2f)), new Color(0.62f, 0.60f, 0.58f));
        BuildCodeCurbs(parent, mid, rot, perp, len, width,
            curbCobble != null ? curbCobble : curbMat);
        BuildPathPolish(parent, a, b, mid, rot, dir, perp, len, width);

        Segments.Add(new Segment(a, b, width));
    }

    // Bordsteine an beiden Seiten: lange, flache Kisten, 0,16 m hoch –
    // der Spieler steigt einfach drüber (kein Collider, blockiert
    // weder Spieler noch Gegner noch Pfadfinder). Fallback, wenn das
    // EMBERHOLD-BorderCourse-Prefab fehlt.
    public static void BuildCodeCurbs(Transform parent, Vector3 mid, Quaternion rot, Vector3 perp, float len, float width, Material curbMat)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            curb.name = "PathCurb";
            DungeonCityVisuals.DestroyObject(curb.GetComponent<Collider>());
            curb.transform.SetParent(parent, false);
            curb.transform.position = mid + perp * (side * (width * 0.5f + 0.125f)) + new Vector3(0f, 0.05f, 0f);
            curb.transform.rotation = rot;
            curb.transform.localScale = new Vector3(0.25f, 0.16f, len);
            if (curbMat != null) curb.GetComponent<Renderer>().material = curbMat;
        }
    }

    // Wege geiler (Janis, 26.12. 21:23): Trailer-Details auf jedem
    // Segment, egal ob Pack-Platten oder Plane-Fallback – leuchtende
    // Runen-Linien am Rand (Cyan West, Magenta Ost/Crimson) mit
    // Runen-Strichen, dunkle Fugen quer alle ~3 m (Platten-Gefuehl),
    // Pfützen mit Glanz und auf der Hauptstraße Kanaldeckel.
    // Alles flach ohne Collider: befahrbar, Pfadfinder merkt nichts,
    // keine Deko steht im Weg. Materialien werden gecacht.
    static Material runeCyanMat, runeMagentaMat, jointMat, puddleMat, manholeMat;
    static Material PolishMat(ref Material cache, Color color, bool unlit, float smoothness)
    {
        if (cache != null) return cache;
        cache = DungeonCityVisuals.CreateMaterial(color, unlit);
        if (cache != null && cache.HasProperty("_Smoothness"))
            cache.SetFloat("_Smoothness", smoothness);
        if (cache != null && cache.HasProperty("_Metallic"))
            cache.SetFloat("_Metallic", smoothness > 0.6f ? 0.55f : 0.05f);
        return cache;
    }

    static void FlatPart(Transform parent, PrimitiveType type, string name,
        Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().material = mat;
        var r = go.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;
    }

    static void BuildPathPolish(Transform parent, Vector3 a, Vector3 b,
        Vector3 mid, Quaternion rot, Vector3 dir, Vector3 perp,
        float len, float width)
    {
        bool east = EastHallPaths || mid.x >= 60f;
        bool main = width > PathWidth + 0.1f;
        Material joint = PolishMat(ref jointMat, new Color(0.07f, 0.07f, 0.08f), false, 0.25f);
        Material puddle = PolishMat(ref puddleMat, new Color(0.05f, 0.10f, 0.16f), false, 0.95f);
        Material manhole = PolishMat(ref manholeMat, new Color(0.16f, 0.16f, 0.18f), false, 0.7f);

        // Runen-Linien entfernt (Janis, 26.12. 22:32: „runray").

        var rng = new System.Random((int)(a.x * 977f + a.z * 131f + b.x * 17f + b.z * 7f));
        // Runen-Striche + Fugen entlang des Segments.
        for (float d = 1.6f; d < len - 0.6f; d += 3.1f)
        {
            Vector3 p = a + dir * d;
            p.y = 0.045f;
            FlatPart(parent, PrimitiveType.Cube, "PathJoint", p, rot,
                new Vector3(width - 0.30f, 0.018f, 0.09f), joint);
        }
        // Pfützen: flache glänzende Scheiben, versetzt zur Mitte.
        int puddles = Mathf.Clamp((int)(len / (main ? 6f : 9f)), 0, main ? 8 : 5);
        for (int i = 0; i < puddles; i++)
        {
            float d = (float)(0.15 + 0.7 * rng.NextDouble()) * len;
            float off = (float)(rng.NextDouble() - 0.5) * (width - 1.1f);
            Vector3 p = a + dir * d + perp * off;
            p.y = 0.05f;
            float r = 0.60f + (float)rng.NextDouble() * 0.65f;
            FlatPart(parent, PrimitiveType.Cylinder, "PathPuddle", p, rot,
                new Vector3(r * 2f, 0.016f, r * 1.35f), puddle);
        }
        // Kanaldeckel nur auf der Hauptstraße.
        if (main)
            for (float d = 6f; d < len - 2f; d += 14f)
            {
                Vector3 p = a + dir * d + perp * ((rng.NextDouble() < 0.5 ? -1f : 1f) * width * 0.22f);
                p.y = 0.05f;
                FlatPart(parent, PrimitiveType.Cylinder, "PathManhole", p, rot,
                    new Vector3(0.68f, 0.03f, 0.68f), manhole);
                FlatPart(parent, PrimitiveType.Cylinder, "PathManholeRing",
                    p + new Vector3(0f, 0.012f, 0f), rot,
                    new Vector3(0.44f, 0.03f, 0.44f), joint);
            }
    }
}
