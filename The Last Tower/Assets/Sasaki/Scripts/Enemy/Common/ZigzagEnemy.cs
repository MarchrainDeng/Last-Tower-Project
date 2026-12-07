using System.Collections;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  E07 ZigzagEnemy（ジグザグ・飛行）
//  上下に大きく揺れながら塔へ近づく → 塔に体当たり（塔のHPが減る）→ 消える
//  速さ・攻撃力は EnemyStatsHolder（moveSpeed / attackDamage）で設定
// ═══════════════════════════════════════════════════════════════════
public class ZigzagEnemy : CommonEnemyBase
{
    [Header("── ジグザグ ──────────────────────")]
    [Tooltip("上下の揺れ幅（マス）")]
    public float swingCells = 3f;
    [Tooltip("1秒あたりの上下の往復回数")]
    public float swingFrequency = 0.8f;
    [Tooltip("ブロックに当たったとみなす半径")]
    public float hitRadius = 0.35f;

    float startY;
    float phase;

    protected override void OnCommonInit()
    {
        startY = RandomFlightY();
        transform.position = new Vector3(transform.position.x, startY, transform.position.z);
        phase = Random.value * Mathf.PI * 2f;
    }

    protected override IEnumerator BehaviorLoop()
    {
        float startX = transform.position.x;
        float baseX = startX;
        float amplitude = swingCells * Cell;

        while (TowerAlive)
        {
            // 目標：塔の一番上（ブロックがなければ塔の少し上）
            Vector2 target = TowerQuery.TryGetTopCell(TowerX, out var top, out _)
                ? (Vector2)top.position
                : (Vector2)towerTransform.position + Vector2.up;

            baseX = Mathf.MoveTowards(baseX, target.x, stats.moveSpeed * Time.deltaTime);
            float total = Mathf.Abs(target.x - startX);
            float progress = total > 0.01f ? 1f - Mathf.Abs(target.x - baseX) / total : 1f;
            float baseY = Mathf.Lerp(startY, target.y, progress);

            phase += Time.deltaTime * swingFrequency * Mathf.PI * 2f;
            float y = baseY + Mathf.Sin(phase) * amplitude;
            transform.position = new Vector3(baseX, y, transform.position.z);

            // ブロックに当たった or 塔の中心まで来た
            bool hitBlock = false;
            foreach (var col in Physics2D.OverlapCircleAll(transform.position, hitRadius, TowerQuery.BlockLayerMask))
            {
                if (TowerQuery.GetLandedBlockFromCollider(col) != null) { hitBlock = true; break; }
            }

            if (hitBlock || Mathf.Abs(baseX - target.x) < 0.05f)
            {
                Ram();
                yield break;
            }
            yield return null;
        }
    }

    void Ram()
    {
        towerHP.TakeDamage(stats.attackDamage);

        // 自分はすぐ消えるので、SEはSFXManager側で鳴らす
        if (SFXManager.Instance != null && attackSE != null) SFXManager.Instance.PlaySFX(attackSE);
        else PlayAttackSE();
        if (Camera.main != null) Camera.main.GetComponent<CameraShake>()?.Shake();
        Destroy(gameObject); // 体当たりしたら消える（撃破数には数えない）
    }
}
