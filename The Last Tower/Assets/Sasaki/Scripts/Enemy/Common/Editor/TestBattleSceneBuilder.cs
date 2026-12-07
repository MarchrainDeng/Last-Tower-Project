using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// ═══════════════════════════════════════════════════════════════════
//  TestBattleSceneBuilder
//  MainScene をコピーして、共通の敵を試せる TestBattle シーンを作る
//  メニュー： Tools > Last Tower > テストバトルシーンを作成
//  ・EnemySpawner は止めて、TestEnemySpawnPanel（左上のUI）から敵を出す
//  ・ボスは出ない（BossManager の出現時間を極端に長くする）
//  ・作成先： Assets/Sasaki/Scene/TestBattle.unity
// ═══════════════════════════════════════════════════════════════════
public static class TestBattleSceneBuilder
{
    const string SourceScene = "Assets/Scenes/MainScene.unity";
    const string TestScene = "Assets/Sasaki/Scene/TestBattle.unity";
    const string PrefabDir = "Assets/Sasaki/Prefabs/CommonEnemy";
    const string CoreBlockPrefab = "Assets/Prefabs/SpecialBlock/CoreBlock.prefab";
    static readonly Vector3 CoreBlockPosition = new Vector3(0.0009070337f, -4.14f, 0f);

    static readonly string[] EnemyOrder =
    {
        "E04_ChargeEnemy", "E05_SplitEnemy", "E06_InkEnemy", "E07_ZigzagEnemy",
        "E08_CrawlerEnemy", "E09_BomberEnemy", "E10_ArcherEnemy", "E11_HookEnemy",
        "E05_SplitEnemySmall",
    };

    // 初回だけ自動で作る（シーンがまだ無いとき）
    [InitializeOnLoadMethod]
    static void AutoBuildOnce()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScene) != null) return;
            if (!AssetDatabase.IsValidFolder(PrefabDir)) return;
            Build();
        };
    }

    [MenuItem("Tools/Last Tower/テストバトルシーンを作成")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScene) != null)
        {
            if (!EditorUtility.DisplayDialog("テストバトルシーン",
                    "TestBattle.unity を MainScene から作り直します（手で変えた内容は消えます）。", "作り直す", "やめる"))
                return;
            // 開いていたら閉じる
            var opened = SceneManager.GetSceneByPath(TestScene);
            if (opened.IsValid() && opened.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    Debug.LogWarning("[TestBattleSceneBuilder] TestBattle を開いたままでは作り直せません。別のシーンを開いてから実行してください。");
                    return;
                }
                EditorSceneManager.CloseScene(opened, true);
            }
            AssetDatabase.DeleteAsset(TestScene);
        }

        if (!AssetDatabase.CopyAsset(SourceScene, TestScene))
        {
            Debug.LogError($"[TestBattleSceneBuilder] {SourceScene} のコピーに失敗しました");
            return;
        }

        // 今開いているシーンを邪魔しないよう、追加で開いて編集→保存→閉じる
        var scene = EditorSceneManager.OpenScene(TestScene, OpenSceneMode.Additive);
        try
        {
            Setup(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (SceneManager.sceneCount > 1)
                EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[TestBattleSceneBuilder] {TestScene} を作成しました");
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScene));
    }

    static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

    static void Setup(Scene scene)
    {
        var spawner = Find<EnemySpawner>(scene);
        if (spawner == null)
        {
            Debug.LogError("[TestBattleSceneBuilder] シーンに EnemySpawner がありません");
            return;
        }

        // 通常の自動出現は止める（Start が呼ばれないので SpawnLoop も動かない）
        spawner.enabled = false;
        EditorUtility.SetDirty(spawner);

        // ボスは出さない
        var boss = Find<BossManager>(scene);
        if (boss != null)
        {
            var so = new SerializedObject(boss);
            so.FindProperty("spawnDelay").floatValue = 999999f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 電気の元になるコアブロックを置く（Stage_01_1 と同じ配置）
        // 土台の絵（台座-38）に描かれた扇風機の箱にぴったり重なる位置。絵がコアの見た目を兼ねる
        // MainScene には置かれていないため、無いと最初からどのブロックも通電しない
        var core = AssetDatabase.LoadAssetAtPath<GameObject>(CoreBlockPrefab);
        if (core != null)
        {
            var coreGo = (GameObject)PrefabUtility.InstantiatePrefab(core, scene);
            coreGo.name = "CoreBlock";
            coreGo.transform.position = CoreBlockPosition;
            var move = coreGo.GetComponent<BlockMoveController>();
            if (move != null) move.enabled = false; // プレイヤーが動かせないようにする
            var landing = coreGo.GetComponent<BlockLanding>();
            if (landing != null) landing.disableLandingEffects = true;

            // 土台の扇風機の当たり判定（Col1）は CoreBlock と重なって押し出してしまうので切る
            // （Stage_01_1 と同じ。CoreBlock がその場所の当たり判定を受け持つ）
            var col1 = scene.GetRootGameObjects()
                            .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                            .FirstOrDefault(t => t.name == "Col1");
            if (col1 != null) col1.gameObject.SetActive(false);
            else Debug.LogWarning("[TestBattleSceneBuilder] 土台の Col1 が見つかりません");
        }
        else Debug.LogWarning($"[TestBattleSceneBuilder] {CoreBlockPrefab} が見つかりません");

        // テストパネル
        var go = new GameObject("TestEnemySpawnPanel");
        SceneManager.MoveGameObjectToScene(go, scene);
        var panel = go.AddComponent<TestEnemySpawnPanel>();
        panel.towerHP = spawner.towerHP;
        panel.towerObject = spawner.towerObject;
        panel.spawnPointL = spawner.spawnPointL;
        panel.spawnPointR = spawner.spawnPointR;
        panel.enemyPrefabs.Clear();
        foreach (var name in EnemyOrder)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");
            if (p != null) panel.enemyPrefabs.Add(p);
            else Debug.LogWarning($"[TestBattleSceneBuilder] {name}.prefab が見つかりません");
        }
        EditorUtility.SetDirty(panel);
    }
}
