using UnityEngine;
using UnityEditor;
using System.Linq;

public static class FridgeSetup
{
    static Transform FindFridge()
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return all.FirstOrDefault(t => t.name.Contains("Kulkas") && t.GetComponentInChildren<MeshRenderer>(true) != null);
    }

    [MenuItem("Tools/Fridge: Dump Hierarchy")]
    static void Dump()
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.name.Contains("Kulkas") && t.GetComponentInChildren<MeshRenderer>(true) != null).ToList();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"=== Kulkas found: {all.Count} ===");
        foreach (var root in all)
        {
            sb.AppendLine($"=== {root.name} pos={root.position} ===");
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var r = t.GetComponent<MeshRenderer>();
                string info = r != null ? $" bounds={r.bounds.min:F2}~{r.bounds.max:F2}" : "";
                string door = t.GetComponent<LoftDoor>() != null ? " <LoftDoor>" : "";
                sb.AppendLine($"{Path(t, root)} {info}{(t.gameObject.activeSelf ? "" : " [inactive]")}{door}");
            }
        }
        string outPath = "kulkas_dump.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString());
        Debug.Log($"dump written: {System.IO.Path.GetFullPath(outPath)}");
    }

    [MenuItem("Tools/Fridge: Setup Doors")]
    static void Setup()
    {
        var roots = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.name.Contains("Kulkas") && t.GetComponentInChildren<MeshRenderer>(true) != null).ToList();
        if (roots.Count == 0) { Debug.LogError("シーンにKulkasがありません — FBXをドラッグして配置してください"); return; }
        foreach (var root in roots) SetupOne(root);
        Debug.Log($"Done: {roots.Count} fridges. 開き方が逆なら LoftDoor の openAngle / hingeLocal.x の符号を反転してください");
    }

    static void SetupOne(Transform root)
    {
        // ドア = 名前が "_Door" で終わるグループ（板・ハンドル・表示パネルを内包）
        var doors = root.GetComponentsInChildren<Transform>(true)
            .Where(t => t.name.EndsWith("_Door") && t.GetComponentInChildren<MeshRenderer>(true) != null).ToList();
        if (doors.Count == 0)
            doors = root.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.Contains("_Door") && !t.name.Contains("Shelf") && t.GetComponent<MeshRenderer>() != null).ToList();

        // 以前間違って子メッシュ(_2等)に付けたLoftDoorを除去
        foreach (var ld in root.GetComponentsInChildren<LoftDoor>(true))
            if (!doors.Contains(ld.transform)) Undo.DestroyObjectImmediate(ld);

        foreach (var door in doors)
        {
            // 子メッシュにクリック判定用コライダー（レイキャストは子→親のLoftDoorを探す）
            foreach (var mf in door.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                {
                    var mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                    mc.sharedMesh = mf.sharedMesh;
                }
            }

            // 蝶番 = ドアグループの全子孫の合成boundsのx端（transformは一切動かさない）
            Vector3 hingeLocal = Vector3.zero;
            var rs = door.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                var wb = rs[0].bounds;
                foreach (var rr in rs) wb.Encapsulate(rr.bounds);
                // 蝶番はハンドル（Cylinder系パーツ）と反対側のx端
                float hingeX = wb.min.x;
                var handles = rs.Where(r => r.name.Contains("Cylinder")).ToList();
                if (handles.Count > 0)
                {
                    float hx = handles.Average(r => r.bounds.center.x);
                    hingeX = (hx - wb.center.x < 0) ? wb.max.x : wb.min.x;
                }
                Vector3 hingeW = new Vector3(hingeX, wb.center.y, wb.center.z);
                hingeLocal = door.InverseTransformPoint(hingeW);
            }

            var ld = door.GetComponent<LoftDoor>() ?? Undo.AddComponent<LoftDoor>(door.gameObject);
            var so = new SerializedObject(ld);
            so.FindProperty("hingeLocal").vector3Value = hingeLocal;
            so.FindProperty("openAngle").floatValue = -100f;
            so.FindProperty("slideOffset").vector3Value = Vector3.zero;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"door setup: {door.name} hingeLocal={hingeLocal}（開き方が逆なら openAngle / hingeLocal.x の符号を反転）");
        }
        EditorUtility.SetDirty(root.gameObject);
        Debug.Log($"{root.name}: {doors.Count} doors setup");
    }

    static string Path(Transform t, Transform root)
    {
        string p = t.name;
        while (t.parent != null && t.parent != root) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
