using UnityEngine;

// 우하단 마스코트 새: 제자리에서 위아래로 부드럽게 떠다니고 살짝 좌우로 흔들림 (Animator의 날갯짓과 별개).
public class IdleHover : MonoBehaviour
{
    public float bobAmplitude = 0.15f;
    public float bobSpeed = 2f;
    public float yawAmplitude = 10f;
    public float yawSpeed = 1.1f;

    Vector3 basePos;
    Quaternion baseRot;
    float t;

    void Start()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
    }

    void Update()
    {
        t += Time.deltaTime;
        transform.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * bobSpeed) * bobAmplitude, 0f);
        transform.localRotation = baseRot * Quaternion.Euler(0f, Mathf.Sin(t * yawSpeed) * yawAmplitude, 0f);
    }
}
