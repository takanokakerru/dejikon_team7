using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// カーソルが乗った瞬間に、相手のボタンと位置を入れ替えるボタン。
/// 「はい」ボタンに付けて、partner に「いいえ」ボタンを割り当てて使う。
/// maxSwaps 回入れ替わったあとは動かなくなるので、必ず押せる。
/// ダイアログが開くたびに、回数と位置は元に戻る。
/// </summary>
public class SwapOnHover : MonoBehaviour, IPointerEnterHandler
{
    public RectTransform partner;

    [Tooltip("入れ替わる回数の上限。大きくするほど「はい」を押しにくくなる")]
    public int maxSwaps = 5;

    private RectTransform self;
    private Vector2 selfStart;
    private Vector2 partnerStart;
    private int swapCount;

    private void Awake()
    {
        self = (RectTransform)transform;
        selfStart = self.anchoredPosition;
        if (partner != null) partnerStart = partner.anchoredPosition;
    }

    private void OnEnable()
    {
        // ダイアログを開き直したら、最初の状態に戻す
        swapCount = 0;
        if (self == null) return;
        self.anchoredPosition = selfStart;
        if (partner != null) partner.anchoredPosition = partnerStart;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (partner == null || swapCount >= maxSwaps) return;

        swapCount++;
        Vector2 tmp = self.anchoredPosition;
        self.anchoredPosition = partner.anchoredPosition;
        partner.anchoredPosition = tmp;
    }
}
