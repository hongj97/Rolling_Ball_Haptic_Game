using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody))]
public class RollingRockController : MonoBehaviour
{
    [SerializeField] private float forwardForce = 22f;
    [SerializeField] private float steerForce = 34f;
    [SerializeField] private float maxForwardSpeed = 10f;
    [SerializeField] private float maxSideSpeed = 6f;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private PathChunkSpawner pathSpawner;
    [SerializeField] private HapticFeedbackPlayer haptics;
    [SerializeField] private float steeringHapticCooldown = 0.35f;
    [SerializeField] private float edgeWarningThreshold = 0.78f;
    [SerializeField] private float edgeWarningCooldown = 0.45f;
    [SerializeField] private float forwardSpeedPer100m = 1.2f;
    [SerializeField] private float forwardForcePer100m = 2f;
    [SerializeField] private float maxForwardSpeedCap = 22f;

    private Rigidbody body;
    private bool isRunning;
    private float lastSteerInput;
    private float nextSteeringHapticTime;
    private float nextEdgeHapticTime;
    private float runStartZ;

    public bool IsRunning
    {
        get { return isRunning; }
    }

    public void SetCameraTransform(Transform followCamera)
    {
        cameraTransform = followCamera;
    }

    public void SetPathSpawner(PathChunkSpawner spawner)
    {
        pathSpawner = spawner;
    }

    public void SetHaptics(HapticFeedbackPlayer feedback)
    {
        haptics = feedback;
    }

    public void StartRunning()
    {
        isRunning = true;
        runStartZ = transform.position.z;
    }

    public void StopRunning()
    {
        isRunning = false;
        if (body == null)
        {
            return;
        }

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    private void FixedUpdate()
    {
        if (!isRunning)
        {
            return;
        }

        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;

        if (cameraTransform != null)
        {
            forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        }

        float traveled = Mathf.Max(0f, transform.position.z - runStartZ);
        float level = Mathf.Floor(traveled / 100f);
        float currentForwardForce = forwardForce + level * forwardForcePer100m;
        float currentMaxForwardSpeed = Mathf.Min(maxForwardSpeedCap, maxForwardSpeed + level * forwardSpeedPer100m);

        float steer = ReadSteerInput();
        UpdateHaptics(steer);
        Vector3 force = forward * currentForwardForce + right * (steer * steerForce);
        body.AddForce(force, ForceMode.Force);

        float forwardSpeed = Vector3.Dot(body.linearVelocity, forward);
        if (forwardSpeed > currentMaxForwardSpeed)
        {
            body.linearVelocity -= forward * (forwardSpeed - currentMaxForwardSpeed);
        }

        float sideSpeed = Vector3.Dot(body.linearVelocity, right);
        if (Mathf.Abs(sideSpeed) > maxSideSpeed)
        {
            body.linearVelocity -= right * (sideSpeed - Mathf.Sign(sideSpeed) * maxSideSpeed);
        }
    }

    private float ReadSteerInput()
    {
        float input = 0f;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input += 1f;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        input += Input.GetAxisRaw("Horizontal");
#endif

        return Mathf.Clamp(input, -1f, 1f);
    }

    private void UpdateHaptics(float steer)
    {
        if (haptics == null)
        {
            return;
        }

        bool startedSteering = Mathf.Abs(steer) > 0.2f && Mathf.Abs(lastSteerInput) <= 0.2f;
        if (startedSteering && Time.time >= nextSteeringHapticTime)
        {
            haptics.PlaySteeringPulse();
            nextSteeringHapticTime = Time.time + steeringHapticCooldown;
        }

        lastSteerInput = steer;

        if (pathSpawner == null)
        {
            return;
        }

        Vector3 center;
        float halfWidth;
        if (!pathSpawner.TryGetNearestCenterlinePoint(transform.position, out center, out halfWidth))
        {
            return;
        }

        float lateralDistance = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(center.x, center.z));
        if (halfWidth > 0.01f && lateralDistance / halfWidth >= edgeWarningThreshold && Time.time >= nextEdgeHapticTime)
        {
            haptics.PlayEdgeWarningPulse();
            nextEdgeHapticTime = Time.time + edgeWarningCooldown;
        }
    }
}
