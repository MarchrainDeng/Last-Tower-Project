using System.Collections;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  E04 ChargeEnemy（突進・地上）
//  スポーン → 近接より速く走って近づく → 塔の一番下に体当たり
//  （塔のHPが減る＋塔に横向きの力）→ 少し後ろへ跳ね返る → もう一度体当たり
//  速さ・攻撃力は EnemyStatsHolder（moveSpeed / attackDamage / stopX）で設定
// ═══════════════════════════════════════════════════════════════════
public class ChargeEnemy : CommonEnemyBase
{
    [Header("── 体当たり ──────────────────────")]
    [Tooltip("塔の下の方のブロックに加える横向きの力（Impulse）。塔が少し揺れる程度に調整")]
    public float bumpForce = 8f;
    [Tooltip("塔の一番下から何マス上までのブロックに力を加えるか")]
    public float bumpAffectHeightCells = 2f;
    [Tooltip("体当たり時にカメラを揺らす")]
    public bool shakeCamera = true;

    [Header("── 跳ね返り ──────────────────────")]
    public float knockbackCells = 2f;
    public float knockbackDuration = 0.35f;
    public float knockbackHopHeight = 0.4f;
    [Tooltip("跳ね返ったあと、次に走り出すまでの待ち時間")]
    public float waitAfterKnockback = 0.4f;

    protected override IEnumerator BehaviorLoop()
    {
        float baseY = transform.position.y;
        float hitX = StopX(0f);

        while (TowerAlive)
        {
            // ① 走って近づく
            while (Mathf.Abs(transform.position.x - hitX) > 0.05f)
            {
                float x = Mathf.MoveTowards(transform.position.x, hitX, stats.moveSpeed * Time.deltaTime);
                transform.position = new Vector3(x, baseY, transform.position.z);
                yield return null;
            }

            // ② 体当たり
            Bump();

            // ③ 少し後ろへ跳ね返る
            float startX = transform.position.x;
            float backX = hitX + Side * knockbackCells * Cell;
            float t = 0f;
            while (t < knockbackDuration)
            {
                t += Time.deltaTime;
                float r = Mathf.Clamp01(t / knockbackDuration);
                float x = Mathf.Lerp(startX, backX, 1f - (1f - r) * (1f - r));
                float y = baseY + Mathf.Sin(r * Mathf.PI) * knockbackHopHeight;
                transform.position = new Vector3(x, y, transform.position.z);
                yield return null;
            }
            transform.position = new Vector3(backX, baseY, transform.position.z);

            yield return new WaitForSeconds(waitAfterKnockback);
        }
    }

    void Bump()
    {
        towerHP.TakeDamage(stats.attackDamage);
        PlayAttackSE();

        if (shakeCamera && Camera.main != null)
            Camera.main.GetComponent<CameraShake>()?.Shake();

        if (!TowerQuery.TryGetBottomY(TowerX, out float bottomY)) return;
        float limitY = bottomY + bumpAffectHeightCells * Cell;
        Vector2 force = new Vector2(-Side * bumpForce, 0f); // 敵がいる側から塔の反対側へ押す

        foreach (var block in TowerQuery.GetLandedBlocks(TowerX))
        {
            var rb = block.GetComponent<Rigidbody2D>();
            if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic) continue;

            foreach (var cell in TowerQuery.GetCells(block))
            {
                if (cell.position.y > limitY) continue;
                rb.AddForceAtPosition(force, cell.position, ForceMode2D.Impulse);
                break; // 1ピースにつき1回
            }
        }
    }
}
