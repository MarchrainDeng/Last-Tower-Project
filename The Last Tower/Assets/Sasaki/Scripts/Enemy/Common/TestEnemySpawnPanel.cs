using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// テストバトル用の敵出現パネル（画面左上のデバッグUI）
/// - ボタン or 数字キー(1〜9)で左から出す / Shift+数字で右から出す
/// - 自動出現のON/OFF、タワー無敵、全滅、時間倍率
/// </summary>
public class TestEnemySpawnPanel : MonoBehaviour
{
    [Header("── 参照 ────────────────────────")]
    public TowerHP towerHP;
    public Transform towerObject;
    public Transform spawnPointL;
    public Transform spawnPointR;

    [Header("── 出せる敵 ────────────────────")]
    public List<GameObject> enemyPrefabs = new();

    [Header("── 自動出現 ────────────────────")]
    public bool autoSpawn = false;
    public float autoSpawnInterval = 4f;

    [Header("── その他 ──────────────────────")]
    public bool invincibleTower = true;
    public bool showPanel = true;

    float autoTimer;
    int autoIndex = -1; // -1 = ランダム
    Vector2 scroll;
    readonly float[] timeScales = { 0.5f, 1f, 2f, 4f };

    void Update()
    {
        if (invincibleTower && towerHP != null)
            towerHP.currentHP = towerHP.maxHP;

        // ボタンを押せるようにカーソルを出しておく
        if (showPanel) Cursor.visible = true;

        HandleKeys();

        if (autoSpawn && enemyPrefabs.Count > 0)
        {
            autoTimer += Time.deltaTime;
            if (autoTimer >= autoSpawnInterval)
            {
                autoTimer = 0f;
                int i = autoIndex >= 0 ? autoIndex : Random.Range(0, enemyPrefabs.Count);
                Spawn(i, Random.value < 0.5f);
            }
        }
    }

    void HandleKeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.f1Key.wasPressedThisFrame) showPanel = !showPanel;

        bool right = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        for (int i = 0; i < digits.Length && i < enemyPrefabs.Count; i++)
        {
            if (kb[digits[i]].wasPressedThisFrame) Spawn(i, right);
        }
        if (kb.kKey.wasPressedThisFrame) KillAll();
    }

    public void Spawn(int index, bool fromRight)
    {
        if (index < 0 || index >= enemyPrefabs.Count) return;
        var prefab = enemyPrefabs[index];
        var point = fromRight ? spawnPointR : spawnPointL;
        if (prefab == null || point == null) return;

        var go = Instantiate(prefab, point.position, Quaternion.identity);

        // EnemySpawnerと同じく、右から出す時は左右反転
        if (fromRight)
        {
            var s = go.transform.localScale;
            s.x = -Mathf.Abs(s.x);
            go.transform.localScale = s;
        }

        EnemyBase enemy = null;
        foreach (var mb in go.GetComponents<MonoBehaviour>())
            if (mb is EnemyBase eb) { enemy = eb; break; }
        var stats = go.GetComponent<EnemyStatsHolder>();
        if (enemy == null || stats == null)
        {
            Debug.LogWarning($"[TestEnemySpawnPanel] {prefab.name} に EnemyBase / EnemyStatsHolder がありません");
            return;
        }
        enemy.Init(stats.stats, towerHP, towerObject);
    }

    public void KillAll()
    {
        foreach (var h in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            if (!h.IsDead) h.TakeDamage(999999f);
    }

    void OnGUI()
    {
        if (!showPanel)
        {
            GUI.Label(new Rect(10, 10, 300, 24), "F1: テストパネル表示");
            return;
        }

        float scale = Mathf.Max(1f, Screen.height / 1080f);
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        GUILayout.BeginArea(new Rect(10, 10, 360, Screen.height / scale - 20), GUI.skin.box);
        GUILayout.Label("<b>テストバトル</b>  (F1で隠す)", new GUIStyle(GUI.skin.label) { richText = true });
        GUILayout.Label("数字キー: 左から / Shift+数字: 右から / K: 全滅");

        scroll = GUILayout.BeginScrollView(scroll);
        for (int i = 0; i < enemyPrefabs.Count; i++)
        {
            var p = enemyPrefabs[i];
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{(i < 9 ? (i + 1).ToString() : " ")}  {(p != null ? p.name : "(なし)")}", GUILayout.Width(220));
            if (GUILayout.Button("← 左")) Spawn(i, false);
            if (GUILayout.Button("右 →")) Spawn(i, true);
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();

        GUILayout.Space(6);
        autoSpawn = GUILayout.Toggle(autoSpawn, $" 自動出現（{autoSpawnInterval:0.0}秒ごと）");
        autoSpawnInterval = GUILayout.HorizontalSlider(autoSpawnInterval, 0.5f, 10f);
        GUILayout.BeginHorizontal();
        GUILayout.Label("自動の敵:", GUILayout.Width(70));
        string autoName = autoIndex >= 0 && autoIndex < enemyPrefabs.Count && enemyPrefabs[autoIndex] != null
            ? enemyPrefabs[autoIndex].name : "ランダム";
        if (GUILayout.Button(autoName))
            autoIndex = autoIndex + 1 >= enemyPrefabs.Count ? -1 : autoIndex + 1;
        GUILayout.EndHorizontal();

        invincibleTower = GUILayout.Toggle(invincibleTower, " タワー無敵");

        GUILayout.BeginHorizontal();
        GUILayout.Label($"速度 x{Time.timeScale:0.#}", GUILayout.Width(70));
        foreach (var t in timeScales)
            if (GUILayout.Button($"x{t}")) Time.timeScale = t;
        GUILayout.EndHorizontal();

        if (GUILayout.Button("敵を全滅 (K)")) KillAll();

        GUILayout.EndArea();
        GUI.matrix = old;
    }
}
