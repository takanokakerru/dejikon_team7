using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 宿泊地選択〜部屋選択(BAD UI版)
/// 1. 都道府県をスライダーで選ぶ(47件)。「決定」→「本当にこの県ですか?」(「はい」にカーソルを合わせると「いいえ」と入れ替わる)
/// 2. 宿泊地(ホテル)を、横3列で並べる(画面には縦8行ぶん見え、残りはスクロール)。
///    評価(★)の低い順。スクロールは SlowScroll で異常に遅い。
///    左上の「戻る」はスタート画面へ。
/// 3. ホテルを選ぶと、右下に「次へ」(左・目立たない)と「戻る」(右・色つき)が出る。
///    色つきの「戻る」は都道府県の選択へ戻る。「次へ」で部屋の選択へ。
/// 4. 部屋の選択: 101〜909のうち、ランダムな連番を5〜10個表示。押すと1/3の確率で満室になり、ホテル選びからやり直し。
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
    [SerializeField] private GameObject roomPanel;

    [Header("都道府県の選択")]
    [SerializeField] private Slider prefectureSlider;
    [SerializeField] private Text prefectureText;
    [SerializeField] private Button decideButton;

    [Header("確認ダイアログ")]
    [SerializeField] private GameObject confirmDialog;
    [SerializeField] private Text confirmText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("宿泊地(ホテル)の一覧")]
    [Tooltip("GridLayoutGroup が付いたもの(横3列)")]
    [SerializeField] private RectTransform lodgingGrid;
    [Tooltip("左上の「戻る」。スタート画面へ戻る")]
    [SerializeField] private Button backToStartButton;
    [Tooltip("ホテルを選んだら出る、右下の2つのボタンをまとめたもの")]
    [SerializeField] private GameObject selectionButtons;
    [Tooltip("左の「次へ」(目立たない)")]
    [SerializeField] private Button nextButton;
    [Tooltip("右の「戻る」(色つき。都道府県の選択へ戻る)")]
    [SerializeField] private Button backToPrefectureButton;

    [Header("部屋の選択")]
    [Tooltip("GridLayoutGroup が付いたもの")]
    [SerializeField] private RectTransform roomGrid;

    [Header("表示")]
    [SerializeField] private Text titleText;
    [SerializeField] private Text messageText;

    [Header("設定")]
    [Tooltip("スタート画面のシーン名。Build Settings に入っている名前に合わせてください")]
    [SerializeField] private string startSceneName = "Start";
    [Tooltip("部屋を予約できたあとに移動するシーン名。空なら移動せず、メッセージを出すだけ")]
    [SerializeField] private string nextSceneName = "";

    private const int LodgingCount = 60;          // 1つの都道府県に並べる宿泊地の数(3列 × 20行)
    private const int RoomCountMin = 5;           // 表示する部屋数(最小)
    private const int RoomCountMax = 10;          // 表示する部屋数(最大)
    private const int RoomNumberMin = 101;
    private const int RoomNumberMax = 909;
    private const float RoomFullChance = 1f / 3f; // 満室になる確率
    private const float FullMessageSeconds = 1.5f;

    private static readonly Color CardColor = new Color(0.9f, 0.9f, 0.9f);
    private static readonly Color CardSelectedColor = new Color(0.7f, 0.88f, 1f);

    /// <summary>選んだ都道府県。次のシーンから参照できます。</summary>
    public static string SelectedPrefecture { get; private set; }

    /// <summary>選んだ宿泊地の名前。</summary>
    public static string SelectedLodging { get; private set; }

    /// <summary>選んだ宿泊地の評価(1.0〜5.0)。</summary>
    public static float SelectedRating { get; private set; }

    /// <summary>予約できた部屋番号。</summary>
    public static int SelectedRoom { get; private set; }

    public const string PrefsPrefecture = "StayPrefecture";
    public const string PrefsLodging = "StayLodging";
    public const string PrefsRating = "StayRating";
    public const string PrefsRoom = "StayRoom";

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

    private int pendingIndex;           // スライダーで今選んでいる都道府県
    private int currentIndex;           // 宿泊地を表示中の都道府県
    private string currentPrefecture;
    private Lodging pendingLodging;     // 一覧で選んだホテル
    private Image selectedCardImage;    // 選んだホテルのカード(色を変えるため)
    private bool busy;                  // 満室メッセージの表示中などは押せない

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
        if (backToStartButton != null) backToStartButton.onClick.AddListener(OnBackToStartClicked);
        if (nextButton != null) nextButton.onClick.AddListener(ShowRoomPanel);
        if (backToPrefectureButton != null) backToPrefectureButton.onClick.AddListener(ShowPrefecturePanel);
    }

    private void Start()
    {
        if (titleText == null || prefectureSlider == null || prefectureText == null || lodgingGrid == null ||
            confirmDialog == null || roomPanel == null || roomGrid == null || selectionButtons == null)
        {
            Debug.LogError("StaySelector: 必要な欄が割り当てられていません。Inspector を確認してください。");
            return;
        }

        ShowPrefecturePanel();
    }

    // ---------------------------------------------------------------- 都道府県の選択

    private void ShowPanel(GameObject target)
    {
        prefecturePanel.SetActive(target == prefecturePanel);
        lodgingPanel.SetActive(target == lodgingPanel);
        roomPanel.SetActive(target == roomPanel);
    }

    private void ShowPrefecturePanel()
    {
        ShowPanel(prefecturePanel);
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

    // ---------------------------------------------------------------- 宿泊地(ホテル)の選択

    private void ShowLodgings(int index)
    {
        currentIndex = index;
        currentPrefecture = Prefectures[index];

        // 選択状態をリセットし、右下のボタンを隠す
        selectedCardImage = null;
        selectionButtons.SetActive(false);

        ClearChildren(lodgingGrid);
        lodgingGrid.anchoredPosition = Vector2.zero; // スクロール位置を先頭に戻す
        foreach (Lodging lodging in GenerateLodgings(index, LodgingCount))
        {
            Lodging selected = lodging;
            string label = selected.name + "\n★" + selected.rating.ToString("0.0", CultureInfo.InvariantCulture);
            Button card = CreateGridButton(lodgingGrid, label, 30);
            card.onClick.AddListener(() => OnLodgingClicked(selected, card));
        }

        ShowPanel(lodgingPanel);
        titleText.text = currentPrefecture + "の宿泊地を選んでください";
        ShowMessage("");
    }

    private void OnLodgingClicked(Lodging lodging, Button card)
    {
        if (selectedCardImage != null) selectedCardImage.color = CardColor;
        selectedCardImage = card.GetComponent<Image>();
        selectedCardImage.color = CardSelectedColor;

        pendingLodging = lodging;
        selectionButtons.SetActive(true);
        ShowMessage("選択中: " + lodging.name + "(★" + lodging.rating.ToString("0.0", CultureInfo.InvariantCulture) + ")");
    }

    private void OnBackToStartClicked()
    {
        if (string.IsNullOrEmpty(startSceneName) || !Application.CanStreamedLevelBeLoaded(startSceneName))
        {
            Debug.LogWarning("StaySelector: スタート画面のシーン名「" + startSceneName + "」が見つかりません。StayManager の Start Scene Name と Build Settings を確認してください。");
            ShowMessage("スタート画面が見つかりません(Start Scene Name を確認してください)");
            return;
        }

        SceneManager.LoadScene(startSceneName);
    }

    // ---------------------------------------------------------------- 部屋の選択

    private void ShowRoomPanel()
    {
        ShowPanel(roomPanel);
        titleText.text = pendingLodging.name + " のお部屋を選んでください";
        ShowMessage("");

        // 101〜909 のうち、ランダムな位置から始まる連番を 5〜10個
        int count = UnityEngine.Random.Range(RoomCountMin, RoomCountMax + 1);
        int start = UnityEngine.Random.Range(RoomNumberMin, RoomNumberMax - count + 2);

        ClearChildren(roomGrid);
        for (int i = 0; i < count; i++)
        {
            int room = start + i;
            Button button = CreateGridButton(roomGrid, room.ToString(), 48);
            button.onClick.AddListener(() => OnRoomClicked(room));
        }
    }

    private void OnRoomClicked(int room)
    {
        if (busy) return;

        // 1/3の確率で満室
        if (UnityEngine.Random.value < RoomFullChance)
        {
            StartCoroutine(RoomFullRoutine());
            return;
        }

        busy = true;
        SelectedPrefecture = currentPrefecture;
        SelectedLodging = pendingLodging.name;
        SelectedRating = pendingLodging.rating;
        SelectedRoom = room;

        PlayerPrefs.SetString(PrefsPrefecture, SelectedPrefecture);
        PlayerPrefs.SetString(PrefsLodging, SelectedLodging);
        PlayerPrefs.SetFloat(PrefsRating, SelectedRating);
        PlayerPrefs.SetInt(PrefsRoom, SelectedRoom);
        PlayerPrefs.Save();

        ShowMessage(SelectedPrefecture + " " + SelectedLodging + " " + room + "号室を予約しました");

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            busy = false;
        }
    }

    private IEnumerator RoomFullRoutine()
    {
        busy = true;
        ShowMessage("この部屋は空いていません");
        yield return new WaitForSeconds(FullMessageSeconds);
        busy = false;

        // ホテルを選ぶ画面からやり直し
        ShowLodgings(currentIndex);
        ShowMessage("満室でした。ホテルを選び直してください");
    }

    // ---------------------------------------------------------------- 共通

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

    private Button CreateGridButton(RectTransform parent, string label, int fontSize)
    {
        var go = new GameObject("Item", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.color = CardColor;

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;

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

        return button;
    }

    private void ShowMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }
}