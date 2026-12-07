using System;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  ArcProjectile  ─  start から end まで山なりに飛び、着弾時にコールバックする
//  （インク弾などで使用。着弾点は発射時に決める）
// ═══════════════════════════════════════════════════════════════════
public class ArcProjectile : MonoBehaviour
{
    Vector3 start, end;
    float duration, height, timer;
    Action<Vector3> onArrive;
    bool launched;

    public void Launch(Vector3 from, Vector3 to, float flightTime, float arcHeight, Action<Vector3> onHit)
    {
        start = from; end = to;
        duration = Mathf.Max(0.05f, flightTime);
        height = arcHeight;
        onArrive = onHit;
        timer = 0f;
        launched = true;
        transform.position = from;
    }

    void Update()
    {
        if (!launched) return;

        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / duration);
        Vector3 p = Vector3.Lerp(start, end, t);
        p.y += Mathf.Sin(t * Mathf.PI) * height;
        transform.position = p;
        transform.Rotate(0f, 0f, 360f * Time.deltaTime);

        if (t >= 1f)
        {
            launched = false;
            onArrive?.Invoke(end);
            Destroy(gameObject);
        }
    }
}
