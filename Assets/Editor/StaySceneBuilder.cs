using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// メニュー「BadUI > 宿泊地選択シーンを自動作成」を押すと、
/// 宿泊地選択シーン(都道府県 → ホテル → 部屋)を、UI配置・スクリプトの割り当て込みで自動で作ります。
/// 必ず Assets/Editor/ フォルダに置いてください。
/// 既存の StaySelection.unity には触らず、StaySelectionDraft.unity として作ります。
/// </summary>
public static class StaySceneBuilder
{
    private const string ScenePath = "Assets/Scenes/StaySelectionDraft.unity";

    [MenuItem("BadUI/宿泊地選択シーンを自動作成")]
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

        // EventSystem
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        eventSystem.AddComponent<StandaloneInputModule>();
#endif

        // タイトルとメッセージ(メッセージは、右下のボタンと重ならないよう左寄せ)
        Text title = CreateText(canvas, "TitleText", "", new Vector2(0, 460), new Vector2(1600, 90), 56, font, Color.white);
        Text message = CreateText(canvas, "MessageText", "", new Vector2(-350, -450), new Vector2(1100, 60), 36, font, new Color(1f, 0.85f, 0.4f));

        // 都道府県パネル(スライダーで選び、決定を押す)
        RectTransform prefecturePanel = CreateStretchPanel(canvas, "PrefecturePanel");
        Text prefectureText = CreateText(prefecturePanel, "PrefectureText", "", new Vector2(0, 120), new Vector2(900, 160), 110, font, Color.white);
        Slider prefectureSlider = CreateSlider(prefecturePanel, "PrefectureSlider", new Vector2(0, -60), new Vector2(300, 80));
        Button decide = CreateButton(prefecturePanel, "DecideButton", "決定", new Vector2(0, -250), new Vector2(320, 110), 56, font);

        // 宿泊地(ホテル)パネル(横3列。画面には8行ぶん見え、残りは遅いスクロールで見る)
        RectTransform lodgingPanel = CreateStretchPanel(canvas, "LodgingPanel");
        RectTransform lodgingGrid = CreateScrollArea(lodgingPanel, "LodgingViewport", "LodgingGrid", new Vector2(540, 80), new Vector2(12, 6), 3);
        Button backToStart = CreateButton(lodgingPanel, "BackToStartButton", "戻る", new Vector2(-760, 460), new Vector2(260, 80), 40, font);

        // ホテルを選んだら右下に出るボタン。左が「次へ」(目立たない)、右が「戻る」(色つきで、次へのボタンに見せかける)
        RectTransform selectionButtons = CreateStretchPanel(lodgingPanel, "SelectionButtons");
        Button next = CreateButton(selectionButtons, "NextButton", "次へ", new Vector2(570, -450), new Vector2(240, 90), 44, font);
        Button backToPrefecture = CreateButton(selectionButtons, "BackToPrefectureButton", "戻る", new Vector2(830, -450), new Vector2(240, 90), 44, font);
        Paint(next, new Color(0.75f, 0.75f, 0.75f), new Color(0.45f, 0.45f, 0.45f));
        Paint(backToPrefecture, new Color(0.2f, 0.6f, 1f), Color.white);

        // 部屋パネル(ランダムな連番の部屋番号が5〜10個並ぶ)
        RectTransform roomPanel = CreateStretchPanel(canvas, "RoomPanel");
        RectTransform roomGrid = CreateGrid(roomPanel, "RoomGrid", new Vector2(0, 40), new Vector2(1500, 300), new Vector2(260, 110), new Vector2(20, 20), 5);

        // 確認ダイアログ(いちばん手前に出す。「はい」にカーソルを合わせると「いいえ」と入れ替わる)
        RectTransform dialog = CreateStretchPanel(canvas, "ConfirmDialog");
        var dim = dialog.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.8f); // 後ろのボタンを押せなくする
        Text confirmText = CreateText(dialog, "ConfirmText", "本当にこの県ですか?", new Vector2(0, 120), new Vector2(1400, 120), 64, font, Color.white);
        Button yes = CreateButton(dialog, "YesButton", "はい", new Vector2(-250, -60), new Vector2(320, 120), 56, font);
        Button no = CreateButton(dialog, "NoButton", "いいえ", new Vector2(250, -60), new Vector2(320, 120), 56, font);
        var swap = yes.gameObject.AddComponent<SwapOnHover>();
        swap.partner = (RectTransform)no.transform;

        // 制御用オブジェクトにスクリプトを付けて、各欄を割り当てる
        var manager = new GameObject("StayManager");
        var selector = manager.AddComponent<StaySelector>();
        var so = new SerializedObject(selector);
        Assign(so, "prefecturePanel", prefecturePanel.gameObject);
        Assign(so, "lodgingPanel", lodgingPanel.gameObject);
        Assign(so, "roomPanel", roomPanel.gameObject);
        Assign(so, "prefectureSlider", prefectureSlider);
        Assign(so, "prefectureText", prefectureText);
        Assign(so, "decideButton", decide);
        Assign(so, "confirmDialog", dialog.gameObject);
        Assign(so, "confirmText", confirmText);
        Assign(so, "yesButton", yes);
        Assign(so, "noButton", no);
        Assign(so, "lodgingGrid", lodgingGrid);
        Assign(so, "backToStartButton", backToStart);
        Assign(so, "selectionButtons", selectionButtons.gameObject);
        Assign(so, "nextButton", next);
        Assign(so, "backToPrefectureButton", backToPrefecture);
        Assign(so, "roomGrid", roomGrid);
        Assign(so, "titleText", title);
        Assign(so, "messageText", message);
        so.ApplyModifiedPropertiesWithoutUndo();

        // ダイアログは最初は閉じておく(実行時は StaySelector が管理する)
        dialog.gameObject.SetActive(false);

        // 保存とビルド設定への登録
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        EditorUtility.DisplayDialog("完成",
            ScenePath + " を作りました。\n\n" +
            "スタート画面に戻るには、Hierarchy の StayManager の「Start Scene Name」に、\n" +
            "スタート画面のシーン名を入れてください(Build Settings に入っている必要があります)。", "OK");
    }

    /// <summary>ボタンの色と文字の色を変える。</summary>
    private static void Paint(Button button, Color buttonColor, Color textColor)
    {
        button.GetComponent<Image>().color = buttonColor;
        button.GetComponentInChildren<Text>().color = textColor;
    }

    private static RectTransform CreateStretchPanel(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static RectTransform CreateGrid(Transform parent, string name, Vector2 pos, Vector2 size, Vector2 cellSize, Vector2 spacing, int columns)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(GridLayoutGroup));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var grid = go.GetComponent<GridLayoutGroup>();
        grid.cellSize = cellSize;
        grid.spacing = spacing;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.childAlignment = TextAnchor.UpperCenter;
        return rt;
    }

    /// <summary>枠(ビューポート)と、その中の内容(グリッド)を作り、遅いスクロールを設定する。内容の方を返す。</summary>
    private static RectTransform CreateScrollArea(Transform parent, string viewportName, string contentName, Vector2 cellSize, Vector2 spacing, int columns)
    {
        var viewportGo = new GameObject(viewportName, typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(SlowScroll));
        viewportGo.transform.SetParent(parent, false);

        var viewport = (RectTransform)viewportGo.transform;
        viewport.anchoredPosition = new Vector2(0, -40);
        viewport.sizeDelta = new Vector2(1700, 700);

        // 透明だが、ホイールやドラッグを受け取るために必要
        viewportGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);

        var contentGo = new GameObject(contentName, typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(viewport, false);

        var content = (RectTransform)contentGo.transform;
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        var grid = contentGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = cellSize;
        grid.spacing = spacing;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.childAlignment = TextAnchor.UpperCenter;

        var fitter = contentGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var slow = viewportGo.GetComponent<SlowScroll>();
        slow.viewport = viewport;
        slow.content = content;

        // 一覧の右横にスクロールバーを置く(つまんで動かせば、下の候補まで見られる)
        slow.scrollbar = CreateScrollbar(parent, "LodgingScrollbar", new Vector2(880, -40), new Vector2(36, 700));

        return content;
    }

    private static Scrollbar CreateScrollbar(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.3f);

        var slidingArea = CreateChild(go.transform, "Sliding Area", null);
        slidingArea.anchorMin = Vector2.zero;
        slidingArea.anchorMax = Vector2.one;
        slidingArea.offsetMin = Vector2.zero;
        slidingArea.offsetMax = Vector2.zero;

        var handle = CreateChild(slidingArea, "Handle", typeof(Image));
        handle.anchorMin = Vector2.zero;
        handle.anchorMax = Vector2.one;
        handle.offsetMin = Vector2.zero;
        handle.offsetMax = Vector2.zero;
        var handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(0.4f, 0.7f, 1f);

        var scrollbar = go.GetComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.TopToBottom; // 上が0、下が1
        scrollbar.size = 0.3f;
        scrollbar.value = 0f;
        return scrollbar;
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
        slider.maxValue = 46f;   // 47都道府県(実行時に StaySelector が設定し直す)
        slider.wholeNumbers = true;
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
            Debug.LogWarning("StaySelector に " + field + " がありません。名前が変わっていないか確認してください。");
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