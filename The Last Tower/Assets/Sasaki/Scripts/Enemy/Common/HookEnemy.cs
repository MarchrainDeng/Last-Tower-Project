using System.Collections;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  E11 HookEnemy（鉤爪・地上）
//  塔から少し離れた位置まで歩いて止まる
//  → 塔の中で一番自分の側に出っ張ったブロックに鉤を投げる（予兆として縄を表示）
//  → 引っかけたブロックを一定時間引っ張る（物理演算で横向きの力）
//  → 鉤を外して、少し待ってからもう一度投げる
//  倒したとき：鉤が外れて力がなくなる（このオブジェクトと一緒にコルーチン・縄が消える）
// ═══════════════════════════════════════════════════════════════════
public class HookEnemy : CommonEnemyBase
{
    [Header("── 位置 ──────────────────────────")]
    [Tooltip("止まる距離（近接の停止位置からさらに何マス外側か）")]
    public float stopDistanceCells = 5f;

    [Header("── 鉤 ────────────────────────────")]
    public Sprite hookSprite;
    [Tooltip("鉤が飛んでいく時間（縄が伸びる予兆）")]
    public float throwDuration = 0.5f;
    public float pullDuration = 3f;
    [Tooltip("引っ張る力（毎物理フレーム加える Force）。調整可能")]
    public float pullForce = 40f;
    [Tooltip("引っ張る向きを少し下向きにする割合（0で真横）")]
    [Range(0f, 1f)] public float pullDownRatio = 0.2f;
    [Tooltip("投げる間隔（投げ始めから次に投げ始めるまで）")]
    public float throwInterval = 6f;
    public float firstThrowDelay = 0.5f;
    [Tooltip("縄を出す手の位置（ローカル、右向き基準）")]
    public Vector2 handOffset = new Vector2(0.45f, 0.2f);

    [Header("── 縄の見た目 ────────────────────")]
    public float ropeWidth = 0.05f;
    public Color ropeColor = new Color(0.45f, 0.3f, 0.15f, 1f);

    [Header("── 予兆 ──────────────────────────")]
    [Tooltip("鉤を投げる前に狙ったブロックを点滅させる時間")]
    public float warnDuration = 0.5f;
    public int warnBlinks = 2;
    public Color warnColor = new Color(1f, 0.15f, 0.15f, 0.75f);

    LineRenderer rope;
    SpriteRenderer hookVisual;

    // 縄のマテリアルは全員で1つを使い回す（1体ごとに作ると残り続けるため）
    static Material sharedRopeMaterial;

    protected override void OnCommonInit()
    {
        if (sharedRopeMaterial == null)
            sharedRopeMaterial = new Material(Shader.Find("Sprites/Default"));

        rope = gameObject.AddComponent<LineRenderer>();
        rope.positionCount = 2;
        rope.startWidth = rope.endWidth = ropeWidth;
        rope.sharedMaterial = sharedRopeMaterial;
        rope.startColor = rope.endColor = ropeColor;
        rope.sortingOrder = 12;
        rope.useWorldSpace = true;
        rope.enabled = false;

        if (hookSprite != null)
        {
            hookVisual = CreateSpriteObject("Hook", hookSprite, transform.position, 13, 0.6f);
            hookVisual.transform.SetParent(transform, true);
            hookVisual.enabled = false;
        }
    }

    Vector3 HandPos => transform.position + new Vector3(-Side * handOffset.x, handOffset.y, 0f);

    protected override IEnumerator BehaviorLoop()
    {
        var dest = new Vector2(StopX(stopDistanceCells), transform.position.y);
        while (!ReachedTarget(dest, 0.05f))
        {
            MoveToward(dest, stats.moveSpeed);
            yield return null;
        }

        yield return new WaitForSeconds(firstThrowDelay);
        while (TowerAlive)
        {
            float cycleStart = Time.time;

            if (TowerQuery.TryGetMostProtrudingCell(TowerX, Side, out var cell, out var block))
                yield return ThrowAndPull(cell, block);

            float wait = throwInterval - (Time.time - cycleStart);
            yield return new WaitForSeconds(Mathf.Max(0.5f, wait));
        }
    }

    IEnumerator ThrowAndPull(Transform cell, BlockLanding block)
    {
        // ⓪ 予兆：狙ったブロックを点滅させる
        TargetWarningFlash.Play(block, warnDuration, warnColor, warnBlinks);
        float w = 0f;
        while (w < warnDuration)
        {
            if (cell == null || !TowerAlive) yield break;
            w += Time.deltaTime;
            yield return null;
        }

        PlayAttackSE();
        rope.enabled = true;
        if (hookVisual != null) hookVisual.enabled = true;

        // ① 鉤を投げる（縄が伸びる＝予兆）
        float t = 0f;
        while (t < throwDuration)
        {
            if (cell == null) { Release(); yield break; }
            t += Time.deltaTime;
            Vector3 tip = Vector3.Lerp(HandPos, cell.position, Mathf.Clamp01(t / throwDuration));
            DrawRope(tip);
            yield return null;
        }

        // ② 一定時間引っ張る
        var rb = block != null ? block.GetComponent<Rigidbody2D>() : null;
        Vector2 force = new Vector2(Side, -pullDownRatio).normalized * pullForce;
        t = 0f;
        while (t < pullDuration && TowerAlive)
        {
            yield return new WaitForFixedUpdate();
            if (cell == null) break; // ブロックが壊れた
            t += Time.fixedDeltaTime;

            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
                rb.AddForceAtPosition(force, cell.position, ForceMode2D.Force);

            DrawRope(cell.position);
        }

        // ③ 鉤を外す
        Release();
    }

    void DrawRope(Vector3 tip)
    {
        rope.SetPosition(0, HandPos);
        rope.SetPosition(1, tip);
        if (hookVisual != null) hookVisual.transform.position = tip;
    }

    void Release()
    {
        rope.enabled = false;
        if (hookVisual != null) hookVisual.enabled = false;
    }
}
