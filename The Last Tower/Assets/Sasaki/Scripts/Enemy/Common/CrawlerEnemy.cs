using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  E08 CrawlerEnemy（這い虫・地上）
//  地面すれすれを近接より少し速く進み、台座の下まで来たら塔の一番下を削る
//  動きは近接（MeleeEnemy）と同じ。スポーン時に地面に張り付く高さへ下げる
// ═══════════════════════════════════════════════════════════════════
public class CrawlerEnemy : MeleeEnemy
{
    [Header("── 這い虫 ────────────────────────")]
    [Tooltip("地面（Groundレイヤー）が見つからないとき、スポーン位置から下げる量")]
    public float fallbackDropY = 0.5f;
    [Tooltip("地面からの浮き")]
    public float groundClearance = 0.02f;

    protected override void OnInit()
    {
        base.OnInit();

        var sr = GetComponent<SpriteRenderer>();
        float halfHeight = sr != null ? sr.bounds.extents.y : 0.15f;
        Vector2 p = transform.position;

        var hit = Physics2D.Raycast(p + Vector2.up * 2f, Vector2.down, 30f, LayerMask.GetMask("Ground"));
        float groundY = hit.collider != null ? hit.point.y : (p.y - fallbackDropY - halfHeight);

        transform.position = new Vector3(p.x, groundY + halfHeight + groundClearance, transform.position.z);
    }
}
