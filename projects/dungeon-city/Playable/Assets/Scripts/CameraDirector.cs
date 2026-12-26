using UnityEngine;

// Cinematic camera moves for Dungeon City:
// - Intro sweep: at Play start the camera flies from high above down to
//   the player over ~2.5 s, then hands over to SimpleFollow.
// - Boss zoom: when a boss wave starts the camera pulls back for a few
//   seconds so the whole boss fits in frame (WaveManager calls BossZoom).
// The existing hit shake (CameraShake2) keeps working on top of both.
public class CameraDirector : MonoBehaviour
{
    static CameraDirector instance;

    // Current zoom factor for SimpleFollow (1 = normal, >1 = pulled back).
    public static float Zoom = 1f;

    SimpleFollow follow;
    bool sweeping;
    float sweepT;
    Vector3 sweepFrom;
    float zoomUntil;

    void Awake()
    {
        instance = this;
    }

    public void BeginIntro(SimpleFollow f)
    {
        follow = f;
        if (follow == null || follow.target == null) return;
        follow.enabled = false;
        sweepFrom = follow.target.position + follow.offset * 2.1f + Vector3.up * 9f;
        transform.position = sweepFrom;
        sweepT = 0f;
        sweeping = true;
    }

    public static void BossZoom()
    {
        if (instance != null) instance.zoomUntil = Time.time + 4f;
    }

    void LateUpdate()
    {
        // Ease the zoom factor towards its target (boss zoom or normal).
        float targetZoom = Time.time < zoomUntil ? 1.25f : 1f;
        Zoom = Mathf.Lerp(Zoom, targetZoom, Time.deltaTime * 1.5f);

        if (!sweeping || follow == null || follow.target == null) return;
        sweepT += Time.deltaTime / 2.5f;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sweepT));
        transform.position = Vector3.Lerp(sweepFrom, follow.target.position + follow.offset, k);
        transform.LookAt(follow.target.position);
        transform.position += CameraShake2.CurrentOffset;
        if (sweepT >= 1f)
        {
            sweeping = false;
            follow.enabled = true;
        }
    }
}
