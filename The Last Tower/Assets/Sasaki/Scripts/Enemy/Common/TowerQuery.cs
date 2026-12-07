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

    /// <summary>着地済みで、塔の近くにあるブロック一覧</summary>
    public static List<BlockLanding> GetLandedBlocks(float towerX)
    {
        var result = new List<BlockLanding>();
        var all = Object.FindObjectsByType<BlockLanding>(FindObjectsSortMode.None);
        foreach (var b in all)
        {
            if (b == null || !b.isActiveAndEnabled || !b.IsLanded) continue;
            if (Mathf.Abs(b.transform.position.x - towerX) > TowerRange) continue;
            result.Add(b);
        }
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
