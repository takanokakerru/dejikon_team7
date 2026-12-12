using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// カーソルが乗るたびに、親の中のランダムな位置へ逃げるボタン。
/// maxDodges 回逃げたあとは動かなくなるので、必ず押せます。
/// 「確定」ボタンに付けて使います。
/// 前提: ボタンのアンカーが中央(Unity の初期設定)であること。
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class DodgeButton : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private int maxDodges = 5;

    private int dodged;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (dodged >= maxDodges) return;

        var self = (RectTransform)transform;
        var parent = self.parent as RectTransform;
        if (parent == null) return;

        dodged++;

        Vector2 half = (parent.rect.size - self.rect.size) * 0.5f;
        self.anchoredPosition = new Vector2(
            Random.Range(-half.x, half.x),
            Random.Range(-half.y, half.y));
    }
}
