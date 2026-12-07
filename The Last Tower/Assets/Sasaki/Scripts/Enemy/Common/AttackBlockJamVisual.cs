using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  AttackBlockJamVisual  ─  攻撃ブロックの機能停止（インク・矢）の見た目
//  ・AttackBlockState.DisableFor() で機能を止め、その間ブロックを指定色に染める
//  ・停止が解けたら元の色に戻して何もしない
// ═══════════════════════════════════════════════════════════════════
[DisallowMultipleComponent]
public class AttackBlockJamVisual : MonoBehaviour
{
    AttackBlockState state;
    SpriteRenderer[] renderers;
    Color[] originalColors;
    bool applied;

    /// <summary>攻撃ブロックを seconds 秒止め、tint 色で染める</summary>
    public static void Apply(AttackBlockState target, float seconds, Color tint, float tintStrength = 0.85f)
    {
        if (target == null) return;
        target.DisableFor(seconds);

        var v = target.GetComponent<AttackBlockJamVisual>();
        if (v == null) v = target.gameObject.AddComponent<AttackBlockJamVisual>();
        v.Begin(target, tint, tintStrength);
    }

    void Begin(AttackBlockState s, Color tint, float strength)
    {
        state = s;
        if (!applied)
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                originalColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            var c = Color.Lerp(originalColors[i], tint, strength);
            c.a = originalColors[i].a;
            renderers[i].color = c;
        }
        applied = true;
    }

    void Update()
    {
        if (!applied) return;
        if (state != null && state.IsDisabled) return;

        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = originalColors[i];
        applied = false;
    }
}
