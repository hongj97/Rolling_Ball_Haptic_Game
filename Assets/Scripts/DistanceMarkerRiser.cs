using UnityEngine;

/// <summary>
/// Keeps a distance-marker sign hidden below the road until the player is within
/// a short lead distance, then smoothly raises it from underground into place.
/// </summary>
public class DistanceMarkerRiser : MonoBehaviour
{
    private Transform player;
    private Vector3 raisedPosition;
    private Vector3 hiddenPosition;
    private float triggerDistance = 8f;
    private float riseDuration = 0.5f;
    private float riseTimer = -1f;
    private bool finished;
    private bool initialized;

    public void Initialize(Transform playerTransform, Vector3 raised, float trigger, float depth, float duration)
    {
        player = playerTransform;
        raisedPosition = raised;
        triggerDistance = Mathf.Max(0.1f, trigger);
        riseDuration = Mathf.Max(0.01f, duration);
        hiddenPosition = raised - Vector3.up * Mathf.Max(0.1f, depth);
        initialized = true;

        // In the editor (not playing) show the sign immediately so the level is visible.
        if (!Application.isPlaying)
        {
            transform.position = raisedPosition;
            finished = true;
            return;
        }

        transform.position = hiddenPosition;
    }

    private void Update()
    {
        if (!initialized || finished)
        {
            return;
        }

        if (player == null)
        {
            transform.position = raisedPosition;
            finished = true;
            return;
        }

        if (riseTimer < 0f)
        {
            float distanceAhead = raisedPosition.z - player.position.z;
            if (distanceAhead > triggerDistance)
            {
                return;
            }

            riseTimer = 0f;
        }

        riseTimer += Time.deltaTime;
        float t = Mathf.Clamp01(riseTimer / riseDuration);
        float eased = Mathf.SmoothStep(0f, 1f, t);
        transform.position = Vector3.Lerp(hiddenPosition, raisedPosition, eased);

        if (t >= 1f)
        {
            transform.position = raisedPosition;
            finished = true;
        }
    }
}
