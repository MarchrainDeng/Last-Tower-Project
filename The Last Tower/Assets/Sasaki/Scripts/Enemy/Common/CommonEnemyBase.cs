using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  CommonEnemyBase  ─  共通の敵（E04〜E11）の共通処理
//  ・Side   : スポーン側（-1:塔の左 / +1:塔の右）
//  ・「塔から Nマス」は、近接敵が止まる位置（stats.stopX）から さらに Nマス外側 とする
// ═══════════════════════════════════════════════════════════════════
public abstract class CommonEnemyBase : EnemyBase
{
    protected float Side { get; private set; } = -1f;
    protected float TowerX => towerTransform != null ? towerTransform.position.x : 0f;
    protected static float Cell => TowerQuery.CellSize;
    protected bool TowerAlive => towerHP != null && !towerHP.IsDead;

    protected override void OnInit()
    {
        Side = transform.position.x < TowerX ? -1f : 1f;
        OnCommonInit();
    }

    protected virtual void OnCommonInit() { }

    /// <summary>塔から（近接の停止位置＋extraCellsマス）離れたX座標</summary>
    protected float StopX(float extraCells) => TowerX + Side * (stats.stopX + extraCells * Cell);

    /// <summary>ほかの飛行敵と同じ高さ（画面の上部 flightRatioMin〜Max）からランダムに選ぶ</summary>
    protected float RandomFlightY()
        => GetWorldYFromViewportRatio(Random.Range(stats.flightRatioMin, stats.flightRatioMax));

    /// <summary>足元の地面のY座標（見つからなければ fallback）</summary>
    protected float FindGroundY(float x, float fromY, float fallback)
    {
        var hit = Physics2D.Raycast(new Vector2(x, fromY + 2f), Vector2.down, 30f, LayerMask.GetMask("Ground"));
        return hit.collider != null ? hit.point.y : fallback;
    }

    /// <summary>実行時に使う簡単なスプライトオブジェクトを作る（弾・影など）</summary>
    protected static SpriteRenderer CreateSpriteObject(string name, Sprite sprite, Vector3 pos, int sortingOrder, float scale = 1f)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    /// <summary>スプライトの見た目の下端Y（SpriteRendererがなければ位置）</summary>
    protected float VisualBottomY()
    {
        var sr = GetComponent<SpriteRenderer>();
        return sr != null ? sr.bounds.min.y : transform.position.y;
    }
}
