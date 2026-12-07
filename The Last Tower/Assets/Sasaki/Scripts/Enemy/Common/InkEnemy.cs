using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  E06 InkEnemy（インク飛ばし・飛行）
//  飛行敵と同じ高さで近づく → 塔から一定の距離で止まる
//  → 一番近い攻撃ブロックへ山なりにインク弾を撃つ
//  → 当たった攻撃ブロックとまわりの攻撃ブロックが黒くなり、一定時間機能が止まる
//  → 少し待って次のインク弾
// ═══════════════════════════════════════════════════════════════════
public class InkEnemy : CommonEnemyBase
{
    [Header("── 位置 ──────────────────────────")]
    [Tooltip("止まる距離（近接の停止位置からさらに何マス外側か）")]
    public float stopDistanceCells = 6f;
    public float hoverAmplitude = 0.2f;
    public float hoverFrequency = 2f;

    [Header("── インク弾 ──────────────────────")]
    public Sprite inkBallSprite;
    public float inkRadiusCells = 1f;
    public float disableDuration = 5f;
    public float fireInterval = 6f;
    [Tooltip("最初の1発を撃つまでの待ち時間")]
    public float firstFireDelay = 1f;
    public float projectileFlightTime = 1.0f;
    public float projectileArcHeight = 2f;
    public Color inkColor = new Color(0.08f, 0.08f, 0.1f, 1f);

    [Header("── 予兆 ──────────────────────────")]
    [Tooltip("撃つ前に狙ったブロックを点滅させる時間")]
    public float warnDuration = 0.5f;
    public int warnBlinks = 2;
    public Color warnColor = new Color(1f, 0.15f, 0.15f, 0.75f);

    float flightY;
    float hoverPhase;

    protected override void OnCommonInit()
    {
        flightY = RandomFlightY();
        transform.position = new Vector3(transform.position.x, flightY, transform.position.z);
    }

    protected override IEnumerator BehaviorLoop()
    {
        // ① 近づく
        var dest = new Vector2(StopX(stopDistanceCells), flightY);
        while (!ReachedTarget(dest, 0.05f))
        {
            MoveToward(dest, stats.moveSpeed);
            yield return null;
        }

        // ② その場でホバリングしながら撃ち続ける
        float timer = fireInterval - firstFireDelay;
        while (TowerAlive)
        {
            HoverStep(dest.x);

            timer += Time.deltaTime;
            if (timer >= fireInterval &&
                TowerQuery.TryGetNearestAttackCell(TowerX, transform.position, out var cell, out var state))
            {
                timer = 0f;

                // 予兆：狙ったブロックを点滅させてから撃つ
                TargetWarningFlash.Play(state, warnDuration, warnColor, warnBlinks);
                float w = 0f;
                while (w < warnDuration && TowerAlive)
                {
                    w += Time.deltaTime;
                    timer += Time.deltaTime;
                    HoverStep(dest.x);
                    yield return null;
                }

                if (cell != null && state != null && TowerAlive)
                    FireInk(cell.position, state);
            }
            yield return null;
        }
    }

    void HoverStep(float x)
    {
        hoverPhase += Time.deltaTime;
        transform.position = new Vector3(x, flightY + Mathf.Sin(hoverPhase * hoverFrequency) * hoverAmplitude, transform.position.z);
    }

    void FireInk(Vector3 target, AttackBlockState directTarget)
    {
        PlayAttackSE();
        var sr = CreateSpriteObject("InkBall", inkBallSprite, transform.position, 20, 0.8f);
        var proj = sr.gameObject.AddComponent<ArcProjectile>();
        proj.Launch(transform.position, target, projectileFlightTime, projectileArcHeight, hitPos => SplashInk(hitPos, directTarget));
    }

    void SplashInk(Vector3 pos, AttackBlockState directTarget)
    {
        var targets = new HashSet<AttackBlockState>();
        if (directTarget != null) targets.Add(directTarget);

        foreach (var col in Physics2D.OverlapCircleAll(pos, inkRadiusCells * Cell + 0.25f, TowerQuery.BlockLayerMask))
        {
            var s = col.GetComponentInParent<AttackBlockState>();
            if (s != null) targets.Add(s);
        }

        foreach (var s in targets)
            AttackBlockJamVisual.Apply(s, disableDuration, inkColor);

        // インクの飛び散り（見た目だけ）
        if (inkBallSprite != null)
        {
            var splat = CreateSpriteObject("InkSplat", inkBallSprite, pos, 21, 2.2f);
            var fade = splat.gameObject.AddComponent<DeathEffectFadeOut>();
            fade.holdDuration = 0.3f;
            fade.fadeDuration = 0.5f;
        }
    }
}
