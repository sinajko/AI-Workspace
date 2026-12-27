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
    public const int Current = 1;

    public static bool GroundOnly => Current <= 1;
    public static bool Walls => Current >= 2;
    public static bool Hills => Current >= 3;
    public static bool Nature => Current >= 4;
    public static bool Full => Current >= 5;
}
