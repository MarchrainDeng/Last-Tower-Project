using System.Collections.Generic;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  TargetWarningFlash  ─  敵に狙われたブロックを赤く点滅させる予兆
//  ・ブロックの各スプライトの上に、同じ形の赤いスプライトを重ねて点滅させる
//    （元の色は触らないので、インク・矢の停止の色替えとぶつからない）
//  ・時間が来たら重ねたスプライトを消して何もしない
//  使い方：TargetWarningFlash.Play(ブロック, 0.5f, 赤, 2);
// ═══════════════════════════════════════════════════════════════════
[DisallowMultipleComponent]
public class TargetWarningFlash : MonoBehaviour
{
    readonly List<SpriteRenderer> sources = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> overlays = new List<SpriteRenderer>();
    float timer, duration;
    int blinks;
    Color color;

    /// <summary>target 以下のスプライトを duration 秒のあいだ blinks 回点滅させる</summary>
    public static void Play(Component target, float duration, Color color, int blinks = 2)
    {
        if (target == null || duration <= 0f) return;
        var f = target.GetComponent<TargetWarningFlash>();
        if (f == null) f = target.gameObject.AddComponent<TargetWarningFlash>();
        f.Begin(duration, color, Mathf.Max(1, blinks));
    }

    void Begin(float d, Color c, int b)
    {
        if (overlays.Count == 0) BuildOverlays();
        duration = d;
        color = c;
        blinks = b;
        timer = 0f;
        enabled = true;
        Apply(true);
    }

    void BuildOverlays()
    {
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr == null) continue;
            if (sr.GetComponentInParent<EnemyArrow>() != null) continue; // 刺さった矢は除く

            var go = new GameObject("WarnOverlay");
            go.transform.SetParent(sr.transform, false);
            var o = go.AddComponent<SpriteRenderer>();
            o.sprite = sr.sprite;
            o.flipX = sr.flipX;
            o.flipY = sr.flipY;
            o.drawMode = sr.drawMode;
            if (sr.drawMode != SpriteDrawMode.Simple) o.size = sr.size;
            o.sortingLayerID = sr.sortingLayerID;
            o.sortingOrder = sr.sortingOrder + 1;
            o.color = Color.clear;

            sources.Add(sr);
            overlays.Add(o);
        }
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= duration)
        {
            Clear();
            enabled = false;
            return;
        }

        // blinks 回、点いて消えるをくり返す
        float phase = timer / duration * blinks;
        Apply(phase - Mathf.Floor(phase) < 0.5f);
    }

    void Apply(bool on)
    {
        for (int i = 0; i < overlays.Count; i++)
        {
            var o = overlays[i];
            if (o == null) continue;
            if (sources[i] != null) o.sprite = sources[i].sprite; // 通電で絵が変わっても追従
            o.color = on ? color : Color.clear;
        }
    }

    void Clear()
    {
        foreach (var o in overlays)
            if (o != null) Destroy(o.gameObject);
        overlays.Clear();
        sources.Clear();
    }

    void OnDestroy() => Clear();
}
