using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Linq;

public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    // 他UIがEscで閉じたフレーム（同じキー押下でメニューを開かないため）
    public static int EscConsumedFrame = -1;

    [SerializeField] private TMP_FontAsset fontAsset;
    [SerializeField] private Sprite menuSprite;      // メニュー背景画像（1024x576）

    static readonly Color DimColor   = new Color(0f, 0f, 0f, 0.62f);
    static readonly Color PanelBg    = new Color(0.055f, 0.06f, 0.078f, 0.97f);
    static readonly Color GoldAccent = new Color(0.72f, 0.66f, 0.50f, 1f);
    static readonly Color TextColor  = new Color(0.88f, 0.87f, 0.84f);
    static readonly Color GrayText   = new Color(0.55f, 0.55f, 0.55f);
    static readonly Color TrackBg    = new Color(0.32f, 0.32f, 0.34f);
    static readonly Color TrackFill  = new Color(0.82f, 0.78f, 0.66f);
    static readonly Color ButtonFill = new Color(0.75f, 0.68f, 0.53f);
    static readonly Color ButtonInk  = new Color(0.12f, 0.11f, 0.09f);

    GameObject canvasObj;
    PlayerMovement player;
    Volume brightnessVolume;
    ColorAdjustments colorAdj;

    float brightness = 1f;    // 0.2 - 2.0
    float sensitivity = 1f;   // 0.2 - 3.0
    float masterVolume = 0.7f;

    void Awake()
    {
        player = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None).FirstOrDefault();

        var vgo = new GameObject("SettingsVolume");
        vgo.transform.SetParent(transform, false);
        brightnessVolume = vgo.AddComponent<Volume>();
        brightnessVolume.isGlobal = true;
        brightnessVolume.priority = 100f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        colorAdj = profile.Add<ColorAdjustments>(true);
        brightnessVolume.profile = profile;

        brightness  = PlayerPrefs.GetFloat("pm_brightness", 1f);
        sensitivity = PlayerPrefs.GetFloat("pm_sens", 1f);
        masterVolume = PlayerPrefs.GetFloat("pm_vol", 0.7f);

        ApplyBrightness();
        ApplySensitivity();
        ApplyVolume();

        BuildUI();
    }

    void OnDestroy()
    {
        if (IsOpen) { Time.timeScale = 1f; IsOpen = false; }
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (IsOpen) Close();
        else if (EscConsumedFrame != Time.frameCount && !OtherUIOpen()) Open();
    }

    bool OtherUIOpen()
    {
        if (ReadableItem.AnyOpen) return true;
        var pc = FindObjectsByType<PCInteraction>(FindObjectsSortMode.None).FirstOrDefault();
        if (pc != null && pc.IsUsingPC) return true;
        var rc = FindObjectsByType<ReceiptController>(FindObjectsSortMode.None).FirstOrDefault();
        if (rc != null && rc.IsReceiptOpen) return true;
        return false;
    }

    void Open()
    {
        IsOpen = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        canvasObj.SetActive(true);
    }

    public void Close()
    {
        IsOpen = false;
        canvasObj.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void ApplyBrightness()
    {
        if (colorAdj != null) colorAdj.postExposure.value = (brightness - 1f) * 2f;
    }

    void ApplySensitivity()
    {
        if (player != null) player.sensitivityScale = sensitivity;
    }

    void ApplyVolume()
    {
        AudioListener.volume = masterVolume;
    }

    // ---------- UI ----------

    // メニュー画像(1024x576)上の実測座標 → UI座標(1920x1080) 変換係数
    const float K = 1080f / 576f; // 1.875
    static Vector2 PX(float x, float y) => new Vector2((x - 512f) * K, (288f - y) * K);
    static Vector2 PS(float w, float h) => new Vector2(w * K, h * K);

    void BuildUI()
    {
        canvasObj = new GameObject("PauseMenuCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObj.AddComponent<GraphicRaycaster>();

        // メニュー画像を全画面に（パネル外クリックで閉じる）
        var bg = AddImg(canvasObj.transform, Color.white, Vector2.zero, new Vector2(1920f, 1080f));
        if (menuSprite != null)
            bg.sprite = menuSprite;
        else
            bg.color = DimColor; // 画像未設定時は従来の暗転にフォールバック
        var bgBtn = bg.gameObject.AddComponent<Button>();
        bgBtn.transition = Selectable.Transition.None;
        bgBtn.onClick.AddListener(Close);

        // パネル領域: クリックを飲み込んで背後の閉じるボタンに届かせない
        AddImg(canvasObj.transform, new Color(0f, 0f, 0f, 0f), PX(512f, 287f), PS(410f, 490f));

        // ---- 焼き込み文字はPNG側で消去済み。同じ位置にTMP文字を重ねる（拡大ボケ防止） ----
        // ノブの上に重ならないよう、スライダーより先に生成して描画順を下げる
        AddText(canvasObj.transform, "メニュー", 36f, TextColor,
            PX(407f, 95f), PS(135f, 30f), TextAlignmentOptions.MidlineLeft);

        float[] labelY = { 163f, 252f, 316f };
        string[] labels = { "明るさ", "マウス感度", "音量" };
        for (int i = 0; i < 3; i++)
            AddText(canvasObj.transform, labels[i], 28f, TextColor,
                PX(450f, labelY[i]), PS(220f, 30f), TextAlignmentOptions.MidlineLeft);

        AddText(canvasObj.transform, "下の文字がかすかに読める程度が目安です", 18f, GrayText,
            PX(475f, 210f), PS(270f, 20f), TextAlignmentOptions.Center);

        AddText(canvasObj.transform, "ゲームに戻る", 26f, ButtonInk,
            PX(511f, 394f), PS(122f, 22f), TextAlignmentOptions.Center);
        AddText(canvasObj.transform, "タイトルへ戻る", 26f, TextColor,
            PX(511f, 443.5f), PS(134f, 21f), TextAlignmentOptions.Center);
        AddText(canvasObj.transform, "ゲームを終了", 26f, TextColor,
            PX(511f, 492f), PS(116f, 22f), TextAlignmentOptions.Center);

        AddText(canvasObj.transform, "Esc で閉じる", 18f, GrayText,
            PX(511f, 561f), PS(92f, 18f), TextAlignmentOptions.Center);

        float[] trackY = { 206.25f, 37.5f, -91.9f };   // 画像内のスライダー行(y=178,268,337)

        AddSliderRow(canvasObj.transform, trackY[0], 0.2f, 2f, brightness, "F2",
            v => { brightness = v; ApplyBrightness(); PlayerPrefs.SetFloat("pm_brightness", v); });
        AddSliderRow(canvasObj.transform, trackY[1], 0.2f, 3f, sensitivity, "F2",
            v => { sensitivity = v; ApplySensitivity(); PlayerPrefs.SetFloat("pm_sens", v); });
        AddSliderRow(canvasObj.transform, trackY[2], 0f, 100f, masterVolume * 100f, "F0",
            v => { masterVolume = v / 100f; ApplyVolume(); PlayerPrefs.SetFloat("pm_vol", masterVolume); });

        AddInvisibleButton(canvasObj.transform, PX(512f, 394f), PS(337f, 36f), Close);
        AddInvisibleButton(canvasObj.transform, PX(512f, 443f), PS(337f, 38f), () => {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
        AddInvisibleButton(canvasObj.transform, PX(512f, 492f), PS(337f, 38f), () => {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });

        canvasObj.SetActive(false);
    }

    void AddInvisibleButton(Transform parent, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var img = AddImg(parent, new Color(1f, 1f, 1f, 0f), pos, size);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0f);
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.10f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.18f);
        colors.selectedColor = new Color(1f, 1f, 1f, 0f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        btn.onClick.AddListener(onClick);
    }

    void AddSliderRow(Transform parent, float trackUY, float min, float max, float initial,
        string format, System.Action<float> onChange)
    {
        float valueUY = trackUY + 20f * K; // 数値行はトラックの上20px
        var valText = AddText(parent, "", 26f, TextColor, new Vector2((640.5f - 512f) * K, valueUY), PS(82f, 26f),
            TextAlignmentOptions.MidlineRight);

        var track = AddImg(parent, TrackBg, new Vector2(0f, trackUY), PS(338f, 3f));
        var fill = AddImg(track.transform, TrackFill, Vector2.zero, PS(338f, 3f));
        var frt = (RectTransform)fill.transform;
        frt.anchorMin = new Vector2(0f, 0f);
        frt.pivot = new Vector2(0f, 0.5f);
        frt.anchoredPosition = Vector2.zero;
        frt.sizeDelta = Vector2.zero;

        var hit = AddImg(track.transform, new Color(0f, 0f, 0f, 0f), Vector2.zero, PS(360f, 34f));
        var knob = AddImg(track.transform, Color.white, Vector2.zero, new Vector2(16f, 16f));
        ((RectTransform)knob.transform).localRotation = Quaternion.Euler(0f, 0f, 45f); // ダイヤ型ノブ
        knob.raycastTarget = false;
        var slider = hit.gameObject.AddComponent<MenuSlider>();
        slider.track = (RectTransform)track.transform;
        slider.fill = frt;
        slider.knob = (RectTransform)knob.transform;
        slider.min = min;
        slider.max = max;
        slider.onChange = v =>
        {
            valText.text = v.ToString(format);
            onChange(v);
        };
        slider.Set(initial);
        valText.text = initial.ToString(format);
    }

    void AddButton(Transform parent, string label, float y, bool filled, UnityEngine.Events.UnityAction onClick)
    {
        var outer = AddImg(parent, filled ? ButtonFill : new Color(0.72f, 0.68f, 0.55f, 0.55f),
            new Vector2(0f, y), new Vector2(340f, 44f));
        var inner = AddImg(outer.transform, filled ? ButtonFill : PanelBg, Vector2.zero,
            new Vector2(filled ? 340f : 336f, filled ? 44f : 40f));

        var t = AddText(outer.transform, label, 17f, filled ? ButtonInk : TextColor,
            Vector2.zero, new Vector2(340f, 44f), TextAlignmentOptions.Center);

        var btn = outer.gameObject.AddComponent<Button>();
        btn.targetGraphic = inner;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = filled ? new Color(1.15f, 1.15f, 1.15f) : new Color(1.3f, 1.3f, 1.3f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        btn.onClick.AddListener(onClick);
    }

    Image AddImg(Transform parent, Color c, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("img", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = c;
        return img;
    }

    TextMeshProUGUI AddText(Transform parent, string text, float fs, Color c,
        Vector2 pos, Vector2 size, TextAlignmentOptions align)
    {
        var go = new GameObject("txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) t.font = fontAsset;
        var mat = t.fontMaterial;
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0f));
        mat.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0f));
        mat.SetColor("_GlowColor", new Color(0f, 0f, 0f, 0f));
        t.text = text;
        t.fontSize = fs;
        t.color = c;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

}

public class MenuSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public RectTransform track, fill, knob;
    public float min, max, value;
    public System.Action<float> onChange;

    public void Set(float v)
    {
        value = Mathf.Clamp(v, min, max);
        float t = Mathf.InverseLerp(min, max, value);
        fill.anchorMax = new Vector2(t, 1f);
        float w = track.rect.width;
        knob.anchoredPosition = new Vector2(Mathf.Lerp(-w / 2f, w / 2f, t), 0f);
    }

    public void OnPointerDown(PointerEventData e) => Drag(e);
    public void OnDrag(PointerEventData e) => Drag(e);

    void Drag(PointerEventData e)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                track, e.position, e.pressEventCamera, out var lp)) return;
        float t = Mathf.Clamp01(lp.x / track.rect.width + 0.5f);
        Set(Mathf.Lerp(min, max, t));
        onChange?.Invoke(value);
    }
}
