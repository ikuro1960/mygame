using System.Text;
using UnityEditor;
using UnityEngine;
using TMPro;

public static class MailDiagnostics
{
    [MenuItem("Tools/Mail Diagnostics")]
    static void Run()
    {
        var sb = new StringBuilder();
        GameObject window = GameObject.Find("Window_MailApp");
        if (window == null)
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                if (tr.name == "Window_MailApp" && tr.gameObject.scene.IsValid()) { window = tr.gameObject; break; }
        if (window == null) { Debug.LogError("Window_MailApp not found"); return; }
        var list = window.transform.Find("MailList_Panel");
        if (list == null) { Debug.LogError("MailList_Panel not found"); return; }

        foreach (var t in list.GetComponentsInChildren<TMP_Text>(true))
        {
            if (string.IsNullOrEmpty(t.text) || !t.text.Contains("差出人")) continue;
            var fa = t.font;
            sb.AppendLine("=== " + t.transform.name + " ===");
            sb.AppendLine("font: " + (fa ? fa.name : "null") + " atlasMode=" + (fa ? fa.atlasPopulationMode.ToString() : "-"));
            sb.AppendLine("material: " + (t.fontSharedMaterial ? t.fontSharedMaterial.name : "null"));
            sb.AppendLine("HasChar 0x30FC: " + (fa ? fa.HasCharacter((char)0x30FC).ToString() : "-"));
            sb.AppendLine("HasChar 0x4E00: " + (fa ? fa.HasCharacter((char)0x4E00).ToString() : "-"));
            var first = t.text.Split('\n')[0];
            var codes = new StringBuilder();
            foreach (var c in first) codes.AppendFormat("U+{0:X4} ", (int)c);
            sb.AppendLine("line1 chars: " + codes);
        }
        Debug.Log(sb.ToString());
    }

    [MenuItem("Tools/Mail Char Info Dump")]
    static void CharInfo()
    {
        var sb = new StringBuilder();
        GameObject window = GameObject.Find("Window_MailApp");
        if (window == null)
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                if (tr.name == "Window_MailApp" && tr.gameObject.scene.IsValid()) { window = tr.gameObject; break; }
        var list = window.transform.Find("MailList_Panel");
        foreach (var t in list.GetComponentsInChildren<TMP_Text>(true))
        {
            if (string.IsNullOrEmpty(t.text) || !t.text.Contains("アセット")) continue;
            var rt = (RectTransform)t.transform;
            Canvas.ForceUpdateCanvases();
            t.ForceMeshUpdate(true, true);
            var ti = t.textInfo;
            sb.AppendFormat("== {0}: rect={1:F0}x{2:F0} prefW={3:F1} fontSize={4} align={5} wrap={6} overflow={7} maxChars={8} scale={9} charCount={10} text=\"{11}\"\n",
                t.name, rt.rect.width, rt.rect.height, t.preferredWidth, t.fontSize, t.alignment,
                t.textWrappingMode, t.overflowMode, t.maxVisibleCharacters, t.transform.lossyScale.x,
                ti.characterCount, t.text);
            for (int i = 0; i < ti.characterCount; i++)
            {
                var c = ti.characterInfo[i];
                sb.AppendFormat("i={0} ch=U+{1:X4} vis={2} matRef={3} page={4} scale={5} org={6:F1} adv={7:F1}\n",
                    i, c.character, c.isVisible, c.materialReferenceIndex, c.pageNumber, c.scale, c.origin, c.xAdvance);
                if (c.character == '―' || c.character == 'ー' || c.character == 'パ' || c.character == 'ト' || c.character == 'ナ' || c.character == 'ズ')
                {
                    var mi = ti.meshInfo[c.materialReferenceIndex];
                    if (c.vertexIndex + 3 < mi.vertices.Length)
                    {
                        var v0 = mi.vertices[c.vertexIndex];
                        var v2 = mi.vertices[c.vertexIndex + 2];
                        var uv0 = mi.uvs0[c.vertexIndex];
                        var uv2 = mi.uvs0[c.vertexIndex + 2];
                        sb.AppendFormat("   BL=({0:F1},{1:F1}) TR=({2:F1},{3:F1}) UV_BL=({4:F4},{5:F4},z={6:F0}) UV_TR=({7:F4},{8:F4})\n",
                            v0.x, v0.y, v2.x, v2.y, uv0.x, uv0.y, uv0.z, uv2.x, uv2.y);
                    }
                }
            }
        }
        Debug.Log(sb.ToString());
    }
}
