using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 生年月日選択シーン(BAD UI版・ダイヤル式)
/// ・年・月・日をそれぞれダイヤルで合わせる。数字は直接入力できない
/// ・回しすぎると数字が戻るので、行き過ぎたら逆方向へ回す必要がある(DialInput)
/// ・日は月に関係なく 1~31 を選べる。存在しない日付で確定すると最初からやり直し
/// </summary>
public class BirthDateSelector : MonoBehaviour
{
    [Header("ダイヤル")]
    [SerializeField] private DialInput yearDial;
    [SerializeField] private DialInput monthDial;
    [SerializeField] private DialInput dayDial;

    [Header("表示テキスト")]
    [SerializeField] private Text yearText;
    [SerializeField] private Text monthText;
    [SerializeField] private Text dayText;
    [SerializeField] private Text messageText;

    [Header("ボタン")]
    [SerializeField] private Button confirmButton;

    [Header("設定")]
    [SerializeField] private int minYear = 1900;
    [SerializeField] private string nextSceneName = "StaySelectionDraft";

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
        maxYear = DateTime.Now.Year;

        if (yearDial != null)
        {
            yearDial.SetRange(minYear, maxYear);
            yearDial.ValueChanged += OnYearChanged;
        }
        if (monthDial != null)
        {
            monthDial.SetRange(1, 12);
            monthDial.ValueChanged += OnMonthChanged;
        }
        if (dayDial != null)
        {
            dayDial.SetRange(1, 31);
            dayDial.ValueChanged += OnDayChanged;
        }

        if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirm);
    }

    private void OnDestroy()
    {
        if (yearDial != null) yearDial.ValueChanged -= OnYearChanged;
        if (monthDial != null) monthDial.ValueChanged -= OnMonthChanged;
        if (dayDial != null) dayDial.ValueChanged -= OnDayChanged;
    }

    private void Start()
    {
        ResetValues();
        ShowMessage("ダイヤルを回して、生年月日を合わせてください");
    }

    private void OnYearChanged(int value)
    {
        year = value;
        Refresh();
    }

    private void OnMonthChanged(int value)
    {
        month = value;
        Refresh();
    }

    private void OnDayChanged(int value)
    {
        day = value;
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
        // ダイヤルを最初の位置(最小の数字)に戻す
        if (yearDial != null) yearDial.ResetDial();
        if (monthDial != null) monthDial.ResetDial();
        if (dayDial != null) dayDial.ResetDial();

        year = minYear;
        month = 1;
        day = 1;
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