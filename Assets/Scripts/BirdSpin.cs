using UnityEngine;

// 새를 일정 간격마다 Y축으로 한바퀴(360도) 돌리는 스핀.
// BirdFollow는 위치만, BirdSpin은 회전만 담당 → 충돌 없음.
public class BirdSpin : MonoBehaviour
{
    public float baseYRotation = 162f; // 평소 바라보는 방향(Y). 162 = 뒷모습
    public float interval = 4f;        // 스핀과 스핀 사이 간격(초)
    public float spinDuration = 0.6f;  // 한바퀴 도는 데 걸리는 시간(초)

    float timer = 0f;
    bool spinning = false;
    float spinElapsed = 0f;

    void OnEnable()
    {
        timer = 0f;
        spinning = false;
        spinElapsed = 0f;
        transform.rotation = Quaternion.Euler(0f, baseYRotation, 0f);
    }

    void Update()
    {
        if (spinning)
        {
            spinElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(spinElapsed / spinDuration);
            // 살짝 가속/감속(부드럽게)
            float eased = Mathf.SmoothStep(0f, 1f, t);
            transform.rotation = Quaternion.Euler(0f, baseYRotation + 360f * eased, 0f);

            if (t >= 1f)
            {
                spinning = false;
                spinElapsed = 0f;
                transform.rotation = Quaternion.Euler(0f, baseYRotation, 0f);
            }
        }
        else
        {
            transform.rotation = Quaternion.Euler(0f, baseYRotation, 0f);
            timer += Time.deltaTime;
            if (timer >= interval)
            {
                timer = 0f;
                spinning = true;
                spinElapsed = 0f;
            }
        }
    }
}
