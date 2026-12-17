using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// ラボの説明の枠に出す「ゲーム画面」を撮る
/// MainScene を開き、コアの上に実際の特殊ブロックのプレハブを積んだ場面を組んで、ゲームのカメラ設定で撮る
/// 撮った画像は Assets/Story/Lab/Art/Shot_<id>.png（ラボのビルダーが読み込む）
/// MainScene は保存しない（撮り終わったら開き直す）
/// メニュー Tools/Story/Capture Lab Shots
/// </summary>
public static class LabShotCapture
{
    const string MainScenePath = "Assets/Scenes/MainScene.unity";
    const string ArtDir = "Assets/Story/Lab/Art";
    const int ShotWidth = 1000, ShotHeight = 580;   // 説明の枠（500x290）の2倍
    static readonly Vector3 CorePosition = new Vector3(0.0009070337f, -4.14f, 0f);   // TestBattle・Stage_01_1 と同じ

    const string CorePrefab = "Assets/Prefabs/SpecialBlock/CoreBlock.prefab";
    const string BoostPrefab = "Assets/Prefabs/SpecialBlock/StickyBlock.prefab";   // 中身は強化ブロック（攻撃速度アップ）
    const string FixedPrefab = "Assets/Prefabs/SpecialBlock/FixedBlock.prefab";
    const string StickySprite = "Assets/Sprites/SpecialBlock/StickyBlock.png";
    const string BoostSprite = "Assets/Sprites/SpecialBlock/強化ブロック.png";
    const string PowerPrefab = "Assets/Prefabs/PowerBlock/PowerBlock_1.prefab";
    const string PowerPrefab2 = "Assets/Prefabs/PowerBlock/PowerBlock_3.prefab";
    const string AttackPrefab = "Assets/Prefabs/AttackBlock/AttackBlock_1.prefab";
    const string AttackPrefab2 = "Assets/Prefabs/AttackBlock/AttackBlock_2.prefab";

    [MenuItem("Tools/Story/Capture Lab Shots")]
    public static void CaptureFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string previous = EditorSceneManager.GetActiveScene().path;
        var log = new StringBuilder();
        CaptureAll(log, false);
        if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        Debug.Log("[LabShotCapture]\n" + log);
    }

    /// <summary>全部のブロックを撮る。survey なら元のカメラの全景も Temp/ に撮る</summary>
    public static void CaptureAll(StringBuilder log, bool survey)
    {
        EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        Directory.CreateDirectory(ArtDir);

        var main = Camera.main;
        log.AppendLine($"camera: pos={main.transform.position} ortho={main.orthographic} size={main.orthographicSize} clear={main.clearFlags}");

        // 画面のUIは撮らない
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            c.enabled = false;

        if (survey)
            Render(main, main.transform.position, main.orthographicSize, 1920, 1080, "Temp/lab_survey.png");

        Shoot("sticky", log, main, stage =>
        {
            var core = Place(stage, CorePrefab, CorePosition.x, null, CorePosition);
            float top = Top(core);
            var sticky = Place(stage, BoostPrefab, 0f, top);
            SwapSprite(sticky, BoostSprite, StickySprite);
            RemoveComponent<AttackSpeedBoostBlock>(sticky);
            float top2 = Top(sticky);
            var b = Bounds(sticky);
            Place(stage, PowerPrefab, b.min.x + 0.55f, top2);
            Place(stage, PowerPrefab2, b.max.x - 0.55f, top2);
        });

        Shoot("fixed", log, main, stage =>
        {
            var core = Place(stage, CorePrefab, CorePosition.x, null, CorePosition);
            var fixedBlock = Place(stage, FixedPrefab, 0f, Top(core));
            var b = Bounds(fixedBlock);
            Place(stage, PowerPrefab, b.min.x + 0.3f, b.max.y);
        });

        Shoot("boost", log, main, stage =>
        {
            var core = Place(stage, CorePrefab, CorePosition.x, null, CorePosition);
            var boost = Place(stage, BoostPrefab, 0f, Top(core));
            var b = Bounds(boost);
            Place(stage, AttackPrefab, b.min.x + 0.5f, b.max.y);
            Place(stage, AttackPrefab2, b.max.x - 0.5f, b.max.y);
        });

        Shoot("core", log, main, stage =>
        {
            var core = Place(stage, CorePrefab, CorePosition.x, null, CorePosition);
            var power = Place(stage, PowerPrefab, 0f, Top(core));
            Place(stage, AttackPrefab, 0f, Top(power));
        });
    }

    // ─── 撮影 ───────────────────────────────────────────────────
    static void Shoot(string id, StringBuilder log, Camera main, System.Action<Transform> build)
    {
        var stage = new GameObject("LabShotStage").transform;
        try
        {
            build(stage);
            var b = Bounds(stage.gameObject);
            float aspect = ShotWidth / (float)ShotHeight;
            float size = Mathf.Max(b.extents.y, b.extents.x / aspect) * 1.45f;
            size = Mathf.Max(size, 1.6f);
            // 地面も少し入るよう、中心を少し下げる
            var center = new Vector3(b.center.x, b.center.y - size * 0.12f, main.transform.position.z);
            string path = ArtDir + "/Shot_" + id + ".png";
            Render(main, center, size, ShotWidth, ShotHeight, path);
            ImportShot(path);
            log.AppendLine($"shot {id}: bounds={b} size={size:0.00}");
        }
        finally
        {
            Object.DestroyImmediate(stage.gameObject);
        }
    }

    static void Render(Camera main, Vector3 position, float orthoSize, int w, int h, string path)
    {
        var go = new GameObject("LabShotCamera");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(main);
        cam.transform.position = position;
        cam.orthographicSize = orthoSize;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(go);
    }

    static void ImportShot(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    // ─── 場面を組む ─────────────────────────────────────────────
    // centerX にそろえ、足元を bottomY に置く（at を渡したらその位置にそのまま置く）
    static GameObject Place(Transform stage, string prefabPath, float centerX, float? bottomY, Vector3? at = null)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) throw new System.Exception("prefab not found: " + prefabPath);
        var go = (GameObject)Object.Instantiate(prefab, stage);
        go.name = prefab.name;
        go.transform.rotation = Quaternion.identity;
        if (at.HasValue)
        {
            go.transform.position = at.Value;
            return go;
        }
        go.transform.position = Vector3.zero;
        var b = Bounds(go);
        go.transform.position += new Vector3(centerX - b.center.x, bottomY.Value - b.min.y, 0f);
        return go;
    }

    static float Top(GameObject go) => Bounds(go).max.y;

    static Bounds Bounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<SpriteRenderer>();
        bool any = false;
        var b = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in renderers)
        {
            if (!r.enabled || r.sprite == null) continue;
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static void SwapSprite(GameObject go, string fromPath, string toPath)
    {
        var from = AssetDatabase.LoadAssetAtPath<Sprite>(fromPath);
        var to = AssetDatabase.LoadAssetAtPath<Sprite>(toPath);
        foreach (var r in go.GetComponentsInChildren<SpriteRenderer>())
            if (r.sprite == from) r.sprite = to;
    }

    static void RemoveComponent<T>(GameObject go) where T : Component
    {
        foreach (var c in go.GetComponentsInChildren<T>())
            Object.DestroyImmediate(c);
    }
}
