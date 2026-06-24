using UnityEngine;

public class ObstacleHitFeedback : MonoBehaviour
{
    [SerializeField] private float slowDownMultiplier = 0.55f;
    [SerializeField] private float knockbackForce = 4f;
    [SerializeField] private float upwardForce = 1.2f;
    [SerializeField] private float cooldown = 0.45f;
    [SerializeField] private HapticFeedbackPlayer haptics;

    private float nextHitTime;
    private EndlessRunnerGameManager gameManager;
    private bool counted;

    public void SetHaptics(HapticFeedbackPlayer feedback)
    {
        haptics = feedback;
    }

    public void SetGameManager(EndlessRunnerGameManager manager)
    {
        gameManager = manager;
    }


    private void OnCollisionEnter(Collision collision)
    {
        if (Time.time < nextHitTime || !collision.collider.CompareTag("Player"))
        {
            return;
        }

        Rigidbody body = collision.rigidbody;
        if (body == null)
        {
            return;
        }

        Vector3 horizontalVelocity = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
        body.linearVelocity = new Vector3(horizontalVelocity.x * slowDownMultiplier, body.linearVelocity.y, horizontalVelocity.z * slowDownMultiplier);

        Vector3 direction = (collision.transform.position - transform.position);
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = -collision.transform.forward;
        }

        body.AddForce(direction.normalized * knockbackForce + Vector3.up * upwardForce, ForceMode.Impulse);
        nextHitTime = Time.time + cooldown;

        if (haptics != null)
        {
            haptics.PlayHeavyPulse();
        }

        if (!counted)
        {
            counted = true;
            if (gameManager != null)
            {
                gameManager.LoseLife();
            }
        }
    }
}
