using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 宿泊地選択画面(BAD UI版)
/// 1. 都道府県をスライダーで選ぶ(47件、1つずつ刻み)。「決定」を押すと
///    「本当にこの県ですか?」が出る。「はい」にカーソルを合わせると「いいえ」と入れ替わる(SwapOnHover)
/// 2. その都道府県の宿泊地を、横4列で並べる(画面には縦8行ぶん見え、残りはスクロール)。
///    評価(★)の低い順に上から表示する。スクロールは SlowScroll で異常に遅い。
/// 宿泊地の名前と評価は都道府県ごとに固定(架空の宿)。
/// </summary>
public class StaySelector : MonoBehaviour
{
    private struct Lodging
    {
        public string name;
        public float rating;
    }

    [Header("パネル")]
    [SerializeField] private GameObject prefecturePanel;
    [SerializeField] private GameObject lodgingPanel;

    [Header("都道府県の選択")]
    [SerializeField] private Slider prefectureSlider;
    [SerializeField] private Text prefectureText;
    [SerializeField] private Button decideButton;

    [Header("確認ダイアログ")]
    [SerializeField] private GameObject confirmDialog;
    [SerializeField] private Text confirmText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("宿泊地の一覧(GridLayoutGroup が付いたもの)")]
    [SerializeField] private RectTransform lodgingGrid;

    [Header("表示")]
    [SerializeField] private Text titleText;
    [SerializeField] private Text messageText;
    [SerializeField] private Button backButton;

    [Header("設定")]
    [Tooltip("宿泊地を選んだあとに移動するシーン名。空なら移動せず、メッセージを出すだけ")]
    [SerializeField] private string nextSceneName = "";

    /// <summary>1つの都道府県に並べる宿泊地の数(4列 × 15行)。画面には8行ぶんしか見えない。</summary>
    private const int LodgingCount = 60;

    /// <summary>選んだ都道府県。次のシーンから参照できます。</summary>
    public static string SelectedPrefecture { get; private set; }

    /// <summary>選んだ宿泊地の名前。</summary>
    public static string SelectedLodging { get; private set; }

    /// <summary>選んだ宿泊地の評価(1.0〜5.0)。</summary>
    public static float SelectedRating { get; private set; }

    public const string PrefsPrefecture = "StayPrefecture";
    public const string PrefsLodging = "StayLodging";
    public const string PrefsRating = "StayRating";

    private static readonly string[] Prefectures =
    {
        "北海道", "青森県", "岩手県", "宮城県", "秋田県", "山形県", "福島県",
        "茨城県", "栃木県", "群馬県", "埼玉県", "千葉県", "東京都", "神奈川県",
        "新潟県", "富山県", "石川県", "福井県", "山梨県", "長野県", "岐阜県",
        "静岡県", "愛知県", "三重県", "滋賀県", "京都府", "大阪府", "兵庫県",
        "奈良県", "和歌山県", "鳥取県", "島根県", "岡山県", "広島県", "山口県",
        "徳島県", "香川県", "愛媛県", "高知県", "福岡県", "佐賀県", "長崎県",
        "熊本県", "大分県", "宮崎県", "鹿児島県", "沖縄県"
    };

    private static readonly string[] NamePrefixes =
    {
        "駅前", "温泉", "海辺", "山の", "城下", "港", "高原", "桜", "空", "森", "湖畔", "夕焼け"
    };

    private static readonly string[] NameSuffixes =
    {
        "ホテル", "旅館", "荘", "イン", "ゲストハウス", "リゾート", "民宿", "別邸"
    };

    private int pendingIndex;          // スライダーで今選んでいる都道府県
    private string currentPrefecture;  // 宿泊地を表示中の都道府県

    private void Awake()
    {
        if (prefectureSlider != null)
        {
            prefectureSlider.wholeNumbers = true;
            prefectureSlider.minValue = 0;
            prefectureSlider.maxValue = Prefectures.Length - 1;
            prefectureSlider.onValueChanged.AddListener(OnPrefectureSliderChanged);
        }

        if (decideButton != null) decideButton.onClick.AddListener(OnDecideClicked);
        if (yesButton != null) yesButton.onClick.AddListener(OnYesClicked);
        if (noButton != null) noButton.onClick.AddListener(OnNoClicked);
        if (backButton != null) backButton.onClick.AddListener(ShowPrefecturePanel);
    }

    private void Start()
    {
        if (titleText == null || prefectureSlider == null || prefectureText == null || lodgingGrid == null || confirmDialog == null)
        {
            Debug.LogError("StaySelector: 必要な欄が割り当てられていません。Inspector を確認してください。");
            return;
        }

        ShowPrefecturePanel();
    }

    private void ShowPrefecturePanel()
    {
        prefecturePanel.SetActive(true);
        lodgingPanel.SetActive(false);
        confirmDialog.SetActive(false);
        titleText.text = "宿泊する都道府県を選んでください";
        ShowMessage("");

        // 毎回、北海道からやり直し
        pendingIndex = 0;
        prefectureSlider.SetValueWithoutNotify(0);
        RefreshPrefectureText();
    }

    private void OnPrefectureSliderChanged(float value)
    {
        pendingIndex = Mathf.Clamp(Mathf.RoundToInt(value), 0, Prefectures.Length - 1);
        RefreshPrefectureText();
    }

    private void RefreshPrefectureText()
    {
        prefectureText.text = Prefectures[pendingIndex];
    }

    private void OnDecideClicked()
    {
        if (confirmText != null)
        {
            confirmText.text = "本当に「" + Prefectures[pendingIndex] + "」ですか?";
        }
        confirmDialog.SetActive(true);
    }

    private void OnYesClicked()
    {
        confirmDialog.SetActive(false);
        ShowLodgings(pendingIndex);
    }

    private void OnNoClicked()
    {
        confirmDialog.SetActive(false);
    }

    private void ShowLodgings(int index)
    {
        currentPrefecture = Prefectures[index];

        ClearChildren(lodgingGrid);
        lodgingGrid.anchoredPosition = Vector2.zero; // スクロール位置を先頭に戻す
        foreach (Lodging lodging in GenerateLodgings(index, LodgingCount))
        {
            Lodging selected = lodging;
            string label = selected.name + "\n★" + selected.rating.ToString("0.0", CultureInfo.InvariantCulture);
            CreateGridButton(lodgingGrid, label, 26, () => OnLodgingSelected(selected));
        }

        prefecturePanel.SetActive(false);
        lodgingPanel.SetActive(true);
        titleText.text = currentPrefecture + "の宿泊地を選んでください";
        ShowMessage("");
    }

    private void OnLodgingSelected(Lodging lodging)
    {
        SelectedPrefecture = currentPrefecture;
        SelectedLodging = lodging.name;
        SelectedRating = lodging.rating;

        PlayerPrefs.SetString(PrefsPrefecture, SelectedPrefecture);
        PlayerPrefs.SetString(PrefsLodging, SelectedLodging);
        PlayerPrefs.SetFloat(PrefsRating, SelectedRating);
        PlayerPrefs.Save();

        ShowMessage(SelectedPrefecture + " " + SelectedLodging + " を選びました");

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    /// <summary>
    /// 都道府県ごとに固定の宿泊地リストを作る(同じ都道府県なら、何度開いても同じ並び・同じ評価)。
    /// </summary>
    private static List<Lodging> GenerateLodgings(int prefectureIndex, int count)
    {
        var rnd = new System.Random(prefectureIndex * 7919 + 13);

        var names = new List<string>();
        foreach (string prefix in NamePrefixes)
        {
            foreach (string suffix in NameSuffixes)
            {
                names.Add(prefix + suffix);
            }
        }

        // シャッフル(Fisher-Yates)
        for (int i = names.Count - 1; i > 0; i--)
        {
            int j = rnd.Next(i + 1);
            string tmp = names[i];
            names[i] = names[j];
            names[j] = tmp;
        }

        var result = new List<Lodging>();
        int n = Mathf.Min(count, names.Count);
        for (int i = 0; i < n; i++)
        {
            result.Add(new Lodging
            {
                name = names[i],
                rating = (float)System.Math.Round(1.0 + rnd.NextDouble() * 4.0, 1)
            });
        }

        // 評価の低い順(★の少ない宿が上、高い宿は下のほう)
        result.Sort((a, b) => a.rating.CompareTo(b.rating));
        return result;
    }

    private static void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }

    private void CreateGridButton(RectTransform parent, string label, int fontSize, UnityAction onClick)
    {
        var go = new GameObject("Item", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.color = new Color(0.9f, 0.9f, 0.9f);

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(go.transform, false);

        var rt = (RectTransform)textGo.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var text = textGo.GetComponent<Text>();
        text.text = label;
        text.font = titleText.font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.black;
        text.raycastTarget = false;
    }

    private void ShowMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }
}
