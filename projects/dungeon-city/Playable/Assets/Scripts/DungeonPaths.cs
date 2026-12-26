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

    public struct Segment
    {
        public Vector3 a, b;
        public Segment(Vector3 from, Vector3 to) { a = from; b = to; }
    }

    // Alle Weg-Segmente des aktuellen Levels (x/z, y ist egal).
    public static readonly List<Segment> Segments = new List<Segment>();

    // Wege bauen: loopWaypoints ist ein geschlossener Ring (letzter
    // Punkt schliesst wieder zum ersten), jede Spur in spurs ist eine
    // offene Linie. y der Wegpunkte wird ignoriert (Wege liegen auf
    // 0,03). Alte Segmente werden ersetzt.
    public static void BuildPaths(Transform parent, Vector3[] loopWaypoints, params Vector3[][] spurs)
    {
        Segments.Clear();
        if (parent == null) return;

        Material curbMat = DungeonCityVisuals.CreateMaterial(new Color(0.16f, 0.15f, 0.14f));
        if (loopWaypoints != null && loopWaypoints.Length >= 2)
        {
            for (int i = 0; i < loopWaypoints.Length; i++)
            {
                Vector3 a = loopWaypoints[i];
                Vector3 b = loopWaypoints[(i + 1) % loopWaypoints.Length];
                BuildSegment(parent, a, b, curbMat);
            }
        }
        if (spurs != null)
        {
            foreach (var spur in spurs)
            {
                if (spur == null || spur.Length < 2) continue;
                for (int i = 0; i < spur.Length - 1; i++)
                    BuildSegment(parent, spur[i], spur[i + 1], curbMat);
            }
        }
    }

    // Segmente von aussen setzen (LevelData beim Play mit Szenen-Level).
    public static void SetSegments(Vector3[] a, Vector3[] b)
    {
        Segments.Clear();
        if (a == null || b == null) return;
        int n = Mathf.Min(a.Length, b.Length);
        for (int i = 0; i < n; i++)
            Segments.Add(new Segment(a[i], b[i]));
    }

    // Einzelnes Weg-Segment nachträglich bauen und eintragen, ohne
    // die vorhandenen Segmente zu löschen – für den Verbinder
    // zwischen West- und Ost-Halle (eine große Ebene). parent muss
    // auf (0,0,0) stehen, a/b sind Welt-Koordinaten.
    public static void AddSegment(Transform parent, Vector3 a, Vector3 b)
    {
        if (parent == null) return;
        Material curbMat = DungeonCityVisuals.CreateMaterial(new Color(0.16f, 0.15f, 0.14f));
        BuildSegment(parent, a, b, curbMat);
    }

    // Liegt diese Position auf einem Weg (2D, x/z)? extraMargin gibt
    // zusätzlich Platz (z.B. Baumstamm-Radius). Ohne Segmente (noch
    // kein Level gebaut) gilt alles als frei.
    public static bool IsOnPath(Vector3 worldPos, float extraMargin = 0f)
    {
        if (Segments.Count == 0) return false;
        float half = PathWidth * 0.5f + extraMargin;
        float half2 = half * half;
        Vector2 p = new Vector2(worldPos.x, worldPos.z);
        foreach (var s in Segments)
        {
            Vector2 a = new Vector2(s.a.x, s.a.z);
            Vector2 b = new Vector2(s.b.x, s.b.z);
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            Vector2 closest = a + ab * t;
            if ((p - closest).sqrMagnitude < half2) return true;
        }
        return false;
    }

    static void BuildSegment(Transform parent, Vector3 a, Vector3 b, Material curbMat)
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
        if (DungeonAssetProps.TryBuildPath(parent, a, b, mid, rot, dir, perp, len, curbMat))
        {
            Segments.Add(new Segment(a, b));
            return;
        }
#endif

        // Fallback (kein Pack / Player-Build): Steinplatten-Streifen
        // als Plane mit floor_stone-Textur, alle 2 m wiederholt
        // (pro Segment eigenes Material wegen Tiling).
        var strip = GameObject.CreatePrimitive(PrimitiveType.Plane);
        strip.name = "StonePath";
        DungeonCityVisuals.DestroyObject(strip.GetComponent<Collider>());
        strip.transform.SetParent(parent, false);
        strip.transform.position = mid;
        strip.transform.rotation = rot;
        strip.transform.localScale = new Vector3(PathWidth / 10f, 1f, len / 10f);
        var stripMat = DungeonCityVisuals.CreateTexturedMaterial("floor_stone",
            new Vector2(1f, Mathf.Max(1f, len / 2f)));
        if (stripMat != null)
        {
            if (stripMat.HasProperty("_BaseColor")) stripMat.SetColor("_BaseColor", new Color(0.75f, 0.75f, 0.75f));
            if (stripMat.HasProperty("_Color")) stripMat.SetColor("_Color", new Color(0.75f, 0.75f, 0.75f));
            strip.GetComponent<Renderer>().material = stripMat;
        }

        BuildCodeCurbs(parent, mid, rot, perp, len, curbMat);

        Segments.Add(new Segment(a, b));
    }

    // Bordsteine an beiden Seiten: lange, flache Kisten, 0,16 m hoch –
    // der Spieler steigt einfach drüber (kein Collider, blockiert
    // weder Spieler noch Gegner noch Pfadfinder). Fallback, wenn das
    // EMBERHOLD-BorderCourse-Prefab fehlt.
    public static void BuildCodeCurbs(Transform parent, Vector3 mid, Quaternion rot, Vector3 perp, float len, Material curbMat)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            curb.name = "PathCurb";
            DungeonCityVisuals.DestroyObject(curb.GetComponent<Collider>());
            curb.transform.SetParent(parent, false);
            curb.transform.position = mid + perp * (side * (PathWidth * 0.5f + 0.125f)) + new Vector3(0f, 0.05f, 0f);
            curb.transform.rotation = rot;
            curb.transform.localScale = new Vector3(0.25f, 0.16f, len);
            if (curbMat != null) curb.GetComponent<Renderer>().material = curbMat;
        }
    }
}
