using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// メニュー「BadUI > 生年月日シーンを自動作成」を押すと、
/// 生年月日選択シーン(UI配置・スクリプトの割り当て込み)を自動で作ります。
/// 必ず Assets/Editor/ フォルダに置いてください。
/// </summary>
public static class BirthDateSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/BirthDateSelection.unity";

    [MenuItem("BadUI/生年月日シーンを自動作成")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("確認", ScenePath + " は既にあります。上書きしますか?", "上書き", "キャンセル"))
        {
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Font font = LoadFont();

        // カメラの背景を暗い単色にする
        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = new Color(0.12f, 0.12f, 0.16f);
        }

        // Canvas
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        Transform canvas = canvasGo.transform;

        // EventSystem(クリックを受け取るのに必要)
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        eventSystem.AddComponent<StandaloneInputModule>();
#endif

        // タイトルとメッセージ
        CreateText(canvas, "Title", "生年月日を入力してください", new Vector2(0, 430), new Vector2(1200, 100), 64, font, Color.white);
        Text message = CreateText(canvas, "MessageText", "", new Vector2(0, 330), new Vector2(1600, 80), 40, font, new Color(1f, 0.5f, 0.5f));

        // 年・月・日の列
        // 年はスライダー式(値の表示は中央、スライダーはその下)
        Text yearText = CreateText(canvas, "YearText", "0", new Vector2(-500, 0), new Vector2(300, 150), 100, font, Color.white);
        CreateText(canvas, "YearUnit", "年", new Vector2(-500 + 190, -20), new Vector2(100, 100), 48, font, Color.white);
        Slider yearSlider = CreateSlider(canvas, "YearSlider", new Vector2(-500, -170), new Vector2(420, 80));

        var month = CreateColumn(canvas, "Month", "月", 0, font);
        var day = CreateColumn(canvas, "Day", "日", 500, font);

        // 確定ボタン(逃げる)
        Button confirm = CreateButton(canvas, "ConfirmButton", "確定", new Vector2(0, -400), new Vector2(360, 120), 56, font);
        confirm.gameObject.AddComponent<DodgeButton>();

        // 制御用オブジェクトにスクリプトを付けて、各欄を割り当てる
        var manager = new GameObject("BirthDateManager");
        var selector = manager.AddComponent<BirthDateSelector>();
        var so = new SerializedObject(selector);
        Assign(so, "yearText", yearText);
        Assign(so, "yearSlider", yearSlider);
        Assign(so, "monthText", month.value);
        Assign(so, "dayText", day.value);
        Assign(so, "messageText", message);
        Assign(so, "monthUpButton", month.up);
        Assign(so, "monthDownButton", month.down);
        Assign(so, "dayUpButton", day.up);
        Assign(so, "dayDownButton", day.down);
        Assign(so, "confirmButton", confirm);
        so.ApplyModifiedPropertiesWithoutUndo();

        // 保存とビルド設定への登録
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        EditorUtility.DisplayDialog("完成", ScenePath + " を作りました。\n再生ボタンで動作を確認できます。", "OK");
    }

    private struct Column
    {
        public Text value;
        public Button up;
        public Button down;
    }

    private static Column CreateColumn(Transform parent, string name, string unit, float x, Font font)
    {
        var column = new Column
        {
            up = CreateButton(parent, name + "UpButton", "▲", new Vector2(x, 170), new Vector2(200, 100), 56, font),
            value = CreateText(parent, name + "Text", "0", new Vector2(x, 0), new Vector2(300, 150), 100, font, Color.white),
            down = CreateButton(parent, name + "DownButton", "▼", new Vector2(x, -170), new Vector2(200, 100), 56, font),
        };

        // 単位(年・月・日)は値の右に表示
        CreateText(parent, name + "Unit", unit, new Vector2(x + 190, -20), new Vector2(100, 100), 48, font, Color.white);
        return column;
    }

    private static Slider CreateSlider(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        // 背景の帯
        var background = CreateChild(go.transform, "Background", typeof(Image));
        background.anchorMin = new Vector2(0f, 0.4f);
        background.anchorMax = new Vector2(1f, 0.6f);
        background.offsetMin = Vector2.zero;
        background.offsetMax = Vector2.zero;
        background.GetComponent<Image>().color = new Color(0.35f, 0.35f, 0.4f);

        // 塗りつぶし部分
        var fillArea = CreateChild(go.transform, "Fill Area", null);
        fillArea.anchorMin = new Vector2(0f, 0.4f);
        fillArea.anchorMax = new Vector2(1f, 0.6f);
        fillArea.offsetMin = new Vector2(5f, 0f);
        fillArea.offsetMax = new Vector2(-15f, 0f);
        var fill = CreateChild(fillArea, "Fill", typeof(Image));
        fill.sizeDelta = new Vector2(10f, 0f);
        fill.GetComponent<Image>().color = new Color(0.4f, 0.7f, 1f);

        // つまみ
        var handleArea = CreateChild(go.transform, "Handle Slide Area", null);
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(10f, 0f);
        handleArea.offsetMax = new Vector2(-10f, 0f);
        var handle = CreateChild(handleArea, "Handle", typeof(Image));
        handle.sizeDelta = new Vector2(40f, 0f);
        var handleImage = handle.GetComponent<Image>();
        handleImage.color = Color.white;

        var slider = go.GetComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 0f;
        return slider;
    }

    private static RectTransform CreateChild(Transform parent, string name, System.Type graphic)
    {
        var go = graphic != null
            ? new GameObject(name, typeof(RectTransform), graphic)
            : new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Assign(SerializedObject so, string field, Object target)
    {
        var prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogWarning("BirthDateSelector に " + field + " がありません。名前が変わっていないか確認してください。");
            return;
        }
        prop.objectReferenceValue = target;
    }

    private static Text CreateText(Transform parent, string name, string content, Vector2 pos, Vector2 size, int fontSize, Font font, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var text = go.GetComponent<Text>();
        text.text = content;
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, int fontSize, Font font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var image = go.GetComponent<Image>();
        image.color = new Color(0.9f, 0.9f, 0.9f);

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;

        CreateText(go.transform, "Label", label, Vector2.zero, size, fontSize, font, Color.black);
        return button;
    }

    private static Font LoadFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }
}
