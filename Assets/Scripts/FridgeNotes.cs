using UnityEngine;
using System.Linq;

public class FridgeNotes : MonoBehaviour
{
    public Texture2D noteTexture;
    public float maxWidth = 0.5f;
    public float surfaceOffset = 0.0015f;

    void Start()
    {
        if (noteTexture == null) return;

        var fridge = FindFridge();
        if (fridge == null) { Debug.LogWarning("FridgeNotes: Kulkasが見つかりません"); return; }

        var doors = fridge.GetComponentsInChildren<LoftDoor>(true)
            .Select(d => d.transform).ToArray();
        if (doors.Length == 0) { Debug.LogWarning("FridgeNotes: ドアが見つかりません"); return; }

        // 最も高い位置にあるドア（目線の高さ）を選ぶ
        Transform best = null; Bounds bestB = default; float bestY = float.MinValue;
        foreach (var d in doors)
        {
            var rs = d.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) continue;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.center.y > bestY) { bestY = b.center.y; best = d; bestB = b; }
        }
        if (best == null) return;

        // 冷蔵庫本体（全ドア以外）のbounds中心
        var bodyRs = fridge.GetComponentsInChildren<Renderer>(true)
            .Where(r => !doors.Any(d => r.transform.IsChildOf(d))).ToArray();
        Vector3 bodyC = fridge.position;
        if (bodyRs.Length > 0)
        {
            var bb = bodyRs[0].bounds;
            foreach (var r in bodyRs) bb.Encapsulate(r.bounds);
            bodyC = bb.center;
        }

        // ドアboundsの水平4面のうち、本体中心から最遠の面 = 正面
        Vector3 dc = bestB.center, e = bestB.extents;
        var cands = new (Vector3 n, Vector3 f)[] {
            (Vector3.right,   dc + new Vector3(e.x, 0, 0)),
            (Vector3.left,    dc - new Vector3(e.x, 0, 0)),
            (Vector3.forward, dc + new Vector3(0, 0, e.z)),
            (Vector3.back,    dc - new Vector3(0, 0, e.z)),
        };
        var front = cands
            .OrderByDescending(c => { var v = c.f - bodyC; v.y = 0; return v.sqrMagnitude; })
            .First();
        Vector3 n = front.n;

        float faceW = Mathf.Abs(n.x) > 0.5f ? bestB.size.z : bestB.size.x;
        float faceH = bestB.size.y;
        float aspect = noteTexture.height / (float)noteTexture.width;
        float w = Mathf.Min(maxWidth, faceW * 0.9f);
        float h = w * aspect;
        if (h > faceH * 0.7f) { h = faceH * 0.7f; w = h / aspect; }

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "FridgeNotesQuad";
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        var rend = go.GetComponent<MeshRenderer>();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetTexture("_BaseMap", noteTexture);
        mat.SetFloat("_Surface", 1);
        mat.SetFloat("_Blend", 0);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0);
        mat.SetFloat("_Cull", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        rend.sharedMaterial = mat;

        go.transform.position = front.f + n * surfaceOffset + Vector3.up * (faceH * 0.1f);
        go.transform.rotation = Quaternion.LookRotation(-n) * Quaternion.Euler(0f, 0f, 180f);
        go.transform.localScale = new Vector3(w, h, 0.004f);
        go.transform.SetParent(best, true); // ドア開閉に追従

        // アクションマーカーが付箋に被らないよう、付箋の下端より下にずらす
        var ld = best.GetComponent<LoftDoor>();
        if (ld != null)
            ld.markerOffset = new Vector3(0f, faceH * 0.1f - h * 0.5f - 0.07f, 0f);
    }

    static Transform FindFridge()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.Contains("Kulkas") && t.GetComponentInChildren<LoftDoor>(true) != null)
                return t;
        return null;
    }
}
