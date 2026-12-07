using System.Collections;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  E09 BomberEnemy（高空爆撃・飛行）
//  塔の一番上より高い位置を飛んで近づく → 塔の真上で止まる（落下位置に影を表示）
//  → 爆弾を落とす → 当たった一番上のブロックが壊れる（攻撃ブロックでも壊れる）
//  → 次の爆弾まで待つ
// ═══════════════════════════════════════════════════════════════════
public class BomberEnemy : CommonEnemyBase
{
    [Header("── 飛行 ──────────────────────────")]
    [Tooltip("塔の一番上から何マス上を飛ぶか")]
    public float heightAboveTopCells = 4f;
    [Tooltip("画面上端からこれ以上はみ出さない余白")]
    public float screenTopMargin = 0.8f;
    public float hoverAmplitude = 0.12f;
    public float hoverFrequency = 3f;

    [Header("── 爆弾 ──────────────────────────")]
    public Sprite bombSprite;
    public Sprite shadowSprite;
    public float bombInterval = 8f;
    [Tooltip("影を出してから爆弾を落とすまでの予兆時間")]
    public float warnDuration = 1.0f;
    public float bombGravity = 12f;

    float hoverPhase;
    SpriteRenderer shadow;

    void ClearShadow()
    {
        if (shadow != null) Destroy(shadow.gameObject);
        shadow = null;
    }

    // 予兆中に倒されたら影も消す
    void OnDestroy() => ClearShadow();

    protected override void OnCommonInit()
    {
        transform.position = new Vector3(transform.position.x, CruiseY(), transform.position.z);
    }

    float CruiseY()
    {
        float topY = TowerQuery.TryGetTopCell(TowerX, out var top, out _)
            ? top.position.y
            : towerTransform.position.y;
        float y = topY + heightAboveTopCells * Cell;

        var cam = Camera.main;
        if (cam != null && cam.orthographic)
            y = Mathf.Min(y, cam.transform.position.y + cam.orthographicSize - screenTopMargin);
        return y;
    }

    protected override IEnumerator BehaviorLoop()
    {
        while (TowerAlive)
        {
            // ① 塔の一番上の真上へ移動
            bool hasTop = TowerQuery.TryGetTopCell(TowerX, out var top, out _);
            float targetX = hasTop ? top.position.x : TowerX;
            var dest = new Vector2(targetX, CruiseY());
            while (!ReachedTarget(dest, 0.05f))
            {
                dest.y = CruiseY();
                MoveToward(dest, stats.moveSpeed);
                yield return null;
            }

            if (!hasTop)
            {
                yield return Hover(dest, 1f);
                continue;
            }

            // ② 影を表示して予兆
            var shadowPos = new Vector3(top.position.x, top.position.y + Cell * 0.5f, 0f);
            shadow = CreateSpriteObject("BombShadow", shadowSprite, shadowPos, 19, 0.6f);
            yield return Hover(dest, warnDuration);
            ClearShadow();

            // ③ 爆弾を落とす
            DropBomb();

            // ④ 次の爆弾まで待つ
            yield return Hover(dest, bombInterval);
        }
    }

    IEnumerator Hover(Vector2 center, float duration)
    {
        float t = 0f;
        while (t < duration && TowerAlive)
        {
            t += Time.deltaTime;
            hoverPhase += Time.deltaTime;
            transform.position = new Vector3(center.x, center.y + Mathf.Sin(hoverPhase * hoverFrequency) * hoverAmplitude, transform.position.z);
            yield return null;
        }
    }

    void DropBomb()
    {
        PlayAttackSE();
        var sr = CreateSpriteObject("Bomb", bombSprite, transform.position + Vector3.down * 0.4f, 20, 0.8f);
        var bomb = sr.gameObject.AddComponent<FallingBomb>();
        bomb.gravity = bombGravity;
        bomb.towerX = TowerX;
    }
}

// ═══════════════════════════════════════════════════════════════════
//  FallingBomb  ─  真下に落ち、最初に当たった塔ブロック（ピース）を壊す
//  地面に当たったら何も壊さずに消える
// ═══════════════════════════════════════════════════════════════════
public class FallingBomb : MonoBehaviour
{
    public float gravity = 12f;
    public float radius = 0.2f;
    public float towerX;
    public float maxLifetime = 6f;

    float velocity;
    float life;

    void Update()
    {
        life += Time.deltaTime;
        if (life > maxLifetime) { Destroy(gameObject); return; }

        velocity += gravity * Time.deltaTime;
        Vector2 from = transform.position;
        float step = velocity * Time.deltaTime;

        var hit = Physics2D.CircleCast(from, radius, Vector2.down, step, TowerQuery.BlockAndGroundLayerMask);
        if (hit.collider != null)
        {
            var block = TowerQuery.GetLandedBlockFromCollider(hit.collider);
            if (block != null) Destroy(block.gameObject);
            Explode(hit.point);
            return;
        }
        transform.position = from + Vector2.down * step;
    }

    void Explode(Vector2 at)
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            // 簡易爆発：オレンジに光って広がりながら消える
            sr.color = new Color(1f, 0.55f, 0.15f, 1f);
            transform.position = at;
            transform.localScale *= 2.5f;
            var fade = gameObject.AddComponent<DeathEffectFadeOut>();
            fade.holdDuration = 0.05f;
            fade.fadeDuration = 0.35f;
            enabled = false;
        }
        else Destroy(gameObject);
    }
}
