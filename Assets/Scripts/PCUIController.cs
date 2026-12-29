using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UEFontAsset = UnityEngine.TextCore.Text.FontAsset;

public class PCUIController : MonoBehaviour
{
    [System.Serializable]
    public class MailEntry
    {
        public string sender;
        public string subject;
        public string date;
        public string email;
        [TextArea(3, 12)]
        public string body;
        [Tooltip("返信の選択肢。空なら返信UIを出さない")]
        public string[] replyOptions;
    }

    [Header("メールデータ（メール一覧の上から順に対応）")]
    [SerializeField] private List<MailEntry> mails = new List<MailEntry>();

    [Header("フォント（NotoSansJP FontAsset優先、無ければttf）")]
    [SerializeField] private UEFontAsset fontAsset;
    [SerializeField] private Font fontFile;

    [Header("メモ帳の本文")]
    [SerializeField, TextArea(5, 20)] private string memoText;

    [Header("返信後の着信通知")]
    [SerializeField] private AudioClip mailNotifySe;
    [SerializeField] private float notifyDelaySeconds = 30f;

    [Header("壁紙グラデーション")]
    [SerializeField] private Color wallColorTop = new Color(0.14f, 0.20f, 0.38f);
    [SerializeField] private Color wallColorBottom = new Color(0.03f, 0.05f, 0.13f);

    private UIDocument doc;
    private Texture2D wallTex;
    private Texture2D glowTex;
    private Label deskTime;
    private Label deskDate;
    private Label taskbarClock;
    private string lastTime;
    private string lastDate;
    private VisualElement mailWindow;
    private VisualElement mailDetail;
    private VisualElement memoWindow;
    private VisualElement mailList;
    private Label detailSubject;
    private Label detailSender;
    private Label detailDate;
    private Label detailBody;
    private VisualElement replySection;
    private VisualElement replyList;
    private readonly Dictionary<int, int> repliedChoice = new Dictionary<int, int>();

    private bool memoOpened;   // メモを開くまでメールは押せない
    private bool mailReadOnce;
    private bool mailCommentShown; // メール初回オープン時の独り言表示済み
    private AudioSource notifySource;
    private bool notifyScheduled;
    private Button iconMailBtn;
    private Button dockMailBtn;

    private EventCallback<PointerUpEvent> onIconMail;
    private EventCallback<PointerUpEvent> onIconMemo;
    private EventCallback<PointerUpEvent> onMailClose;
    private EventCallback<PointerUpEvent> onDetailBack;
    private EventCallback<PointerUpEvent> onMemoClose;

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        if (doc == null) return;
        if (doc.rootVisualElement == null)
        {
            StartCoroutine(DeferredInit());
            return;
        }
        Init();
    }

    private System.Collections.IEnumerator DeferredInit()
    {
        yield return null;
        if (doc.rootVisualElement != null) Init();
    }

    private void Init()
    {

        var root = doc.rootVisualElement;
        mailWindow = root.Q<VisualElement>("MailWindow");
        SetupDesktop(root);
        mailDetail = root.Q<VisualElement>("MailDetail");
        memoWindow = root.Q<VisualElement>("MemoWindow");
        mailList = root.Q<VisualElement>("MailList");

        detailSubject = root.Q<Label>("DetailSubject");
        detailSender = root.Q<Label>("DetailSender");
        detailDate = root.Q<Label>("DetailDate");
        detailBody = root.Q<Label>("DetailBody");
        replySection = root.Q<VisualElement>("ReplySection");
        replyList = root.Q<VisualElement>("ReplyList");

        ApplyFont(root);
        PrewarmFontAtlas();

        iconMailBtn = root.Q<Button>("IconMailButton");
        dockMailBtn = root.Q<Button>("DockMailButton");

        onIconMail = evt =>
        {
            if (!memoOpened) return;
            SetVisible(mailWindow, true);
            if (!mailCommentShown)
            {
                mailCommentShown = true;
                MonologueUI.Show("久しぶりだな、旧同僚の樋口からメールが来てる", null, 0.97f, true);
            }
        };
        onIconMemo = evt =>
        {
            if (!memoOpened)
            {
                memoOpened = true;
                SetMailEnabled(true);
                if (TaskPanelUI.Instance != null)
                    TaskPanelUI.Instance.SetTask("PCのメールを確認する");
            }
            SetVisible(memoWindow, true);
        };
        onMailClose = evt =>
        {
            if (MonologueUI.IsShowing) return;
            SetVisible(mailDetail, false);
            SetVisible(mailWindow, false);
        };
        onDetailBack = evt => { if (!MonologueUI.IsShowing) HideDetail(); };
        onMemoClose = evt => SetVisible(memoWindow, false);

        // 初期状態は全ウィンドウ非表示（レイアウトは確定済みにしておく）
        SetVisible(mailWindow, false);
        SetVisible(mailDetail, false);
        SetVisible(memoWindow, false);

        // 横スクロールバーは出さない
        foreach (var sv in root.Query<ScrollView>().ToList())
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;

        // 装飾用・表示専用要素は当たり判定を抜く（ボタンに被さってクリックを吸うのを防ぐ）
        foreach (var el in root.Query<Label>().ToList())
            el.pickingMode = PickingMode.Ignore;
        foreach (var el in root.Query<VisualElement>(className: "search-box").ToList())
            el.pickingMode = PickingMode.Ignore;
        foreach (var el in root.Query<VisualElement>(className: "mail-emptycard").ToList())
            el.pickingMode = PickingMode.Ignore;
        foreach (var el in root.Query<VisualElement>(className: "detail-header-box").ToList())
            el.pickingMode = PickingMode.Ignore;
        foreach (var el in root.Query<VisualElement>(className: "detail-divider").ToList())
            el.pickingMode = PickingMode.Ignore;

        WireButton(root, "IconMailButton", onIconMail);
        WireButton(root, "IconMemoButton", onIconMemo);
        WireButton(root, "DockMailButton", onIconMail);
        WireButton(root, "DockMemoButton", onIconMemo);
        WireButton(root, "MailCloseButton", onMailClose);
        WireButton(root, "DetailBackButton", onDetailBack);
        WireButton(root, "MemoCloseButton", onMemoClose);

        SetMailEnabled(false); // メモ確認までメールはロック
        BuildMailList();
        UpdatePreview(0);

        var memoLabel = root.Q<Label>("MemoText");
        if (memoLabel != null) memoLabel.text = memoText;
    }

    private void SetupDesktop(VisualElement root)
    {
        var desk = root.Q<VisualElement>("DesktopRoot");
        if (desk == null) return;

        if (wallTex == null) wallTex = MakeGradient();
        desk.style.backgroundImage = new StyleBackground(wallTex);

        if (glowTex == null) glowTex = MakeGlow();
        foreach (var g in root.Query<VisualElement>(className: "wall-glow").ToList())
            g.style.backgroundImage = new StyleBackground(glowTex);

        deskTime = root.Q<Label>("DeskClockTime");
        deskDate = root.Q<Label>("DeskClockDate");
        taskbarClock = root.Q<Label>("TaskbarClock");

        SetGlyph(root, "MailGlyph", '✉', '＠', '@');
        SetGlyph(root, "MemoGlyph", '✎', '≡', '|');
        SetGlyph(root, "DockMailGlyph", '✉', '＠', '@');
        SetGlyph(root, "DockMemoGlyph", '✎', '≡', '|');
    }

    private void SetGlyph(VisualElement root, string name, params char[] candidates)
    {
        var label = root.Q<Label>(name);
        if (label == null) return;
        foreach (var c in candidates)
        {
            if (c < 128 || HasChar(c))
            {
                label.text = c.ToString();
                return;
            }
        }
    }

    private bool HasChar(char c)
    {
        if (fontAsset != null && fontAsset.HasCharacter(c)) return true;
        return fontFile != null && fontFile.GetCharacterInfo(c, out _);
    }

    private static readonly Color[] AvatarPalette =
    {
        new Color(0.30f, 0.50f, 0.90f),
        new Color(0.16f, 0.62f, 0.60f),
        new Color(0.90f, 0.55f, 0.20f),
        new Color(0.58f, 0.42f, 0.78f),
        new Color(0.30f, 0.66f, 0.40f),
        new Color(0.85f, 0.38f, 0.42f),
    };

    private static Color AvatarColor(string sender)
    {
        int h = 17;
        foreach (var c in sender) h = h * 31 + c;
        return AvatarPalette[(h & 0x7fffffff) % AvatarPalette.Length];
    }

    private static string Initial(string sender)
    {
        foreach (var c in sender)
            if (!char.IsWhiteSpace(c) && c != '【' && c != '[' && c != '(')
                return c.ToString();
        return "?";
    }

    private Texture2D MakeGradient()
    {
        const int h = 256;
        var tex = new Texture2D(4, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            float t = (float)y / (h - 1);
            t = t * t * (3f - 2f * t); // smoothstep
            var c = Color.Lerp(wallColorBottom, wallColorTop, t);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return tex;
    }

    private Texture2D MakeGlow()
    {
        const int s = 256;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float dx = (x - s / 2f) / (s / 2f);
            float dy = (y - s / 2f) / (s / 2f);
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * 0.5f));
        }
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return tex;
    }

    void Update()
    {
        if (deskTime == null) return;
        var now = DateTime.Now;
        string t = now.ToString("HH:mm");
        string d = now.ToString("M月d日 dddd");
        if (t != lastTime)
        {
            lastTime = t;
            deskTime.text = t;
            if (taskbarClock != null)
                taskbarClock.text = $"{now:HH:mm}\n{now:M/d}";
        }
        if (d != lastDate)
        {
            lastDate = d;
            if (deskDate != null) deskDate.text = d;
        }
    }

    private void ShowDetail()
    {
        SetVisible(mailDetail, true);
        mailDetail.AddToClassList("anim-swap");
        mailDetail.style.opacity = 0f;
        mailDetail.style.translate = new Translate(28f, 0f);
        mailDetail.schedule.Execute(() =>
        {
            mailDetail.style.opacity = 1f;
            mailDetail.style.translate = new Translate(0f, 0f);
        }).StartingIn(20);
    }

    private void HideDetail()
    {
        mailDetail.AddToClassList("anim-swap");
        mailDetail.style.opacity = 0f;
        mailDetail.style.translate = new Translate(28f, 0f);
        mailDetail.schedule.Execute(() => SetVisible(mailDetail, false)).StartingIn(150);
    }

    private void SetVisible(VisualElement el, bool visible)
    {
        if (el == null) return;
        el.style.visibility = visible ? Visibility.Visible : Visibility.Hidden;
        el.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
    }

    private void SetMailEnabled(bool enabled)
    {
        foreach (var b in new[] { iconMailBtn, dockMailBtn })
            if (b != null) b.style.opacity = enabled ? 1f : 0.35f;
    }

    private void WireButton(VisualElement root, string name, EventCallback<PointerUpEvent> cb)
    {
        var btn = root.Q<Button>(name);
        if (btn == null) return;
        btn.UnregisterCallback<PointerUpEvent>(cb);
        btn.RegisterCallback<PointerUpEvent>(cb);
    }

    private void ApplyFont(VisualElement root)
    {
        var def = MakeFontDef();
        if (!def.HasValue) return;
        foreach (var el in root.Query<Label>().ToList())
            el.style.unityFontDefinition = def.Value;
    }

    // 画面内で使う全文字をアトラスに事前登録（初回表示時のベイク停滞を防ぐ）
    public void PrewarmFontAtlas()
    {
        if (fontAsset == null) return;
        var chars = new HashSet<uint>();
        void Collect(string s)
        {
            if (s == null) return;
            foreach (var c in s) chars.Add(c);
        }
        Collect("受信トレイ検索件名差出人受信日時メモ帳取材仕事．ｔｘ×←→≡✉✎＠@");
        Collect("0123456789:月日曜火水木金土");
        Collect("返信›");
        foreach (var m in mails)
        {
            Collect(m.sender); Collect(m.subject); Collect(m.date);
            Collect(m.email); Collect(m.body);
            if (m.replyOptions != null)
                foreach (var r in m.replyOptions) Collect(r);
        }
        Collect(memoText);
        var arr = new uint[chars.Count];
        chars.CopyTo(arr);
        fontAsset.TryAddCharacters(arr);
    }

    private FontDefinition? MakeFontDef()
    {
        // アトラスが破損したFontAssetは使わない（計測時に例外になる）
        if (fontAsset != null && fontAsset.atlasTextures != null
            && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
            return new FontDefinition { fontAsset = fontAsset };
        if (fontFile != null)
            return new FontDefinition { font = fontFile };
        return null;
    }

    private void BuildMailList()
    {
        mailList.Clear();
        for (int i = 0; i < mails.Count; i++)
        {
            int index = i;
            var item = new Button();
            item.AddToClassList("mail-item");

            var avatar = new VisualElement();
            avatar.AddToClassList("mi-avatar");
            avatar.pickingMode = PickingMode.Ignore;
            avatar.style.backgroundColor = AvatarColor(mails[i].sender);
            var avatarText = new Label(Initial(mails[i].sender));
            avatarText.AddToClassList("mi-avatar-text");
            avatarText.pickingMode = PickingMode.Ignore;
            avatar.Add(avatarText);

            var col = new VisualElement();
            col.AddToClassList("mi-col");
            col.pickingMode = PickingMode.Ignore;
            var row = new VisualElement();
            row.AddToClassList("mi-row");
            var sender = new Label(mails[i].sender);
            sender.AddToClassList("mi-sender");
            var date = new Label(mails[i].date);
            date.AddToClassList("mi-date");
            row.Add(sender);
            row.Add(date);
            var subject = new Label(mails[i].subject);
            subject.AddToClassList("mi-subject");
            col.Add(row);
            col.Add(subject);

            var def = MakeFontDef();
            if (def.HasValue)
                foreach (var l in new[] { avatarText, sender, date, subject })
                    l.style.unityFontDefinition = def.Value;

            item.Add(avatar);
            item.Add(col);
            item.RegisterCallback<PointerUpEvent>(_ => OpenMail(index));
            mailList.Add(item);
        }
    }

    public void OpenMail(int index)
    {
        if (index < 0 || index >= mails.Count) return;
        if (MonologueUI.IsShowing) return; // 独り言表示中は操作不可
        var mail = mails[index];
        detailSubject.text = string.IsNullOrEmpty(mail.subject) ? "(件名なし)" : mail.subject;
        detailSender.text = "差出人: " + mail.sender
            + (string.IsNullOrEmpty(mail.email) ? "" : $" <{mail.email}>");
        detailDate.text = string.IsNullOrEmpty(mail.date) ? "" : $"受信日時: {mail.date}";
        detailBody.text = mail.body;
        bool hasReplies = mail.replyOptions != null && mail.replyOptions.Length > 0;
        SetVisible(replySection, false); // 返信欄は独り言を読んでから出す
        ShowDetail();
        if (!mailReadOnce && hasReplies)
        {
            mailReadOnce = true;
            if (TaskPanelUI.Instance != null)
                TaskPanelUI.Instance.SetTask("樋口に返信する", "変なバイトを引き受けるかどうか");
            MonologueUI.Show("……いわゆる除霊の現場、か。まあ、返信だけはしておこう",
                () => BuildReplies(index), 0.97f, true);
        }
        else
        {
            BuildReplies(index);
        }
        var scroll = mailDetail.Q<ScrollView>("DetailScroll");
        if (scroll != null) scroll.scrollOffset = Vector2.zero;
    }

    // 返信選択肢の構築（replyOptions が無いメールではセクションごと非表示）
    private void BuildReplies(int mailIndex)
    {
        if (replySection == null || replyList == null) return;
        replyList.Clear();
        var mail = mails[mailIndex];
        bool hasReplies = mail.replyOptions != null && mail.replyOptions.Length > 0;
        SetVisible(replySection, hasReplies);
        if (!hasReplies) return;

        int chosen = repliedChoice.TryGetValue(mailIndex, out int c) ? c : -1;
        if (chosen >= 0) { SetVisible(replySection, false); return; } // 送信済みなら非表示
        var def = MakeFontDef();
        for (int i = 0; i < mail.replyOptions.Length; i++)
        {
            int ri = i;
            var btn = new Button();
            btn.AddToClassList("reply-btn");
            var lbl = new Label(mail.replyOptions[i]);
            lbl.AddToClassList("reply-text");
            lbl.pickingMode = PickingMode.Ignore;
            var arrow = new Label("›");
            arrow.AddToClassList("reply-arrow");
            arrow.pickingMode = PickingMode.Ignore;
            btn.Add(lbl);
            btn.Add(arrow);
            if (def.HasValue)
            {
                lbl.style.unityFontDefinition = def.Value;
                arrow.style.unityFontDefinition = def.Value;
            }
            btn.RegisterCallback<PointerUpEvent>(_ => ChooseReply(mailIndex, ri));
            replyList.Add(btn);
        }
    }

    private void ChooseReply(int mailIndex, int replyIndex)
    {
        repliedChoice[mailIndex] = replyIndex;
        SetVisible(replySection, false); // 送信したら選択肢は消す
        if (TaskPanelUI.Instance != null)
            TaskPanelUI.Instance.SetTask("先生(？)からの返信を待つ");
        // 一定時間後に返信メール着信（PCを閉じていても通知・コメントは出る。
        // このオブジェクトはPC閉鎖で非アクティブ化されるため、常駐のMonologueUI上でタイマーを回す）
        if (!notifyScheduled)
        {
            notifyScheduled = true;
            MonologueUI.RunAfter(notifyDelaySeconds, OnMailArrived);
        }
    }

    private void OnMailArrived()
    {
        if (notifySource == null)
        {
            notifySource = gameObject.AddComponent<AudioSource>();
            notifySource.playOnAwake = false;
            notifySource.spatialBlend = 0f;
        }
        if (mailNotifySe != null) notifySource.PlayOneShot(mailNotifySe);
        MonologueUI.Show("メールが届いたか……？", null, 0.9f, true);
        if (TaskPanelUI.Instance != null)
            TaskPanelUI.Instance.SetTask("先生(？)からのメールを確認する");

        // 先生(？)からの返信メールを一覧の先頭に追加
        mails.Insert(0, new MailEntry
        {
            sender = "九十九堂事務所",
            subject = "本日の集合について",
            date = "今日 02:42:11",
            email = "info@tsukumo***.jp",
            body = "樋口 様のご紹介でご連絡いたします。\n本日19時までに、下記住所の事務所へお越しください。\n\n住所：××市××町1-2-3\n（最寄り駅から徒歩8分。看板は出ておりません）\n\n持ち物は、懐中電灯と、動きやすい服装のみで結構です。\n作業内容は到着後にご説明します。\n\nなお、現場で見聞きしたことは、外部に漏らさないようお願いいたします。\n日当と交通費は、作業終了後にお渡しします。\n\n――九十九堂（つくもどう）事務所"
        });
        PrewarmFontAtlas(); // 新メールの文字をアトラスへ登録
        BuildMailList();
        UpdatePreview(0);
    }

    private void UpdatePreview(int index)
    {
        var root = doc.rootVisualElement;
        var header = root.Q<Label>("PreviewHeader");
        var subject = root.Q<Label>("PreviewSubject");
        var body = root.Q<Label>("PreviewBody");
        var avatar = root.Q<VisualElement>("PreviewAvatar");
        var avatarText = root.Q<Label>("PreviewAvatarText");
        if (header == null || body == null || index >= mails.Count) return;
        var mail = mails[index];
        header.text = $"{mail.sender}  {mail.date}";
        if (subject != null) subject.text = mail.subject;
        if (avatar != null) avatar.style.backgroundColor = AvatarColor(mail.sender);
        if (avatarText != null) avatarText.text = Initial(mail.sender);
        string b = mail.body.Replace("\r", "").Replace("\n", " ");
        if (b.Length > 90) b = b.Substring(0, 90) + "…";
        body.text = b;
    }
}
