using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LoftSceneSetup
{
    const string FbxPath = "Assets/Materials/loft-18-mini-office-venvironment/source/17 \u043B\u043E\u0444\u0442 SAVE \u0441 \u043E\u043A\u0440\u0443\u0436\u0435\u043D\u0438\u0435\u043C.fbx";
    const string AptScene = "Assets/Scenes/LuxuryApartment.unity";
    const string OutScene = "Assets/Scenes/LoftOffice.unity";
    const float EnvScale = 1.4f;

    [MenuItem("Tools/Loft: Dump Materials")]
    static void ExtractAndDump()
    {
        var env = GameObject.Find("LoftEnvironment");
        if (env == null) { Debug.LogError("LoftEnvironment not found in open scene"); return; }
        var sb = new System.Text.StringBuilder();
        foreach (var mr in env.GetComponentsInChildren<Renderer>(true))
        {
            var b = mr.bounds;
            sb.Append($"{mr.name} | pos=({b.center.x:F1},{b.center.y:F1},{b.center.z:F1}) size=({b.size.x:F1},{b.size.y:F1},{b.size.z:F1}) | ");
            foreach (var m in mr.sharedMaterials)
                if (m != null)
                {
                    var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                    sb.Append($"[{m.name} tex={(tex != null ? tex.name : "NULL")}] ");
                }
            sb.AppendLine();
        }
        Debug.Log(sb.ToString());
    }

    [MenuItem("Tools/Loft: Assign Textures")]
    static void AssignTextures()
    {
        var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null) { Debug.LogError("FBX importer not found"); return; }

        const string matDir = "Assets/Materials/loft-18-mini-office-venvironment/materials";
        const string texDir = "Assets/Materials/loft-18-mini-office-venvironment/textures/";
        if (!AssetDatabase.IsValidFolder(matDir))
            AssetDatabase.CreateFolder("Assets/Materials/loft-18-mini-office-venvironment", "materials");

        string plaster = texDir + "268cf78a35475778949a749881b2524f.jpeg";   // 白プラスター壁
        string concrete = texDir + "8c32b25386973f0873c51bf5ef4c8479.jpeg";  // コンクリート
        string wood = texDir + "f4531c3c47c2e3ddb249a1c231524021.jpeg";      // 木目
        string rug = texDir + "00e5d293d3aa1b089cf5cc2d3de9fdd6.jpeg";       // ラグ
        string grass = texDir + "5265920287467156cead43895f5dbede.jpeg";     // 芝生
        string facade1 = texDir + "01f6faa734989bf81fbb9822aca86ef8.jpeg";   // 外観（白）
        string facade2 = texDir + "b7797db766b51d22889da0b343b19dc7.jpeg";   // 外観（コンクリート）
        string facade3 = texDir + "56b56cc105dee3ccb563e45f5b5d5ff3.jpeg";   // 外観（ダーク）
        string facade4 = texDir + "e1b38f73d4f8e41622b410c2bb73086f.jpeg";   // 外観（緑白）

        string leaf = texDir + "Без названия129_20260820133330.png";         // 葉（透過PNG）

        var sage = new Color(0.53f, 0.58f, 0.50f);     // くすみセージグリーン（ソファ等）
        var fabric = new Color(0.55f, 0.60f, 0.62f);   // グレー生地（椅子）
        var charcoal = new Color(0.32f, 0.32f, 0.35f); // チャコール（小物）

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        int count = 0;
        // (マテリアル名, テクスチャパス, タイリング, アルファ抜き, ティント色null可)
        var assigns = new (string name, string tex, float tile, bool clip, Color? tint)[]
        {
            ("плита",         concrete, 1f, false, null),  // スラブ（床/天井）
            ("дерево пальмы", wood,     1f, false, null),  // ヤシの幹
            ("растительность", leaf,    1f, true,  null),  // 葉っぱ（アルファ抜き・両面）
            ("Lit",           plaster,  3f, false, null),  // 室内壁
            ("Material",      plaster,  3f, false, null),
            ("Material.001",  plaster,  3f, false, null),  // 内壁 + 外周塀
            ("Material.003",  plaster,  3f, false, null),  // 内装
            ("Material.006",  rug,      1f, false, null),  // 床のラグパネル
            ("Material.010",  plaster,  3f, false, null),  // 収納家具
            ("Material.013",  grass,    10f, false, null), // 屋外地面(79m級)
            ("Material.015",  facade4,  1f, false, null),  // 外の建物
            ("Material.017",  grass,    8f, false, null),  // 屋外地面
            ("Material.018",  facade1,  1f, false, null),
            ("Material.019",  facade3,  1f, false, null),
            ("Material.020",  facade2,  1f, false, null),
            ("Material.021",  facade1,  1f, false, null),
            ("Material.022",  facade2,  1f, false, null),
            ("Material.023",  facade4,  1f, false, null),
            // 家具（PBRパックテクスチャはアルベドに使えないので無地×ティント）
            ("Material.005",  null, 1f, false, sage),    // ソファ/ベッド台
            ("Material.007",  null, 1f, false, charcoal),// 小さい椅子/スツール
            ("Material.008",  null, 1f, false, sage),    // テーブル
            ("Material.009",  null, 1f, false, sage),    // 大きいソファ
            ("Material.011",  null, 1f, false, charcoal),// 黒い椅子
            ("Material.012",  null, 1f, false, sage),    // デスク
            ("Material.014",  null, 1f, false, fabric),  // 丸椅子
            ("Material.016",  null, 1f, false, sage),    // キャビネット
        };

        foreach (var a in assigns)
        {
            Texture2D tex = null;
            if (a.tex != null)
            {
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(a.tex);
                if (tex == null) { Debug.LogWarning("texture not found: " + a.tex); continue; }
            }
            string matPath = $"{matDir}/{SanitizeFileName(a.name)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", a.tint ?? Color.white);
            mat.SetFloat("_Smoothness", 0.15f);
            mat.SetVector("_BaseMapST", new Vector4(a.tile, a.tile, 0, 0));
            if (a.clip)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.4f);
                mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(mat);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), a.name), mat);
            count++;
        }
        AssetDatabase.SaveAssets();
        importer.SaveAndReimport();
        Debug.Log($"Loft: remapped {count} materials");
    }

    static string SanitizeFileName(string s)
    {
        foreach (var c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s;
    }

    [MenuItem("Tools/Loft: Split Pane Into Sliding Door")]
    static void SplitPane()
    {
        var pane = Selection.activeGameObject;
        if (pane == null || pane.GetComponent<Renderer>() == null)
        {
            Debug.LogWarning("ガラス板のオブジェクトを選択してから実行してください");
            return;
        }
        var b = pane.GetComponent<Renderer>().bounds;
        bool alongX = b.size.x >= b.size.z;
        float len = alongX ? b.size.x : b.size.z;
        float h = b.size.y;
        float c = alongX ? b.center.x : b.center.z;
        float start = c - len / 2f, end = c + len / 2f;
        float doorW = 1.4f;
        float d0 = c - doorW / 2f, d1 = c + doorW / 2f;

        // ガラスマテリアル
        const string matDir = "Assets/Materials/loft-18-mini-office-venvironment/materials";
        var glass = AssetDatabase.LoadAssetAtPath<Material>(matDir + "/glass.mat");
        if (glass == null)
        {
            glass = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            glass.SetFloat("_Surface", 1f);
            glass.SetColor("_BaseColor", new Color(0.55f, 0.65f, 0.7f, 0.25f));
            glass.SetFloat("_Smoothness", 0.9f);
            glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(glass, matDir + "/glass.mat");
        }

        var parent = new GameObject("SplitGlassWall");
        Vector3 CenterAt(float t) => alongX
            ? new Vector3(t, b.center.y, b.center.z)
            : new Vector3(b.center.x, b.center.y, t);
        Vector3 SizeFor(float segLen) => alongX
            ? new Vector3(segLen, h, 0.06f)
            : new Vector3(0.06f, h, segLen);

        // 固定部分（左右）
        void FixedSeg(float s0, float s1)
        {
            if (s1 - s0 < 0.05f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "GlassFixed";
            go.transform.SetParent(parent.transform);
            go.transform.position = CenterAt((s0 + s1) / 2);
            go.transform.localScale = SizeFor(s1 - s0);
            go.GetComponent<MeshRenderer>().sharedMaterial = glass;
        }
        FixedSeg(start, d0);
        FixedSeg(d1, end);

        // スライド扉（中央）
        var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "GlassDoor";
        door.transform.SetParent(parent.transform);
        door.transform.position = CenterAt(c);
        door.transform.localScale = SizeFor(doorW - 0.04f);
        door.GetComponent<MeshRenderer>().sharedMaterial = glass;
        var ld = door.AddComponent<LoftDoor>();
        var so = new SerializedObject(ld);
        var off = alongX ? new Vector3(doorW + 0.1f, 0, 0) : new Vector3(0, 0, doorW + 0.1f);
        so.FindProperty("slideOffset").vector3Value = off;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 元のペインを非表示（戻せるよう）
        pane.GetComponent<Renderer>().enabled = false;
        var col = pane.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"Loft: pane split — 扉幅{doorW}m スライド{off}。扉位置がずれていたらGlassDoorを移動してください");
    }

    [MenuItem("Tools/Loft: Restore Split Pane")]
    static void RestorePane()
    {
        var sw = GameObject.Find("SplitGlassWall");
        if (sw != null) Object.DestroyImmediate(sw);

        int n = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (r != null && !r.enabled)
            {
                r.enabled = true;
                var c = r.GetComponent<Collider>();
                if (c != null) c.enabled = true;
                n++;
            }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"Loft: restored ({n} renderers re-enabled)");
    }

    [MenuItem("Tools/Loft: Make Selection A Door")]
    static void MakeDoor()
    {
        var go = Selection.activeGameObject;
        if (go == null)
        {
            Debug.LogWarning("Hierarchyで扉にしたいオブジェクトを選択してから実行してください");
            return;
        }
        if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
        if (go.GetComponent<LoftDoor>() == null) go.AddComponent<LoftDoor>();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"Loft: '{go.name}' をクリック開閉ドアにしました。回転が中心軸なら hingeLocal を端に設定してください");
    }

    [MenuItem("Tools/Loft: Move Player To Floor")]
    static void MovePlayerToFloor()
    {
        var player = GameObject.Find("Player");
        if (player == null) { Debug.LogError("Player not found"); return; }
        var p = player.transform.position;
        // 室内の床に当てる：天井(3.4)より下からレイを飛ばす＋スポーンは室内の開けた位置に固定
        var spawnXZ = new Vector3(0f, 0f, 2f);
        if (Physics.Raycast(new Vector3(spawnXZ.x, 3.0f, spawnXZ.z), Vector3.down, out var hit, 20f))
        {
            var cc = player.GetComponent<CharacterController>();
            float pivotToFeet = cc != null
                ? p.y - cc.bounds.min.y   // ピボットから足元までの距離
                : 0.9f;
            player.transform.position = new Vector3(spawnXZ.x, hit.point.y + pivotToFeet + 0.02f, spawnXZ.z);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"Loft: player moved to floor (hit={hit.collider.name}, y={hit.point.y:F2})");
        }
        else Debug.LogWarning("Loft: no floor found under player");
    }

    [MenuItem("Tools/Loft: Apply Sunset Lighting")]
    static void ApplySunset()
    {
        // --- 夕暮れの太陽 ---
        Light sun = null;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) sun = l;
        if (sun == null)
            sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(9f, -125f, 0f); // 低い角度＝長い影
        sun.color = new Color(1f, 0.58f, 0.32f);                  // 夕日のオレンジ
        sun.intensity = 1.0f;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = 0.05f;
        sun.shadowNormalBias = 0.6f;

        // --- 環境光（夕暮れの空色） ---
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.30f, 0.28f, 0.38f);      // 上空：薄紫
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.38f, 0.26f);  // 地平：オレンジ
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.14f, 0.18f);   // 地面：暗紫

        // --- 夕暮れのもや ---
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.45f, 0.34f, 0.36f);
        RenderSettings.fogStartDistance = 30f;
        RenderSettings.fogEndDistance = 120f;

        // --- 室内灯（LuxuryApartment参考：暖色ポイント） ---
        var old = GameObject.Find("LoftLights");
        if (old != null) Object.DestroyImmediate(old);
        var parent = new GameObject("LoftLights");
        var warm = new Color(1f, 0.72f, 0.45f); // 電球色
        var spots = new (Vector3 pos, float range, float intensity)[]
        {
            (new Vector3(0f,  3.2f, 3f), 12f, 2.5f),  // リビング中央
            (new Vector3(-5f, 3.2f, 1f), 10f, 2.0f),  // 奥側
            (new Vector3(3f,  3.2f, 8f), 10f, 2.0f),  // ダイニング側
            (new Vector3(3f,  6.5f, 7f), 10f, 2.0f),  // 2階
            (new Vector3(-3f, 6.5f, 7f), 10f, 2.0f),  // 2階
        };
        foreach (var s in spots)
        {
            var go = new GameObject("LoftLight");
            go.transform.SetParent(parent.transform);
            go.transform.position = s.pos;
            var pl = go.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = warm;
            pl.range = s.range;
            pl.intensity = s.intensity;
            pl.shadows = LightShadows.None;
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Loft: sunset lighting applied (sun + ambient + " + spots.Length + " point lights)");
    }

    [MenuItem("Tools/Loft: Remove Dialogue Clones")]
    static void RemoveClones()
    {
        if (SceneManager.GetActiveScene().path != AptScene)
        {
            Debug.LogWarning("このツールはLuxuryApartmentシーンを開いた状態で実行してください（現在: " +
                SceneManager.GetActiveScene().path + "）");
            return;
        }
        int n = 0;
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.name.Contains("OpeningManager(Clone)") ||
                go.name.Contains("OpeningPanel(Clone)") ||
                go.name == "DialogueCanvas")
            {
                Object.DestroyImmediate(go);
                n++;
            }
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"Removed {n} duplicated dialogue objects");
    }

    [MenuItem("Tools/Loft: Copy Opening Dialogue")]
    static void CopyDialogue()
    {
        var loft = SceneManager.GetActiveScene();

        // 既存の会話オブジェクトは全削除してから1セットだけ作り直す（重複防止）
        var stale = new System.Collections.Generic.List<GameObject>();
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.scene == loft &&
                (go.name.StartsWith("OpeningManager") || go.name.StartsWith("OpeningPanel") ||
                 go.name.StartsWith("DialogueCanvas") || go.name == "OpeningManager(Clone)" ||
                 go.name == "OpeningPanel(Clone)"))
                stale.Add(go);
        foreach (var go in stale)
            if (go != null) Object.DestroyImmediate(go);

        var apt = EditorSceneManager.OpenScene(AptScene, OpenSceneMode.Additive);
        GameObject manager = null, panel = null;
        foreach (var root in apt.GetRootGameObjects())
        {
            if (root.name == "OpeningManager") manager = root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "OpeningPanel") panel = t.gameObject;
        }
        if (manager == null || panel == null)
        {
            EditorSceneManager.CloseScene(apt, true);
            Debug.LogError("OpeningManager/OpeningPanel not found in " + AptScene);
            return;
        }

        var managerCopy = Object.Instantiate(manager);
        var panelCopy = Object.Instantiate(panel);
        managerCopy.name = "OpeningManager";
        panelCopy.name = "OpeningPanel";
        SceneManager.MoveGameObjectToScene(managerCopy, loft);
        SceneManager.MoveGameObjectToScene(panelCopy, loft);
        EditorSceneManager.CloseScene(apt, true);

        // Canvasが無ければ作成
        if (panelCopy.GetComponentInParent<Canvas>() == null)
        {
            var canvasGo = new GameObject("DialogueCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            panelCopy.transform.SetParent(canvasGo.transform, false);
        }

        // 全画面黒背景→透明に（部屋が見える）
        var img = panelCopy.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
        {
            var c = img.color;
            c.a = 0f;
            img.color = c;
            img.raycastTarget = false;
        }

        // ADV風の下部会話バー＋名前ボックスを構築
        var dialogueTMP = panelCopy.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        var bar = panelCopy.transform.Find("DialogueBar") as RectTransform;
        if (bar == null)
        {
            var barGo = new GameObject("DialogueBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bar = (RectTransform)barGo.transform;
            bar.SetParent(panelCopy.transform, false);
            bar.SetSiblingIndex(0); // テキストより背面に
        }
        bar.anchorMin = new Vector2(0, 0);
        bar.anchorMax = new Vector2(1, 0);
        bar.pivot = new Vector2(0.5f, 0);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(0, 220);
        var barImg = bar.GetComponent<UnityEngine.UI.Image>();
        barImg.color = new Color(0f, 0f, 0f, 0.72f);
        barImg.raycastTarget = false;

        // 本文をバーの中へ
        var textRt = (RectTransform)dialogueTMP.transform;
        textRt.SetParent(bar, false);
        textRt.anchorMin = new Vector2(0, 0);
        textRt.anchorMax = new Vector2(1, 1);
        textRt.offsetMin = new Vector2(90, 35);
        textRt.offsetMax = new Vector2(-90, -25);

        // 名前ボックス
        var nameBox = bar.Find("NameBox") as RectTransform;
        if (nameBox == null)
        {
            var nbGo = new GameObject("NameBox", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            nameBox = (RectTransform)nbGo.transform;
            nameBox.SetParent(bar, false);
        }
        nameBox.anchorMin = new Vector2(0, 1);
        nameBox.anchorMax = new Vector2(0, 1);
        nameBox.pivot = new Vector2(0, 1);
        nameBox.anchoredPosition = new Vector2(80, 12);
        nameBox.sizeDelta = new Vector2(220, 50);
        var nbImg = nameBox.GetComponent<UnityEngine.UI.Image>();
        nbImg.color = new Color(0.05f, 0.05f, 0.06f, 1f);
        nbImg.raycastTarget = false;

        var nameTMP = nameBox.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if (nameTMP == null)
        {
            var ntGo = new GameObject("NameText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            ntGo.transform.SetParent(nameBox, false);
            nameTMP = ntGo.GetComponent<TMPro.TextMeshProUGUI>();
        }
        var ntRt = (RectTransform)nameTMP.transform;
        ntRt.anchorMin = Vector2.zero;
        ntRt.anchorMax = Vector2.one;
        ntRt.offsetMin = Vector2.zero;
        ntRt.offsetMax = Vector2.zero;
        nameTMP.font = dialogueTMP.font;
        nameTMP.text = "レン";
        nameTMP.fontSize = 30;
        nameTMP.color = Color.white;
        nameTMP.alignment = TMPro.TextAlignmentOptions.Center;
        nameTMP.raycastTarget = false;

        // 続きマーカー ▼
        var mark = bar.Find("NextMark") as RectTransform;
        if (mark == null)
        {
            var mkGo = new GameObject("NextMark", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            mark = (RectTransform)mkGo.transform;
            mark.SetParent(bar, false);
        }
        mark.anchorMin = new Vector2(1, 0);
        mark.anchorMax = new Vector2(1, 0);
        mark.pivot = new Vector2(1, 0);
        mark.anchoredPosition = new Vector2(-30, 10);
        mark.sizeDelta = new Vector2(40, 30);
        var mkTMP = mark.GetComponent<TMPro.TextMeshProUGUI>();
        mkTMP.font = dialogueTMP.font;
        mkTMP.text = "▼";
        mkTMP.fontSize = 22;
        mkTMP.color = new Color(1f, 1f, 1f, 0.8f);
        mkTMP.alignment = TMPro.TextAlignmentOptions.Center;
        mkTMP.raycastTarget = false;

        // 参照を張り替え
        var player = GameObject.Find("Player");
        MonoBehaviour od = null;
        foreach (var mb in managerCopy.GetComponents<MonoBehaviour>())
            if (mb.GetType().Name == "OpeningDialogue") od = mb;
        var so = new SerializedObject(od);
        so.FindProperty("openingPanel").objectReferenceValue = panelCopy;
        so.FindProperty("dialogueText").objectReferenceValue =
            panelCopy.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        so.FindProperty("playerObject").objectReferenceValue = player;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(loft);
        Debug.Log("Loft: opening dialogue ready (manager + panel + canvas, alpha=0.55)");
    }

    [MenuItem("Tools/Loft: Build Perimeter Wall")]
    static void BuildWall()
    {
        var old = GameObject.Find("PerimeterWall");
        if (old != null) Object.DestroyImmediate(old);
        var parent = new GameObject("PerimeterWall");

        // マテリアル：白プラスター + 黒（既存の塀と同じ白×黒）
        const string matDir = "Assets/Materials/loft-18-mini-office-venvironment/materials";
        var white = AssetDatabase.LoadAssetAtPath<Material>(matDir + "/Material.001.mat"); // 白プラスター
        var black = AssetDatabase.LoadAssetAtPath<Material>(matDir + "/wall_black.mat");
        if (black == null)
        {
            black = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            black.SetColor("_BaseColor", new Color(0.09f, 0.09f, 0.10f));
            black.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(black, matDir + "/wall_black.mat");
        }

        // 外の植木すべてを囲む外縁（上=白、下=黒い帯 — 既存の塀と同じ模様）
        const float minX = -16f, maxX = 26f, minZ = -17f, maxZ = 26f;
        const float h = 3.8f, t = 0.2f, baseH = 1.5f, y0 = -0.95f; // 既存の塀(Cube.034系: -0.95〜2.85)と同じ高さ
        BuildSide(parent, minX, minZ, maxX, minZ, y0, h, t, baseH, white, black); // 北
        BuildSide(parent, minX, maxZ, maxX, maxZ, y0, h, t, baseH, white, black); // 南
        BuildSide(parent, minX, minZ, minX, maxZ, y0, h, t, baseH, white, black); // 西
        BuildSide(parent, maxX, minZ, maxX, maxZ, y0, h, t, baseH, white, black); // 東

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Loft: perimeter wall built (white top + black band)");
    }

    static void BuildSide(GameObject parent, float x1, float z1, float x2, float z2,
                          float y0, float h, float t, float baseH, Material white, Material black)
    {
        var dir = new Vector3(x2 - x1, 0, z2 - z1);
        float len = dir.magnitude + t * 2f; // コーナーで重なるよう両端に伸ばす
        var mid = new Vector3((x1 + x2) / 2, 0, (z1 + z2) / 2);
        bool alongX = Mathf.Abs(dir.x) > Mathf.Abs(dir.z);

        // 下の黒い帯
        var lo = alongX ? new Vector3(len, baseH, t) : new Vector3(t, baseH, len);
        MakeWall(parent, mid + new Vector3(0, y0 + baseH / 2, 0), lo, black);
        // 上の白い壁
        float topH = h - baseH;
        var hi = alongX ? new Vector3(len, topH, t) : new Vector3(t, topH, len);
        MakeWall(parent, mid + new Vector3(0, y0 + baseH + topH / 2, 0), hi, white);
    }

    static void MakeWall(GameObject parent, Vector3 pos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(parent.transform);
        go.transform.position = pos;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    [MenuItem("Tools/Loft: Fixup Current Scene")]
    static void Fixup()
    {
        var env = GameObject.Find("LoftEnvironment");
        if (env == null) { Debug.LogError("LoftEnvironment not found in open scene"); return; }

        env.transform.localScale = Vector3.one * EnvScale;

        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional)
            {
                l.shadowBias = 0.02f;
                l.shadowNormalBias = 1.2f;
            }

        int mats = 0;
        var seen = new System.Collections.Generic.HashSet<Material>();
        foreach (var mr in env.GetComponentsInChildren<Renderer>(true))
            foreach (var m in mr.sharedMaterials)
                if (m != null && seen.Add(m))
                {
                    if (m.HasProperty("_Smoothness")) { m.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), 0.2f)); mats++; }
                    if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0f);
                    EditorUtility.SetDirty(m);
                }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(env.scene);
        Debug.Log($"Loft fixup done: scale={EnvScale}, materials adjusted={mats}");
    }

    [MenuItem("Tools/Create Loft Office Scene")]
    static void Create()
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null) { Debug.LogError("FBX not found: " + FbxPath); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var env = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        env.name = "LoftEnvironment";
        env.transform.position = Vector3.zero;
        env.transform.localScale = Vector3.one * EnvScale;

        int cols = 0;
        foreach (var mf in env.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.GetComponent<Collider>() == null)
            {
                mf.gameObject.AddComponent<MeshCollider>();
                cols++;
            }
        }

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.color = new Color(1f, 0.96f, 0.88f);
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var apt = EditorSceneManager.OpenScene(AptScene, OpenSceneMode.Additive);
        var player = FindRoot(apt, "Player");
        if (player != null)
        {
            SceneManager.MoveGameObjectToScene(player, scene);
            player.transform.position = new Vector3(0f, 2f, 0f);
        }
        else
        {
            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            var c = cam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = new Vector3(0f, 1.6f, 5f);
            cam.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }
        EditorSceneManager.CloseScene(apt, true);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, OutScene);
        Debug.Log($"Created {OutScene} (MeshColliders={cols}, Player={(player != null ? "copied" : "not found")})");
    }

    static GameObject FindRoot(Scene s, string name)
    {
        foreach (var go in s.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }
}
