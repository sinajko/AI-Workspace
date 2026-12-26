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

    // Steinwege (DungeonPaths): Start- und Endpunkte aller Segmente,
    // damit Play sie aus der Szene wieder eintragen kann (ArenaRooms
    // läuft bei einem Szenen-Level nicht, die Wege stehen aber schon
    // in der Szene – Spawns sollen sie trotzdem meiden).
    public Vector3[] pathA;
    public Vector3[] pathB;
}
