using UnityEngine;

// DungeonExternalBuildings: echte 3D-Gebaeude-Modelle aus dem
// Internet statt Code-Boxen (Janis, 26.12. 21:32 Uhr: „dann
// baue sie besorge sie sir im internet").
//
// Quellen (beide CC0, frei auch fuer kommerzielle Spiele,
// Quellen + Lizenzen in QUELLEN-EXTERNE-GEBAEUDE.txt):
// - Quaternius „LowPoly Medieval Village Pack" (komplette
//   Haeuser: House_1..4, Inn, Blacksmith, Bell_Tower, Mill,
//   Sawmill, Stable), via OpenGameArt.
// - Kenney „Fantasy Town Kit 2.0" (Deko: Schornstein, Laterne,
//   Banner, kaputte Wand/Zaun, Karren, Saeule), via OpenGameArt.
//
// Die FBX liegen auf Janis' PC unter
// Assets/Resources/ExternalBuildings/ (Resources, damit sie in
// Play UND Player-Build laden). Fehlen sie, gibt TryPlace false
// zurueck und der Aufrufer baut das Code-Haus wie bisher.
public static class DungeonExternalBuildings
{
    // Alle 10 Modelle (Janis, 26.12. 22:28: ALLE Haeuser mit
    // Assets ersetzen, keine Code-Boxen mehr sichtbar).
    public static readonly string[] AllHouses =
    {
        "ExternalBuildings/Quaternius/House_1",
        "ExternalBuildings/Quaternius/House_2",
        "ExternalBuildings/Quaternius/House_3",
        "ExternalBuildings/Quaternius/House_4",
        "ExternalBuildings/Quaternius/Inn",
        "ExternalBuildings/Quaternius/Blacksmith",
        "ExternalBuildings/Quaternius/Bell_Tower",
        "ExternalBuildings/Quaternius/Mill",
        "ExternalBuildings/Quaternius/Stable",
        "ExternalBuildings/Quaternius/Sawmill",
    };
    public static readonly string[] SouthHouses =
    {
        "ExternalBuildings/Quaternius/House_1",
        "ExternalBuildings/Quaternius/House_2",
        "ExternalBuildings/Quaternius/House_3",
        "ExternalBuildings/Quaternius/House_4",
        "ExternalBuildings/Quaternius/Inn",
        "ExternalBuildings/Quaternius/Blacksmith",
    };
    public static readonly string[] TowerHouses =
    {
        "ExternalBuildings/Quaternius/Bell_Tower",
        "ExternalBuildings/Quaternius/Mill",
        "ExternalBuildings/Quaternius/House_1",
        "ExternalBuildings/Quaternius/Inn",
        "ExternalBuildings/Quaternius/Stable",
        "ExternalBuildings/Quaternius/Sawmill",
        "ExternalBuildings/Quaternius/House_3",
        "ExternalBuildings/Quaternius/Blacksmith",
    };

    // Zaehler fuer den Log-Beweis: wie viele Asset-Haeuser
    // stehen, wie oft musste der Code-Fallback ran.
    public static int PlacedCount;
    public static int FallbackCount;

    static bool? available;
    public static bool Available
    {
        get
        {
            if (available == null)
                available = Resources.Load<GameObject>(SouthHouses[0]) != null;
            return available.Value;
        }
    }

    // Stellt ein externes Gebaeude auf pos (Boden y=0), Front
    // nach rotY, gemessen auf targetHeight skaliert (Grund-
    // flaeche max. maxFoot, damit nichts in Wege/Tore ragt).
    // ruined = Ost-Ruinen: dunkel, Fenster aus, leicht schief.
    // Probiert alle Modelle der Reihe nach (ab startIdx), bis
    // eins laedt - ein fehlendes Modell darf nie ein Code-Haus
    // erzwingen, solange andere Assets da sind.
    public static bool TryPlaceAny(Transform parent, string[] models,
        int startIdx, Vector3 pos, float rotY, float targetHeight,
        float maxFoot, bool ruined, System.Random rng,
        bool toppled = false)
    {
        for (int i = 0; i < models.Length; i++)
            if (TryPlace(parent, models[(startIdx + i) % models.Length],
                    pos, rotY, targetHeight, maxFoot, ruined, rng, toppled))
                return true;
        FallbackCount++;
        return false;
    }

    public static bool TryPlace(Transform parent, string resource,
        Vector3 pos, float rotY, float targetHeight, float maxFoot,
        bool ruined, System.Random rng, bool toppled = false)
    {
        try
        {
            var prefab = Resources.Load<GameObject>(resource);
            if (prefab == null) return false;
            var go = Object.Instantiate(prefab, parent);
            go.name = "ExternalBuilding";
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Bounds b = BoundsIn(parent, go);
            if (b.size.y < 0.1f) { Destroy(go); return false; }
            float s = targetHeight / b.size.y;
            float foot = Mathf.Max(b.size.x, b.size.z) * s;
            if (foot > maxFoot) s *= maxFoot / foot;
            go.transform.localScale = Vector3.one * s;
            if (toppled)
                // Umgekipptes Asset-Haus (Ost-Suedreihe): liegt
                // auf der Front, Dach zur Halle - statt Code-
                // ToppledHouse. Bounds-Zentrierung unten setzt
                // den tiefsten Punkt auf y=0.
                go.transform.localRotation = Quaternion.Euler(68f, rotY, 4f);
            else if (ruined)
                go.transform.localRotation = Quaternion.Euler(
                    (float)rng.NextDouble() * 2f - 1f, rotY,
                    (float)rng.NextDouble() * 3f - 1.5f);
            Bounds placed = BoundsIn(parent, go);
            Vector3 lp = go.transform.localPosition;
            lp.x += pos.x - placed.center.x;
            lp.z += pos.z - placed.center.z;
            lp.y -= placed.min.y;
            go.transform.localPosition = lp;
            // Collider aus den gemessenen Bounds (Haus-lokal).
            if (go.GetComponentsInChildren<Collider>().Length == 0)
            {
                Bounds local = BoundsIn(go.transform, go);
                var box = go.AddComponent<BoxCollider>();
                box.center = local.center;
                box.size = local.size;
            }
            DungeonMaterialFix.FixUnder(go);
            Tint(go, ruined);
            if (!toppled) Decorate(parent, pos, rotY, placed, ruined, rng);
            PlacedCount++;
            return true;
        }
        catch { return false; }
    }

    // Kenney-Deko ans Haus: Laterne + Banner an der Front,
    // Ost zusaetzlich kaputte Wand/Zaun als Ruinen-Rest.
    static void Decorate(Transform parent, Vector3 pos, float rotY,
        Bounds placed, bool ruined, System.Random rng)
    {
        Vector3 front = Quaternion.Euler(0f, rotY, 0f) * Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, front);
        float half = Mathf.Max(placed.extents.x, placed.extents.z);
        // Moos am Haus-Sockel (Janis, 27.12. 00:11), Ruinen
        // staerker + Alien-Farn davor (Returnal Biom 1).
        int mossCount = ruined ? 3 : 2;
        for (int i = 0; i < mossCount; i++)
        {
            float sideOff = (float)rng.NextDouble() * half * 1.5f
                - half * 0.75f;
            DungeonMoss.Patch(parent,
                pos + front * (half + 0.05f) + right * sideOff
                    + new Vector3(0f, 0.55f, 0f),
                front,
                1.7f + (float)rng.NextDouble() * 1.3f,
                1.0f + (float)rng.NextDouble() * 0.7f, rng);
        }
        if (ruined)
            DungeonMoss.FernCluster(parent,
                pos + front * (half + 0.9f) - right * half * 0.5f,
                1.1f, rng);
        PlaceDeco(parent, "ExternalBuildings/Kenney/lantern",
            pos + front * (half + 0.7f) + right * 1.4f, rotY, 2.2f);
        if (!ruined)
            PlaceDeco(parent, rng.Next(2) == 0
                    ? "ExternalBuildings/Kenney/banner-red"
                    : "ExternalBuildings/Kenney/banner-green",
                pos + front * (half + 0.15f) - right * 1.6f, rotY, 2.6f);
        else
        {
            PlaceDeco(parent, "ExternalBuildings/Kenney/wall-broken",
                pos + front * (half + 1.6f) + right * 2.2f, rotY + 25f, 2.4f);
            PlaceDeco(parent, "ExternalBuildings/Kenney/fence-broken",
                pos + front * (half + 2.2f) - right * 2.4f, rotY - 15f, 1.1f);
        }
    }

    static void PlaceDeco(Transform parent, string resource,
        Vector3 pos, float rotY, float targetHeight)
    {
        try
        {
            var prefab = Resources.Load<GameObject>(resource);
            if (prefab == null) return;
            var go = Object.Instantiate(prefab, parent);
            go.name = "ExternalDeco";
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Bounds b = BoundsIn(parent, go);
            if (b.size.y < 0.05f) { Destroy(go); return; }
            go.transform.localScale = Vector3.one * (targetHeight / b.size.y);
            Bounds placed = BoundsIn(parent, go);
            Vector3 lp = go.transform.localPosition;
            lp.y -= placed.min.y;
            go.transform.localPosition = lp;
            foreach (var c in go.GetComponentsInChildren<Collider>())
                Destroy(c);
            DungeonMaterialFix.FixUnder(go);
            Tint(go, false);
        }
        catch { }
    }

    // Material-Farben auf den Trailer-Look abstimmen: dunkler,
    // Daecher Schiefer, Fenster warm leuchtend (Ruinen: aus).
    // Material-Namen der Packs: Plaster/Beige/RoofTiles/Stone/
    // Wood/Windows usw. (Quaternius), Kenney nutzt colormap.
    // Material-Cache: bei ~100 Asset-Haeusern nicht 100x
    // dasselbe Material klonen.
    static readonly System.Collections.Generic.Dictionary<string, Material>
        TintCache = new System.Collections.Generic.Dictionary<string, Material>();

    static void Tint(GameObject go, bool ruined)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string cacheKey = mats[i].name + "|" + ruined;
                Material cached;
                if (TintCache.TryGetValue(cacheKey, out cached) && cached != null)
                {
                    mats[i] = cached;
                    continue;
                }
                var m = new Material(mats[i]);
                string n = m.name.ToLowerInvariant();
                Color c = m.HasProperty("_BaseColor")
                    ? m.GetColor("_BaseColor") : Color.white;
                if (n.Contains("window"))
                {
                    c = ruined ? new Color(0.05f, 0.06f, 0.08f)
                               : new Color(1f, 0.62f, 0.22f);
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", ruined
                            ? Color.black : new Color(1f, 0.45f, 0.12f) * 1.6f);
                    }
                }
                else if (n.Contains("roof"))
                    c = ruined ? new Color(0.10f, 0.11f, 0.14f)
                               : new Color(0.16f, 0.19f, 0.26f);
                else if (n.Contains("plaster") || n.Contains("beige"))
                    c *= ruined ? 0.22f : 0.38f;
                else if (n.Contains("stone"))
                    c *= ruined ? 0.30f : 0.48f;
                else if (n.Contains("wood"))
                    c *= ruined ? 0.26f : 0.44f;
                else
                    c *= ruined ? 0.36f : 0.55f;
                // Biom-1-Angleich: gruener/gedaempfter, damit
                // Quaternius/Kenney/Code-Haeuser eine Welt sind.
                c = new Color(c.r * 0.72f, c.g * 0.95f, c.b * 0.78f, 1f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                TintCache[cacheKey] = m;
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }

    static Bounds BoundsIn(Transform space, GameObject obj)
    {
        var bounds = new Bounds();
        bool first = true;
        foreach (var r in obj.GetComponentsInChildren<Renderer>())
        {
            if (r == null || !r.enabled) continue;
            Bounds wb = r.bounds;
            Vector3 c = wb.center, e = wb.extents;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 p = space.InverseTransformPoint(
                            c + new Vector3(e.x * x, e.y * y, e.z * z));
                        if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                        else bounds.Encapsulate(p);
                    }
        }
        return bounds;
    }

    static void Destroy(Object o)
    {
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }
}
