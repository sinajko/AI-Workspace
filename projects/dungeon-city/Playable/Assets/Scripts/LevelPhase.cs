// Voll spielbar (Janis, 27.12. 17:10: Phase-1-Reduktion
// zurueckgenommen, Current=5 = alles an: Monster, Haeuser,
// Deko, Muster-Halle; 160x200, neue Wege, Fluss/See bleiben).
// Strukturierter Neuaufbau (Janis, 27.12. 16:15): nicht mehr
// alles auf einmal hinknallen. Eine Phase nach der anderen,
// Janis testet jede Phase, erst nach seinem OK kommt die
// naechste. Alles andere bleibt im Code stehen und wird nur
// nicht gebaut, solange seine Phase nicht dran ist.
//
// Phase 1: nur Boden (flach, eine Textur, Waldboden-Wege nach
//          Janis' Zeichnung) + Spieler zum Laufen. Keine
//          Monster, keine Haeuser, keine Deko, keine Baeume,
//          keine Felsen, keine sichtbaren Waende.
// Phase 2: Waende. Phase 3: Huegel. Phase 4: Baeume/Wiese/
//          Felsen. Danach Rest (Haeuser, Deko, Monster, ...).
// Plan: projects/dungeon-city/PHASEN-PLAN.md
public static class LevelPhase
{
    public const int Current = 5; // Voll spielbar (Janis 27.12. 17:10: spielbare Version wieder live)

    // Levelgroesse (Janis, 27.12. 16:21: 160 x 200 m statt
    // 120 x 120). 2x2 Hallen, jede 80 x 100 m. Welt-Bereich
    // x -4..156, z -5..195. Janis' Zeichnung (alt -3..117)
    // wird proportional darauf skaliert.
    public const float MapWidth = 160f, MapDepth = 200f;
    public const float HallWidth = 80f, HallDepth = 100f;
    public const float MapMinX = -4f, MapMaxX = 156f;
    public const float MapMinZ = -5f, MapMaxZ = 195f;
    public static float ScaleX(float oldX)
    { return MapMinX + (oldX + 3f) * (MapWidth / 120f); }
    public static float ScaleZ(float oldZ)
    { return MapMinZ + (oldZ + 3f) * (MapDepth / 120f); }

    public static bool GroundOnly => Current <= 1;
    public static bool Walls => Current >= 2;
    public static bool Hills => Current >= 3;
    public static bool Nature => Current >= 4;
    public static bool Full => Current >= 5;
}
