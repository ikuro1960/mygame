#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 右上タスク表示（B案）をシーンに生成するEditorスクリプト。
// 置き場所: Assets/Editor/TaskPanelSetup.cs
// 実行: メニュー Tools > Task Panel > Create Task Panel (B)
// TaskPanelUI.cs は Assets 直下（Editorフォルダの外）に置くこと。
public static class TaskPanelSetup
{
    static readonly Color PanelColor = new Color(0.06f, 0.07f, 0.08f, 0.66f);
    static readonly Color AccentColor = new Color(0.77f, 0.70f, 0.54f, 1f);
    static readonly Color HeadingColor = new Color(0.77f, 0.70f, 0.54f, 1f);
    static readonly Color TitleColor = new Color(0.91f, 0.90f, 0.87f, 1f);

    [MenuItem("Tools/Task Panel/Create Task Panel (B)")]
    public static void Create()
    {
        var canvas = FindOrCreateCanvas();
        var font = FindJapaneseFont();

        // パネル本体（右上アンカー）
        var panel = new GameObject("TaskPanel", typeof(RectTransform), typeof(Image),
            typeof(CanvasGroup), typeof(TaskPanelUI), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        Undo.RegisterCreatedObjectUndo(panel, "Create Task Panel");
        panel.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-56f, -56f);
        rt.sizeDelta = new Vector2(504f, 0f);

        var image = panel.GetComponent<Image>();
        image.color = PanelColor;
        image.raycastTarget = false;

        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(36, 36, 28, 28);
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = panel.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 左端アクセント線
        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        accent.transform.SetParent(panel.transform, false);
        var accentRt = (RectTransform)accent.transform;
        accentRt.anchorMin = new Vector2(0f, 0f);
        accentRt.anchorMax = new Vector2(0f, 1f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.sizeDelta = new Vector2(6f, 0f);
        accentRt.anchoredPosition = Vector2.zero;
        accent.GetComponent<Image>().color = AccentColor;
        accent.GetComponent<Image>().raycastTarget = false;
        accent.GetComponent<LayoutElement>().ignoreLayout = true;

        var heading = MakeText(panel.transform, "Heading", "現在のタスク", 30f, HeadingColor, font, true);
        var title = MakeText(panel.transform, "Title", "団地の一室を調べる", 44f, TitleColor, font, false);

        var list = new GameObject("CheckList", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        list.transform.SetParent(panel.transform, false);
        var listLayout = list.GetComponent<VerticalLayoutGroup>();
        listLayout.spacing = 0f;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = false;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;
        list.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var ui = panel.GetComponent<TaskPanelUI>();
        ui.canvasGroup = panel.GetComponent<CanvasGroup>();
        ui.headingText = heading;
        ui.titleText = title;
        ui.checkListRoot = (RectTransform)list.transform;
        ui.checkFont = font;
        ui.AddCheck("依頼人に話を聞く");
        ui.AddCheck("集合ポストを確認する");
        ui.AddCheck("302号室の玄関を開ける");
        ui.CompleteCheck(0);
        ui.CompleteCheck(1);

        Selection.activeGameObject = panel;
        if (font == null)
            Debug.LogWarning("[TaskPanel] 日本語TMPフォントアセットが見つかりませんでした。" +
                "しっぽり明朝やNoto Sans JP等からTMP Font Assetを作成し、" +
                "Heading / Title と TaskPanelUI の Check Font に割り当ててください。");
        else
            Debug.Log("[TaskPanel] 生成しました。使用フォント: " + font.name);
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size,
        Color color, TMP_FontAsset font, bool bold)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        ((RectTransform)obj.transform).sizeDelta = new Vector2(0f, size * 1.35f);
        var tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.raycastTarget = false;
        if (bold) tmp.fontStyle = FontStyles.Bold;
        if (font != null) tmp.font = font;
        return tmp;
    }

    static Canvas FindOrCreateCanvas()
    {
        var existing = Object.FindFirstObjectByType<Canvas>();
        if (existing != null) return existing;

        var obj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(obj, "Create Canvas");
        var canvas = obj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = obj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    static TMP_FontAsset FindJapaneseFont()
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        TMP_FontAsset fallback = null;
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset == null) continue;
            string n = asset.name.ToLowerInvariant();
            if (n.Contains("jp") || n.Contains("noto") || n.Contains("shippori") ||
                n.Contains("yusei") || n.Contains("mincho") || n.Contains("gothic") ||
                n.Contains("mplus") || n.Contains("japanese"))
                return asset;
            if (!n.Contains("liberation") && fallback == null) fallback = asset;
        }
        return fallback;
    }
}
#endif
