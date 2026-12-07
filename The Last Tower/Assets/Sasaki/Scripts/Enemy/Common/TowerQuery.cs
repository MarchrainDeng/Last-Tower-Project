using System.Collections.Generic;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  TowerQuery  ─  共通の敵が「塔のブロック」を探すためのユーティリティ
//  ・着地済み（BlockLanding.IsLanded）のブロックだけを塔の一部とみなす
//  ・1マス = ブロック1セル分（ブロックは0.5スケールのため 0.5 ワールド単位）
// ═══════════════════════════════════════════════════════════════════
public static class TowerQuery
{
    // 1マスのワールドサイズ（仕様書の「〜マス」はこの値で換算する）
    public static float CellSize = 0.5f;

    // 塔の中心からこの横距離より遠いブロックは「塔から落ちたもの」として無視する
    public static float TowerRange = 6f;

    // ブロックとして判定するレイヤー（Ground を含めない）
    public static int BlockLayerMask => LayerMask.GetMask("NoPowerBlock", "PowerBlock", "AttackBlock");

    // ブロック＋地面（矢・爆弾が止まる対象）
    public static int BlockAndGroundLayerMask => LayerMask.GetMask("Ground", "NoPowerBlock", "PowerBlock", "AttackBlock");

    // シーン全体の検索（FindObjectsByType）は重いので、この秒数のあいだは前回の結果を使い回す
    public static float CacheInterval = 0.2f;

    static readonly List<BlockLanding> cache = new List<BlockLanding>();
    static float cacheTime = float.NegativeInfinity;
    static float cacheTowerX;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache()
    {
        cache.Clear();
        cacheTime = float.NegativeInfinity;
    }

    /// <summary>着地済みで、塔の近くにあるブロック一覧（最大 CacheInterval 秒前の結果）</summary>
    public static List<BlockLanding> GetLandedBlocks(float towerX)
    {
        bool fresh = Time.time - cacheTime < CacheInterval
                  && Time.time >= cacheTime
                  && Mathf.Approximately(cacheTowerX, towerX);
        if (!fresh)
        {
            cache.Clear();
            foreach (var b in Object.FindObjectsByType<BlockLanding>(FindObjectsSortMode.None))
            {
                if (b == null || !b.isActiveAndEnabled || !b.IsLanded) continue;
                if (Mathf.Abs(b.transform.position.x - towerX) > TowerRange) continue;
                cache.Add(b);
            }
            cacheTime = Time.time;
            cacheTowerX = towerX;
        }

        // 呼び出し側がループ中に別の検索をしても壊れないよう、コピーを返す
        // （キャッシュ中に壊れたブロックはここで除く）
        var result = new List<BlockLanding>(cache.Count);
        foreach (var b in cache)
            if (b != null && b.isActiveAndEnabled) result.Add(b);
        return result;
    }

    /// <summary>ブロック（ピース）を構成する1マスずつのTransform</summary>
    public static IEnumerable<Transform> GetCells(BlockLanding block)
    {
        bool any = false;
        if (block.childBlocks != null)
        {
            foreach (var c in block.childBlocks)
            {
                if (c == null) continue;
                any = true;
                yield return c;
            }
        }
        if (any) yield break;

        // childBlocks が未設定のときは Collider を持つ直下の子をセルとみなす
        foreach (Transform c in block.transform)
        {
            if (c.GetComponent<Collider2D>() != null) yield return c;
        }
    }

    /// <summary>塔の一番上のセル</summary>
    public static bool TryGetTopCell(float towerX, out Transform cell, out BlockLanding owner)
    {
        cell = null; owner = null;
        float best = float.NegativeInfinity;
        foreach (var b in GetLandedBlocks(towerX))
        {
            foreach (var c in GetCells(b))
            {
                if (c.position.y > best) { best = c.position.y; cell = c; owner = b; }
            }
        }
        return cell != null;
    }

    /// <summary>塔の一番下のセルのY座標</summary>
    public static bool TryGetBottomY(float towerX, out float bottomY)
    {
        bottomY = float.PositiveInfinity;
        foreach (var b in GetLandedBlocks(towerX))
            foreach (var c in GetCells(b))
                bottomY = Mathf.Min(bottomY, c.position.y);
        return !float.IsPositiveInfinity(bottomY);
    }

    /// <summary>side 側（-1:左 / +1:右）に一番出っ張っているセル</summary>
    public static bool TryGetMostProtrudingCell(float towerX, float side, out Transform cell, out BlockLanding owner)
    {
        cell = null; owner = null;
        float best = float.NegativeInfinity;
        foreach (var b in GetLandedBlocks(towerX))
        {
            foreach (var c in GetCells(b))
            {
                float score = c.position.x * side;
                if (score > best) { best = score; cell = c; owner = b; }
            }
        }
        return cell != null;
    }

    /// <summary>from に一番近い攻撃ブロックのセル</summary>
    public static bool TryGetNearestAttackCell(float towerX, Vector2 from, out Transform cell, out AttackBlockState state)
    {
        cell = null; state = null;
        float best = float.PositiveInfinity;
        foreach (var b in GetLandedBlocks(towerX))
        {
            var s = b.GetComponent<AttackBlockState>();
            if (s == null) continue;
            foreach (var c in GetCells(b))
            {
                float d = ((Vector2)c.position - from).sqrMagnitude;
                if (d < best) { best = d; cell = c; state = s; }
            }
        }
        return cell != null;
    }

    /// <summary>コライダーから、着地済みの塔ブロック（BlockLanding）を取得する</summary>
    public static BlockLanding GetLandedBlockFromCollider(Collider2D col)
    {
        if (col == null) return null;
        var b = col.GetComponentInParent<BlockLanding>();
        return (b != null && b.IsLanded) ? b : null;
    }
}
