using UnityEngine;
using UnityEngine.InputSystem;

public class LoftDoor : MonoBehaviour, IInteractable
{
    [Header("共通")]
    [SerializeField] private float interactDistance = 6f;

    [Header("回転開閉（slideOffsetがゼロの時）")]
    [SerializeField] private float openAngle = 95f;      // 開く角度（度）
    [SerializeField] private float speed = 120f;         // 回転速度（度/秒）
    [SerializeField] private Vector3 hingeLocal = Vector3.zero; // 蝶番のローカル位置

    [Header("スライド開閉（slideOffsetを設定すると引き戸）")]
    [SerializeField] private Vector3 slideOffset = Vector3.zero; // ローカル方向へのスライド量（例: x=2.5）
    [SerializeField] private float slideSpeed = 1.2f;    // m/秒

    public Vector3 markerOffset = Vector3.zero;          // アクションマーカーの表示位置オフセット（ワールド）

    private Quaternion initRot;
    private Vector3 initPos;
    private Vector3 hingeWorld;
    private Vector3 rel;
    private float angle;
    private bool isOpen;
    private Camera cam;

    private static readonly System.Collections.Generic.List<LoftDoor> all = new();
    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    public string ActionLabel => isOpen ? "閉じる" : "開ける";
    public void Interact()
    {
        isOpen = !isOpen;
        Debug.Log($"[LoftDoor] toggle {name} → {(isOpen ? "open" : "close")}");
    }

    void Awake()
    {
        initRot = transform.rotation;
        initPos = transform.position;
        hingeWorld = transform.TransformPoint(hingeLocal);
        rel = transform.position - hingeWorld;

        var r = GetComponentInChildren<Renderer>();
        Debug.Log($"[LoftDoor] {name} pos={transform.position} bounds={(r != null ? r.bounds.ToString() : "none")}");
    }

    void Update()
    {
        if (slideOffset != Vector3.zero)
        {
            Vector3 targetPos = initPos + initRot * (isOpen ? slideOffset : Vector3.zero);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, slideSpeed * Time.deltaTime);
        }
        else
        {
            float target = isOpen ? openAngle : 0f;
            if (!Mathf.Approximately(angle, target))
            {
                angle = Mathf.MoveTowards(angle, target, speed * Time.deltaTime);
                var rot = Quaternion.Euler(0, angle, 0);
                transform.rotation = rot * initRot;
                transform.position = hingeWorld + rot * rel;
            }
        }

        // 会話UI表示中などカーソルが出ている間は操作しない。読み物表示中も同様
        if (Cursor.lockState != CursorLockMode.Locked || ReadableItem.AnyOpen) return;

        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null)
            {
                var pm = FindFirstObjectByType<PlayerMovement>();
                if (pm != null) cam = pm.GetComponentInChildren<Camera>(true);
            }
            if (cam == null) cam = FindFirstObjectByType<Camera>();
        }
        if (cam == null) return;

        // EキーはPlayerInteraction（IInteractable.Interact）側で処理するためクリックのみ
        bool pressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (!pressed) return;

        // レイキャストでドアを直接狙う
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        LoftDoor best = null; float bestDist = float.MaxValue; float blockDist = float.MaxValue;
        foreach (var hit in Physics.RaycastAll(ray, interactDistance))
        {
            var d = hit.collider.GetComponentInParent<LoftDoor>();
            if (d != null && hit.distance < bestDist) { best = d; bestDist = hit.distance; }
            else if (d == null && hit.distance < blockDist) { blockDist = hit.distance; }
        }
        if (blockDist < bestDist) best = null; // 手前にドア以外がある＝壁越し

        // レイが当たらなくても、近くにいれば一番近いドアを開閉
        if (best == null)
        {
            foreach (var d in all)
            {
                var r = d.GetComponentInChildren<Renderer>();
                // ピボットが板から離れているモデルがあるので、bounds（見た目の範囲）で距離を測る
                float dist = r != null
                    ? Mathf.Sqrt(r.bounds.SqrDistance(cam.transform.position))
                    : Vector3.Distance(cam.transform.position, d.transform.position);
                if (dist < bestDist) { best = d; bestDist = dist; }
            }
            if (bestDist > 2.2f) { Debug.Log($"[LoftDoor] too far ({bestDist:F2}m)"); best = null; }

            // 壁越しに開かないよう、カメラ→ドア間の視線を確認（途中にドア以外があれば不可）
            if (best != null)
            {
                Vector3 target = best.GetComponentInChildren<Renderer>().bounds.center;
                Vector3 dir = target - cam.transform.position;
                if (Physics.Raycast(cam.transform.position, dir.normalized, out var block, dir.magnitude - 0.1f)
                    && block.collider.GetComponentInParent<LoftDoor>() != best)
                {
                    best = null;
                }
            }
        }

        if (best == this) Interact();
    }
}
