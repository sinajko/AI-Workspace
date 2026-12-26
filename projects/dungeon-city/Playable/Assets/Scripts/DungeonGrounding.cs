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
        Vector3 origin = new Vector3(pos.x, referenceY + 2.6f, pos.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, 5.2f,
            ~0, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == null || hit.normal.y < 0.55f) continue;
            Transform t = hit.collider.transform;
            if (t.GetComponentInParent<Health>() != null) continue;
            if (t.GetComponentInParent<QuestGiver>() != null) continue;
            if (t.GetComponentInParent<DrivableCar>() != null) continue;
            float y = hit.point.y;
            // Nur Boden/Bruecke/Rampe nahe der Referenz: nichts
            // Hohes (Dach, Tisch, Auto, Fluss-Blocker-Oberkante).
            if (y > referenceY + 0.48f) continue;
            if (y < referenceY - 2.4f) continue;
            if (y > best) best = y;
        }
        return float.IsNegativeInfinity(best) ? fallback : best;
    }

    public static Vector3 Grounded(Vector3 pos, float referenceY, float fallback = 0f)
    {
        pos.y = GroundY(pos, referenceY, fallback);
        return pos;
    }
}
