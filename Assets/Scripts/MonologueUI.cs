using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 独り言コメント（画面下部にテキスト表示・タイプライター＋クリック送り）
// 使い方:
//   MonologueUI.Show("久しぶりだな、旧同僚の樋口からメールが来てる");
//   MonologueUI.Show(new[]{"行1","行2"}, () => { /* 読了後の処理 */ });
public class MonologueUI : MonoBehaviour
{
    public static MonologueUI Instance { get; private set; }
    public static bool IsShowing => Instance != null && Instance.showing;

    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private AudioClip advanceSe;
    [SerializeField] private float fallbackTypeSeconds = 1.0f;

    CanvasGroup group;
    Image boxImg;
    TextMeshProUGUI bodyText;
    Image markL;
    Image markR;
    AudioSource se;
    Coroutine typeRoutine;
    const float DefaultBgAlpha = 0.88f;

    string[] lines;
    int lineIndex;
    string currentLine;
    bool typing;
    bool showing;
    bool instantMode;
    Action onDone;

    void Awake()
    {
        Instance = this;
        BuildUI();
        se = gameObject.AddComponent<AudioSource>();
        se.playOnAwake = false;
        se.spatialBlend = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- API ----------

    public static void Show(string line, Action onDone = null, float bgAlpha = DefaultBgAlpha, bool instant = false)
    {
        Show(new[] { line }, onDone, bgAlpha, instant);
    }

    // 常駐オブジェクト上で遅延実行（PC画面など非アクティブ化されるオブジェクトからも安全）
    public static void RunAfter(float seconds, Action action)
    {
        if (Instance == null) { action?.Invoke(); return; }
        Instance.StartCoroutine(Instance.DelayRoutine(seconds, action));
    }

    IEnumerator DelayRoutine(float seconds, Action action)
    {
        yield return new WaitForSecondsRealtime(seconds);
        action?.Invoke();
    }

    public static void Show(string[] ls, Action onDone = null, float bgAlpha = DefaultBgAlpha, bool instant = false)
    {
        if (Instance == null || ls == null || ls.Length == 0) { onDone?.Invoke(); return; }
        Instance.Begin(ls, onDone, bgAlpha, instant);
    }

    void Begin(string[] ls, Action done, float bgAlpha, bool instant)
    {
        instantMode = instant;
        if (boxImg != null)
        {
            var bc = boxImg.color;
            bc.a = bgAlpha;
            boxImg.color = bc;
        }
        lines = ls;
        lineIndex = 0;
        onDone = done;
        showing = true;
        group.alpha = 1f;
        group.blocksRaycasts = true;
        StartLine(ls[0]);
    }

    void Update()
    {
        if (!showing) return;
        // ⌄マーク点滅
        if (!typing && markL != null)
        {
            float a = Mathf.Lerp(0.3f, 1f, Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
            var c = markL.color; c.a = a; markL.color = c;
            c = markR.color; c.a = a; markR.color = c;
        }
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) Advance();
    }

    void Advance()
    {
        if (typing)
        {
            // タイプ中クリック → 全文表示＋SE停止
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            typing = false;
            if (se != null) se.Stop();
            bodyText.maxVisibleCharacters = 99999;
            SetMark(true);
            return;
        }
        lineIndex++;
        if (lineIndex < lines.Length)
        {
            StartLine(lines[lineIndex]);
            return;
        }
        // 終了
        showing = false;
        group.alpha = 0f;
        group.blocksRaycasts = false;
        SetMark(false);
        if (se != null) se.Stop();
        var cb = onDone;
        onDone = null;
        cb?.Invoke();
    }

    void StartLine(string line)
    {
        currentLine = line;
        Prewarm(line);
        bodyText.text = line;
        SetMark(false);
        if (typeRoutine != null) StopCoroutine(typeRoutine);
        if (advanceSe != null && !instantMode)
        {
            typing = true;
            bodyText.maxVisibleCharacters = 0;
            if (se != null) { se.Stop(); se.PlayOneShot(advanceSe); }
            typeRoutine = StartCoroutine(Typewrite());
        }
        else
        {
            typing = false;
            bodyText.maxVisibleCharacters = 99999;
            SetMark(true);
        }
    }

    IEnumerator Typewrite()
    {
        float dur = Mathf.Max(0.05f, advanceSe.length);
        int total = currentLine.Length;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            bodyText.maxVisibleCharacters = Mathf.Clamp((int)(t / dur * total), 0, total);
            yield return null;
        }
        bodyText.maxVisibleCharacters = 99999;
        typing = false;
        SetMark(true);
    }

    void SetMark(bool visible)
    {
        float a = visible ? 1f : 0f;
        if (markL != null) { var c = markL.color; c.a = a; markL.color = c; }
        if (markR != null) { var c = markR.color; c.a = a; markR.color = c; }
    }

    // 動的アトラス対策: 表示文字を先にフォントへ登録
    void Prewarm(string s)
    {
        if (font == null || string.IsNullOrEmpty(s)) return;
        var arr = new uint[s.Length];
        for (int i = 0; i < s.Length; i++) arr[i] = s[i];
        font.TryAddCharacters(arr);
    }

    // ---------- ランタイムUI生成 ----------

    void BuildUI()
    {
        var canvasObj = new GameObject("MonologueCanvas", typeof(RectTransform));
        canvasObj.transform.SetParent(transform, false);
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // 下部中央のコメントボックス
        var box = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        box.transform.SetParent(canvasObj.transform, false);
        var boxRt = (RectTransform)box.transform;
        boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0f);
        boxRt.pivot = new Vector2(0.5f, 0f);
        boxRt.anchoredPosition = new Vector2(0f, 56f);
        boxRt.sizeDelta = new Vector2(1240f, 96f);
        boxImg = box.GetComponent<Image>();
        boxImg.color = new Color(0.05f, 0.06f, 0.09f, DefaultBgAlpha);
        boxImg.raycastTarget = false;
        group = box.GetComponent<CanvasGroup>();

        bodyText = MakeText(boxRt, "Body", 26f, new Color(0.94f, 0.93f, 0.90f));
        var textRt = (RectTransform)bodyText.transform;
        textRt.anchorMin = new Vector2(0f, 0f);
        textRt.anchorMax = new Vector2(1f, 1f);
        textRt.offsetMin = new Vector2(28f, 8f);
        textRt.offsetMax = new Vector2(-28f, -8f);
        bodyText.alignment = TextAlignmentOptions.MidlineLeft;

        // 「⌄」進行マーク（テキスト右下、細矩形2本を45°回転）
        var mark = new GameObject("Mark", typeof(RectTransform));
        mark.transform.SetParent(boxRt, false);
        var markRt = (RectTransform)mark.transform;
        markRt.anchorMin = markRt.anchorMax = markRt.pivot = new Vector2(1f, 0f);
        markRt.anchoredPosition = new Vector2(-20f, 8f);
        markRt.sizeDelta = new Vector2(26f, 14f);
        markL = MakeMarkBar(markRt, -1f);
        markR = MakeMarkBar(markRt, 1f);
        SetMark(false);

        group.alpha = 0f;
        group.blocksRaycasts = false;
    }

    Image MakeMarkBar(RectTransform parent, float dir)
    {
        var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(parent, false);
        var brt = (RectTransform)bar.transform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(5.5f * dir, 0f);
        brt.sizeDelta = new Vector2(13f, 2.5f);
        brt.localRotation = Quaternion.Euler(0f, 0f, 45f * dir);
        var img = bar.GetComponent<Image>();
        img.color = new Color(0.9f, 0.9f, 0.88f, 0f);
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI MakeText(Transform parent, string name, float size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = color;
        tmp.raycastTarget = false;
        if (font == null && TaskPanelUI.Instance != null) font = TaskPanelUI.Instance.checkFont;
        if (font != null) tmp.font = font;
        return tmp;
    }
}
