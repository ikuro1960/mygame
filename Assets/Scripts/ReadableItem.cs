using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// 雑誌・メモなど「読む」アクションができるオブジェクト
// Eキーで白地の記事パネルを開閉する（UIはランタイム生成）
public class ReadableItem : MonoBehaviour, IInteractable
{
    [Header("フォント（日本語SDF）")]
    [SerializeField] private TMP_FontAsset fontAsset;

    [Header("記事内容")]
    [SerializeField] private string masthead = "週刊真相";
    [SerializeField] private string issueInfo = "20XX年8月3日号　通巻第482号";
    [SerializeField] private string headline = "深夜の田んぼに円形のあと　目撃される青白い光";
    [SerializeField] private string subhead = "萱野地区でこの夏４件目　残された「空白の記録」";
    [SerializeField, TextArea(10, 30)] private string column1 =
        "――萱野（かやの）地区の田んぼで、七月以降、まんまるいへこみが四つも見つかった。大きいものは十一メートル。いねは折れず、まん中の土だけが少し焼けていた。\n" +
        "　けいさつはけものかイタズラとみているが、足あとも車のあともない。見つけた人は言う。「夜中の二時すぎ、外が青白く光った。次の朝、あのあとがあった」と。\n" +
        "　三十年以上前の地方紙にも、同じ場所に「神の円」という小さな記事が残る。夜に山から下りてくる「山帰り」の言い伝えもある。";
    [SerializeField, TextArea(6, 30)] private string column2 =
        "　専門家は「風のせいとも言えるが、同じ場所にばかり出るのはおかしい」と話す。\n" +
        "　そして――この記事を書き上げた次の朝、記者の家の庭にも、まったく同じまるいあとが出ていた。";
    [SerializeField] private string photoCaption = "▲ 八月二日の夜明け前、萱野地区の田んぼに出たあと（住民提供）";
    [SerializeField] private string footer = "取材・文＝本誌記者";

    public string ActionLabel => isOpen ? "閉じる" : "読む";
    public bool IsOpen => isOpen;
    public static bool AnyOpen { get; private set; }

    private bool isOpen;
    private GameObject canvasObj;
    private MonoBehaviour[] playerScripts;

    public void Interact()
    {
        if (isOpen) Close();
        else Open();
    }

    void Update()
    {
        if (isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
            PauseMenu.EscConsumedFrame = Time.frameCount; // 同じEscでポーズメニューを開かせない
        }
    }

    void Open()
    {
        if (canvasObj == null) BuildUI();
        canvasObj.SetActive(true);
        isOpen = true;
        AnyOpen = true;
        SetPlayerControl(false);
    }

    void Close()
    {
        if (canvasObj != null) canvasObj.SetActive(false);
        isOpen = false;
        AnyOpen = false;
        SetPlayerControl(true);
    }

    void OnDisable()
    {
        if (isOpen) Close();
    }

    private void SetPlayerControl(bool isEnabled)
    {
        if (playerScripts == null)
        {
            var pm = FindFirstObjectByType<PlayerMovement>();
            if (pm != null) playerScripts = pm.GetComponentsInChildren<MonoBehaviour>();
        }
        if (playerScripts == null) return;
        foreach (var s in playerScripts)
        {
            if (s != this && !(s is PlayerInteraction)) s.enabled = isEnabled;
        }
    }

    // ============ UI生成（新聞の切り抜き風・白地メモ） ============

    static readonly Color PaperColor = new Color(0.957f, 0.945f, 0.894f);
    static readonly Color InkColor = new Color(0.10f, 0.10f, 0.10f);
    static readonly Color GrayInk = new Color(0.30f, 0.30f, 0.30f);

    void BuildUI()
    {
        canvasObj = new GameObject("ReadableCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var paper = canvasObj.transform;

        // 影（紙の右下にずらして置く）
        AddImg(paper, new Color(0f, 0f, 0f, 0.35f), new Vector2(13f, -15f), new Vector2(1104f, 764f));
        // 白地の紙
        AddImg(paper, PaperColor, Vector2.zero, new Vector2(1100f, 760f));

        // マストヘッド（紙名）＋発行情報
        AddText(paper, masthead, 42f, InkColor, new Vector2(-190f, 330f), new Vector2(560f, 60f),
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        AddText(paper, issueInfo, 16f, GrayInk, new Vector2(250f, 334f), new Vector2(520f, 30f),
            TextAlignmentOptions.MidlineRight);

        // 新聞風の二段罫線
        AddImg(paper, InkColor, new Vector2(0f, 292f), new Vector2(1010f, 4f));
        AddImg(paper, new Color(0.1f, 0.1f, 0.1f, 0.8f), new Vector2(0f, 285f), new Vector2(1010f, 2f));

        // 見出し・副見出し
        AddText(paper, headline, 36f, InkColor, new Vector2(-25f, 227f), new Vector2(990f, 56f),
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        AddText(paper, subhead, 16f, GrayInk, new Vector2(-55f, 178f), new Vector2(850f, 30f),
            TextAlignmentOptions.MidlineLeft);

        // 本文1段目（左・縦長）
        AddText(paper, column1, 19f, new Color(0.17f, 0.17f, 0.17f),
            new Vector2(-258f, -95f), new Vector2(500f, 470f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 14f);

        // 写真枠＋円形痕の写真＋キャプション（右）
        AddImg(paper, new Color(0.17f, 0.17f, 0.17f), new Vector2(258f, 45f), new Vector2(500f, 210f));
        var photo = AddImg(paper, Color.white, new Vector2(258f, 45f), new Vector2(480f, 190f));
        var ptex = MakePhotoTexture();
        photo.sprite = Sprite.Create(ptex, new Rect(0, 0, ptex.width, ptex.height), new Vector2(0.5f, 0.5f), 100f);
        AddText(paper, photoCaption, 13f, GrayInk, new Vector2(258f, -76f), new Vector2(500f, 22f),
            TextAlignmentOptions.TopLeft);

        // 本文2段目（右・写真の下）
        AddText(paper, column2, 19f, new Color(0.17f, 0.17f, 0.17f),
            new Vector2(258f, -200f), new Vector2(500f, 220f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 14f);

        // フッター＋操作ヒント
        AddText(paper, footer, 14f, GrayInk, new Vector2(258f, -345f), new Vector2(500f, 20f),
            TextAlignmentOptions.MidlineRight);
        AddText(paper, "E / ESC で閉じる", 13f, new Color(0.3f, 0.3f, 0.3f, 0.55f),
            new Vector2(-350f, -358f), new Vector2(280f, 16f), TextAlignmentOptions.MidlineLeft);

        canvasObj.SetActive(false);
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
        Vector2 pos, Vector2 size, TextAlignmentOptions align,
        FontStyles style = FontStyles.Normal, float lineSpacing = 0f)
    {
        var go = new GameObject("txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) t.font = fontAsset;
        // 共有マテリアルのUnderlay/Outline/Glowが文字背景に四角を描くため、インスタンス化して無効化
        var mat = t.fontMaterial;
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0f));
        mat.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0f));
        mat.SetColor("_GlowColor", new Color(0f, 0f, 0f, 0f));
        t.text = text;
        t.fontSize = fs;
        t.color = c;
        t.alignment = align;
        t.fontStyle = style;
        t.lineSpacing = lineSpacing;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        return t;
    }

    // 写真枠用：夜の水田を真上から撮った円形痕（踏み倒された明るい輪＋焦げた中心）
    Texture2D MakePhotoTexture()
    {
        const int w = 224, h = 140;
        var px = new Color32[w * h];
        const float cx = w / 2f, cy = h / 2f;
        const float rIn = 40f, rOut = 55f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float n = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
            float n2 = Mathf.PerlinNoise(x * 0.35f + 50f, y * 0.35f + 50f);

            // 夜の水田（暗い緑がかった泥色・ノイズ入り）
            Color c = new Color(0.09f + n * 0.05f, 0.12f + n * 0.06f, 0.07f + n * 0.03f);

            if (r < rOut)
            {
                float t = r / rIn; // 内側の正規化半径
                Color inner = new Color(0.30f + n * 0.10f, 0.28f + n * 0.08f, 0.16f);  // 踏み倒された稲
                Color scorch = new Color(0.05f, 0.045f, 0.04f);                        // 焦げた中心
                Color disc = Color.Lerp(scorch, inner, Mathf.SmoothStep(0f, 1f, t * 0.9f + n2 * 0.15f));
                if (r < rIn)
                {
                    c = disc;
                }
                else
                {
                    // 輪の帯：均一な明るさだが外縁に向かって溶けていく
                    float band = Mathf.InverseLerp(rOut, rIn, r);
                    Color ringCol = new Color(0.62f + n * 0.10f, 0.57f + n * 0.10f, 0.38f + n * 0.06f);
                    c = Color.Lerp(c, ringCol, Mathf.Clamp01(band * 1.6f));
                }
            }
            // 外縁のヴィネットで写真らしい締まり
            float vx = Mathf.Abs(x - cx) / cx, vy = Mathf.Abs(y - cy) / cy;
            float vig = 1f - 0.35f * Mathf.Max(vx * vx, vy * vy);
            px[y * w + x] = new Color32(
                (byte)(c.r * vig * 255f), (byte)(c.g * vig * 255f), (byte)(c.b * vig * 255f), 255);
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return tex;
    }
}
