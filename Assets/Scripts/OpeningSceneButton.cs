using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// OpeningScene의 START 버튼에 연결: 누르면(또는 Enter) 게임 씬으로 전환.
public class OpeningSceneButton : MonoBehaviour
{
    [Tooltip("로드할 게임 씬 이름 (Build Settings에 등록돼 있어야 함)")]
    public string gameSceneName = "RollingBallPrototype";

    [Tooltip("Enter 키로도 게임 시작")]
    public bool startOnEnter = true;

    [Tooltip("이름 입력칸 (START 시 GameData.playerName 에 저장)")]
    public InputField nameInput;

    // 버튼 OnClick 에서 호출
public void LoadGameScene()
    {
        // 입력값(또는 랜덤 생성 이름)을 전역 GameData 에 저장
        string n = nameInput != null ? nameInput.text : "";
        if (string.IsNullOrEmpty(n)) n = StartScreenController.CurrentName;
        GameData.playerName = (n != null) ? n.Trim() : "";
        SceneManager.LoadScene(gameSceneName);
    }

    private void Update()
    {
        if (startOnEnter && WasEnterPressed())
        {
            LoadGameScene();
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
