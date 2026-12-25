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
        body.constraints |= RigidbodyConstraints.FreezePositionY |
                            RigidbodyConstraints.FreezeRotationX |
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

    private void FixedUpdate()
    {
        if (target == null) return;

        // No grid at all (not built yet): walk straight at the target.
        if (directFallback)
        {
            Vector3 toTarget = target.position - body.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                Vector3 dir = toTarget.normalized;
                body.MovePosition(Vector3.MoveTowards(body.position, target.position, moveSpeed * Time.fixedDeltaTime));
                body.MoveRotation(Quaternion.LookRotation(dir, Vector3.up));
            }
            return;
        }
        // No route (e.g. wall between us): wait, do not phase through walls.
        if (path.Count == 0) return;
        if (waypointIndex >= path.Count) return;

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
            body.MovePosition(Vector3.MoveTowards(current, destination, moveSpeed * Time.fixedDeltaTime));
            body.MoveRotation(Quaternion.LookRotation(direction, Vector3.up));
        }
    }
}