using UnityEngine;
using System.Collections;
using System.IO.Ports;
using System.Text;

// COM 포트 시리얼 연결을 소유하는 영구 싱글턴.
// 연결 시 펀웨어 부팅 시그니처를 확인해야만 'Connected'로 처리한다(핸드셰이크).
// OpeningScene에서 연결하면 DontDestroyOnLoad로 게임 씬까지 유지된다.
public class HapticConnection : MonoBehaviour
{
    public static HapticConnection Instance { get; private set; }

    [Header("시리얼 설정")]
    public int baudRate = 115200;

    [Tooltip("연결 확인용 펀웨어 부팅 시그니처(소문자 포함 비교)")]
    public string deviceSignature = "haptic_monitor";

    [Tooltip("핸드셰이크 타임아웃(초). DTR 리셋 후 Nano 부팅 시간 고려(~1.5s)")]
    public float handshakeTimeout = 2.5f;

    [Tooltip("에디터 테스트용: 실제 포트 없이 연결 성공으로 처리(전송은 무시)")]
    public bool mockMode = false;

    private SerialPort sp;
    private bool mockConnected;
    private bool verified;            // 시그니처 확인됨

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // 사용 가능한 COM 포트 목록
    public static string[] ListPorts()
    {
        try { return SerialPort.GetPortNames(); }
        catch { return new string[0]; }
    }

    public bool IsConnected
    {
        get { return mockConnected || (verified && sp != null && sp.IsOpen); }
    }

    public string ConnectedPort { get; private set; }

    // 코루틴 핸드셰이크 연결. 결과를 onResult(bool success)로 콜백.
    // 포트를 열면 DTR로 Nano가 리셋되며 setup()이 부팅 메시지를 다시 뿜는다.
    // 그 메시지에서 시그니처를 찾으면 진짜 햄틱 장치로 간주.
    public IEnumerator ConnectRoutine(string portName, System.Action<bool> onResult)
    {
        Close();

        if (mockMode)
        {
            mockConnected = true;
            verified = true;
            ConnectedPort = portName;
            GameData.hapticPort = portName;
            Debug.Log("[Haptic] (mock) 연결됨: " + portName);
            if (onResult != null) onResult(true);
            yield break;
        }

        if (string.IsNullOrEmpty(portName))
        {
            if (onResult != null) onResult(false);
            yield break;
        }

        bool opened = false;
        try
        {
            sp = new SerialPort(portName, baudRate);
            sp.ReadTimeout = 60;
            sp.WriteTimeout = 60;
            sp.DtrEnable = true;   // Nano 리셋 -> setup() 재실행 -> 부팅 메시지
            sp.NewLine = "\n";
            sp.Open();
            try { sp.DiscardInBuffer(); } catch { }
            opened = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Haptic] 포트 열기 실패(" + portName + "): " + e.Message);
            sp = null;
        }

        if (!opened)
        {
            if (onResult != null) onResult(false);
            yield break;
        }

        // 부팅 메시지 대기(시그니처 탐색) — 프레임당 논블로 읽어 블로킹 최소화
        float deadline = Time.realtimeSinceStartup + handshakeTimeout;
        var sb = new StringBuilder();
        bool found = false;
        string sig = (deviceSignature != null ? deviceSignature.ToLowerInvariant() : "");

        while (Time.realtimeSinceStartup < deadline && !found)
        {
            string chunk = null;
            try { chunk = sp.ReadExisting(); }
            catch (System.Exception) { chunk = null; }

            if (!string.IsNullOrEmpty(chunk))
            {
                sb.Append(chunk.ToLowerInvariant());
                if (sig.Length > 0 && sb.ToString().Contains(sig)) found = true;
            }
            if (!found) yield return null;   // 다음 프레임까지 양보(블로킹 방지)
        }

        if (found)
        {
            verified = true;
            ConnectedPort = portName;
            GameData.hapticPort = portName;
            Debug.Log("[Haptic] 장치 확인됨: " + portName);
            if (onResult != null) onResult(true);
        }
        else
        {
            Debug.Log("[Haptic] " + portName + " 응답에 시그니처 없음 -> 연결 안 함");
            Close();
            if (onResult != null) onResult(false);
        }
    }

    // 모든 포트를 순회하며 햄틱 장치를 찾는다. 찾으면 그 포트로 연결된 상태가 됨.
    // onResult(찾은 포트명 또는 null)
    public IEnumerator DetectRoutine(System.Action<string> onResult)
    {
        string[] ports = ListPorts();
        if (ports == null || ports.Length == 0)
        {
            if (onResult != null) onResult(null);
            yield break;
        }

        foreach (var p in ports)
        {
            bool ok = false;
            yield return ConnectRoutine(p, r => ok = r);
            if (ok)
            {
                if (onResult != null) onResult(p);
                yield break;
            }
        }
        if (onResult != null) onResult(null);
    }

    // "L{left} R{right}" 전송 (0~255)
    public void SendLR(int left, int right)
    {
        if (!GameData.hapticEnabled) return;
        if (mockConnected) return;
        if (sp == null || !sp.IsOpen) return;
        left = Mathf.Clamp(left, 0, 255);
        right = Mathf.Clamp(right, 0, 255);
        try { sp.Write("L" + left + " R" + right + "\n"); }
        catch (System.Exception e) { Debug.LogWarning("[Haptic] LR 전송 실패: " + e.Message); }
    }

    // "P{p} G{g} V{v}" 전송 (0~100)
    public void Send(int p, int g, int v)
    {
        if (!GameData.hapticEnabled) return;
        if (mockConnected) return;
        if (sp == null || !sp.IsOpen) return;
        p = Mathf.Clamp(p, 0, 100);
        g = Mathf.Clamp(g, 0, 100);
        v = Mathf.Clamp(v, 0, 100);
        try { sp.Write("P" + p + " G" + g + " V" + v + "\n"); }
        catch (System.Exception e) { Debug.LogWarning("[Haptic] 전송 실패: " + e.Message); }
    }

    public void Close()
    {
        mockConnected = false;
        verified = false;
        ConnectedPort = null;
        if (sp != null)
        {
            try
            {
                if (sp.IsOpen) { try { sp.Write("L0 R0\n"); } catch { } sp.Close(); }
            }
            catch { }
            sp = null;
        }
    }

    void OnApplicationQuit() { Close(); }
}
