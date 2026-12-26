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

    // Nord-Verbinder der doppelt so großen Map (2x2 Hallen,
    // Welt-Koordinaten): von der Süd-Halle durchs Nord-Tor
    // (x 24..36 bei z=57) in die Nord-Halle, Route zwischen
    // Süd-Haus und Süd-Block hindurch (geprüft). IsOnPath hält
    // diese Strecken schon beim Bau jeder Halle frei, obwohl
    // die Segmente erst nach allen Hallen gelegt werden.
    public static readonly Segment[] NorthConnectors =
    {
        new Segment(new Vector3(27f, 0f, 42f), new Vector3(28.5f, 0f, 48f), MainRoadWidth),
        new Segment(new Vector3(28.5f, 0f, 48f), new Vector3(28.5f, 0f, 57f), MainRoadWidth),
        new Segment(new Vector3(28.5f, 0f, 57f), new Vector3(22.5f, 0f, 59.5f)),
        new Segment(new Vector3(22.5f, 0f, 59.5f), new Vector3(21.85f, 0f, 62f)),
        new Segment(new Vector3(21.85f, 0f, 62f), new Vector3(21.85f, 0f, 70f)),
        new Segment(new Vector3(21.85f, 0f, 70f), new Vector3(27f, 0f, 72f)),
        new Segment(new Vector3(87f, 0f, 42f), new Vector3(88.5f, 0f, 48f), MainRoadWidth),
        new Segment(new Vector3(88.5f, 0f, 48f), new Vector3(88.5f, 0f, 57f), MainRoadWidth),
        new Segment(new Vector3(88.5f, 0f, 57f), new Vector3(82.5f, 0f, 59.5f)),
        new Segment(new Vector3(82.5f, 0f, 59.5f), new Vector3(81.85f, 0f, 62f)),
        new Segment(new Vector3(81.85f, 0f, 62f), new Vector3(81.85f, 0f, 70f)),
        new Segment(new Vector3(81.85f, 0f, 70f), new Vector3(87f, 0f, 72f)),
    };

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
        Vector2 p = new Vector2(worldPos.x, worldPos.z);
        foreach (var s in Segments)
            if (NearSegment(p, s, extraMargin)) return true;
        // Nord-Verbinder freihalten: Beim Bau einer Halle sind
        // die Koordinaten lokal (0..57) – der Punkt wird in alle
        // vier Hallen-Offsets übersetzt und gegen die Welt-
        // Segmente geprüft. So steht keine Deko auf der Route,
        // egal in welcher Halle sie gerade gebaut wird.
        foreach (var s in NorthConnectors)
        {
            if (NearSegment(p, s, extraMargin)) return true;
            if (NearSegment(p + new Vector2(60f, 0f), s, extraMargin)) return true;
            if (NearSegment(p + new Vector2(0f, 60f), s, extraMargin)) return true;
            if (NearSegment(p + new Vector2(60f, 60f), s, extraMargin)) return true;
        }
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
        var stripMat = DungeonCityVisuals.CreateTexturedMaterial("floor_stone",
            new Vector2(width / PathWidth, Mathf.Max(1f, len / 2f)));
        if (stripMat != null)
        {
            if (stripMat.HasProperty("_BaseColor")) stripMat.SetColor("_BaseColor", new Color(0.75f, 0.75f, 0.75f));
            if (stripMat.HasProperty("_Color")) stripMat.SetColor("_Color", new Color(0.75f, 0.75f, 0.75f));
            strip.GetComponent<Renderer>().material = stripMat;
        }

        BuildCodeCurbs(parent, mid, rot, perp, len, width, curbMat);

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
}
