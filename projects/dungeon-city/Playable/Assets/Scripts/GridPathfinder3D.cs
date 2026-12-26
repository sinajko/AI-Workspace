using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// XZ-grid A* pathfinding for Dungeon City's 3D top-down ARPG.
/// Ground is detected with a downward ray; obstacles use a dedicated layer mask.
/// </summary>
public class GridPathfinder3D : MonoBehaviour
{
    public static GridPathfinder3D Instance { get; private set; }

    [Header("Grid")]
    [Min(1)] public int width = 60;
    [Min(1)] public int height = 60;
    [Min(0.1f)] public float cellSize = 1f;
    public Vector2 origin = new Vector2(-3f, -3f);
    public float groundRayHeight = 3f;
    public float groundRayDepth = 5f;
    public LayerMask groundMask = ~0;

    [Header("Obstacles")]
    public LayerMask obstacleMask = ~0;
    [Min(0.05f)] public float obstacleRadius = 0.4f;
    [Min(0.05f)] public float obstacleCheckHeight = 0.8f;

    [Header("Search")]
    [Min(1)] public int maxSearchNodes = 18000;
    [Min(0f)] public float actorHeight = 1f;

    private bool[] walkable;
    private float[] groundHeights;
    private readonly List<int> cachedReachableCells = new List<int>();
    private Vector2Int cachedReachableStart;
    private bool hasReachableCache;
    private static readonly RaycastHit[] GroundHits = new RaycastHit[16];
    private static readonly Collider[] ObstacleHits = new Collider[32];

    private static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0),
        new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1),
        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    private struct HeapNode
    {
        public int index;
        public float priority;
        public HeapNode(int nodeIndex, float nodePriority)
        {
            index = nodeIndex;
            priority = nodePriority;
        }
    }

    private sealed class MinHeap
    {
        private readonly List<HeapNode> items = new List<HeapNode>();
        public int Count { get { return items.Count; } }

        public void Push(HeapNode item)
        {
            items.Add(item);
            int child = items.Count - 1;
            while (child > 0)
            {
                int parent = (child - 1) / 2;
                if (items[parent].priority <= items[child].priority) break;
                HeapNode swap = items[parent];
                items[parent] = items[child];
                items[child] = swap;
                child = parent;
            }
        }

        public HeapNode Pop()
        {
            HeapNode result = items[0];
            int last = items.Count - 1;
            items[0] = items[last];
            items.RemoveAt(last);

            int parent = 0;
            while (true)
            {
                int left = parent * 2 + 1;
                int right = left + 1;
                if (left >= items.Count) break;
                int smallest = right < items.Count && items[right].priority < items[left].priority ? right : left;
                if (items[parent].priority <= items[smallest].priority) break;
                HeapNode swap = items[parent];
                items[parent] = items[smallest];
                items[smallest] = swap;
                parent = smallest;
            }
            return result;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Dungeon City: Es darf nur einen GridPathfinder3D pro Szene geben.", this);
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Configure(Vector3 worldOrigin, int gridWidth, int gridHeight, float size)
    {
        origin = new Vector2(worldOrigin.x, worldOrigin.z);
        width = Mathf.Max(1, gridWidth);
        height = Mathf.Max(1, gridHeight);
        cellSize = Mathf.Max(0.1f, size);
    }

    public void RebuildGrid()
    {
        int total = width * height;
        hasReachableCache = false;
        cachedReachableCells.Clear();
        walkable = new bool[total];
        groundHeights = new float[total];

        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = ToIndex(x, z);
                Vector3 center = CellCenter(x, z, 0f);
                // Hoehen-Terrain (Janis, 26.12. 23:00): Ray ueber
                // der Terrainhoehe starten, sonst fehlen Huegel
                // im Grid (Gegner wuerden dort nicht spawnen/
                // laufen). Das Terrain-Mesh (DungeonGround) ist
                // der Boden – nicht die tiefste Flaeche (alte
                // Logik fuer flachen Boden + Daecher darueber).
                float terrainY = DungeonHeight.HeightAtWorld(center.x, center.z);
                float rayHeight = Mathf.Max(groundRayHeight, terrainY + 3f);
                Vector3 rayStart = center + Vector3.up * rayHeight;
                int hitCount = Physics.RaycastNonAlloc(
                    rayStart,
                    Vector3.down,
                    GroundHits,
                    rayHeight + groundRayDepth,
                    groundMask,
                    QueryTriggerInteraction.Ignore);

                bool hasGround = false;
                RaycastHit groundHit = new RaycastHit();
                float lowestGroundY = float.PositiveInfinity;
                bool hasTerrain = false;
                for (int h = 0; h < hitCount; h++)
                {
                    Collider hitCollider = GroundHits[h].collider;
                    if (hitCollider == null || GroundHits[h].normal.y < 0.6f) continue;
                    if (hitCollider.CompareTag("Player")) continue;
                    if (hitCollider.GetComponentInParent<EnemyAI>() != null ||
                        hitCollider.GetComponentInParent<BossController>() != null) continue;
                    if (hitCollider.gameObject.name == "DungeonGround")
                    {
                        groundHit = GroundHits[h];
                        hasGround = true;
                        hasTerrain = true;
                        continue;
                    }
                    if (!hasTerrain && GroundHits[h].point.y < lowestGroundY)
                    {
                        lowestGroundY = GroundHits[h].point.y;
                        groundHit = GroundHits[h];
                        hasGround = true;
                    }
                }

                if (!hasGround)
                {
                    walkable[index] = false;
                    continue;
                }

                Vector3 obstaclePoint = new Vector3(center.x, groundHit.point.y + obstacleCheckHeight, center.z);
                bool blocked = false;
                if (obstacleMask.value != 0)
                {
                    int obstacleCount = Physics.OverlapSphereNonAlloc(
                        obstaclePoint, obstacleRadius, ObstacleHits, obstacleMask,
                        QueryTriggerInteraction.Ignore);
                    for (int o = 0; o < obstacleCount; o++)
                    {
                        Collider obstacle = ObstacleHits[o];
                        if (obstacle == null || obstacle.CompareTag("Player")) continue;
                        // Terrain-Mesh ist Boden, kein Hindernis
                        // (Hang oberhalb der Zelle wuerde sonst
                        // jede Hangzelle blockieren).
                        if (obstacle.gameObject.name == "DungeonGround") continue;
                        if (obstacle.GetComponentInParent<Health>() != null) continue;
                        blocked = true;
                        break;
                    }
                }

                walkable[index] = !blocked;
                groundHeights[index] = groundHit.point.y;
            }
        }
    }

    public bool FindPath(Vector3 worldStart, Vector3 worldTarget, List<Vector3> result)
    {
        result.Clear();
        if (walkable == null || walkable.Length != width * height) return false;

        Vector2Int start = WorldToCell(worldStart);
        Vector2Int goal = WorldToCell(worldTarget);
        if (!IsInside(start) || !IsInside(goal)) return false;

        if (!IsWalkable(goal) && !TryFindNearbyWalkable(goal, 4, out goal)) return false;
        if (!IsWalkable(start) && !TryFindNearbyWalkable(start, 4, out start)) return false;

        int total = width * height;
        int startIndex = ToIndex(start.x, start.y);
        int goalIndex = ToIndex(goal.x, goal.y);
        float[] gScore = new float[total];
        int[] parent = new int[total];
        bool[] closed = new bool[total];
        for (int i = 0; i < total; i++)
        {
            gScore[i] = float.PositiveInfinity;
            parent[i] = -1;
        }

        MinHeap open = new MinHeap();
        gScore[startIndex] = 0f;
        open.Push(new HeapNode(startIndex, Heuristic(start, goal)));
        int visited = 0;

        while (open.Count > 0 && visited < maxSearchNodes)
        {
            HeapNode item = open.Pop();
            int currentIndex = item.index;
            if (closed[currentIndex]) continue;
            if (currentIndex == goalIndex)
            {
                BuildPath(parent, startIndex, goalIndex, result);
                return result.Count > 0 || startIndex == goalIndex;
            }

            closed[currentIndex] = true;
            visited++;
            Vector2Int current = FromIndex(currentIndex);

            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int next = current + Directions[d];
                if (!IsInside(next) || !IsWalkable(next)) continue;
                // Steigungsgrenze (Hoehen-Terrain): Gegner
                // klettern keine Klippen, sie routen ueber
                // Rampen/Wege. Max. Terrain-Steigung ca.
                // 0,73 m/m, Grenze 0,85 (diagonal 1,2).
                if (groundHeights != null)
                {
                    float dh = Mathf.Abs(
                        groundHeights[ToIndex(next.x, next.y)] -
                        groundHeights[ToIndex(current.x, current.y)]);
                    bool diag = next.x != current.x && next.y != current.y;
                    if (dh > (diag ? 1.2f : 0.85f)) continue;
                }

                bool diagonal = next.x != current.x && next.y != current.y;
                if (diagonal && (!IsWalkable(new Vector2Int(current.x, next.y)) ||
                                 !IsWalkable(new Vector2Int(next.x, current.y))))
                    continue;

                int nextIndex = ToIndex(next.x, next.y);
                if (closed[nextIndex]) continue;

                float tentative = gScore[currentIndex] + (diagonal ? 1.41421356f : 1f);
                if (tentative >= gScore[nextIndex]) continue;

                gScore[nextIndex] = tentative;
                parent[nextIndex] = currentIndex;
                open.Push(new HeapNode(nextIndex, tentative + Heuristic(next, goal)));
            }
        }

        return false;
    }

    public bool TryGetRandomWalkablePosition(Vector3 from, float minimumDistance, out Vector3 position)
    {
        position = from;
        if (walkable == null || walkable.Length == 0) return false;

        if (!BuildReachableCache(from)) return false;
        if (cachedReachableCells.Count == 0) return false;

        int startIndex = Random.Range(0, cachedReachableCells.Count);
        for (int offset = 0; offset < cachedReachableCells.Count; offset++)
        {
            int index = cachedReachableCells[(startIndex + offset) % cachedReachableCells.Count];
            Vector2Int cell = FromIndex(index);
            Vector3 candidate = CellCenter(cell.x, cell.y, groundHeights[index] + actorHeight);
            Vector2 delta = new Vector2(candidate.x - from.x, candidate.z - from.z);
            if (delta.sqrMagnitude < minimumDistance * minimumDistance) continue;
            position = candidate;
            return true;
        }
        return false;
    }

    private bool BuildReachableCache(Vector3 from)
    {
        Vector2Int start = WorldToCell(from);
        if (!IsInside(start)) return false;
        if (!IsWalkable(start) && !TryFindNearbyWalkable(start, 4, out start)) return false;
        if (hasReachableCache && cachedReachableStart == start) return true;

        cachedReachableCells.Clear();
        bool[] visited = new bool[walkable.Length];
        Queue<int> queue = new Queue<int>();
        int startIndex = ToIndex(start.x, start.y);
        visited[startIndex] = true;
        queue.Enqueue(startIndex);

        while (queue.Count > 0)
        {
            int currentIndex = queue.Dequeue();
            cachedReachableCells.Add(currentIndex);
            Vector2Int current = FromIndex(currentIndex);

            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int next = current + Directions[d];
                if (!IsInside(next) || !IsWalkable(next)) continue;
                // Steigungsgrenze (Hoehen-Terrain): Gegner
                // klettern keine Klippen, sie routen ueber
                // Rampen/Wege. Max. Terrain-Steigung ca.
                // 0,73 m/m, Grenze 0,85 (diagonal 1,2).
                if (groundHeights != null)
                {
                    float dh = Mathf.Abs(
                        groundHeights[ToIndex(next.x, next.y)] -
                        groundHeights[ToIndex(current.x, current.y)]);
                    bool diag = next.x != current.x && next.y != current.y;
                    if (dh > (diag ? 1.2f : 0.85f)) continue;
                }
                bool diagonal = next.x != current.x && next.y != current.y;
                if (diagonal && (!IsWalkable(new Vector2Int(current.x, next.y)) ||
                                 !IsWalkable(new Vector2Int(next.x, current.y)))) continue;

                int nextIndex = ToIndex(next.x, next.y);
                if (visited[nextIndex]) continue;
                visited[nextIndex] = true;
                queue.Enqueue(nextIndex);
            }
        }

        cachedReachableStart = start;
        hasReachableCache = true;
        return true;
    }

    private void BuildPath(int[] parent, int startIndex, int goalIndex, List<Vector3> result)
    {
        List<int> reversed = new List<int>();
        int current = goalIndex;
        int safety = width * height;
        while (current != startIndex && current >= 0 && safety-- > 0)
        {
            reversed.Add(current);
            current = parent[current];
        }
        if (current != startIndex)
        {
            result.Clear();
            return;
        }
        for (int i = reversed.Count - 1; i >= 0; i--)
        {
            int index = reversed[i];
            Vector2Int cell = FromIndex(index);
            result.Add(CellCenter(cell.x, cell.y, groundHeights[index] + actorHeight));
        }
    }

    private bool TryFindNearbyWalkable(Vector2Int center, int radius, out Vector2Int found)
    {
        for (int r = 1; r <= radius; r++)
        {
            for (int x = -r; x <= r; x++)
            {
                for (int z = -r; z <= r; z++)
                {
                    if (Mathf.Abs(x) != r && Mathf.Abs(z) != r) continue;
                    Vector2Int candidate = center + new Vector2Int(x, z);
                    if (IsInside(candidate) && IsWalkable(candidate))
                    {
                        found = candidate;
                        return true;
                    }
                }
            }
        }
        found = center;
        return false;
    }

    private float Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dz = Mathf.Abs(a.y - b.y);
        int diagonal = Mathf.Min(dx, dz);
        return dx + dz + (1.41421356f - 2f) * diagonal;
    }

    private Vector2Int WorldToCell(Vector3 world)
    {
        return new Vector2Int(
            Mathf.FloorToInt((world.x - origin.x) / cellSize),
            Mathf.FloorToInt((world.z - origin.y) / cellSize));
    }

    private Vector3 CellCenter(int x, int z, float y)
    {
        return new Vector3(
            origin.x + (x + 0.5f) * cellSize,
            y,
            origin.y + (z + 0.5f) * cellSize);
    }

    private bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.y >= 0 && cell.x < width && cell.y < height;
    }

    private bool IsWalkable(Vector2Int cell)
    {
        return IsInside(cell) && walkable[ToIndex(cell.x, cell.y)];
    }

    // Ist diese Weltposition begehbar? Für Spawn-Punkte, damit kein
    // Gegner in einem Baumstamm, einer Truhe oder einem Tisch spawnt.
    // Ohne Grid (noch nicht gebaut) gilt alles als begehbar.
    public bool IsWalkableAt(Vector3 worldPos)
    {
        if (walkable == null || walkable.Length != width * height) return true;
        return IsWalkable(WorldToCell(worldPos));
    }

    private int ToIndex(int x, int z) { return z * width + x; }
    private Vector2Int FromIndex(int index) { return new Vector2Int(index % width, index / width); }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 1f, 0.18f);
        for (int x = 0; x <= width; x++)
        {
            Vector3 a = new Vector3(origin.x + x * cellSize, 0.05f, origin.y);
            Gizmos.DrawLine(a, a + Vector3.forward * (height * cellSize));
        }
        for (int z = 0; z <= height; z++)
        {
            Vector3 a = new Vector3(origin.x, 0.05f, origin.y + z * cellSize);
            Gizmos.DrawLine(a, a + Vector3.right * (width * cellSize));
        }
    }
}