using UnityEngine;

// 돌이 화면 한쪽 끝에서 반대쪽 끝까지 가로질러 굴러가고, 다 지나가면 랜덤 위치/속도/방향으로 재시작.
public class SpinAndDrift : MonoBehaviour
{
    [Header("배치 범위(월드)")]
    public float yMin = -4.5f;
    public float yMax = 5.5f;
    public float zMin = 12f;
    public float zMax = 22f;
    public float edgeMargin = 2.5f;   // 화면 밖으로 완전히 나가는 여유

    [Header("속도")]
    public float speedMin = 1.5f;
    public float speedMax = 3.5f;

    [Header("굴르기")]
    public float rollPerSpeed = 70f;  // 이동속도 1당 회전 deg/sec
    public float tumble = 12f;        // 보조축 약한 텔블

    Camera cam;
    int dir = 1;
    float speed = 2f;
    float exitX = 14f;
    Vector3 spinAxis = Vector3.forward;
    float tumbleA, tumbleB;

    void Awake()
    {
        cam = Camera.main;
        if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
    }

    void Start()
    {
        Respawn(true);
    }

    void Update()
    {
        transform.position += Vector3.right * (dir * speed * Time.deltaTime);

        float roll = speed * rollPerSpeed * Time.deltaTime;
        transform.Rotate(spinAxis, -dir * roll, Space.World);
        transform.Rotate(Vector3.right, tumbleA * Time.deltaTime, Space.Self);
        transform.Rotate(Vector3.up, tumbleB * Time.deltaTime, Space.Self);

        if ((dir > 0 && transform.position.x > exitX) || (dir < 0 && transform.position.x < -exitX))
        {
            Respawn(false);
        }
    }

    float HalfWidthAt(float z)
    {
        if (cam == null) return 14f;
        float d = z - cam.transform.position.z;
        Vector3 r = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, d));
        Vector3 m = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, d));
        return Mathf.Abs(r.x - m.x);
    }

    void Respawn(bool firstSpawn)
    {
        dir = Random.value < 0.5f ? 1 : -1;
        speed = Random.Range(speedMin, speedMax);
        float y = Random.Range(yMin, yMax);
        float z = Random.Range(zMin, zMax);

        float halfW = HalfWidthAt(z);
        exitX = halfW + edgeMargin;

        float x = firstSpawn ? Random.Range(-halfW, halfW) : -dir * exitX;
        transform.position = new Vector3(x, y, z);
        transform.rotation = Random.rotation;

        spinAxis = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.2f, 0.2f), 1f).normalized;
        tumbleA = Random.Range(-tumble, tumble);
        tumbleB = Random.Range(-tumble, tumble);
    }
}
