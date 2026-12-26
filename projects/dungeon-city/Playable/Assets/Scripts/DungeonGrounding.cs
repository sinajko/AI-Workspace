using UnityEngine;

// Bodenkontakt fuer Gegner/Boss/Auto/Loot (Janis, 26.12.:
// "Die Gegner laufen auch nicht auf dem Boden, sondern die
// schweben"). Der Spieler-Root steht 1 m ueber den Fuessen,
// Gegner-Fuesse sitzen am Root (lokal y=0) - wer die Spieler-Y
// kopiert, laesst Gegner 1 m schweben. Diese Hilfe misst die
// echte Bodenhoehe unter einem Punkt (Boden y=0, Brueckendeck
// ca. 0,30, Rampen dazwischen) und lehnt Daecher/Tische/Auto/
// Fluss-Blocker ab: akzeptiert wird nur eine nach oben zeigende
// Flaeche knapp ueber bis deutlich unter der Referenzhoehe.
public static class DungeonGrounding
{
    static readonly RaycastHit[] hits = new RaycastHit[24];

    public static float GroundY(Vector3 pos, float referenceY, float fallback = 0f)
    {
        // Hoehen-Terrain (Janis, 26.12. 23:00): Der Ray startet
        // ueber der Terrainhoehe an diesem Punkt, sonst verfehlt
        // er Huegel, wenn die Referenz (z.B. Spieler unten im
        // Tal, Spawn-Referenz 0) tiefer liegt als der Huegel.
        float terrainY = DungeonHeight.HeightAtWorld(pos.x, pos.z);
        float originY = Mathf.Max(referenceY, terrainY) + 2.6f;
        Vector3 origin = new Vector3(pos.x, originY, pos.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits,
            originY - Mathf.Min(referenceY, terrainY) + 2.6f,
            ~0, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        float terrainBest = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == null || hit.normal.y < 0.55f) continue;
            Transform t = hit.collider.transform;
            if (t.GetComponentInParent<Health>() != null) continue;
            if (t.GetComponentInParent<QuestGiver>() != null) continue;
            if (t.GetComponentInParent<DrivableCar>() != null) continue;
            float y = hit.point.y;
            // Das Terrain-Mesh selbst zaehlt immer (auch wenn es
            // ueber der Referenz liegt – Gegner-Spawn auf dem
            // Huegel, Truhe auf der Hoehe).
            if (hit.collider.gameObject.name == "DungeonGround")
            {
                if (y > terrainBest) terrainBest = y;
                continue;
            }
            // Nur Boden/Bruecke/Rampe nahe der Referenz: nichts
            // Hohes (Dach, Tisch, Auto, Fluss-Blocker-Oberkante).
            // Referenz ist jetzt die hoehere von Spieler-/
            // Terrainhoehe, damit Brueckendecks auf Hoehenzuegen
            // (Deck ca. 0,30 ueber Gelaende) weiter zaehlen.
            float refY = Mathf.Max(referenceY, terrainY);
            if (y > refY + 0.48f) continue;
            if (y < refY - 2.4f) continue;
            if (y > best) best = y;
        }
        // Bruecke/Rampe ueber dem Terrain gewinnt, sonst das
        // Terrain selbst, sonst bisheriger Fallback.
        if (!float.IsNegativeInfinity(best) &&
            (float.IsNegativeInfinity(terrainBest) || best > terrainBest))
            return best;
        if (!float.IsNegativeInfinity(terrainBest)) return terrainBest;
        return float.IsNegativeInfinity(best) ? fallback : best;
    }

    public static Vector3 Grounded(Vector3 pos, float referenceY, float fallback = 0f)
    {
        pos.y = GroundY(pos, referenceY, fallback);
        return pos;
    }
}
