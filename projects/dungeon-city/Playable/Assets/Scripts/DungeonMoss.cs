using UnityEngine;

// Echtes Moos statt gruener Kreise (Janis, 27.12. 00:11:
// "moos soll das sein .. dein ernst.. such dir moos und mach
// es dahin wo es hinsollte. such auch mal so sachen wie bei
// returnal"). Moos-Textur: Poly Haven "Forest Leaves 02"
// (Rob Tuytel, CC0), unregelmaessige Alpha-Maske aus dem
// Foto geschnitten - siehe QUELLEN-MOOS.txt. Moos haengt
// jetzt da, wo es hingehoert: Ruinenwaende, Felswaende,
// Baumstaemme, Haus-Sockel, Flussufer. Keine Kreise mehr
// auf dem Boden.
public static class DungeonMoss
{
    static Material mossMat;
    static Material fernMat;

    static Material MossMaterial(bool fern)
    {
        if (fern && fernMat != null) return fernMat;
        if (!fern && mossMat != null) return mossMat;
        var m = DungeonCityVisuals.CreateTexturedMaterial("moss_patch");
        if (m == null) return null;
        // Dunkles, sattes Moosgruen; Farn-Variante tealig wie
        // Returnal-Leuchtflora (Biom 1), aber nicht hellblau.
        Color tint = fern ? new Color(0.30f, 0.62f, 0.48f, 1f)
                          : new Color(0.55f, 0.68f, 0.50f, 1f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 0f);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
        if (fern) fernMat = m; else mossMat = m;
        return m;
    }

    // Moos-Fleck an einer Flaeche: pos = Punkt auf der Flaeche
    // (parent-lokal), facing = Richtung, in die die Flaeche
    // zeigt (parent-lokal). Fleck liegt 6 cm davor, zufaellig
    // gedreht, ungleichmaessig gross - nie ein Kreis.
    public static void Patch(Transform parent, Vector3 pos,
        Vector3 facing, float width, float height,
        System.Random rng)
    {
        var mat = MossMaterial(false);
        if (mat == null || parent == null) return;
        Vector3 dir = facing.normalized;
        var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
        go.name = "MossPatch";
        DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos + dir * 0.06f;
        float roll = (float)rng.NextDouble() * 360f;
        go.transform.localRotation =
            Quaternion.AngleAxis(roll, dir) *
            Quaternion.LookRotation(dir) *
            Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale =
            new Vector3(width / 10f, 1f, height / 10f);
        var r = go.GetComponent<Renderer>();
        r.material = mat;
        r.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;
    }

    // Alien-Farn wie Returnal Biom 1: drei gekreuzte
    // Moos-Textur-Flaechen, tealig, am Fuss von Ruinen/
    // Klippen/Haeusern. Kein Collider.
    public static void FernCluster(Transform parent, Vector3 pos,
        float size, System.Random rng)
    {
        var mat = MossMaterial(true);
        if (mat == null || parent == null) return;
        float baseYaw = (float)rng.NextDouble() * 360f;
        for (int i = 0; i < 3; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "AlienFern";
            DungeonCityVisuals.DestroyObject(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition =
                pos + new Vector3(0f, size * 0.42f, 0f);
            Vector3 dir = Quaternion.Euler(0f,
                baseYaw + i * 60f, 0f) * Vector3.forward;
            go.transform.localRotation =
                Quaternion.LookRotation(dir) *
                Quaternion.Euler(78f, 0f, 0f);
            go.transform.localScale =
                new Vector3(size / 10f, 1f, size * 0.85f / 10f);
            var r = go.GetComponent<Renderer>();
            r.material = mat;
            r.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
        }
    }
}
