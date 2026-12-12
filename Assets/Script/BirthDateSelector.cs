using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 生年月日選択シーン(BAD UI版)
/// ・年はスライダー式。1年刻みだが、スライダーが短く1年ぶんの間隔が狭いので、ぴったり合わせにくい
/// ・月と日は▲▼ボタン。押しっぱなしの連続動作は遅い
/// ・一定確率で「逆方向に動く」「数個飛ぶ」いたずらが起きる(月・日)
/// ・日は月に関係なく 1~31 を選べる。存在しない日付で確定すると最初からやり直し
/// </summary>
public class BirthDateSelector : MonoBehaviour
{
    private enum Field { Month, Day }

    [Header("表示テキスト")]
    [SerializeField] private Text yearText;
    [SerializeField] private Text monthText;
    [SerializeField] private Text dayText;
    [SerializeField] private Text messageText;

    [Header("ボタン")]
    [Tooltip("生まれた年を選ぶスライダー(最小・最大・1年刻みは実行時に自動設定されます)")]
    [SerializeField] private Slider yearSlider;
    [SerializeField] private Button monthUpButton;
    [SerializeField] private Button monthDownButton;
    [SerializeField] private Button dayUpButton;
    [SerializeField] private Button dayDownButton;
    [SerializeField] private Button confirmButton;

    [Header("設定")]
    [SerializeField] private int minYear = 1900;
    [SerializeField] private string nextSceneName = "StaySelectionDraft";
    [Tooltip("ボタンを押したとき、いたずらが起きる確率(0~1)")]
    [Range(0f, 1f)] [SerializeField] private float mischiefChance = 0.15f;
    [SerializeField] private float repeatDelay = 0.6f;
    [SerializeField] private float repeatInterval = 0.2f;

    /// <summary>失敗した回数。スコア処理(木根田さん担当)から参照できます。</summary>
    public static int MistakeCount { get; private set; }

    /// <summary>確定した生年月日。次のシーンから参照できます。</summary>
    public static DateTime SelectedBirthDate { get; private set; }

    public const string PrefsKey = "BirthDate";

    private int year;
    private int month;
    private int day;
    private int maxYear;

    private void Awake()
    {
        maxYear = DateTime.Now.Year+30;

        if (yearSlider != null)
        {
            // 1年刻み(整数)。範囲は minYear ~ 今年
            yearSlider.wholeNumbers = true;
            yearSlider.minValue = minYear;
            yearSlider.maxValue = maxYear;
            yearSlider.onValueChanged.AddListener(OnYearSliderChanged);
        }

        Bind(monthUpButton, Field.Month, +1);
        Bind(monthDownButton, Field.Month, -1);
        Bind(dayUpButton, Field.Day, +1);
        Bind(dayDownButton, Field.Day, -1);

        if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirm);
    }

    private void Start()
    {
        ResetValues();
        ShowMessage("生年月日を入力してください");
    }

    private void Bind(Button button, Field field, int direction)
    {
        if (button == null) return;

        var repeat = button.GetComponent<RepeatButton>();
        if (repeat == null) repeat = button.gameObject.AddComponent<RepeatButton>();

        repeat.initialDelay = repeatDelay;
        repeat.interval = repeatInterval;
        repeat.OnStep = () => Step(field, direction);
    }

    /// <summary>
    /// スライダーの位置をそのまま年にする(1年刻み)。
    /// スライダーの幅に対して年数が多い(約126年)ので、1年ぶんの間隔が数ピクセルしかなく、狙った年に止めにくい。
    /// </summary>
    private void OnYearSliderChanged(float value)
    {
        year = Mathf.Clamp(Mathf.RoundToInt(value), minYear, maxYear);
        Refresh();
    }

    private void Step(Field field, int direction)
    {
        int step = direction;

        // いたずら: 逆方向に動く or 2~5個飛ぶ
        if (UnityEngine.Random.value < mischiefChance)
        {
            step = UnityEngine.Random.value < 0.5f
                ? -direction
                : direction * UnityEngine.Random.Range(2, 6);
        }

        switch (field)
        {
            case Field.Month: month = Mathf.Clamp(month + step, 1, 12); break;
            case Field.Day:   day   = Mathf.Clamp(day + step, 1, 31); break;
        }

        Refresh();
    }

    private void OnConfirm()
    {
        // 月ごとの日数チェックは確定するまでやらない(これが嫌がらせ)
        if (day > DateTime.DaysInMonth(year, month))
        {
            Fail($"{year}年{month}月に{day}日はありません。最初からやり直してください。");
            return;
        }

        var date = new DateTime(year, month, day);
        if (date > DateTime.Today)
        {
            Fail("未来から来た方ですか? 最初からやり直してください。");
            return;
        }

        SelectedBirthDate = date;
        PlayerPrefs.SetString(PrefsKey, date.ToString("yyyy-MM-dd"));
        PlayerPrefs.Save();

        SceneManager.LoadScene(nextSceneName);
    }

    private void Fail(string message)
    {
        MistakeCount++;
        ResetValues();
        ShowMessage(message);
    }

    private void ResetValues()
    {
        year = minYear;
        month = 1;
        day = 1;
        if (yearSlider != null) yearSlider.SetValueWithoutNotify(minYear);
        Refresh();
    }

    private void Refresh()
    {
        if (yearText != null) yearText.text = year.ToString();
        if (monthText != null) monthText.text = month.ToString();
        if (dayText != null) dayText.text = day.ToString();
    }

    private void ShowMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }
}
