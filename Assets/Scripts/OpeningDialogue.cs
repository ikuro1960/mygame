using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem; // 新しいInput Systemを使用

public class OpeningDialogue : MonoBehaviour
{
    [Header("UI要素")]
    [SerializeField] private GameObject openingPanel;
    [SerializeField] private TextMeshProUGUI dialogueText;

    [Header("プレイヤーオブジェクト（Hierarchyから直接入れる）")]
    [SerializeField] private GameObject playerObject;

    [Header("セリフリスト")]
    [TextArea(2, 5)]
    [SerializeField] private string[] dialogueLines = new string[]
    {
        "――時計は深夜2時を回っていた。",
        "締め切り間近の原稿。フリーライターになってから、こんな夜更かしばかりだ。",
        "最近、街で囁かれている「とある集団」の噂……記事のネタにはなりそうだが。",
        "……腹が減ったな。少し頭を冷やすついでに、近所で夜食でも買ってくるか。"
    };

    [Header("文字送りSE")]
    [SerializeField] private AudioClip advanceSe;

    private int currentIndex = 0;
    private MonoBehaviour[] playerScripts;
    private AudioSource seSource;
    private Coroutine typeRoutine;
    private string currentLine = "";
    private CanvasGroup nextMark; // 次へ進めることを示す⌄マーク

    void Awake()
    {
        seSource = gameObject.AddComponent<AudioSource>();
        seSource.playOnAwake = false;
        seSource.spatialBlend = 0f;

        if (playerObject != null)
        {
            playerScripts = playerObject.GetComponentsInChildren<MonoBehaviour>();
        }
    }

    void Start()
    {
        SetPlayerControl(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        BuildNextMark();

        if (dialogueLines.Length > 0 && dialogueText != null)
        {
            ShowLine();
        }
    }

    // 「次へ」マーク: テキスト領域の右下に⌄（フォント非依存の矩形2本）
    private void BuildNextMark()
    {
        if (dialogueText == null) return;
        var go = new GameObject("NextMark", typeof(RectTransform), typeof(CanvasGroup));
        var rt = (RectTransform)go.transform;
        rt.SetParent(dialogueText.transform, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-4f, 2f);
        rt.sizeDelta = new Vector2(26f, 14f);
        nextMark = go.GetComponent<CanvasGroup>();
        nextMark.alpha = 0f;
        nextMark.gameObject.SetActive(false);

        foreach (float rot in new[] { -45f, 45f })
        {
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var brt = (RectTransform)bar.transform;
            brt.SetParent(rt, false);
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(rot < 0f ? -4f : 4f, 0f);
            brt.sizeDelta = new Vector2(13f, 2.5f);
            brt.localRotation = Quaternion.Euler(0f, 0f, rot);
            var img = bar.GetComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.9f, 0.9f, 0.88f, 0.9f);
            img.raycastTarget = false;
        }
    }

    void Update()
    {
        bool isClicked = false;

        // 新しいInput Systemでのマウス左クリック・キー入力判定
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            isClicked = true;
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame ||
                Keyboard.current.enterKey.wasPressedThisFrame ||
                Keyboard.current.eKey.wasPressedThisFrame)
            {
                isClicked = true;
            }
        }

        // 次へマークを点滅
        if (nextMark != null && nextMark.gameObject.activeSelf)
            nextMark.alpha = 0.3f + 0.7f * Mathf.Abs(Mathf.Sin(Time.time * 3.5f));

        if (isClicked)
        {
            AdvanceDialogue();
        }
    }

    private void SetNextMark(bool on)
    {
        if (nextMark == null) return;
        nextMark.gameObject.SetActive(on);
        nextMark.alpha = on ? 1f : 0f;
    }

    private void AdvanceDialogue()
    {
        // タイプ中に押されたら即全文表示（SEも止める）
        if (typeRoutine != null)
        {
            StopCoroutine(typeRoutine);
            typeRoutine = null;
            if (seSource != null) seSource.Stop();
            if (dialogueText != null) dialogueText.maxVisibleCharacters = 99999;
            SetNextMark(true);
            return;
        }

        currentIndex++;

        if (currentIndex < dialogueLines.Length)
        {
            ShowLine();
        }
        else
        {
            EndDialogue();
        }
    }

    private void ShowLine()
    {
        SetNextMark(false);
        currentLine = dialogueLines[currentIndex];
        if (seSource != null && advanceSe != null)
        {
            seSource.Stop(); // 前の音声を止めてから鳴らす
            seSource.PlayOneShot(advanceSe);
            typeRoutine = StartCoroutine(TypeLine(currentLine, advanceSe.length));
        }
        else
        {
            dialogueText.text = currentLine;
            dialogueText.maxVisibleCharacters = 99999;
            SetNextMark(true);
        }
    }

    // SEが鳴り終わるまでに1文字ずつ表示（タイプライター演出）
    private System.Collections.IEnumerator TypeLine(string line, float duration)
    {
        dialogueText.text = line;
        dialogueText.maxVisibleCharacters = 0;
        int total = line.Length;
        float dur = Mathf.Max(0.05f, duration);
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            dialogueText.maxVisibleCharacters = Mathf.Clamp((int)(t / dur * total), 0, total);
            yield return null;
        }
        dialogueText.maxVisibleCharacters = 99999;
        typeRoutine = null;
        SetNextMark(true);
    }

    private void EndDialogue()
    {
        if (seSource != null) seSource.Stop(); // 明転時に音声停止
        if (openingPanel != null) openingPanel.SetActive(false);

        // オープニング終了＝調査タスクの発生
        if (TaskPanelUI.Instance != null)
        {
            TaskPanelUI.Instance.SetTask("PCでメモを確認する");
        }

        SetPlayerControl(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        this.enabled = false;
    }

    private void SetPlayerControl(bool isEnabled)
    {
        if (playerScripts == null) return;

        foreach (var script in playerScripts)
        {
            if (script != this)
            {
                script.enabled = isEnabled;
            }
        }
    }
}