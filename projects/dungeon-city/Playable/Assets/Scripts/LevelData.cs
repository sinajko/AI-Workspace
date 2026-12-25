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
}
