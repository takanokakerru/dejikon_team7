using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 異常に遅いスクロール。マウスホイールもドラッグも、ほんの少ししか動かない。
/// 横のスクロールバー(scrollbar)でも下まで見られるが、バーを動かした量のうち
/// scrollbarSensitivity ぶんしか内容が動かない(つまみはカーソルより遅れてついてくる)。
/// 下まで行くには、バーを何往復も動かす必要がある。
/// ビューポート(マスクの付いた枠)に付けて使う。StaySceneBuilder が自動で設定します。
/// </summary>
public class SlowScroll : MonoBehaviour, IScrollHandler, IDragHandler
{
    public RectTransform viewport;
    public RectTransform content;

    [Tooltip("横に置くスクロールバー(なくても動く)")]
    public Scrollbar scrollbar;

    [Tooltip("ホイール1ノッチで動く距離(ピクセル)。小さいほど遅い")]
    public float wheelPixelsPerNotch = 3f;

    [Tooltip("ドラッグした距離のうち、実際に動く割合。小さいほど遅い")]
    public float dragRatio = 0.03f;

    [Tooltip("スクロールバーを1本ぶん動かしたとき、内容が動く割合(0〜1)。小さいほど、何往復も動かす必要がある")]
    [Range(0.01f, 1f)]
    public float scrollbarSensitivity = 0.25f;

    private float lastBarValue;       // 直前にスクロールバーが示した値(つまむ位置から求めた値)
    private bool scrollbarDragging;   // スクロールバーをつまんでいる最中か

    private void Awake()
    {
        if (scrollbar == null) return;

        scrollbar.onValueChanged.AddListener(OnScrollbarChanged);

        // つまみ始め・離したときを知るために、スクロールバーにイベント受け取りを付ける
        var trigger = scrollbar.GetComponent<EventTrigger>();
        if (trigger == null) trigger = scrollbar.gameObject.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.BeginDrag, _ => BeginScrollbarDrag());
        AddTrigger(trigger, EventTriggerType.EndDrag, _ => scrollbarDragging = false);
    }

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, UnityAction<BaseEventData> action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(action);
        trigger.triggers.Add(entry);
    }

    private void BeginScrollbarDrag()
    {
        // つまんだ時点のつまみの位置を、動かし始めの基準にする
        scrollbarDragging = true;
        lastBarValue = scrollbar.value;
    }

    private void LateUpdate()
    {
        // ホイールやドラッグで内容が動いたら、スクロールバーのつまみも合わせる
        if (scrollbar == null || content == null || viewport == null) return;

        float contentHeight = content.rect.height;
        float maxY = Mathf.Max(0f, contentHeight - viewport.rect.height);

        float fraction = maxY > 0f ? Mathf.Clamp01(content.anchoredPosition.y / maxY) : 0f;

        scrollbar.size = contentHeight > 0f ? Mathf.Clamp01(viewport.rect.height / contentHeight) : 1f;
        scrollbar.SetValueWithoutNotify(fraction);

        // つまんでいない間は、基準をつまみの現在位置に合わせておく
        if (!scrollbarDragging) lastBarValue = fraction;
    }

    private void OnScrollbarChanged(float value)
    {
        if (content == null || viewport == null) return;

        // バーが動いた量のうち、scrollbarSensitivity ぶんだけ内容を動かす
        float maxY = Mathf.Max(0f, content.rect.height - viewport.rect.height);
        float delta = value - lastBarValue;
        lastBarValue = value;
        Move(delta * scrollbarSensitivity * maxY);
    }

    public void OnScroll(PointerEventData eventData)
    {
        // ホイールを上に回す(+)と、内容は下へ動く(= y が小さくなる)
        Move(-eventData.scrollDelta.y * wheelPixelsPerNotch);
    }

    public void OnDrag(PointerEventData eventData)
    {
        // 上にドラッグすると、内容は上へ動く(= y が大きくなる)
        Move(eventData.delta.y * dragRatio);
    }

    private void Move(float deltaY)
    {
        if (content == null || viewport == null) return;

        float maxY = Mathf.Max(0f, content.rect.height - viewport.rect.height);
        Vector2 pos = content.anchoredPosition;
        pos.y = Mathf.Clamp(pos.y + deltaY, 0f, maxY);
        content.anchoredPosition = pos;
    }
}