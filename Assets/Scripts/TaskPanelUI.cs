using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 右上タスク表示（ミニマル: テキストのみ、背景パネルなし）
// ランタイムに自分でUIを生成する（checkListRoot が未設定なら Awake で構築）
// 使い方:
//   TaskPanelUI.Instance.SetTask("除霊師の事務所へ行く", "知人からの紹介状を持っていく");
//   TaskPanelUI.Instance.CompleteCheck(0);                      // 1つ目を完了（取り消し線＋薄色）
//   TaskPanelUI.Instance.CompleteCheck("知人からの紹介状を持っていく"); // 文字でも可
//   TaskPanelUI.Instance.Hide(); TaskPanelUI.Instance.Show();
public class TaskPanelUI : MonoBehaviour
{
    public static TaskPanelUI Instance { get; private set; }

    [Header("参照（未設定なら自動生成）")]
    public CanvasGroup canvasGroup;
    public TMP_Text headingText;
    public TMP_Text titleText;
    public RectTransform checkListRoot;
    public TMP_FontAsset checkFont;
    [SerializeField] private AudioClip taskSe; // タスク発生SE

    [Header("見た目")]
    public Color normalColor = new Color(0.91f, 0.90f, 0.87f);
    public Color doneColor = new Color(0.55f, 0.56f, 0.54f);
    public Color subColor = new Color(0.72f, 0.72f, 0.69f);
    public Color accentColor = new Color(0.77f, 0.70f, 0.54f);
    public float headingFontSize = 22f;
    public float titleFontSize = 38f;
    public float checkFontSize = 24f;
    public float rowHeight = 34f;

    [Header("挙動")]
    [Tooltip("0なら常時表示。秒数を入れると表示後その秒数で自動で消える")]
    public float autoHideSeconds = 0f;
    public float fadeSeconds = 0.3f;

    class Row
    {
        public string label;
        public bool done;
        public TMP_Text text;
    }

    readonly List<Row> rows = new List<Row>();
    Coroutine fadeRoutine;
    Coroutine autoHideRoutine;
    bool suppressed; // PC画面などの使用中はコンパクト表示にする
    AudioSource seSource;
    RectTransform panelRt;
    LayoutElement headingLe;
    LayoutElement titleLe;
    LayoutElement dividerLe;
    const float HeadingRowH = 32f;
    const float TitleRowH = 52f;
    const float DividerW = 260f;
    const float CompactScale = 0.55f; // 抑制時のフォント縮小率

    void Awake()
    {
        Instance = this;
        // 共有マテリアル側の装飾を一度だけ消す（個別インスタンス化はアトラス更新で破損するため）
        if (checkFont != null)
        {
            var fm = checkFont.material;
            fm.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0f));
            fm.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0f));
            fm.SetColor("_GlowColor", new Color(0f, 0f, 0f, 0f));
        }
        if (checkListRoot == null) BuildUI();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        seSource = gameObject.AddComponent<AudioSource>();
        seSource.playOnAwake = false;
        seSource.spatialBlend = 0f; // 2D再生
        // タスクが設定されるまで非表示
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- ランタイムUI生成 ----------

    void BuildUI()
    {
        var canvasObj = new GameObject("TaskPanelCanvas", typeof(RectTransform));
        canvasObj.transform.SetParent(transform, false);
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // パネル（背景なし・右上アンカー・右揃え）
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        panel.transform.SetParent(canvasObj.transform, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-48f, -40f);
        rt.sizeDelta = new Vector2(560f, 0f);

        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.UpperRight;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        panel.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        panelRt = rt;

        // 見出し「タスク」
        headingText = MakeText(panel.transform, "Heading", "タスク", headingFontSize,
            new Color(0.75f, 0.75f, 0.72f));
        headingLe = headingText.gameObject.AddComponent<LayoutElement>();
        headingLe.preferredHeight = HeadingRowH;

        // 細い区切り線
        var line = new GameObject("Divider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        line.transform.SetParent(panel.transform, false);
        dividerLe = line.GetComponent<LayoutElement>();
        dividerLe.preferredWidth = DividerW;
        dividerLe.preferredHeight = 2f;
        var lineImg = line.GetComponent<Image>();
        lineImg.color = new Color(0.72f, 0.70f, 0.62f, 0.45f);
        lineImg.raycastTarget = false;

        // タイトル
        titleText = MakeText(panel.transform, "Title", "", titleFontSize, normalColor);
        titleLe = titleText.gameObject.AddComponent<LayoutElement>();
        titleLe.preferredHeight = TitleRowH;

        // チェック（サブ項目）リスト
        var list = new GameObject("CheckList", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        list.transform.SetParent(panel.transform, false);
        var listLayout = list.GetComponent<VerticalLayoutGroup>();
        listLayout.spacing = 0f;
        listLayout.childAlignment = TextAnchor.UpperRight;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = false;
        listLayout.childForceExpandHeight = false;
        list.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        canvasGroup = panel.GetComponent<CanvasGroup>();
        checkListRoot = (RectTransform)list.transform;
        Prewarm("タスク"); // 見出しの文字も事前登録
    }

    TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineRight;
        tmp.raycastTarget = false;
        if (checkFont != null) tmp.font = checkFont;
        return tmp;
    }

    // ---------- API ----------

    // 動的アトラス対策: 表示する文字を先にフォントアセットへ登録（文字化け防止）
    void Prewarm(string s)
    {
        if (checkFont == null || string.IsNullOrEmpty(s)) return;
        var arr = new uint[s.Length];
        for (int i = 0; i < s.Length; i++) arr[i] = s[i];
        checkFont.TryAddCharacters(arr);
    }

    public void SetHeading(string heading)
    {
        Prewarm(heading);
        if (headingText != null) headingText.text = heading;
    }

    public void SetTask(string title, params string[] checks)
    {
        if (seSource != null && taskSe != null) seSource.PlayOneShot(taskSe);
        Prewarm(title);
        if (checks != null) foreach (var c in checks) Prewarm(c);
        if (titleText != null) titleText.text = title;
        ClearChecks();
        if (checks != null)
            foreach (var c in checks) AddCheck(c);
        Show();
    }

    public void AddCheck(string label)
    {
        Prewarm(label);
        float f = suppressed ? CompactScale : 1f;
        var labelObj = new GameObject("Check", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        labelObj.transform.SetParent(checkListRoot, false);
        labelObj.GetComponent<LayoutElement>().preferredHeight = rowHeight * f;

        var labelText = labelObj.GetComponent<TextMeshProUGUI>();
        labelText.text = label;
        labelText.fontSize = checkFontSize * f;
        labelText.alignment = TextAlignmentOptions.MidlineRight;
        labelText.color = subColor;
        labelText.raycastTarget = false;
        if (checkFont != null) labelText.font = checkFont;

        rows.Add(new Row { label = label, done = false, text = labelText });
    }

    public void ClearChecks()
    {
        foreach (var r in rows)
            if (r.text != null) Destroy(r.text.gameObject);
        rows.Clear();
    }

    public void CompleteCheck(int index)
    {
        if (index < 0 || index >= rows.Count) return;
        ApplyDone(rows[index]);
        Show();
    }

    public void CompleteCheck(string label)
    {
        foreach (var r in rows)
            if (r.label == label) { ApplyDone(r); break; }
        Show();
    }

    void ApplyDone(Row r)
    {
        r.done = true;
        r.text.text = "<s>" + r.label + "</s>";
        r.text.color = doneColor;
    }

    public bool AllChecksDone()
    {
        foreach (var r in rows) if (!r.done) return false;
        return rows.Count > 0;
    }

    public void Show()
    {
        gameObject.SetActive(true);
        StartFade(1f);
        if (autoHideRoutine != null) StopCoroutine(autoHideRoutine);
        if (autoHideSeconds > 0f) autoHideRoutine = StartCoroutine(AutoHide());
    }

    public void Hide()
    {
        StartFade(0f);
    }

    // PC画面などの他UIを開いている間はコンパクト表示（フォントサイズで縮小。
    // TransformスケールだとSDFのシャープネスがずれてグリフ矩形が透けて見えるため）
    public void SetSuppressed(bool s)
    {
        suppressed = s;
        if (panelRt == null) return;
        float f = s ? CompactScale : 1f;
        if (headingText != null) headingText.fontSize = headingFontSize * f;
        if (titleText != null) titleText.fontSize = titleFontSize * f;
        if (headingLe != null) headingLe.preferredHeight = HeadingRowH * f;
        if (titleLe != null) titleLe.preferredHeight = TitleRowH * f;
        if (dividerLe != null) { dividerLe.preferredWidth = DividerW * f; dividerLe.preferredHeight = Mathf.Max(1f, 2f * f); }
        foreach (var r in rows)
        {
            if (r.text == null) continue;
            r.text.fontSize = checkFontSize * f;
            var le = r.text.GetComponent<LayoutElement>();
            if (le != null) le.preferredHeight = rowHeight * f;
        }
        panelRt.localScale = Vector3.one;
        panelRt.anchoredPosition = s ? new Vector2(-30f, -270f) : new Vector2(-48f, -40f); // デスク時計(top10%)の下
    }

    IEnumerator AutoHide()
    {
        yield return new WaitForSeconds(autoHideSeconds);
        Hide();
    }

    void StartFade(float target)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(target));
    }

    IEnumerator FadeTo(float target)
    {
        if (canvasGroup == null) yield break;
        float from = canvasGroup.alpha;
        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(t / fadeSeconds));
            yield return null;
        }
        canvasGroup.alpha = target;
        canvasGroup.blocksRaycasts = target > 0.5f;
    }
}
