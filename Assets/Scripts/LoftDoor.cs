using UnityEngine;
using UnityEngine.InputSystem;

public class LoftDoor : MonoBehaviour
{
    [Header("共通")]
    [SerializeField] private float interactDistance = 3.5f;

    [Header("回転開閉（slideOffsetがゼロの時）")]
    [SerializeField] private float openAngle = 95f;      // 開く角度（度）
    [SerializeField] private float speed = 120f;         // 回転速度（度/秒）
    [SerializeField] private Vector3 hingeLocal = Vector3.zero; // 蝶番のローカル位置

    [Header("スライド開閉（slideOffsetを設定すると引き戸）")]
    [SerializeField] private Vector3 slideOffset = Vector3.zero; // ローカル方向へのスライド量（例: x=2.5）
    [SerializeField] private float slideSpeed = 1.2f;    // m/秒

    private Quaternion initRot;
    private Vector3 initPos;
    private Vector3 hingeWorld;
    private Vector3 rel;
    private float angle;
    private bool isOpen;

    void Awake()
    {
        initRot = transform.rotation;
        initPos = transform.position;
        hingeWorld = transform.TransformPoint(hingeLocal);
        rel = transform.position - hingeWorld;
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

        // 会話UI表示中などカーソルが出ている間は操作しない
        if (Cursor.lockState != CursorLockMode.Locked) return;

        var cam = Camera.main;
        if (cam == null) return;

        bool pressed =
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
        if (!pressed) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        if (Physics.Raycast(ray, out var hit, interactDistance) &&
            hit.collider.GetComponentInParent<LoftDoor>() == this)
        {
            isOpen = !isOpen;
        }
    }
}
