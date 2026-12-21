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
    [SerializeField] private string headline = "深夜の圃場に円形痕　目撃される青白い光";
    [SerializeField] private string subhead = "萱野地区で今夏４例目　残される「空白の記録」";
    [SerializeField, TextArea(10, 30)] private string column1 =
        "――県北部の農村、萱野（かやの）地区で七月以降、水田に不自然な円形のへこみが相次いで見つかっている。最大で直径十一メートル。稲は折れず、均等に寝かしつけられたように倒れ、中心の土だけがかすかに焼けた跡を残す。\n" +
        "　地元消防と県警は「獣害ないし悪質ないたずら」との見方を示すが、周辺に足跡や車輪痕は確認されていない。初めて通報した農家の男性（７１）は「夜中の二時すぎ、犬が一斉に吠えてな。窓の外が青白く光っていた。翌朝、あの跡があった」と語る。\n" +
        "　記録を遡ると、昭和三十年代の地方紙にも同地区で「盆の麦畑に神の円」とする短報が残る。当時の役場文書には「観測機器なし、原因不明、被害届なし」の一文のみ。以来、公式な記録は空白のままだ。";
    [SerializeField, TextArea(6, 30)] private string column2 =
        "　気象の専門家は「下降気流や渦で原理的には説明できる。だが同一地点への集中は異例」と慎重な見方を示す。地区の古老の間には、夜に山から人里へ下りてくる「山帰り」の言い伝えが今も残る。\n" +
        "　取材中の深夜、記者も圃場脇で待機した。午前三時、虫の音が一瞬にして止み、足元から低い振動が這い上がるのを感じた。空には星がひとつ、東へゆっくり流れていた。少なくとも、記者にはそう見えた。";
    [SerializeField] private string photoCaption = "▲ 八月二日未明、萱野地区の水田に出現した痕跡（住民提供）";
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
        AddImg(paper, new Color(0f, 0f, 0f, 0.35f), new Vector2(9f, -11f), new Vector2(782f, 542f));
        // 白地の紙
        AddImg(paper, PaperColor, Vector2.zero, new Vector2(780f, 540f));

        // マストヘッド（紙名）＋発行情報
        AddText(paper, masthead, 30f, InkColor, new Vector2(-158f, 236f), new Vector2(400f, 46f),
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        AddText(paper, issueInfo, 12f, GrayInk, new Vector2(180f, 242f), new Vector2(370f, 24f),
            TextAlignmentOptions.MidlineRight);

        // 新聞風の二段罫線
        AddImg(paper, InkColor, new Vector2(0f, 208f), new Vector2(720f, 3f));
        AddImg(paper, new Color(0.1f, 0.1f, 0.1f, 0.8f), new Vector2(0f, 203f), new Vector2(720f, 1f));

        // 見出し・副見出し
        AddText(paper, headline, 26f, InkColor, new Vector2(-20f, 164f), new Vector2(700f, 40f),
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        AddText(paper, subhead, 12f, GrayInk, new Vector2(-40f, 129f), new Vector2(600f, 22f),
            TextAlignmentOptions.MidlineLeft);

        // 本文1段目（左・縦長）
        AddText(paper, column1, 13f, new Color(0.17f, 0.17f, 0.17f),
            new Vector2(-195f, -45f), new Vector2(340f, 365f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 14f);

        // 写真枠＋円形痕のイメージ＋キャプション（右）
        AddImg(paper, new Color(0.17f, 0.17f, 0.17f), new Vector2(195f, 35f), new Vector2(340f, 180f));
        var ring = AddImg(paper, new Color(1f, 1f, 1f, 0.25f), new Vector2(195f, 40f), new Vector2(120f, 120f));
        ring.sprite = Sprite.Create(MakeRingTexture(), new Rect(0, 0, 96, 96), new Vector2(0.5f, 0.5f), 96);
        AddText(paper, photoCaption, 10f, GrayInk, new Vector2(195f, -62f), new Vector2(340f, 28f),
            TextAlignmentOptions.TopLeft);

        // 本文2段目（右・写真の下）
        AddText(paper, column2, 13f, new Color(0.17f, 0.17f, 0.17f),
            new Vector2(195f, -150f), new Vector2(340f, 150f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 14f);

        // フッター＋操作ヒント
        AddText(paper, footer, 10f, GrayInk, new Vector2(195f, -243f), new Vector2(340f, 18f),
            TextAlignmentOptions.MidlineRight);
        AddText(paper, "E / ESC で閉じる", 10f, new Color(0.3f, 0.3f, 0.3f, 0.55f),
            new Vector2(-240f, -254f), new Vector2(200f, 16f), TextAlignmentOptions.MidlineLeft);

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

    // 写真枠内の円形痕イメージ用リング
    Texture2D MakeRingTexture()
    {
        const int s = 96;
        var px = new Color32[s * s];
        const float half = s / 2f;
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float r = Mathf.Sqrt((x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half));
            float a = Mathf.Clamp01(2f - Mathf.Abs(r - 34f)) * 0.9f;      // 外輪
            a = Mathf.Max(a, Mathf.Clamp01(1.5f - Mathf.Abs(r - 20f)) * 0.5f); // 内輪
            a = Mathf.Max(a, Mathf.Clamp01(1.5f - r) * 0.7f);              // 中心点
            px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
        }
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return tex;
    }
}
