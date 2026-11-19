using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using TMPro;

public static class MailFontGenerator
{
    const string NotoPath = "Assets/Fonts/NotoSansJP-VariableFont_wght SDF.asset";

    // 既存のNoto SDF（Dynamic）へ、エディタ上で必要文字を事前登録して永続化する。
    // 実行時の動的グリフ追加はUnity6で空グリフになるバグがあるため、事前登録で回避する。
    [MenuItem("Tools/Bake Mail Chars Into Mail Font")]
    static void Bake()
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NotoPath);
        if (fa == null) { Debug.LogError("Noto SDF not found at " + NotoPath); return; }

        string charset = CollectChars();
        bool ok = fa.TryAddCharacters(charset, out string missing);
        Debug.Log("glyphs=" + fa.glyphTable.Count + " chars=" + fa.characterTable.Count
            + " hasU30FC=" + fa.HasCharacter('ー') + " ok=" + ok
            + (string.IsNullOrEmpty(missing) ? "" : " missing=" + missing));

        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        Debug.Log("Baked into " + NotoPath);
    }

    // アトラスが複数ページに分断されており、「ー」がページ2にあるため
    // ページ0を引くテキストで空白になる。全消去して1ページに再パックする。
    [MenuItem("Tools/Rebake Mail Font At Heavier Weight")]
    static void RebakeWeight()
    {
        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NotoPath);
        Font src = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansJP-VariableFont_wght.ttf");
        if (fontAsset == null || src == null) { Debug.LogError("font/src missing"); return; }

        // Enumerate named instances of the variable font (FreeType: instance index in high bits of faceIndex)
        var instances = new List<(int faceIndex, string style)>();
        for (int i = 0; i < 12; i++)
        {
            int fi = (i << 16);
            if (FontEngine.LoadFontFace(src, 239, fi) != FontEngineError.Success) break;
            string style = FontEngine.GetFaceInfo().styleName;
            instances.Add((fi, style));
        }
        Debug.Log("Instances: " + string.Join(", ", instances.Select(n => $"0x{n.faceIndex:X}:{n.style}")));

        // Prefer Medium, then Regular, SemiBold, Bold
        int chosen = -1; string chosenName = "";
        foreach (var want in new[] { "Medium", "Regular", "SemiBold", "Bold" })
        {
            var hit = instances.FirstOrDefault(n => n.style == want);
            if (hit.style != null) { chosen = hit.faceIndex; chosenName = hit.style; break; }
        }
        if (chosen == -1) { Debug.LogError("no usable instance"); return; }

        var so = new SerializedObject(fontAsset);
        so.FindProperty("m_FaceInfo.m_FaceIndex").intValue = chosen;
        so.FindProperty("m_FaceInfo.m_StyleName").stringValue = chosenName;
        so.ApplyModifiedPropertiesWithoutUndo();

        var chars = CollectChars();
        fontAsset.ClearFontAssetData();
        fontAsset.TryAddCharacters(chars, out string missing);
        bool hasU30FC = fontAsset.HasCharacter('ー');
        // measure ー glyph height
        float h = -1;
        var tc = fontAsset.characterTable.FirstOrDefault(c => c.unicode == 0x30FC);
        if (tc != null)
        {
            var g = fontAsset.glyphTable.FirstOrDefault(gl => gl.index == tc.glyphIndex);
            if (g != null) h = g.metrics.height;
        }
        Debug.Log($"weight={chosenName} glyphs={fontAsset.glyphTable.Count} chars={fontAsset.characterTable.Count} hasU30FC={hasU30FC} u30fcHeight={h} missing={missing}");
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        Debug.Log($"Rebaked at weight {chosenName}: {NotoPath}");
    }

    [MenuItem("Tools/Rebuild Mail Font Atlas")]
    static void Rebuild()
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NotoPath);
        if (fa == null) { Debug.LogError("Noto SDF not found"); return; }

        fa.ClearFontAssetData(true);
        string charset = CollectChars();
        fa.TryAddCharacters(charset, out string missing);
        Debug.Log("glyphs=" + fa.glyphTable.Count + " chars=" + fa.characterTable.Count
            + " atlasPages=" + fa.atlasTextures.Length + " hasU30FC=" + fa.HasCharacter('ー')
            + (string.IsNullOrEmpty(missing) ? "" : " missing=" + missing));

        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        Debug.Log("Rebuilt atlas in " + NotoPath);
    }

    // メールアプリ内テキストをNotoフォントに戻す（壊れた空フォントの割当を解除）
    [MenuItem("Tools/Restore Noto Font To Mail App")]
    static void Restore()
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NotoPath);
        if (fa == null) { Debug.LogError("Noto SDF not found"); return; }
        GameObject window = FindMailWindow();
        if (window == null) { Debug.LogError("Window_MailApp not found"); return; }

        int n = 0;
        foreach (var t in window.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(t, "restore noto font");
            t.font = fa;
            t.fontSharedMaterial = fa.material;
            EditorUtility.SetDirty(t);
            n++;
        }
        var ctrl = window.GetComponent<MailAppController>();
        if (ctrl != null)
        {
            Undo.RecordObject(ctrl, "restore noto font");
            var so = new SerializedObject(ctrl);
            so.FindProperty("overrideFont").objectReferenceValue = fa;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ctrl);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(window.scene);
        Debug.Log("Restored Noto font to " + n + " texts. Save the scene (Ctrl+S).");
    }

    static GameObject FindMailWindow()
    {
        GameObject window = GameObject.Find("Window_MailApp");
        if (window == null)
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.name == "Window_MailApp" && t.gameObject.scene.IsValid()) return t.gameObject;
        return window;
    }

    static string CollectChars()
    {
        var sb = new StringBuilder();
        for (char c = ' '; c <= '~'; c++) sb.Append(c);
        for (char c = 'ぁ'; c <= 'ゟ'; c++) sb.Append(c);
        for (char c = 'ァ'; c <= 'ヿ'; c++) sb.Append(c);
        sb.Append("。、・「」『』（）【】〈〉《》〔〕…―ー〜～！？：；．，／＼％＃＆＊＋－＝＜＞＠￥＾｜｀｛｝＿“”‘’×÷※→←↑↓●○■□▲△▼▽◆◇☆★〒〆");

        var window = FindMailWindow();
        var ctrl = window ? window.GetComponent<MailAppController>() : null;
        if (ctrl != null)
        {
            var so = new SerializedObject(ctrl);
            var list = so.FindProperty("mails");
            for (int i = 0; i < list.arraySize; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                foreach (var p in new[] { "sender", "subject", "date", "email", "body" })
                    sb.Append(e.FindPropertyRelative(p).stringValue);
            }
        }
        if (window)
            foreach (var t in window.GetComponentsInChildren<TMP_Text>(true))
                sb.Append(t.text);
        return sb.ToString();
    }
}
