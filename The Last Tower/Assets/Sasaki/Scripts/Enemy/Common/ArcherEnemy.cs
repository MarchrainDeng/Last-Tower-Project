using System.Collections;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  E10 ArcherEnemy（弓兵・地上）
//  塔から離れた位置まで歩いて止まる → 塔の中段の高さに水平に矢を撃つ
//  → 矢は最初に当たったブロックで止まる（塔のHPが減る）
//    攻撃ブロックに当たった場合は、その攻撃ブロックが少しの間止まる
//  → 少し待って次の矢
//  矢のダメージは EnemyStatsHolder の attackDamage
// ═══════════════════════════════════════════════════════════════════
public class ArcherEnemy : CommonEnemyBase
{
    [Header("── 位置 ──────────────────────────")]
    [Tooltip("止まる距離（近接の停止位置からさらに何マス外側か）")]
    public float stopDistanceCells = 8f;

    [Header("── 矢 ────────────────────────────")]
    public Sprite arrowSprite;
    [Tooltip("矢を撃つ高さ（地面から何マス）。弓兵ごとにこの範囲でランダム")]
    public Vector2 shootHeightCellsRange = new Vector2(2f, 6f);
    public float fireInterval = 4f;
    public float firstFireDelay = 0.6f;
    public float arrowSpeed = 10f;
    public float attackBlockDisableDuration = 3f;
    public Color disabledTint = new Color(0.35f, 0.35f, 0.35f, 1f);

    float shootY;

    protected override void OnCommonInit()
    {
        float groundY = FindGroundY(transform.position.x, transform.position.y, VisualBottomY());
        shootY = groundY + Random.Range(shootHeightCellsRange.x, shootHeightCellsRange.y) * Cell;
    }

    protected override IEnumerator BehaviorLoop()
    {
        var dest = new Vector2(StopX(stopDistanceCells), transform.position.y);
        while (!ReachedTarget(dest, 0.05f))
        {
            MoveToward(dest, stats.moveSpeed);
            yield return null;
        }

        yield return new WaitForSeconds(firstFireDelay);
        while (TowerAlive)
        {
            Shoot();
            yield return new WaitForSeconds(fireInterval);
        }
    }

    void Shoot()
    {
        PlayAttackSE();
        var pos = new Vector3(transform.position.x, shootY, 0f);
        var sr = CreateSpriteObject("Arrow", arrowSprite, pos, 20, 0.8f);
        var arrow = sr.gameObject.AddComponent<EnemyArrow>();
        arrow.direction = new Vector2(-Side, 0f);
        arrow.speed = arrowSpeed;
        arrow.damage = stats.attackDamage;
        arrow.towerHP = towerHP;
        arrow.disableDuration = attackBlockDisableDuration;
        arrow.disabledTint = disabledTint;
        if (Side > 0f) sr.flipX = true; // 右から撃つときは左向き
    }
}

// ═══════════════════════════════════════════════════════════════════
//  EnemyArrow  ─  水平に飛び、最初に当たったブロックで止まる
// ═══════════════════════════════════════════════════════════════════
public class EnemyArrow : MonoBehaviour
{
    public Vector2 direction = Vector2.right;
    public float speed = 10f;
    public float damage = 1f;
    public TowerHP towerHP;
    public float disableDuration = 3f;
    public Color disabledTint = Color.gray;
    public float maxDistance = 40f;
    public float stuckLifetime = 1.5f;

    float traveled;
    bool stuck;

    void Update()
    {
        if (stuck) return;

        float step = speed * Time.deltaTime;
        Vector2 from = transform.position;
        var hit = Physics2D.Raycast(from, direction, step, TowerQuery.BlockAndGroundLayerMask);
        if (hit.collider != null)
        {
            transform.position = hit.point;
            OnHit(hit.collider);
            return;
        }

        transform.position = from + direction * step;
        traveled += step;
        if (traveled > maxDistance) Destroy(gameObject);
    }

    void OnHit(Collider2D col)
    {
        stuck = true;

        var block = TowerQuery.GetLandedBlockFromCollider(col);
        if (block != null)
        {
            if (towerHP != null) towerHP.TakeDamage(damage);

            var attack = block.GetComponent<AttackBlockState>();
            if (attack != null)
                AttackBlockJamVisual.Apply(attack, disableDuration, disabledTint, 0.6f);

            // ブロックに刺さったまま一緒に動く
            transform.SetParent(col.transform, true);
        }

        var fade = gameObject.AddComponent<DeathEffectFadeOut>();
        fade.holdDuration = stuckLifetime;
        fade.fadeDuration = 0.4f;
    }
}
