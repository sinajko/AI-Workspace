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
    // Neue Zeichnung Janis 27.12. 16:27 (wege_1.png, Top-Down,
    // rote Linien exakt, Overlay-Check, alte braune Wege ersetzt).
    public static readonly Vector2[][] DrawingLines =
    {
        new[] { V(-0.4f,48.4f), V(-0.4f,68.4f), V(-0.4f,92.2f), V(-0.4f,108.3f), V(2.4f,111.0f), V(14.7f,110.8f), V(24.5f,109.3f), V(26.0f,102.0f), V(26.3f,92.2f), V(26.0f,74.6f), V(27.0f,59.0f) },
        new[] { V(-1.8f,92.2f), V(14.7f,91.8f), V(26.3f,92.2f), V(43.2f,93.0f), V(54.9f,93.8f), V(57.7f,94.5f), V(49.5f,88.6f), V(41.4f,82.3f), V(38.4f,78.1f), V(40.4f,74.0f), V(46.3f,73.1f) },
        new[] { V(10.6f,72.7f), V(20.6f,73.3f), V(27.0f,73.1f), V(33.1f,71.1f), V(33.1f,59.0f), V(45.1f,58.4f), V(69.7f,58.6f), V(88.8f,58.9f), V(91.8f,59.0f) },
        new[] { V(10.6f,72.7f), V(10.4f,52.1f), V(9.8f,34.0f), V(11.2f,26.9f), V(17.1f,24.4f), V(35.3f,24.7f), V(58.6f,24.9f), V(79.5f,25.2f), V(95.2f,25.2f) },
        new[] { V(11.2f,26.9f), V(10.6f,19.5f), V(14.7f,14.5f), V(26.0f,13.2f), V(33.5f,15.0f), V(35.1f,20.3f), V(34.5f,24.7f) },
        new[] { V(-0.3f,27.2f), V(-0.1f,11.6f), V(1.4f,2.9f), V(7.0f,-0.3f), V(30.4f,-1.3f), V(54.9f,-1.8f), V(58.6f,-0.3f), V(58.7f,11.6f), V(58.6f,24.9f) },
        new[] { V(95.2f,25.2f), V(101.3f,25.7f), V(102.3f,32.8f), V(102.3f,43.4f), V(102.6f,47.8f), V(112.3f,48.1f), V(114.8f,47.8f) },
        new[] { V(114.8f,47.8f), V(115.2f,32.8f), V(113.9f,19.1f), V(108.5f,10.3f), V(98.6f,6.2f), V(88.8f,7.5f), V(81.9f,15.0f), V(78.7f,24.7f) },
        new[] { V(64.3f,82.3f), V(64.0f,99.5f), V(64.8f,109.3f), V(79.5f,110.3f), V(99.1f,110.5f), V(110.9f,110.0f), V(111.9f,96.4f), V(112.3f,81.8f) },
        new[] { V(64.3f,82.3f), V(74.6f,83.3f), V(86.9f,84.3f), V(88.8f,79.6f), V(88.8f,68.4f), V(88.8f,58.9f) },
        new[] { V(88.8f,77.7f), V(100.1f,81.4f), V(112.3f,81.8f), V(112.4f,65.9f), V(112.3f,48.1f) },
        new[] { V(80.0f,46.5f), V(68.7f,46.9f), V(60.8f,45.6f), V(58.7f,39.7f), V(60.3f,30.9f), V(67.2f,26.2f), V(78.7f,24.7f) },
        new[] { V(-0.4f,48.4f), V(-0.4f,45.9f), V(4.9f,46.1f), V(9.8f,46.5f) },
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
        // 160x200 (Janis 27.12. 16:21): Zeichnung proportional
        // skalieren, Halle 80x100, Welt x -4..156, z -5..195.
        float minX = offsetX - 4f, maxX = offsetX + 76f;
        float minZ = offsetZ - 5f, maxZ = offsetZ + 95f;
        foreach (var line in DrawingLines)
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector2 a = new Vector2(LevelPhase.ScaleX(line[i].x),
                                        LevelPhase.ScaleZ(line[i].y));
                Vector2 b = new Vector2(LevelPhase.ScaleX(line[i + 1].x),
                                        LevelPhase.ScaleZ(line[i + 1].y));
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
        float seam = seamX ? 76f : 95f; // skalierte Naht 160x200
        foreach (var line in DrawingLines)
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector2 pa = new Vector2(LevelPhase.ScaleX(line[i].x),
                                         LevelPhase.ScaleZ(line[i].y));
                Vector2 pb = new Vector2(LevelPhase.ScaleX(line[i + 1].x),
                                         LevelPhase.ScaleZ(line[i + 1].y));
                float a = seamX ? pa.x : pa.y;
                float b = seamX ? pb.x : pb.y;
                if ((a - seam) * (b - seam) >= 0f) continue;
                float t = (seam - a) / (b - a);
                float at = seamX
                    ? Mathf.Lerp(pa.y, pb.y, t)
                    : Mathf.Lerp(pa.x, pb.x, t);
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
        // Fluss/See/Bruecken (Janis 27.12. 17:01 unsichtbar):
        // Sweep darf Bruecken-Planken nicht vom Weg schieben.
        "Fluss", "SeeWasser", "Bruecke", "Planke", "Gelaender", "Pfosten",
        "Veridian", "Village", "Safe", "WorldGate", "WorldNorthGate",
        "Gate", "Arch", "AlienArch", "Janis", "Player", "Quest",
        "Vendor", "Mimic", "Chest", "Spawn",
        "MountainBackdrop", "DrivableCar", "BoundaryCollider",
            "MossPatch", "AlienFern", "ReelTech", "WetPuddle", "LightCone",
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

    // Wege sauber (Janis, 27.12. 00:18: "die wege sind
    // immernoch kacke"): KEIN Band-Mesh mehr. Die ueberlappenden
    // transparenten Segmente machten Flecken an jedem Stoss und
    // die Blatt-Textur wirkte dreckig. Der Weg wird jetzt als
    // sauberer Waldboden direkt in die Boden-Textur gemalt
    // (DungeonGroundTexture, Abstandsfeld zu genau diesen
    // Segmenten, weiche Kante) - keine Stoesse, keine Flecken,
    // folgt dem Terrain exakt. Hier wird nur das Segment
    // registriert (IsOnPath/ClearPaths/Bruecken/Maske).
    static void BuildSegment(Transform parent, Vector3 a, Vector3 b, float width, Material curbMat)
    {
        Vector3 dir = b - a;
        dir.y = 0f;
        if (dir.magnitude < 0.1f) return;
        Segments.Add(new Segment(a, b, width));
    }

    // Bordsteine gibt es nicht mehr (Waldboden-Wege, Janis
    // 23:59). Methode bleibt als No-Op, weil DungeonAssetProps
    // sie noch referenziert.
    public static void BuildCodeCurbs(Transform parent, Vector3 mid, Quaternion rot, Vector3 perp, float len, float width, Material curbMat)
    {
    }

}
