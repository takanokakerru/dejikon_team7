using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 異常に遅いスクロール。マウスホイールもドラッグも、ほんの少ししか動かない。
/// ただし、横のスクロールバー(scrollbar)をつまんで動かせば、普通の速さで下まで見られる。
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

    private void Awake()
    {
        if (scrollbar != null) scrollbar.onValueChanged.AddListener(OnScrollbarChanged);
    }

    private void LateUpdate()
    {
        // ホイールやドラッグで内容が動いたら、スクロールバーのつまみも合わせる
        if (scrollbar == null || content == null || viewport == null) return;

        float contentHeight = content.rect.height;
        float maxY = Mathf.Max(0f, contentHeight - viewport.rect.height);

        scrollbar.size = contentHeight > 0f ? Mathf.Clamp01(viewport.rect.height / contentHeight) : 1f;
        scrollbar.SetValueWithoutNotify(maxY > 0f ? Mathf.Clamp01(content.anchoredPosition.y / maxY) : 0f);
    }

    private void OnScrollbarChanged(float value)
    {
        if (content == null || viewport == null) return;

        float maxY = Mathf.Max(0f, content.rect.height - viewport.rect.height);
        Vector2 pos = content.anchoredPosition;
        pos.y = Mathf.Clamp01(value) * maxY;
        content.anchoredPosition = pos;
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
