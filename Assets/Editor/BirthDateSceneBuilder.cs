using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// メニュー「BadUI > 生年月日シーンを自動作成」を押すと、
/// 生年月日選択シーン(ダイヤル式。UI配置・スクリプトの割り当て込み)を自動で作ります。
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

        // EventSystem(クリックやドラッグを受け取るのに必要)
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        eventSystem.AddComponent<StandaloneInputModule>();
#endif

        // タイトルとメッセージ
        CreateText(canvas, "Title", "生年月日を入力してください", new Vector2(0, 430), new Vector2(1200, 100), 64, font, Color.white);
        Text message = CreateText(canvas, "MessageText", "", new Vector2(0, 330), new Vector2(1600, 80), 40, font, new Color(1f, 0.5f, 0.5f));

        // 年・月・日のダイヤル(数字は上に表示。ダイヤルは回して使う)
        Text yearText = CreateText(canvas, "YearText", "0", new Vector2(-500, 200), new Vector2(300, 150), 100, font, Color.white);
        CreateText(canvas, "YearUnit", "年", new Vector2(-500 + 190, 180), new Vector2(100, 100), 48, font, Color.white);
        DialInput yearDial = CreateDial(canvas, "YearDial", new Vector2(-500, -40), 6f);

        Text monthText = CreateText(canvas, "MonthText", "0", new Vector2(0, 200), new Vector2(300, 150), 100, font, Color.white);
        CreateText(canvas, "MonthUnit", "月", new Vector2(190, 180), new Vector2(100, 100), 48, font, Color.white);
        DialInput monthDial = CreateDial(canvas, "MonthDial", new Vector2(0, -40), 30f);

        Text dayText = CreateText(canvas, "DayText", "0", new Vector2(500, 200), new Vector2(300, 150), 100, font, Color.white);
        CreateText(canvas, "DayUnit", "日", new Vector2(500 + 190, 180), new Vector2(100, 100), 48, font, Color.white);
        DialInput dayDial = CreateDial(canvas, "DayDial", new Vector2(500, -40), 12f);

        // 確定ボタン(逃げる)
        Button confirm = CreateButton(canvas, "ConfirmButton", "確定", new Vector2(0, -400), new Vector2(360, 120), 56, font);
        confirm.gameObject.AddComponent<DodgeButton>();

        // 制御用オブジェクトにスクリプトを付けて、各欄を割り当てる
        var manager = new GameObject("BirthDateManager");
        var selector = manager.AddComponent<BirthDateSelector>();
        var so = new SerializedObject(selector);
        Assign(so, "yearDial", yearDial);
        Assign(so, "monthDial", monthDial);
        Assign(so, "dayDial", dayDial);
        Assign(so, "yearText", yearText);
        Assign(so, "monthText", monthText);
        Assign(so, "dayText", dayText);
        Assign(so, "messageText", message);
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

    /// <summary>
    /// 回せるダイヤルを作る。円の中に目盛り(上の赤い印が基準)があり、回すと目盛りも一緒に回る。
    /// degreesPerStep は、1つ数字が変わるのに必要な回転角度(度)。
    /// </summary>
    private static DialInput CreateDial(Transform parent, string name, Vector2 pos, float degreesPerStep)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(DialInput));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(260, 260);

        var image = go.GetComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"); // 円形の画像
        image.color = new Color(0.8f, 0.82f, 0.9f);
        image.raycastTarget = true; // つかんで回すために必要

        // 目盛り(上・右・下・左の4本。上だけ赤くて長い)。ダイヤルと一緒に回る
        for (int i = 0; i < 4; i++)
        {
            var holder = CreateChild(go.transform, "Tick" + i, null);
            holder.anchorMin = Vector2.zero;
            holder.anchorMax = Vector2.one;
            holder.offsetMin = Vector2.zero;
            holder.offsetMax = Vector2.zero;
            holder.localRotation = Quaternion.Euler(0f, 0f, -i * 90f);

            var bar = CreateChild(holder, "Bar", typeof(Image));
            bar.anchorMin = new Vector2(0.5f, 1f);
            bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -14f);
            bar.sizeDelta = i == 0 ? new Vector2(16f, 64f) : new Vector2(10f, 36f);

            var barImage = bar.GetComponent<Image>();
            barImage.color = i == 0 ? new Color(1f, 0.35f, 0.3f) : new Color(0.3f, 0.3f, 0.4f);
            barImage.raycastTarget = false;
        }

        var dial = go.GetComponent<DialInput>();
        dial.degreesPerStep = degreesPerStep;
        dial.friction = 1.5f; // 小さいほど、手を離したあとも長く回り続ける
        return dial;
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