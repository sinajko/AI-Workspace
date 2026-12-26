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
// Waldboden-Wege (Janis, 26.12. 23:59: "mache die wege ohne
// feste textur. such dir waldboden als textur"): KEINE
// Pflasterplatten/Bordsteine/Fugen/Pfuetzen mehr. Jedes Segment
// ist ein weiches Band mit Waldboden-Textur (Poly Haven
// "Forest Floor", CC0, Resources/DungeonCity/forest_path.png,
// Alpha-Auslauf an den Raendern eingebacken), folgt dem
// Terrain pro Vertex (DungeonHeight.LiftPathMesh).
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
        "ForestPath", "StonePath", "MainRoad", "Path", "DungeonGround",
        "Wall", "Bridge", "River", "Water", "House", "External",
        "Veridian", "Village", "Safe", "WorldGate", "WorldNorthGate",
        "Gate", "Arch", "AlienArch", "Janis", "Player", "Quest",
        "Vendor", "Mimic", "Chest", "Spawn",
        "MountainBackdrop", "DrivableCar", "BoundaryCollider",
            "MossPatch", "AlienFern",
    };
    // reground=true nur fuer den finalen Sweep NACH
    // DungeonHeight.Apply (Sachen stehen schon auf Terrain-
    // hoehe, y wird um die Hoehendifferenz korrigiert).
    // Beim Hallenbau (vor Apply) bleibt y unveraendert,
    // sonst wuerde Apply doppelt heben.
    // NOTFALL-FIX (Janis, 27.12. 00:16: "es ist alles weg"):
    // Die rekursive Version rief pro Knoten
    // GetComponentsInChildren auf (quadratisch bei zehntausenden
    // Objekten) und fror den Levelbau in Halle 1 ein - Szenen-
    // Level war schon entfernt, Neubau kam nie an. Jetzt linear:
    // eine Traversierung, Bounds bottom-up gecacht, Kandidaten
    // top-down, drei Paesse nur noch mit gecachten Werten.
    struct SweepCandidate
    {
        public Transform t;
        public Vector3 center;
        public float radius;
    }

    public static int ClearPaths(Transform root, bool reground = false)
    {
        if (root == null || Segments.Count == 0) return 0;
        int moved = 0;
        var candidates = CollectSweepCandidates(root);
        // Drei Durchlaeufe: Geschobenes darf nicht auf dem
        // naechsten Wegstueck landen (Kurven/Kreuzungen der
        // Zeichnungs-Wege).
        for (int pass = 0; pass < 3; pass++)
        for (int i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            if (c.t == null) continue;
            Vector3 center = c.center;
            // Naechstes Segment + Abstand zur Wegkante.
            float bestDist = float.MaxValue; Vector3 bestPoint = center; float bestHalf = 1.2f;
            foreach (var seg in Segments)
            {
                Vector2 a = new Vector2(seg.a.x, seg.a.z);
                Vector2 bb = new Vector2(seg.b.x, seg.b.z);
                Vector2 pp = new Vector2(center.x, center.z);
                Vector2 ab = bb - a;
                float t = ab.sqrMagnitude > 0.0001f
                    ? Mathf.Clamp01(Vector2.Dot(pp - a, ab) / ab.sqrMagnitude) : 0f;
                Vector2 q = a + ab * t;
                float d = Vector2.Distance(pp, q);
                if (d < bestDist)
                {
                    bestDist = d; bestHalf = seg.width * 0.5f;
                    bestPoint = new Vector3(q.x, center.y, q.y);
                }
            }
            float radius = c.radius;
            if (bestDist >= bestHalf + radius + 1.2f) continue;
            Vector3 away = center - bestPoint; away.y = 0f;
            if (away.sqrMagnitude < 0.001f) away = Vector3.right;
            away.Normalize();
            float push = bestHalf + radius + 1.6f - bestDist;
            Vector3 before = c.t.position;
            c.t.position += away * push;
            c.center += away * push;
            if (reground)
            {
                Vector3 after = c.t.position;
                float dy = DungeonHeight.HeightAtWorld(after.x, after.z)
                         - DungeonHeight.HeightAtWorld(before.x, before.z);
                c.t.position = after + Vector3.up * dy;
                c.center += Vector3.up * dy;
            }
            candidates[i] = c;
            if (pass == 0) moved++;
        }
        if (moved > 0)
            Debug.Log("Dungeon City: " + moved + " Sachen vom Weg gerauemt.");
        return moved;
    }

    static bool IsSweepKeep(Transform t)
    {
        foreach (var k in SweepKeep)
            if (t.name.StartsWith(k)) return true;
        return false;
    }

    // Linear statt quadratisch: alle Transforms einmal holen,
    // Keep-Teilbaeume markieren, Renderer-Bounds von unten nach
    // oben zusammenfuehren, dann die hoechsten Gruppen <= 7 m
    // als Kandidaten nehmen (Kinder gehoeren zur Gruppe).
    static System.Collections.Generic.List<SweepCandidate>
        CollectSweepCandidates(Transform root)
    {
        var result = new System.Collections.Generic.List<SweepCandidate>();
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        var keepTree = new System.Collections.Generic.HashSet<Transform>();
        foreach (var t in all)
        {
            if (t == root) continue;
            if (IsSweepKeep(t) || (t.parent != null && keepTree.Contains(t.parent)))
                keepTree.Add(t);
        }
        var bounds = new System.Collections.Generic.Dictionary<Transform, Bounds>();
        for (int i = all.Length - 1; i >= 0; i--)
        {
            Transform t = all[i];
            Bounds b;
            bool has = bounds.TryGetValue(t, out b);
            var rend = t.GetComponent<Renderer>();
            if (rend != null)
            {
                if (has) b.Encapsulate(rend.bounds);
                else { b = rend.bounds; has = true; }
            }
            if (!has) continue;
            bounds[t] = b;
            Transform parent = t.parent;
            if (parent != null && parent != root.parent)
            {
                Bounds pb;
                if (bounds.TryGetValue(parent, out pb))
                {
                    pb.Encapsulate(b);
                    bounds[parent] = pb;
                }
                else bounds[parent] = b;
            }
        }
        // Top-down: hoechste Gruppe <= 7 m ist Kandidat.
        var stack = new System.Collections.Generic.Stack<Transform>();
        for (int i = root.childCount - 1; i >= 0; i--)
            stack.Push(root.GetChild(i));
        while (stack.Count > 0)
        {
            Transform t = stack.Pop();
            if (t == null || keepTree.Contains(t) ||
                !t.gameObject.activeInHierarchy) continue;
            Bounds b;
            if (bounds.TryGetValue(t, out b) &&
                b.size.x <= 7f && b.size.z <= 7f)
            {
                result.Add(new SweepCandidate
                {
                    t = t,
                    center = b.center,
                    radius = Mathf.Max(b.extents.x, b.extents.z)
                });
                continue; // Kinder gehoeren zur Gruppe
            }
            for (int i = t.childCount - 1; i >= 0; i--)
                stack.Push(t.GetChild(i));
        }
        return result;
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
        // 1,6 m Abstand zur Wegkante (breiter freier Korridor,
        // Janis 23:59). Negative Margins (bewusst
        // am Wegrand) bleiben unveraendert.
        if (extraMargin >= 0f) extraMargin += 1.6f;
        Vector2 p = new Vector2(worldPos.x, worldPos.z);
        foreach (var s in Segments)
            if (NearSegment(p, s, extraMargin)) return true;
        return false;
    }

    // Waldboden-Band statt Platten (Janis, 26.12. 23:59):
    // weiches Mesh entlang des Segments, Waldboden-Textur mit
    // Alpha-Auslauf, keine Bordsteine/Fugen/Pfuetzen/Kanal-
    // deckel. Vertices alle ~1 m, damit das Band dem Terrain
    // folgt (DungeonHeight hebt jeden Vertex einzeln).
    static Material forestPathMat;
    static Material ForestPathMaterial()
    {
        if (forestPathMat != null) return forestPathMat;
        forestPathMat = DungeonCityVisuals.CreateTexturedMaterial("forest_path");
        if (forestPathMat == null) return null;
        // Transparent, damit der Alpha-Auslauf der Textur wirkt.
        if (forestPathMat.HasProperty("_Surface"))
            forestPathMat.SetFloat("_Surface", 1f);
        if (forestPathMat.HasProperty("_Blend"))
            forestPathMat.SetFloat("_Blend", 0f);
        if (forestPathMat.HasProperty("_AlphaClip"))
            forestPathMat.SetFloat("_AlphaClip", 0f);
        if (forestPathMat.HasProperty("_ZWrite"))
            forestPathMat.SetFloat("_ZWrite", 0f);
        forestPathMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        forestPathMat.renderQueue = 3000;
        return forestPathMat;
    }

    static void BuildSegment(Transform parent, Vector3 a, Vector3 b, float width, Material curbMat)
    {
        Vector3 dir = b - a;
        dir.y = 0f;
        float len = dir.magnitude;
        if (len < 0.1f) return;
        dir /= len;
        Vector3 perp = new Vector3(dir.z, 0f, -dir.x);
        // Sichtbares Band breiter als der Weg, Rand laeuft aus.
        float bandWidth = width + 1.6f;
        int steps = Mathf.Max(1, Mathf.CeilToInt(len / 1f));
        // Querschnitt: 5 Punkte, UV-u 0..1 (Alpha in Textur).
        float[] across = { -0.5f, -0.25f, 0f, 0.25f, 0.5f };
        var verts = new Vector3[(steps + 1) * across.Length];
        var uvs = new Vector2[verts.Length];
        for (int i = 0; i <= steps; i++)
        {
            Vector3 center = a + dir * (len * i / steps);
            for (int j = 0; j < across.Length; j++)
            {
                Vector3 v = center + perp * (across[j] * bandWidth);
                v.y = 0.04f;
                int idx = i * across.Length + j;
                verts[idx] = v;
                // Textur alle ~2,4 m laengs wiederholen.
                uvs[idx] = new Vector2(j / (float)(across.Length - 1),
                    len * i / steps / 2.4f);
            }
        }
        var tris = new int[steps * (across.Length - 1) * 6];
        int t = 0;
        for (int i = 0; i < steps; i++)
            for (int j = 0; j < across.Length - 1; j++)
            {
                int v0 = i * across.Length + j;
                int v1 = v0 + 1;
                int v2 = v0 + across.Length;
                int v3 = v2 + 1;
                tris[t++] = v0; tris[t++] = v2; tris[t++] = v1;
                tris[t++] = v1; tris[t++] = v2; tris[t++] = v3;
            }
        var mesh = new Mesh();
        mesh.name = "ForestPath";
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("ForestPath");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.material = ForestPathMaterial();
        renderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;

        Segments.Add(new Segment(a, b, width));
    }

    // Bordsteine gibt es nicht mehr (Waldboden-Wege, Janis
    // 23:59). Methode bleibt als No-Op, weil DungeonAssetProps
    // sie noch referenziert.
    public static void BuildCodeCurbs(Transform parent, Vector3 mid, Quaternion rot, Vector3 perp, float len, float width, Material curbMat)
    {
    }

}
