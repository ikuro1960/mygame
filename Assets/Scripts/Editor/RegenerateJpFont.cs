using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using TMPro;

// フォントアセットを「SDFAAレンダーモードの動的フォント」として再生成する。
// 既存アセットはBitmap(SMOOTH_HINTED)で生成されており、拡縮すると文字が荒くなるため。
// メニュー: Tools > Regenerate JP Fonts (SDF) を1回実行するだけ。
// 出力パスが同じ＝GUIDも同一なので、既存の参照はすべてそのまま使える。
public static class RegenerateJpFont
{
    const string TtfPath = "Assets/Fonts/NotoSansCJKjp-Medium.otf";

    [MenuItem("Tools/Regenerate JP Fonts (SDF)")]
    static void Run()
    {
        Regen("Assets/Fonts/NotoSansJP-VariableFont_wght SDF.asset", 90);
        Regen("Assets/Fonts/NotoSansJP_UITK_Medium.asset", 90);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[RegenerateJpFont] 完了: 両フォントをSDFAA/Dynamicで再生成しました");
    }

    static void Regen(string outPath, int pointSize)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
        if (font == null) { Debug.LogError($"[RegenerateJpFont] TTFが見つかりません: {TtfPath}"); return; }

        var fa = TMP_FontAsset.CreateFontAsset(
            font, pointSize, 9, GlyphRenderMode.SDFAA,
            4096, 4096, AtlasPopulationMode.Dynamic, true);
        fa.name = Path.GetFileNameWithoutExtension(outPath);

        AssetDatabase.CreateAsset(fa, outPath);

        // マテリアルとアトラステクスチャをサブアセットとして埋め込む
        foreach (var tex in fa.atlasTextures)
            if (tex != null) AssetDatabase.AddObjectToAsset(tex, fa);
        if (fa.material != null)
            AssetDatabase.AddObjectToAsset(fa.material, fa);

        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        // 破損したインポート成果物を破棄して強制的に再インポートする
        // （参照がnull解決してLiberationSansにフォールバックする症状の対策）
        AssetDatabase.ImportAsset(outPath,
            ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

        var reloaded = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
        Debug.Log($"[RegenerateJpFont] {outPath} (pointSize={pointSize}) reload={(reloaded != null ? "OK" : "FAILED")}");
    }
}
