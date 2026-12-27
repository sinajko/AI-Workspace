using UnityEngine;

// Data of a hand-editable level that was built into the scene with
// "Dungeon City / Level in Szene bauen". The level root carries this
// component; FloorController uses it at Play instead of generating a
// new level, so everything Janis moves, copies or deletes in the
// Editor stays exactly where he put it.
public class LevelData : MonoBehaviour
{
    // Rooms (x, z) for enemy spawns and wandering.
    public Vector2[] roomMins;
    public Vector2[] roomMaxs;

    // Map bounds for the pathfinding grid.
    public float minX, minZ, maxX, maxZ;
    public int mapCellsX, mapCellsZ;
    public float cellSize = 1f;

    public int seed = 1337;

    // Bau-Version der gespeicherten Szene (Janis, 27.12. 00:20:
    // "in der bearbeiten ansicht sind die wege noch die alten").
    // Bei jeder sichtbaren Level-Aenderung erhoehen - der Editor
    // baut die Szene dann beim Start selbst neu und speichert,
    // damit Bearbeiten-Ansicht = Play-Stand. Janis_Level bleibt.
    public const int CurrentBuildVersion = 2026122715;
    public int buildVersion;

    // Steinwege (DungeonPaths): Start- und Endpunkte aller Segmente,
    // damit Play sie aus der Szene wieder eintragen kann (ArenaRooms
    // läuft bei einem Szenen-Level nicht, die Wege stehen aber schon
    // in der Szene – Spawns sollen sie trotzdem meiden). pathW =
    // Breite je Segment (Hauptstraße 3,4 m, Nebenwege 2,4 m); bei
    // alten Szenen ohne pathW gilt überall die normale Breite.
    public Vector3[] pathA;
    public Vector3[] pathB;
    public float[] pathW;
}
