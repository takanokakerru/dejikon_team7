using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// ダイヤル式の数字入力。マウスでつかんで回すと、数字が変わる。数字を直接入力することはできない。
/// ・時計回りに回すと数字が増え、反時計回りに回すと減る
/// ・最大(または最小)を回しすぎると、数字は戻り始める(行き過ぎたら逆方向へ回す必要がある)
/// ・手を離したあとも、勢いでしばらく回り続ける(friction で調整)
/// 使うときは、円形の Image を持つオブジェクトに付ける。BirthDateSceneBuilder が自動で設定します。
/// </summary>
public class DialInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Tooltip("1つ数字が変わるのに必要な回転角度(度)。小さいほど敏感で、行き過ぎやすい")]
    public float degreesPerStep = 12f;

    [Tooltip("手を離したあとの、回り続ける勢いの減り方。小さいほど長く回り続ける。0 で勢いなし(離すとすぐ止まる)")]
    public float friction = 1.5f;

    [Tooltip("回る速さの上限(度/秒)。勢いをつけすぎても、これ以上は速くならない")]
    public float maxAngularSpeed = 1800f;

    /// <summary>数字が変わったときに呼ばれる。</summary>
    public event Action<int> ValueChanged;

    /// <summary>いま合わせている数字。</summary>
    public int Value { get; private set; }

    private int minValue;
    private int maxValue = 1;
    private float totalAngle;        // 時計回りを正とした、回転の合計(度)
    private float lastPointerAngle;  // 直前のカーソルの角度(度)
    private float angularVelocity;   // 回る速さ(度/秒、時計回りが正)
    private float lastDragTime;
    private bool dragging;

    /// <summary>数字の範囲を決めて、ダイヤルを最初の位置(最小の数字)に戻す。</summary>
    public void SetRange(int min, int max)
    {
        minValue = min;
        maxValue = Mathf.Max(min, max);
        ResetDial();
    }

    /// <summary>ダイヤルを最初の位置(最小の数字)に戻す。</summary>
    public void ResetDial()
    {
        totalAngle = 0f;
        angularVelocity = 0f;
        dragging = false;
        Value = minValue;
        ApplyVisual();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        dragging = true;
        angularVelocity = 0f;
        lastPointerAngle = PointerAngle(eventData);
        lastDragTime = Time.unscaledTime;
    }

    public void OnDrag(PointerEventData eventData)
    {
        float angle = PointerAngle(eventData);

        // 時計回りを正にする(数学の角度は反時計回りが正なので、符号を反転)
        float delta = -Mathf.DeltaAngle(lastPointerAngle, angle);
        lastPointerAngle = angle;

        float dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
        angularVelocity = Mathf.Lerp(angularVelocity, delta / dt, 0.5f);
        angularVelocity = Mathf.Clamp(angularVelocity, -maxAngularSpeed, maxAngularSpeed);
        lastDragTime = Time.unscaledTime;

        Rotate(delta);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        dragging = false;

        // 離す直前に止まっていたなら、勢いはつけない
        if (Time.unscaledTime - lastDragTime > 0.08f) angularVelocity = 0f;
    }

    private void Update()
    {
        if (dragging) return;

        if (friction <= 0f || Mathf.Abs(angularVelocity) < 1f)
        {
            angularVelocity = 0f;
            return;
        }

        // 勢いで回り続け、だんだん遅くなる
        float dt = Time.unscaledDeltaTime;
        Rotate(angularVelocity * dt);
        angularVelocity *= Mathf.Exp(-friction * dt);
    }

    private void Rotate(float deltaDegrees)
    {
        totalAngle += deltaDegrees;
        ApplyVisual();

        // 回転量を「行って戻る」波にして数字にする。端を過ぎると、数字は逆向きに進む
        float steps = totalAngle / Mathf.Max(degreesPerStep, 0.01f);
        int v = minValue + Mathf.RoundToInt(Mathf.PingPong(steps, maxValue - minValue));
        if (v != Value)
        {
            Value = v;
            ValueChanged?.Invoke(v);
        }
    }

    private void ApplyVisual()
    {
        // 時計回りの回転は、Unity では Z 軸の角度がマイナス方向
        transform.localRotation = Quaternion.Euler(0f, 0f, -totalAngle);
    }

    private float PointerAngle(PointerEventData eventData)
    {
        Vector2 center = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, transform.position);
        Vector2 d = eventData.position - center;
        return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }
}