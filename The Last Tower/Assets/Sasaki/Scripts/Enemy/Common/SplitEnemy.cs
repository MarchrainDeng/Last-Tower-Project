using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  E05 SplitEnemy（分裂・地上）
//  近接と同じ動きで近づき塔を殴る → HPが0になると、その場で小さい敵2体に分かれる
//  小さい敵は smallEnemyPrefab（MeleeEnemy＋EnemyStatsHolder）。これ以上は分裂しない
// ═══════════════════════════════════════════════════════════════════
public class SplitEnemy : MeleeEnemy
{
    [Header("── 分裂 ──────────────────────────")]
    public GameObject smallEnemyPrefab;
    public int splitCount = 2;
    [Tooltip("分裂した敵どうしの横の間隔")]
    public float splitSpacing = 0.6f;

    protected override void OnInit()
    {
        base.OnInit();
        var health = GetComponent<EnemyHealth>();
        if (health != null) health.OnDied += HandleDied;
    }

    void HandleDied(EnemyHealth _)
    {
        if (smallEnemyPrefab == null || towerHP == null || towerHP.IsDead) return;

        var mySr = GetComponent<SpriteRenderer>();
        float bottomY = mySr != null ? mySr.bounds.min.y : transform.position.y;
        float facing = Mathf.Sign(transform.localScale.x);

        for (int i = 0; i < splitCount; i++)
        {
            float offsetX = (i - (splitCount - 1) * 0.5f) * splitSpacing;
            var go = Instantiate(smallEnemyPrefab, transform.position + new Vector3(offsetX, 0f, 0f), Quaternion.identity);

            // 向きを親に合わせる
            var s = go.transform.localScale;
            s.x = Mathf.Abs(s.x) * facing;
            go.transform.localScale = s;

            // 足元の高さを親にそろえる
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null)
                go.transform.position += new Vector3(0f, bottomY - sr.bounds.min.y, 0f);

            var enemy = go.GetComponent<EnemyBase>();
            var holder = go.GetComponent<EnemyStatsHolder>();
            if (enemy != null && holder != null)
                enemy.Init(holder.stats, towerHP, towerTransform);
        }
    }
}
