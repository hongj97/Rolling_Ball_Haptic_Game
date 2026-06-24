using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class HapticFeedbackPlayer : MonoBehaviour
{
    [SerializeField] private float lightLowFrequency = 0.2f;
    [SerializeField] private float lightHighFrequency = 0.35f;
    [SerializeField] private float heavyLowFrequency = 0.7f;
    [SerializeField] private float heavyHighFrequency = 0.9f;
    [SerializeField] private float steeringLowFrequency = 0.12f;
    [SerializeField] private float steeringHighFrequency = 0.2f;
    [SerializeField] private float edgeLowFrequency = 0.45f;
    [SerializeField] private float edgeHighFrequency = 0.65f;
    [SerializeField] private float lightDuration = 0.08f;
    [SerializeField] private float heavyDuration = 0.22f;
    [SerializeField] private float steeringDuration = 0.04f;
    [SerializeField] private float edgeDuration = 0.1f;

    private Coroutine rumbleRoutine;

    public void PlayLightPulse()
    {
        PlayPulse(lightLowFrequency, lightHighFrequency, lightDuration);
    }

    public void PlayHeavyPulse()
    {
        PlayPulse(heavyLowFrequency, heavyHighFrequency, heavyDuration);
    }

    public void PlaySteeringPulse()
    {
        PlayPulse(steeringLowFrequency, steeringHighFrequency, steeringDuration);
    }

    public void PlayEdgeWarningPulse()
    {
        PlayPulse(edgeLowFrequency, edgeHighFrequency, edgeDuration);
    }

private void PlayPulse(float lowFrequency, float highFrequency, float duration)
    {
        if (!GameData.hapticEnabled) return;   // NO HAPTIC 모드: 럼블도 끔
#if ENABLE_INPUT_SYSTEM
        if (Gamepad.current != null)
        {
            if (rumbleRoutine != null)
            {
                StopCoroutine(rumbleRoutine);
            }

            rumbleRoutine = StartCoroutine(Rumble(lowFrequency, highFrequency, duration));
            return;
        }
#endif

#if UNITY_IOS || UNITY_ANDROID
        Handheld.Vibrate();
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private IEnumerator Rumble(float lowFrequency, float highFrequency, float duration)
    {
        Gamepad.current.SetMotorSpeeds(lowFrequency, highFrequency);
        yield return new WaitForSeconds(duration);

        if (Gamepad.current != null)
        {
            Gamepad.current.SetMotorSpeeds(0f, 0f);
        }

        rumbleRoutine = null;
    }
#endif

    private void OnDisable()
    {
#if ENABLE_INPUT_SYSTEM
        if (Gamepad.current != null)
        {
            Gamepad.current.SetMotorSpeeds(0f, 0f);
        }
#endif
    }
}
