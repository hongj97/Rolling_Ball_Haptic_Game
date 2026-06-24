using UnityEngine;

// 호환용 전달자: 실제 시리얼 연결은 HapticConnection(영구 싱글턴)이 소유한다.
// 기존 BallHaptic 등의 haptic.SendLR(...) 호출을 HapticConnection 으로 위임한다.
// (포트 연결/선택은 OpeningScene의 햄틱 모드 흐름에서 처리)
public class HapticSerial : MonoBehaviour
{
    public void Send(int p, int g, int v)
    {
        if (HapticConnection.Instance != null) HapticConnection.Instance.Send(p, g, v);
    }

    public void SendLR(int left, int right)
    {
        if (HapticConnection.Instance != null) HapticConnection.Instance.SendLR(left, right);
    }
}