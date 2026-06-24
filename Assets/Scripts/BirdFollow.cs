using UnityEngine;

public class BirdFollow : MonoBehaviour
{
    public Transform target;          // Rolling_Rock_Player
    public float heightOffset = 1.2f;

    void LateUpdate()
    {
        if (target == null) return;
        transform.position = target.position + Vector3.up * heightOffset;
        // 위치만 따라감, 회전은 안 받음 → 새는 항상 바로 섬
    }
}
