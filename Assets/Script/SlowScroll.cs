using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 異常に遅いスクロール。マウスホイールもドラッグも、ほんの少ししか動かない。
/// ビューポート(マスクの付いた枠)に付けて使う。StaySceneBuilder が自動で設定します。
/// </summary>
public class SlowScroll : MonoBehaviour, IScrollHandler, IDragHandler
{
    public RectTransform viewport;
    public RectTransform content;

    [Tooltip("ホイール1ノッチで動く距離(ピクセル)。小さいほど遅い")]
    public float wheelPixelsPerNotch = 3f;

    [Tooltip("ドラッグした距離のうち、実際に動く割合。小さいほど遅い")]
    public float dragRatio = 0.03f;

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
