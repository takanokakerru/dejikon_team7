using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 押しっぱなしで一定間隔ごとに処理を繰り返すボタン用コンポーネント。
/// BirthDateSelector が実行時に自動で ▲▼ ボタンへ追加するので、手動で付ける必要はありません。
/// </summary>
public class RepeatButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public Action OnStep;
    public float initialDelay = 0.6f; // 押してから連続動作が始まるまでの時間(わざと長め)
    public float interval = 0.2f;     // 連続動作の間隔(わざと遅め)

    private bool pressed;
    private float timer;

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
        timer = initialDelay;
        OnStep?.Invoke();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pressed = false;
    }

    private void OnDisable()
    {
        pressed = false;
    }

    private void Update()
    {
        if (!pressed) return;

        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f)
        {
            timer = interval;
            OnStep?.Invoke();
        }
    }
}
