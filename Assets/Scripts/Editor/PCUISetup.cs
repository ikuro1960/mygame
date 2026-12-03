using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;

public static class PCUISetup
{
    const string UxmlPath = "Assets/UI/PCScreen.uxml";
    const string PanelPath = "Assets/UI/PCScreenPanel.asset";
    const string UitkFontPath = "Assets/Fonts/NotoSansJP_UITK_Medium.asset";
    const string TtfPath = "Assets/Fonts/NotoSansJP-VariableFont_wght.ttf";

    [MenuItem("Tools/Setup PC UI Toolkit")]
    static void Setup()
    {
        var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
        var fontFile = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
        if (uxml == null) { Debug.LogError("PCScreen.uxml not found"); return; }
        if (fontFile == null) { Debug.LogError("NotoSansJP ttf not found at " + TtfPath); return; }

        var fontAsset = EnsureUitkFont();
        if (fontAsset == null) Debug.LogWarning("UITK FontAsset生成失敗。ttfフォントにフォールバックします");

        var ps = EnsurePanelSettings();

        GameObject screen = FindScreen();
        if (screen == null) { Debug.LogError("PC_ScreenUI not found"); return; }

        // 旧uGUI要素を無効化（子オブジェクトごと非表示＋背景Imageも消す）
        var img = screen.GetComponent<UnityEngine.UI.Image>();
        if (img != null) img.enabled = false;
        foreach (Transform child in screen.transform)
            child.gameObject.SetActive(false);

        var doc = screen.GetComponent<UIDocument>();
        if (doc == null) doc = screen.AddComponent<UIDocument>();
        doc.visualTreeAsset = uxml;
        doc.panelSettings = ps;

        var ctrl = screen.GetComponent<PCUIController>();
        if (ctrl == null) ctrl = screen.AddComponent<PCUIController>();

        var so = new SerializedObject(ctrl);
        so.FindProperty("fontFile").objectReferenceValue = fontFile;
        if (fontAsset != null)
            so.FindProperty("fontAsset").objectReferenceValue = fontAsset;

        // 旧MailAppControllerからメールデータをコピー
        var oldCtrl = screen.GetComponentInChildren<MailAppController>(true);
        if (oldCtrl != null)
        {
            var soOld = new SerializedObject(oldCtrl);
            var src = soOld.FindProperty("mails");
            so.CopyFromSerializedProperty(src);
        }

        // 旧Window_MemoのTMPテキストからメモ本文をコピー
        var memo = FindMemoText();
        if (!string.IsNullOrEmpty(memo))
            so.FindProperty("memoText").stringValue = memo;

        so.ApplyModifiedPropertiesWithoutUndo();

        // 全表示文字をアトラスに事前ベイク（実行時のグリフ生成停滞を防ぐ）
        if (fontAsset != null)
        {
            ctrl.PrewarmFontAtlas();
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
        }

        EditorUtility.SetDirty(ctrl);
        EditorUtility.SetDirty(doc);
        if (img != null) EditorUtility.SetDirty(img);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(screen.scene);
        Debug.Log("PC UI Toolkit setup done. Save the scene (Ctrl+S).");
    }

    static FontAsset EnsureUitkFont()
    {
        var fa = AssetDatabase.LoadAssetAtPath<FontAsset>(UitkFontPath);
        if (fa != null && fa.material != null
            && fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
            return fa;

        // サブアセットが失われた古いアセットは作り直す
        AssetDatabase.DeleteAsset(UitkFontPath);

        string ttf = Application.dataPath + "/Fonts/NotoSansJP-VariableFont_wght.ttf";
        fa = FontAsset.CreateFontAsset(ttf, 0x50000, 90, 11,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 4096, 4096);
        if (fa == null) return null;

        // アトラスとマテリアルを強制生成してから本体＋サブアセットとして保存
        fa.TryAddCharacters(new uint[] { 0x20, 0x3042 });
        var mat = fa.material;

        AssetDatabase.CreateAsset(fa, UitkFontPath);
        if (mat != null) AssetDatabase.AddObjectToAsset(mat, fa);
        if (fa.atlasTextures != null)
            foreach (var t in fa.atlasTextures)
                if (t != null) AssetDatabase.AddObjectToAsset(t, fa);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(UitkFontPath);
        Debug.Log($"Created UITK font asset at {UitkFontPath} (material={(mat != null)}, atlases={(fa.atlasTextures != null ? fa.atlasTextures.Length : 0)})");
        return fa;
    }

    static PanelSettings EnsurePanelSettings()
    {
        var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
        if (ps != null) return ps;
        ps = ScriptableObject.CreateInstance<PanelSettings>();
        ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        ps.referenceResolution = new Vector2Int(1920, 1080);
        ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        ps.match = 0f;
        AssetDatabase.CreateAsset(ps, PanelPath);
        AssetDatabase.SaveAssets();
        return ps;
    }

    static GameObject FindScreen()
    {
        var go = GameObject.Find("PC_ScreenUI");
        if (go == null)
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.name == "PC_ScreenUI" && t.gameObject.scene.IsValid()) return t.gameObject;
        return go;
    }

    static string FindMemoText()
    {
        string best = null;
        foreach (var t in Resources.FindObjectsOfTypeAll<TMPro.TMP_Text>())
            if (t.gameObject.scene.IsValid()
                && FindInParents(t.transform, "Window_Memo")
                && !string.IsNullOrEmpty(t.text) && t.text.Contains("取材メモ")
                && (best == null || t.text.Length > best.Length))
                best = t.text;
        return best;
    }

    static bool FindInParents(Transform t, string name)
    {
        while (t != null)
        {
            if (t.name == name) return true;
            t = t.parent;
        }
        return false;
    }
}
