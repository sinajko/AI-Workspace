using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyPathFollower3D : MonoBehaviour
{
    [Min(0.1f)] public float moveSpeed = 2.6f;
    [Min(0.05f)] public float repathInterval = 0.4f;
    [Min(0.05f)] public float waypointTolerance = 0.3f;
    [Min(0.1f)] public float targetMoveThreshold = 0.8f;

    private Rigidbody body;
    private Transform target;
    private readonly List<Vector3> path = new List<Vector3>();
    private int waypointIndex;
    private float nextRepathTime;
    private Vector3 lastTargetPosition;
    // True when no grid exists (yet): steer straight at the target instead
    // of standing still. Enemies must never just stand around.
    private bool directFallback;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;
        // Y nicht einfrieren: Gegner muessen auf Bruecken hoch
        // und wieder runter (Bodenkontakt, Janis 26.12.).
        body.constraints |= RigidbodyConstraints.FreezeRotationX |
                            RigidbodyConstraints.FreezeRotationZ;
    }

    public void SetTarget(Transform newTarget, float speed)
    {
        if (newTarget == null)
        {
            StopFollowing();
            return;
        }

        moveSpeed = Mathf.Max(0.1f, speed);
        if (target != newTarget)
        {
            target = newTarget;
            nextRepathTime = 0f;
        }

        if (Time.time >= nextRepathTime ||
            (target.position - lastTargetPosition).sqrMagnitude >= targetMoveThreshold * targetMoveThreshold)
            RecalculatePath();
    }

    public void StopFollowing()
    {
        target = null;
        path.Clear();
        waypointIndex = 0;
    }

    private void RecalculatePath()
    {
        if (target == null) return;
        nextRepathTime = Time.time + repathInterval;
        lastTargetPosition = target.position;
        waypointIndex = 0;
        path.Clear();

        GridPathfinder3D pathfinder = GridPathfinder3D.Instance;
        if (pathfinder != null)
        {
            // No route through the walls: stand still and wait for the
            // next repath, never walk straight through a wall.
            directFallback = false;
            pathfinder.FindPath(body.position, target.position, path);
        }
        else
        {
            directFallback = true;
            path.Clear();
        }
    }

    // Fuesse auf den Boden ziehen (Boden/Brueckendeck/Rampe),
    // sanft statt Snap. Referenz ist die aktuelle Root-Hoehe,
    // damit Daecher/Tische nie als Boden zaehlen.
    Vector3 Grounded(Vector3 pos)
    {
        float ground = DungeonGrounding.GroundY(pos, pos.y, pos.y);
        pos.y = Mathf.MoveTowards(pos.y, ground, 3.2f * Time.fixedDeltaTime);
        return pos;
    }

    private void FixedUpdate()
    {
        if (target == null)
        {
            // Auch im Leerlauf nicht schweben.
            Vector3 idle = Grounded(body.position);
            if (Mathf.Abs(idle.y - body.position.y) > 0.001f)
                body.MovePosition(idle);
            return;
        }

        // No grid at all (not built yet): walk straight at the target.
        if (directFallback)
        {
            Vector3 toTarget = target.position - body.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                Vector3 dir = toTarget.normalized;
                Vector3 dest = target.position;
                dest.y = body.position.y;
                body.MovePosition(Grounded(Vector3.MoveTowards(body.position, dest, moveSpeed * Time.fixedDeltaTime)));
                body.MoveRotation(Quaternion.LookRotation(dir, Vector3.up));
            }
            return;
        }
        // No route (e.g. wall between us): wait, do not phase through walls.
        if (path.Count == 0 || waypointIndex >= path.Count)
        {
            Vector3 idle = Grounded(body.position);
            if (Mathf.Abs(idle.y - body.position.y) > 0.001f)
                body.MovePosition(idle);
            return;
        }

        Vector3 current = body.position;
        Vector3 destination = path[waypointIndex];
        destination.y = current.y;
        Vector3 delta = destination - current;

        if (delta.sqrMagnitude <= waypointTolerance * waypointTolerance)
        {
            waypointIndex++;
            if (waypointIndex >= path.Count) return;
            destination = path[waypointIndex];
            destination.y = current.y;
            delta = destination - current;
        }

        if (delta.sqrMagnitude > 0.0001f)
        {
            Vector3 direction = delta.normalized;
            body.MovePosition(Grounded(Vector3.MoveTowards(current, destination, moveSpeed * Time.fixedDeltaTime)));
            body.MoveRotation(Quaternion.LookRotation(direction, Vector3.up));
        }
    }
}