using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// OpeningScene 화면 흐름: 인트로(타이틀/이름) -> 모드 선택(HAPTIC/NO HAPTIC)
//  -> (HAPTIC) COM 포트 연결 -> 게임 씬,  (NO HAPTIC) 바로 게임 씬.
public class OpeningFlow : MonoBehaviour
{
    public enum Step { Intro, Mode, Connect }

    [Header("게임 씬 로더")]
    public OpeningSceneButton sceneLoader;   // 이름 저장 + 게임 씬 로드
    public InputField nameInput;

    [Header("인트로에서 숨길 오브젝트들")]
    public GameObject[] introObjects;

    [Header("패널")]
    public GameObject modePanel;
    public GameObject connectPanel;

    [Header("모드 버튼")]
    public Button hapticButton;
    public Button noHapticButton;

    [Header("연결 패널")]
    public Dropdown portDropdown;
    public Button refreshButton;
    public Button connectButton;
    public Button detectButton;
    public Button backButton;
    public Button startGameButton;
    public Text statusText;

    [Header("인트로 START 버튼")]
    public Button startButton;

    [Header("이름 경고 텍스트")]
    public Text nameWarningText;

    private bool emptyNameWarned;

    private Step step = Step.Intro;

    void Start()
    {
        if (startButton != null) startButton.onClick.AddListener(OnStartPressed);
        if (hapticButton != null) hapticButton.onClick.AddListener(OnHaptic);
        if (noHapticButton != null) noHapticButton.onClick.AddListener(OnNoHaptic);
        if (refreshButton != null) refreshButton.onClick.AddListener(PopulatePorts);
        if (connectButton != null) connectButton.onClick.AddListener(OnConnect);
        if (detectButton != null) detectButton.onClick.AddListener(OnDetect);
        if (backButton != null) backButton.onClick.AddListener(OnBack);
        if (startGameButton != null) startGameButton.onClick.AddListener(LoadGame);

        if (modePanel != null) modePanel.SetActive(false);
        if (connectPanel != null) connectPanel.SetActive(false);
        if (nameInput != null) nameInput.onValueChanged.AddListener(OnNameChanged);
        if (nameWarningText != null) nameWarningText.gameObject.SetActive(false);
        SetIntroVisible(true);
        step = Step.Intro;
    }

    void Update()
    {
        // 인트로에서만 Enter로 다음 단계
        if (step == Step.Intro && WasEnterPressed()) OnStartPressed();
    }

    void SetIntroVisible(bool on)
    {
        if (introObjects == null) return;
        foreach (var go in introObjects) if (go != null) go.SetActive(on);
    }

public void OnStartPressed()
    {
        if (step != Step.Intro) return;

        string nm = (nameInput != null && nameInput.text != null) ? nameInput.text.Trim() : "";
        if (string.IsNullOrEmpty(nm))
        {
            if (!emptyNameWarned)
            {
                // 첫 시도: 경고만 표시하고 진행 보류
                emptyNameWarned = true;
                if (nameWarningText != null)
                {
                    nameWarningText.text = "Please enter a name (or press START again to skip)";
                    nameWarningText.gameObject.SetActive(true);
                }
                return;
            }
            // 경고 후 다시 눌렀으면 그대로 진행 (씬 로드 시 랜덤 이름으로 폴백)
        }

        GameData.playerName = nm;
        if (nameWarningText != null) nameWarningText.gameObject.SetActive(false);
        emptyNameWarned = false;
        SetIntroVisible(false);
        if (modePanel != null) modePanel.SetActive(true);
        step = Step.Mode;
    }

void OnNameChanged(string v)
    {
        string t = (v != null) ? v.Trim() : "";
        if (!string.IsNullOrEmpty(t))
        {
            emptyNameWarned = false;
            if (nameWarningText != null) nameWarningText.gameObject.SetActive(false);
        }
    }


    public void OnHaptic()
    {
        GameData.hapticEnabled = true;
        if (modePanel != null) modePanel.SetActive(false);
        if (connectPanel != null) connectPanel.SetActive(true);
        step = Step.Connect;
        PopulatePorts();
        SetStatus("Not connected", false);
        if (startGameButton != null) startGameButton.interactable = false;
    }

    public void OnNoHaptic()
    {
        GameData.hapticEnabled = false;
        LoadGame();
    }

    public void PopulatePorts()
    {
        if (portDropdown == null) return;
        portDropdown.ClearOptions();
        var ports = HapticConnection.ListPorts();
        var opts = new System.Collections.Generic.List<string>();
        if (ports != null) foreach (var p in ports) opts.Add(p);
        if (opts.Count == 0) opts.Add("(no ports)");
        portDropdown.AddOptions(opts);
        portDropdown.value = 0;
        portDropdown.RefreshShownValue();
    }

public void OnConnect()
    {
        if (HapticConnection.Instance == null) { SetStatus("No HapticConnection in scene", false); return; }
        string port = (portDropdown != null && portDropdown.options.Count > 0)
            ? portDropdown.options[portDropdown.value].text : "";
        if (string.IsNullOrEmpty(port) || port == "(no ports)") { SetStatus("No port selected", false); return; }

        SetStatus("Connecting...", false);
        SetBusy(true);
        if (startGameButton != null) startGameButton.interactable = false;

        HapticConnection.Instance.StartCoroutine(
            HapticConnection.Instance.ConnectRoutine(port, ok =>
            {
                SetBusy(false);
                SetStatus(ok ? ("Connected: " + port) : ("No haptic device on " + port), ok);
                if (startGameButton != null) startGameButton.interactable = ok;
            }));
    }

    public void OnDetect()
    {
        if (HapticConnection.Instance == null) { SetStatus("No HapticConnection in scene", false); return; }
        SetStatus("Detecting... (a few seconds)", false);
        SetBusy(true);
        if (startGameButton != null) startGameButton.interactable = false;

        HapticConnection.Instance.StartCoroutine(
            HapticConnection.Instance.DetectRoutine(found =>
            {
                SetBusy(false);
                if (!string.IsNullOrEmpty(found))
                {
                    SelectPortInDropdown(found);
                    SetStatus("Connected: " + found, true);
                    if (startGameButton != null) startGameButton.interactable = true;
                }
                else
                {
                    SetStatus("No haptic device found", false);
                    if (startGameButton != null) startGameButton.interactable = false;
                }
            }));
    }

    void SetBusy(bool busy)
    {
        if (connectButton != null) connectButton.interactable = !busy;
        if (detectButton != null) detectButton.interactable = !busy;
        if (backButton != null) backButton.interactable = !busy;
        if (refreshButton != null) refreshButton.interactable = !busy;
        if (portDropdown != null) portDropdown.interactable = !busy;
    }

    void SelectPortInDropdown(string port)
    {
        if (portDropdown == null) return;
        for (int i = 0; i < portDropdown.options.Count; i++)
            if (portDropdown.options[i].text == port) { portDropdown.value = i; portDropdown.RefreshShownValue(); return; }
        portDropdown.options.Add(new Dropdown.OptionData(port));
        portDropdown.value = portDropdown.options.Count - 1;
        portDropdown.RefreshShownValue();
    }

    public void OnBack()
    {
        if (connectPanel != null) connectPanel.SetActive(false);
        if (modePanel != null) modePanel.SetActive(true);
        step = Step.Mode;
    }

    void SetStatus(string msg, bool ok)
    {
        if (statusText == null) return;
        statusText.text = msg;
        statusText.color = ok ? new Color(0.4f, 0.85f, 0.4f) : new Color(0.9f, 0.55f, 0.45f);
    }

    void LoadGame()
    {
        if (sceneLoader != null) sceneLoader.LoadGameScene();
        else SceneManager.LoadScene("RollingBallPrototype");
    }

    bool WasEnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#else
        return false;
#endif
    }
}
