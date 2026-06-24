using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FallRespawn : MonoBehaviour
{
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private float fallY = -8f;
    [SerializeField] private float groundY = 0.75f;   // 트랙 표면 Y (pathY와 동일). 공이 여기 + 반지름에 안착
    [SerializeField] private EndlessRunnerGameManager gameManager;

    private Rigidbody body;
    private bool hasFallen;

    public void SetRespawnPoint(Transform point)
    {
        respawnPoint = point;
    }

    public void SetGameManager(EndlessRunnerGameManager manager)
    {
        gameManager = manager;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (!hasFallen && transform.position.y < fallY)
        {
            hasFallen = true;
            if (gameManager != null)
            {
                gameManager.HandlePlayerFall();
            }

            // Let the ball keep falling. It is only repositioned on restart (Respawn).
        }
    }

    public void Respawn()
    {
        Vector3 position = respawnPoint != null ? respawnPoint.position : Vector3.zero;

        // 공이 트랙 위에 안착하도록 콜라이더 반지름만큼 높이 보정 (마커 Y와 무관).
        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere != null)
        {
            float scale = Mathf.Max(transform.lossyScale.x, Mathf.Max(transform.lossyScale.y, transform.lossyScale.z));
            position.y = groundY + sphere.radius * scale + 0.05f;
        }

        transform.position = position;
        transform.rotation = Quaternion.identity;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        hasFallen = false;
    }
}
