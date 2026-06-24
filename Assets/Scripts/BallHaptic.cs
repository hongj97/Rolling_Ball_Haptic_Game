using UnityEngine;
public class BallHaptic : MonoBehaviour
{
    [Header("연결")]
    public HapticSerial haptic;            // HapticManager의 HapticSerial
    public Transform ball;                 // Rolling_Rock_Player
    public PathChunkSpawner pathSpawner;   // 중심선 조회용 (Controller가 쓰는 것과 동일 참조)
    public EndlessRunnerGameManager gameManager;   // 게임 진행 상태 확인용 (시작 전/게임오버 시 정지)
    [Header("전송 주기")]
    public float sendInterval = 0.05f;     // 20Hz
    [Header("상보적 크로스페이드")]
    [Range(0f, 255f)]   public float totalCenter = 90f;   // 중앙에서 전체 세기
    [Range(0f, 255f)]   public float totalEdge   = 220f;  // 가장자리에서 전체 세기
    [Range(1f, 4f)]     public float edgeCurve   = 2.0f;  // 가장자리 급증 곡선
    [Range(0.4f, 1.5f)] public float gamma       = 0.6f;  // 좌우 대비 (작을수록 부드러움)
    public int minDrive = 50;                             // 최소 구동값 (ERM 확실히 돌게)
    [Range(0f, 0.95f)]  public float smoothing   = 0.5f;  // 평활 (0=즉시, 클수록 부드럽게)
    [Header("현재 출력 (Play 중 실시간)")]
    public int currentP;        // pan 0(좌)~50(중)~100(우)
    public float currentT;      // -1 ~ 0 ~ +1
    [Header("◀ 왼쪽 모터 L")]
    public int currentLeftV;
    [Header("오른쪽 모터 R ▶")]
    public int currentRightV;
    [Header("디버그")]
    public bool logValues = false;
    private float timer;
    private bool wasSending;
    private float smoothLeft, smoothRight;
    void Update()
    {
        timer += Time.deltaTime;
        if (timer < sendInterval) return;
        timer = 0f;
        if (haptic == null || ball == null || pathSpawner == null) return;

        // 게임 시작 전 / 게임오버 후에는 정지
        if (gameManager != null && !gameManager.HasStarted)
        {
            if (wasSending) { haptic.SendLR(0, 0); wasSending = false; }
            currentLeftV = 0; currentRightV = 0; currentP = 50; currentT = 0f;
            smoothLeft = 0f; smoothRight = 0f;
            return;
        }

        Vector3 center;
        float halfWidth;
        if (!pathSpawner.TryGetNearestCenterlinePoint(ball.position, out center, out halfWidth))
        {
            // 조회 실패: 중앙 캐리어 유지 (끊김 방지)
            int idle = Mathf.Clamp(Mathf.RoundToInt(totalCenter * 0.5f), minDrive, 255);
            haptic.SendLR(idle, idle);
            currentLeftV = idle; currentRightV = idle;
            wasSending = true;
            return;
        }

        float signedOffset = ball.position.x - center.x;
        float t = Mathf.Clamp(signedOffset / halfWidth, -1f, 1f);
        currentT = t;

        // --- 팬텀 위치 (0=왼쪽, 0.5=중앙, 1=오른쪽) ---
        float pos = (t + 1f) * 0.5f;
        currentP = Mathf.RoundToInt(pos * 100f);

        // --- 상보적 좌우 비율 (감마 가중으로 부드럽게) ---
        float lw = Mathf.Pow(1f - pos, gamma);   // 왼쪽 가중치
        float rw = Mathf.Pow(pos, gamma);        // 오른쪽 가중치

        // --- 전체 세기: 이탈할수록 강하게 (가장자리 경고) ---
        float dev = Mathf.Abs(t);                // 0(중앙) ~ 1(가장자리)
        float total = Mathf.Lerp(totalCenter, totalEdge, Mathf.Pow(dev, edgeCurve));

        // --- 목표 좌우값 + 평활 (지수 이동 평균) ---
        float targetLeft  = total * lw;
        float targetRight = total * rw;
        smoothLeft  = Mathf.Lerp(targetLeft,  smoothLeft,  smoothing);
        smoothRight = Mathf.Lerp(targetRight, smoothRight, smoothing);

        // --- 좌우 모터값 (0~255) ---
        int left  = Mathf.Clamp(Mathf.RoundToInt(smoothLeft),  0, 255);
        int right = Mathf.Clamp(Mathf.RoundToInt(smoothRight), 0, 255);

        // --- 최소 구동값 보정 (ERM이 확실히 돌게, 0이 아니면 최소 minDrive) ---
        if (left  > 0 && left  < minDrive) left  = minDrive;
        if (right > 0 && right < minDrive) right = minDrive;

        haptic.SendLR(left, right);
        wasSending = true;
        currentLeftV = left;
        currentRightV = right;

        if (logValues)
            Debug.Log($"t={t:F2} P={currentP} | L={left} R={right}");
    }

    void OnDisable()
    {
        if (haptic != null) haptic.SendLR(0, 0);  // 비활성 시 정지
    }
}
