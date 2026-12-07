using UnityEngine;

/*
----------------------------------------
【功能 / 機能】
处理敌人生命值相关事件

敵のライフ値に関するイベントを処理する

【负责人 / 担当】
Deng Guangpeng
トウ　コウホウ

【创建日期 / 作成日】
2026/07/08

---------------------------------------
*/

public class EnemyHealth : MonoBehaviour
{
    // 敌人属性
    // 敵ステータス
    private EnemyStatsHolder statsHolder;

    // すでに死亡処理を実行したか
    // Destroy(gameObject) は実際には同フレーム末に反映されるため、
    // ガードが無いと同じフレームの複数ヒットで Die() が複数回走り、
    // 撃破数が多重にカウントされてしまう
    private bool isDead = false;

    [Header("── 死亡演出 ──────────────────────")]
    public GameObject deathEffectPrefab;
    public float deathEffectDuration = 2f;
    [Tooltip("死亡演出のうち、フェードアウトに使う時間（deathEffectDurationの範囲内）")]
    public float deathEffectFadeDuration = 0.6f;

    // 追加：倒されたときに呼ばれるイベント（分裂する敵などが使う）
    public event System.Action<EnemyHealth> OnDied;

    public bool IsDead => isDead;

    private void Awake()
    {
        // 获取敌人属性
        // 敵ステータスを取得する
        statsHolder = GetComponent<EnemyStatsHolder>();
    }

    /// <summary>
    /// 受到伤害
    /// ダメージを受ける
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (statsHolder == null)
            return;

        // すでに死亡処理済みなら何もしない（撃破数の多重カウント防止）
        if (isDead)
            return;

        // 扣除生命值
        // HPを減少させる
        statsHolder.stats.HP -= damage;

        // 防止生命值小于0
        // HPが0未満にならないようにする
        statsHolder.stats.HP = Mathf.Max(0, statsHolder.stats.HP);

        //Debug.Log($"Enemy HP : {statsHolder.stats.HP}");

        // 判断是否死亡
        // 死亡判定
        if (statsHolder.stats.HP <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// 敌人死亡
    /// 敵が死亡する
    /// </summary>
    private void Die()
    {
        // 二重実行防止
        if (isDead)
            return;

        isDead = true;

        // 追加：撃破数をカウント
        if (GameStatsManager.Instance != null)
            GameStatsManager.Instance.OnEnemyDefeated();
        // TODO：以后播放死亡动画、掉落金币等
        // TODO：今後、死亡アニメーションやドロップ処理などを追加

        // 追加：死亡SEを鳴らす
        var enemyBase = GetComponent<EnemyBase>();
        if (enemyBase != null)
            enemyBase.PlayDeathSE();

        // 死亡演出を生成して親から切り離す
        if (deathEffectPrefab != null)
        {
            var effect = Instantiate(deathEffectPrefab, transform.position, transform.rotation);
            effect.transform.SetParent(null);

            // 追加：即座に消すのではなく、徐々に透明度を上げてフェードアウトさせてから破棄する
            var fader = effect.GetComponent<DeathEffectFadeOut>();
            if (fader == null)
                fader = effect.AddComponent<DeathEffectFadeOut>();

            fader.fadeDuration = Mathf.Clamp(deathEffectFadeDuration, 0f, deathEffectDuration);
            fader.holdDuration = Mathf.Max(0f, deathEffectDuration - fader.fadeDuration);
        }

        // 追加：死亡イベント通知（分裂など）
        OnDied?.Invoke(this);

        Destroy(gameObject);
        Debug.Log(gameObject + " is dead.");
    }
}
