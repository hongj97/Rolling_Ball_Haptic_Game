using UnityEngine;
using UnityEngine.UI;
using System.Collections;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EndlessRunnerGameManager : MonoBehaviour
{
    [SerializeField] private RollingRockController playerController;
    [SerializeField] private Transform player;
    [SerializeField] private FallRespawn fallRespawn;
    [SerializeField] private PathChunkSpawner pathSpawner;
    [SerializeField] private Button startButton;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private Text distanceText;
    [SerializeField] private Text scoreText;
    [SerializeField] private HapticFeedbackPlayer haptics;
    [SerializeField] private float scorePerMeter = 10f;
    [SerializeField] private int maxLives = 3;
    [SerializeField] private Graphic[] hearts;
    [SerializeField] private Color heartActiveColor = Color.red;
    [SerializeField] private Color heartInactiveColor = new Color(0.4f, 0.4f, 0.4f, 1f);
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Text gameOverScoreText;
    [SerializeField] private Text gameOverDistanceText;
    [SerializeField] private Text countdownText;
    [SerializeField] private float countdownStep = 1f;
    [SerializeField] private LeaderboardView leaderboardView;
    [SerializeField] private Button restartButton;   // 게임오버 시 Enter(Submit) 타겟

    private bool hasStarted;
    private Vector3 startPosition;
    private float distance;
    private int score;
    private int lives;
    private bool countingDown;
    private SmoothFollowCamera followCamera;

    public bool HasStarted
    {
        get { return hasStarted; }
    }

    private void Awake()
    {
        // 프레임 페이싱 안정화 (무제한 FPS로 인한 달리기 화면 끊김/입력 씨힘 방지)
        QualitySettings.vSyncCount = 1;
    }

    private void Start()
    {
        SetMenuVisible(false);
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (playerController != null)
        {
            playerController.StopRunning();
        }

        if (player != null)
        {
            startPosition = player.position;
        }

        lives = maxLives;
        UpdateHearts();
        ResetProgress();
        BeginCountdown();
    }

    private void Update()
    {
        if (!hasStarted)
        {
            // 게임오버 후 Enter로 재시작 (카운트다운 중엔 무시)
            if (!countingDown && WasEnterPressed())
            {
                BeginCountdown();
            }
            return;
        }

        if (player == null)
        {
            return;
        }

        distance = Mathf.Max(0f, player.position.z - startPosition.z);
        score = Mathf.FloorToInt(distance * scorePerMeter);
        UpdateProgressUI();
    }

    public void StartRun()
    {
        hasStarted = true;
        SetMenuVisible(false);
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        lives = maxLives;
        UpdateHearts();

        if (pathSpawner != null)
        {
            pathSpawner.ResetChunks();
        }

        if (fallRespawn != null)
        {
            fallRespawn.Respawn();
        }

        if (player != null)
        {
            startPosition = player.position;
        }

        ResetProgress();

        if (playerController != null)
        {
            playerController.StartRunning();
        }

        if (haptics != null)
        {
            haptics.PlayLightPulse();
        }
    }

    public void BeginCountdown()
    {
        if (countingDown) return;
        StartCoroutine(CountdownAndStart());
    }

    private System.Collections.IEnumerator CountdownAndStart()
    {
        countingDown = true;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (playerController != null) playerController.StopRunning();

        // 재시작: 카운트다운 표시 전에 플레이어를 원점으로 되돌리고 코스/HUD 초기화
        if (pathSpawner != null) pathSpawner.ResetChunks();
        if (fallRespawn != null) fallRespawn.Respawn();
        // 카메라도 즉시 원점으로 스냅 (낙하 추적로 멀어진 카메라가 카운트다운 동안 천천히 따라오는 문제 방지)
        if (followCamera == null) followCamera = FindFirstObjectByType<SmoothFollowCamera>();
        if (followCamera != null) followCamera.SnapToTarget();
        if (player != null) startPosition = player.position;
        lives = maxLives;
        UpdateHearts();
        ResetProgress();

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);
            string[] steps = { "3", "2", "1", "GO!" };
            for (int i = 0; i < steps.Length; i++)
            {
                countdownText.text = steps[i];
                if (haptics != null) haptics.PlayLightPulse();
                yield return new WaitForSeconds(i < steps.Length - 1 ? countdownStep : countdownStep * 0.6f);
            }
            countdownText.gameObject.SetActive(false);
        }

        countingDown = false;
        StartRun();
    }


    public void HandlePlayerFall()
    {
        GameOver();
    }

public void GoHome()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene("OpeningScene");
    }


    public void LoseLife()
    {
        if (!hasStarted)
        {
            return;
        }

        lives = Mathf.Max(0, lives - 1);
        UpdateHearts();

        if (haptics != null)
        {
            haptics.PlayHeavyPulse();
        }

        if (lives <= 0)
        {
            GameOver();
        }
    }

    private void UpdateHearts()
    {
        if (hearts == null)
        {
            return;
        }

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null)
            {
                continue;
            }

            hearts[i].color = i < lives ? heartActiveColor : heartInactiveColor;
        }
    }

private void GameOver()
    {
        hasStarted = false;
        if (countdownText != null) countdownText.gameObject.SetActive(false);

        if (playerController != null)
        {
            playerController.StopRunning();
        }

        // 리더보드에 기록 추가 (이름 빈 값이면 Player)
        string pname = string.IsNullOrEmpty(GameData.playerName) ? "Player" : GameData.playerName;
        int rankIndex = Leaderboard.Add(pname, Mathf.FloorToInt(distance), score);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (leaderboardView != null)
        {
            leaderboardView.Refresh(rankIndex);
        }

        // Enter(Submit)로 바로 재시작되도록 Restart 버튼을 선택 상태로 둔다
        if (restartButton != null && UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }

        SetMenuVisible(false);

        if (haptics != null)
        {
            haptics.PlayHeavyPulse();
        }
    }


    private void ResetProgress()
    {
        distance = 0f;
        score = 0;
        UpdateProgressUI();
    }

    private void UpdateProgressUI()
    {
        if (distanceText != null)
        {
            distanceText.text = "Distance " + Mathf.FloorToInt(distance).ToString() + " m";
        }

        if (scoreText != null)
        {
            scoreText.text = "SCORE " + score.ToString();
        }
    }

    private void SetMenuVisible(bool visible)
    {
        if (startPanel != null)
        {
            startPanel.SetActive(visible);
        }
    }

    private bool WasEnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#else
        return false;
#endif
    }
}
