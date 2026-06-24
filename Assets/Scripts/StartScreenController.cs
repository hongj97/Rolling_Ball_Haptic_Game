using UnityEngine;
using UnityEngine.UI;

// 시작화면: 이름 입력 + 랜덤 이름 생성 + 시작화면에서 바위가 천천히 구르는 아이들 회전.
public class StartScreenController : MonoBehaviour
{
    [Header("이름 입력")]
    public InputField nameInput;     // 이름 입력 칸
    public Button randomButton;      // 랜덤 이름 생성 버튼

    [Header("아이들 회전 (시작화면에서 바위가 천천히 구르게)")]
    public Transform idleSpinTarget;            // BoulderMesh
    public float idleSpinSpeed = 25f;           // deg/sec
    public Vector3 idleSpinAxis = Vector3.up;   // 회전축
    public EndlessRunnerGameManager gameManager;

    // 다른 스크립트에서 읽을 수 있는 현재 플레이어 이름
    public static string CurrentName = "";

    static readonly string[] adjectives = {
        "Swift","Brave","Mighty","Rolling","Cosmic","Turbo","Golden","Wild",
        "Lucky","Epic","Mega","Sneaky","Bouncy","Rocky","Speedy","Thunder"
    };
    static readonly string[] nouns = {
        "Boulder","Pebble","Bird","Falcon","Rock","Comet","Marble","Rumble",
        "Roller","Stone","Sparrow","Avalanche","Goggle","Dash","Wing","Crag"
    };

    void Awake()
    {
        if (randomButton != null) randomButton.onClick.AddListener(RandomizeName);
        if (nameInput != null) nameInput.onValueChanged.AddListener(OnNameChanged);
    }

    void OnNameChanged(string v)
    {
        CurrentName = v;
    }

    // 랜덤 버튼에서 호출: 형용사+명사+숫자 조합 이름 생성
    public void RandomizeName()
    {
        string a = adjectives[Random.Range(0, adjectives.Length)];
        string n = nouns[Random.Range(0, nouns.Length)];
        string generated = a + n + Random.Range(1, 100).ToString();
        if (nameInput != null) nameInput.text = generated;
        CurrentName = generated;
    }

    void Update()
    {
        // 게임이 아직 시작 전이면 바위를 천천히 굴린다 (시작화면 연출)
        if (idleSpinTarget != null && (gameManager == null || !gameManager.HasStarted))
        {
            idleSpinTarget.Rotate(idleSpinAxis.normalized * idleSpinSpeed * Time.deltaTime, Space.World);
        }
    }
}
