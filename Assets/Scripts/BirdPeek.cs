using UnityEngine;
using System.Collections;

// 새가 카메라 화면의 랜덤 가장자리에서 얼굴 반만 보이게 천천히 나왔다가, 잠깐 머문 뒤 빠르게 쏙 들어간다.
// 등장하는 가장자리에 맞춰 몸도 회전(forward축 롤)해서 머리가 항상 화면 안쪽을 향한다.
public class BirdPeek : MonoBehaviour
{
    public Camera cam;                 // 부모 카메라 (비우면 parent/Camera.main)
    public float localZ = 9f;          // 카메라 기준 깊이(크기 유지)
    public float emergeTime = 1.8f;    // 천천히 나오는 시간
    public float holdTime = 0.8f;      // 머무는 시간
    public float hideTime = 0.25f;     // 빠르게 들어가는 시간
    public float gapMin = 0.4f;        // 다음 등장까지 대기(최소)
    public float gapMax = 1.5f;        // 다음 등장까지 대기(최대)
    [Range(0f, 1f)] public float reveal = 0.18f; // 0=정확히 반만 보임, 클수록 더 보임

    [Header("정면 기준 자세 + 가장자리별 롤(카메라 forward축)")]
    public Vector3 baseFacingEuler = Vector3.zero; // 기본: 뷰어 정면
    public float rightAngle = 90f;     // 오른쪽 등장 → 머리가 왼쪽(중앙)으로
    public float topAngle = 180f;      // 위 등장 → 뒤집혀 머리가 아래(중앙)로
    public float leftAngle = 270f;     // 왼쪽 등장
    public float bottomAngle = 0f;     // 아래 등장

    Vector3 centerOffsetLocal;
    Vector3 extentsLocal = Vector3.one;
    Quaternion baseRot = Quaternion.identity;

    void Awake()
    {
        if (cam == null) cam = GetComponentInParent<Camera>();
        if (cam == null) cam = Camera.main;
        baseRot = Quaternion.Euler(baseFacingEuler);
    }

    void Start()
    {
        StartCoroutine(PeekLoop());
    }

    void ComputeBounds()
    {
        var rends = GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return;
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        Transform p = transform.parent;
        Vector3 offW = b.center - transform.position;
        centerOffsetLocal = p != null ? p.InverseTransformVector(offW) : offW;
        Vector3 exL = p != null ? p.InverseTransformVector(b.extents) : b.extents;
        extentsLocal = new Vector3(Mathf.Abs(exL.x), Mathf.Abs(exL.y), Mathf.Abs(exL.z));
    }

    void FrustumHalf(out float halfW, out float halfH)
    {
        float vfov = (cam != null ? cam.fieldOfView : 60f) * Mathf.Deg2Rad;
        halfH = localZ * Mathf.Tan(vfov * 0.5f);
        halfW = halfH * (cam != null ? cam.aspect : 1.33f);
    }

    IEnumerator PeekLoop()
    {
        while (true)
        {
            Vector3 hidden, peek;
            PickSpot(out hidden, out peek);
            transform.localPosition = hidden;
            yield return Move(hidden, peek, emergeTime, true);   // 천천히 슥
            yield return new WaitForSeconds(holdTime);
            yield return Move(peek, hidden, hideTime, false);    // 빠르게 쏙
            yield return new WaitForSeconds(Random.Range(gapMin, gapMax));
        }
    }

    // 가장자리 4곳 중 랜덤. 등장 방향에 맞춰 forward축 롤로 머리가 화면 안쪽을 향하게 한다.
    void PickSpot(out Vector3 hidden, out Vector3 peek)
    {
        float halfW, halfH; FrustumHalf(out halfW, out halfH);
        int edge = Random.Range(0, 4); // 0=right,1=left,2=top,3=bottom

        float roll = bottomAngle;
        if (edge == 0) roll = rightAngle;
        else if (edge == 1) roll = leftAngle;
        else if (edge == 2) roll = topAngle;

        // 정면(뷰어)을 유지한 채 카메라 forward(parent local +Z)축으로 롤
        transform.localRotation = Quaternion.AngleAxis(roll, Vector3.forward) * baseRot;

        // 회전을 반영해 바운즈(중심오프셋/크기) 재계산
        ComputeBounds();
        float exX = extentsLocal.x, exY = extentsLocal.y;
        float pad = 0.5f;

        Vector3 cPeek, cHidden;
        if (edge == 0)        // right
        {
            float y = Random.Range(-0.5f, 0.5f) * halfH;
            cPeek   = new Vector3(halfW - reveal * exX, y, localZ);
            cHidden = new Vector3(halfW + exX + pad, y, localZ);
        }
        else if (edge == 1)   // left
        {
            float y = Random.Range(-0.5f, 0.5f) * halfH;
            cPeek   = new Vector3(-halfW + reveal * exX, y, localZ);
            cHidden = new Vector3(-halfW - exX - pad, y, localZ);
        }
        else if (edge == 2)   // top
        {
            float x = Random.Range(-0.5f, 0.5f) * halfW;
            cPeek   = new Vector3(x, halfH - reveal * exY, localZ);
            cHidden = new Vector3(x, halfH + exY + pad, localZ);
        }
        else                  // bottom
        {
            float x = Random.Range(-0.5f, 0.5f) * halfW;
            cPeek   = new Vector3(x, -halfH + reveal * exY, localZ);
            cHidden = new Vector3(x, -halfH - exY - pad, localZ);
        }
        peek = cPeek - centerOffsetLocal;
        hidden = cHidden - centerOffsetLocal;
    }

    IEnumerator Move(Vector3 a, Vector3 b, float dur, bool easeOut)
    {
        float e = 0f;
        while (e < dur)
        {
            e += Time.deltaTime;
            float k = Mathf.Clamp01(e / dur);
            k = easeOut ? 1f - (1f - k) * (1f - k) : k * k; // 나올땐 감속, 들어갈땐 가속
            transform.localPosition = Vector3.Lerp(a, b, k);
            yield return null;
        }
        transform.localPosition = b;
    }
}
