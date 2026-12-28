using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    [Header("設定")]
    [SerializeField] private float interactDistance = 2.5f; // 調べられる距離（メートル）
    [SerializeField] private float aimRadius = 0.08f;        // 照準判定の太さ（薄いものも狙いやすく）
    [SerializeField] private LayerMask interactLayer = ~0;   // 対象レイヤー（デフォルトは全て）
    [SerializeField] private Camera playerCamera;            // プレイヤーのカメラ

    [Header("アクション印（照準が合った時に出るマーカー）")]
    [SerializeField] private float markerSize = 0.05f;       // 印の大きさ（距離1mあたり）
    [SerializeField] private Color markerColor = Color.white;
    [SerializeField] private TMP_FontAsset labelFontAsset;   // 行動ラベル用フォント（日本語SDF）

    private IInteractable currentInteractable = null;
    private Transform marker;
    private Transform keycap;
    private SpriteRenderer keycapSprite;
    private Transform label;
    private TextMeshPro markerLabel;
    private float labelWidth;
    private Transform markerTarget;
    private Renderer[] markerRenderers;

    void Start()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
        CreateMarker();
    }

    void Update()
    {
        // 画面中央から前方にレイ（視線）を飛ばす
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        Transform aimedTarget = null;
        string labelText = null;

        // まず中央の細いレイで判定（遮蔽関係を正しく保つ）
        currentInteractable = null;
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, interactDistance, interactLayer))
        {
            currentInteractable = hit.collider.GetComponentInParent<IInteractable>();
        }
        // レイが対象を捉えられなかった時だけ、太めの球で「狙いのズレ」を救済する
        // （雑誌のような小さい物・机の上の薄い物向け。手前の障害物から6cm以上奥は拾わない）
        if (currentInteractable == null)
        {
            var hits = Physics.SphereCastAll(ray, aimRadius, interactDistance, interactLayer);
            if (hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                float blockDist = hits[0].distance;
                foreach (var h in hits)
                {
                    if (h.distance - blockDist > 0.06f) break;
                    var it = h.collider.GetComponentInParent<IInteractable>();
                    if (it != null)
                    {
                        currentInteractable = it;
                        break;
                    }
                }
            }
        }
        if (currentInteractable != null)
        {
            aimedTarget = ((Component)currentInteractable).transform;
            labelText = currentInteractable.ActionLabel;
        }

        UpdateMarker(aimedTarget, labelText);

        // Eキーが押された時の処理
        if (!PauseMenu.IsOpen && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            currentInteractable?.Interact();
        }
    }

    // オブジェクト上に浮かぶ「キーキャップ＋行動名」マーカー（ランタイム生成）
    void CreateMarker()
    {
        var go = new GameObject("InteractMarker");
        marker = go.transform;

        var keyObj = new GameObject("Keycap");
        keycap = keyObj.transform;
        keycap.SetParent(marker, false);
        keycap.localScale = Vector3.one * 0.55f;
        keycapSprite = keyObj.AddComponent<SpriteRenderer>();
        var tex = MakeKeycapTexture();
        keycapSprite.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        keycapSprite.color = markerColor;

        var labelObj = new GameObject("Label");
        markerLabel = labelObj.AddComponent<TextMeshPro>();
        label = markerLabel.transform; // TextMeshPro追加でTransform→RectTransformに置き換わるため後で取得
        label.SetParent(marker, false);
        markerLabel.font = labelFontAsset;
        markerLabel.fontSize = 1f;
        markerLabel.alignment = TextAlignmentOptions.MidlineLeft;
        markerLabel.color = markerColor;
        markerLabel.enableWordWrapping = false;
        markerLabel.overflowMode = TextOverflowModes.Overflow;
        var rt = markerLabel.rectTransform;
        rt.sizeDelta = new Vector2(10f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);

        go.SetActive(false);
    }

    void UpdateMarker(Transform target, string labelText)
    {
        if (marker == null) return;
        if (target == null || Cursor.lockState != CursorLockMode.Locked)
        {
            if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
            return;
        }
        if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);

        bool hasLabel = !string.IsNullOrEmpty(labelText) && markerLabel.font != null;
        label.gameObject.SetActive(hasLabel);
        if (hasLabel && markerLabel.text != labelText)
        {
            markerLabel.text = labelText;
            // 実測サイズから正規化してキーキャップと釣り合う大きさにする
            var pref = markerLabel.GetPreferredValues(labelText);
            float h = Mathf.Max(pref.y, 0.001f);
            float s = 0.5f / h;
            label.localScale = Vector3.one * s;
            labelWidth = pref.x * s;
        }

        // キーキャップ＋ラベルを中央揃えで横並びに
        const float keyW = 0.55f, gap = 0.15f;
        float total = keyW + (hasLabel ? gap + labelWidth : 0f);
        keycap.localPosition = new Vector3(-total / 2f + keyW / 2f, 0f, 0f);
        if (hasLabel)
        {
            label.localPosition = new Vector3(-total / 2f + keyW + gap, 0f, 0f);
        }

        // 対象オブジェクト全体（棚や取っ手を含む）の合成boundsのカメラ側表面に固定配置
        if (target != markerTarget)
        {
            markerTarget = target;
            markerRenderers = target.GetComponentsInChildren<Renderer>();
        }
        Bounds b;
        if (markerRenderers != null && markerRenderers.Length > 0)
        {
            b = markerRenderers[0].bounds;
            foreach (var r in markerRenderers) b.Encapsulate(r.bounds);
        }
        else
        {
            b = new Bounds(target.position, Vector3.zero);
        }
        Vector3 anchor = b.center;
        var door = target.GetComponent<LoftDoor>();
        if (door != null) anchor += door.markerOffset;
        Vector3 toCam = playerCamera.transform.position - anchor;
        Vector3 dir = toCam.normalized;
        float ext = b.extents.x * Mathf.Abs(dir.x) + b.extents.y * Mathf.Abs(dir.y) + b.extents.z * Mathf.Abs(dir.z);
        marker.position = anchor + dir * (ext + 0.04f);
        marker.rotation = Quaternion.LookRotation(marker.position - playerCamera.transform.position);
        marker.localScale = Vector3.one * markerSize * toCam.magnitude;
    }

    // 「E」キーキャップ風アイコンのテクスチャを生成（アンチエイリアス付き）
    Texture2D MakeKeycapTexture()
    {
        const int s = 64;
        var px = new Color32[s * s];
        const float half = s / 2f, halfBox = 26f, radius = 9f;

        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float xf = x + 0.5f, yf = y + 0.5f;

            // 角丸矩形までの距離（負=内側）
            float dx = Mathf.Abs(xf - half) - (halfBox - radius);
            float dy = Mathf.Abs(yf - half) - (halfBox - radius);
            float d = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                    + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;

            float fill = Mathf.Clamp01(-d - 1.5f) * 0.42f;                  // 半透明の暗い下地
            float white = Mathf.Clamp01(1.6f - Mathf.Abs(d)) * 0.8f;        // 白い枠線
            white = Mathf.Max(white, Mathf.Clamp01(1.4f - DistE(xf, yf)) * 0.95f); // 「E」

            float a = white + fill * (1f - white);
            float t = a <= 0f ? 0f : white / a;
            px[y * s + x] = new Color32(
                (byte)Mathf.Lerp(14f, 255f, t),
                (byte)Mathf.Lerp(14f, 255f, t),
                (byte)Mathf.Lerp(18f, 255f, t),
                (byte)(a * 255f));
        }

        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return tex;
    }

    // 「E」の字形を4本の矩形の合成として表現（64px基準・左下原点）
    static float DistE(float x, float y)
    {
        float d = RectDist(x, y, 21f, 14f, 27f, 50f); // 縦棒
        d = Mathf.Min(d, RectDist(x, y, 21f, 44f, 46f, 50f)); // 上横棒
        d = Mathf.Min(d, RectDist(x, y, 21f, 29f, 42f, 35f)); // 中横棒
        d = Mathf.Min(d, RectDist(x, y, 21f, 14f, 46f, 20f)); // 下横棒
        return d;
    }

    static float RectDist(float x, float y, float x0, float y0, float x1, float y1)
    {
        float dx = Mathf.Max(0f, Mathf.Max(x0 - x, x - x1));
        float dy = Mathf.Max(0f, Mathf.Max(y0 - y, y - y1));
        return Mathf.Sqrt(dx * dx + dy * dy);
    }
}
