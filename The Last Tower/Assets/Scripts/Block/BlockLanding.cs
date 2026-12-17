using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BlockLanding : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private StickyBlockJoint stickyBlockJoint;
    public Transform[] childBlocks;

    [Header("Landing Collision")]
    [SerializeField] private LayerMask landingLayer;
    [Range(0.1f, 1f)]
    [SerializeField] private float minimumSupportNormalY = 0.5f;

    [Header("Fixed Block Settings")]
    [SerializeField] private int fixedBlockSettleFrames = 3;
    [SerializeField] private float fixedBlockMaxSpeed = 0.05f;

    [Header("Physics Material")]
    [SerializeField] private PhysicsMaterial2D fallingMaterial;
    [SerializeField] private PhysicsMaterial2D landMaterial;
    [Min(0.01f)]
    [SerializeField] private float landedMass = 10f;

    [Header("Pedestal Shake")]
    [Tooltip("带独立子刚体的底座向接触方块传递的水平速度比例。 / 子剛体を持つ台座の横揺れの伝達率。")]
    [Range(0f, 1f)] [SerializeField] private float shakeTransfer = 0.25f;

    [Header("Landing Timing")]
    [Min(0f)]
    [SerializeField] private float rotationLockDuration = 0.2f;
    [Min(0f)]
    [SerializeField] private float normalBlockLandingDelay = 0.2f;

    [Header("Landing Effects")]
    [SerializeField] private AudioClip landingSound;
    public bool disableLandingEffects = false;

    private BlockSelectionFlowManager flowManager;
    private readonly List<Collider2D> solids = new List<Collider2D>(4);
    private LayerMask[] originalSendLayers;
    private bool originalFreezeRotation;
    private Rigidbody2D pedestal;
    private Collider2D nestedSurface;
    private float lastPedestalX;
    private bool stabilize;
    private bool lockedByLanding;
    private float? rotationUnlockTime;
    private readonly List<ContactPoint2D> contacts = new List<ContactPoint2D>();

    public bool IsLanded { get; private set; }
    internal LayerMask LandingLayer => landingLayer;
    internal IReadOnlyList<Collider2D> Solids => solids;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        if (stickyBlockJoint == null)
            stickyBlockJoint = GetComponent<StickyBlockJoint>();

        rb.GetAttachedColliders(solids, false);
    }

    private void OnEnable()
    {
        if (IsLanded || rb.bodyType != RigidbodyType2D.Dynamic)
            return;

        // 只接收塔的碰撞反作用力。玩家移动和快速下落不能向塔传递冲量。
        // 操作中は塔からの反力だけを受け、移動・急降下の力を塔に伝えない。
        originalFreezeRotation = rb.freezeRotation;
        rb.freezeRotation = true;
        originalSendLayers = new LayerMask[solids.Count];
        for (int i = 0; i < solids.Count; i++)
        {
            Collider2D cell = solids[i];
            originalSendLayers[i] = cell.forceSendLayers;
            cell.forceSendLayers = originalSendLayers[i].value & ~landingLayer.value;
        }
        ApplyMaterial(fallingMaterial);
    }

    private void RestoreContactForces()
    {
        if (originalSendLayers == null)
            return;

        for (int i = 0; i < solids.Count; i++)
        {
            if (solids[i] != null)
                solids[i].forceSendLayers = originalSendLayers[i];
        }
        originalSendLayers = null;
    }

    private void OnDisable()
    {
        SetHorizontalLock(false);
        ReleaseLandingRotation();

        // Boss 接管方块时，归还控制期的临时物理设置。
        // ボスが操作を奪った場合も一時設定を戻す。
        if (originalSendLayers == null)
            return;

        RestoreContactForces();
        if (rb != null)
            rb.freezeRotation = originalFreezeRotation;
    }

    private void ApplyMaterial(PhysicsMaterial2D material)
    {
        rb.sharedMaterial = material;
        foreach (Collider2D cell in solids)
        {
            if (cell != null)
                cell.sharedMaterial = material;
        }
    }

    public void SetFlowManager(BlockSelectionFlowManager manager)
    {
        flowManager = manager;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryLandFromCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryLandFromCollision(collision);
    }

    internal static Bounds ContactBounds(Collider2D cell)
    {
        Bounds bounds = cell.bounds;
        // BoxCollider2D.bounds 不含外扩的圆角半径。
        // ボックスの外側にある角丸の半径を含める。
        if (cell is BoxCollider2D box)
            bounds.Expand(2f * box.edgeRadius);
        return bounds;
    }

    private void TryLandFromCollision(Collision2D collision)
    {
        if (IsLanded || !isActiveAndEnabled || rb == null || collision.rigidbody == rb ||
            (landingLayer.value & (1 << collision.collider.gameObject.layer)) == 0)
            return;

        // 擦墙时保持零摩擦和玩家控制，只有朝上的支撑面才能触发落地。
        // 壁に触れても操作を続け、下から支えられた時だけ着地する。
        for (int i = 0; i < collision.contactCount; i++)
        {
            var contact = collision.GetContact(i);
            Vector2 normal = contact.normal;
            if (normal.y <= 0.1f)
                continue;

            // 接触偏移会提前报告圆角接触。横向投影还隔着空隙时，仍是擦边。
            // 接触マージンだけで角が触れた場合は、着地と判定しない。
            Bounds a = ContactBounds(contact.collider);
            Bounds b = ContactBounds(contact.otherCollider);
            if (a.max.x <= b.min.x || b.max.x <= a.min.x)
                continue;

            if (normal.y >= minimumSupportNormalY || HasOpposingSupport(normal))
            {
                Land(collision.collider);
                return;
            }
        }
    }

    // 过窄的 V 形槽口可能由两个斜面一起托住。竖直墙面不能算支撑。
    // 狭すぎる入口で左右の斜面に支えられた場合。垂直な壁は除外する。
    private bool HasOpposingSupport(Vector2 normal)
    {
        rb.GetContacts(contacts);
        foreach (var contact in contacts)
        {
            if (contact.normal.y > 0.1f && normal.x * contact.normal.x < 0f &&
                (landingLayer.value & (1 << contact.collider.gameObject.layer)) != 0)
                return true;
        }
        return false;
    }

    private void Land(Collider2D support)
    {
        IsLanded = true;

        // 在统计、黏着及普通落地处理前检查教学
        // 統計・粘着・通常着地処理の前にチュートリアルを判定する
        if (BlockOperationTutorial.Instance != null &&
            BlockOperationTutorial.Instance.TryHandleLanding(this))
        {
            return;
        }

        // 选牌可以延迟，移动输入不能延迟停止。
        // 選択の待ち時間中も操作入力は既に停止している。
        if (TryGetComponent(out BlockMoveController moveController))
            moveController.enabled = false;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.mass = landedMass;
        // 先撤掉操作速度，再恢复双向接触。下一块即使立刻生成也能得到支撑。
        // 操作速度を消してから、次のブロックを支える通常の接触に戻す。
        RestoreContactForces();
        ApplyMaterial(landMaterial);

        bool fixedBlock = TryGetComponent<FixedBlock>(out _);
        if (fixedBlock)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.useFullKinematicContacts = true;
            StartCoroutine(FixBlockAfterSettled());
        }
        else
        {
            // 普通块立即受重力，底座震动通过落地摩擦沿塔传递。
            // 重力はすぐに有効にし、操作終了後は台座の揺れを伝える。
            rb.gravityScale = 1f;
            TrackPedestal(support);
            rotationUnlockTime = Time.fixedTime + rotationLockDuration;
            UpdateHorizontalLock();
        }

        // 统计放置方块数量
        // 配置したブロック数をカウントする
        if (GameStatsManager.Instance != null)
        {
            GameStatsManager.Instance.OnBlockPlaced();
        }

        // 未禁用落地效果时播放音效
        // 着地演出が無効でない場合に効果音を再生する
        if (!disableLandingEffects &&
            SFXManager.Instance != null)
        {
            SFXManager.Instance.PlaySFX(landingSound);
        }

        // 未禁用落地效果时，播放手柄震动
        // 着地演出が無効でない場合、ゲームパッドを振動させる
        if (!disableLandingEffects)
        {
            GamepadVibrationManager.Instance?.PlayVibration(
                0.5f, 0.9f, 0.15f
            );
        }

        if (stickyBlockJoint != null)
        {
            stickyBlockJoint.SetLanded(true);
        }

        PlayCameraShake();

        if (fixedBlock)
            RequestNextSelection();
        else
            StartCoroutine(RequestNextSelectionLater());
    }

    private void TrackPedestal(Collider2D surface)
    {
        // Col2 有独立的刚体，实际震动由父级 Ground 驱动。
        // Col2 自身ではなく、台座を動かす親の Ground を追う。
        var support = surface.attachedRigidbody;
        if (support != null && support.TryGetComponent(out BlockLanding lower))
        {
            pedestal = lower.pedestal;
        }
        else if (support != null && support.bodyType == RigidbodyType2D.Kinematic &&
            support.transform.parent != null &&
            support.transform.parent.TryGetComponent(out Rigidbody2D parentBody))
        {
            pedestal = parentBody;
            nestedSurface = surface;
        }
        else
        {
            pedestal = support;
        }

        stabilize = true;
        lastPedestalX = pedestal != null ? pedestal.position.x : 0f;
    }

    private void FixedUpdate()
    {
        if (stabilize && rb != null)
            UpdateHorizontalLock();
    }

    private void UpdateHorizontalLock()
    {
        // TowerHP 和 BossHand 震动时会解除底座的 X 锁。整塔一起释放，始终保留 Y 重力。
        // 台座のX固定が外れたら塔全体も解除する。重力や敵の引っ張りを妨げない。
        float deltaX = 0f;
        bool shaking = false;
        if (pedestal != null && pedestal.simulated)
        {
            float x = pedestal.position.x;
            deltaX = x - lastPedestalX;
            shaking = Mathf.Abs(deltaX) > 0.0001f ||
                (pedestal.bodyType == RigidbodyType2D.Kinematic &&
                 pedestal.constraints == RigidbodyConstraints2D.FreezeRotation);
            lastPedestalX = x;
        }
        bool dynamicBody = rb.bodyType == RigidbodyType2D.Dynamic;
        // 只稳定已平衡的方块。翻倒时重心必须能绕支点横向移动。
        // 重心が支点を越えたら、転倒に必要な横移動と回転をすぐに許可する。
        bool canStabilize = dynamicBody && !shaking && rb.totalForce.x == 0f &&
            rb.linearVelocity.sqrMagnitude <= 0.01f * 0.01f &&
            Mathf.Abs(rb.angularVelocity) <= 1f && HasBalancedSupport();

        SetHorizontalLock(canStabilize);
        if (rotationUnlockTime.HasValue && (!canStabilize || Time.fixedTime >= rotationUnlockTime.Value))
            ReleaseLandingRotation();

        // 父级移动时，独立的子刚体不一定有接触速度。仅给直接接触底座的块补偿，
        // 其余层通过摩擦传递。限速以防底座复位时弹飞方块。
        // 親の移動が子の接触速度に反映されない場合、接地中の最下段だけを補う。
        if (dynamicBody && Mathf.Abs(deltaX) > 0.0001f && nestedSurface != null &&
            rb.IsTouching(nestedSurface))
        {
            const float maxShakeSpeed = 5f;
            float surfaceSpeed = Mathf.Clamp(deltaX / Time.fixedDeltaTime, -maxShakeSpeed, maxShakeSpeed);
            rb.linearVelocityX = Mathf.Lerp(rb.linearVelocityX, surfaceSpeed, shakeTransfer);
        }
    }

    private bool HasBalancedSupport()
    {
        // 按实际接触点判断支撑范围，不用预制体原点或整块包围盒。
        // 複合形状の重心と、実際に荷重を受ける接触点を比較する。
        float centerX = rb.worldCenterOfMass.x;
        bool left = false;
        bool right = false;
        rb.GetContacts(contacts);
        foreach (var contact in contacts)
        {
            if (contact.normal.y < minimumSupportNormalY ||
                (landingLayer.value & (1 << contact.collider.gameObject.layer)) == 0)
                continue;

            left |= contact.point.x < centerX;
            right |= contact.point.x > centerX;
            if (left && right)
                return true;
        }
        return false;
    }

    private void SetHorizontalLock(bool shouldLock)
    {
        if (rb == null || lockedByLanding == shouldLock)
            return;

        const RigidbodyConstraints2D axis = RigidbodyConstraints2D.FreezePositionX;
        if (shouldLock && (rb.constraints & axis) != 0)
            return;

        if (shouldLock)
            rb.constraints |= axis;
        else
            rb.constraints &= ~axis;
        lockedByLanding = shouldLock;
    }

    private void PlayCameraShake()
    {
        // 禁用落地效果时，不触发相机抖动
        // 着地演出が無効な場合、カメラを揺らさない
        if (disableLandingEffects)
            return;

        Camera mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        CameraShake cameraShake =
            mainCamera.GetComponent<CameraShake>();

        if (cameraShake != null)
        {
            cameraShake.Shake();
        }
    }

    private IEnumerator FixBlockAfterSettled()
    {
        if (rb == null)
            yield break;

        int stableFrameCount = 0;

        while (stableFrameCount < fixedBlockSettleFrames)
        {
            yield return new WaitForFixedUpdate();

            if (rb == null)
                yield break;

            float currentSpeed = rb.linearVelocity.magnitude;
            float currentAngularSpeed =
                Mathf.Abs(rb.angularVelocity);

            if (currentSpeed <= fixedBlockMaxSpeed &&
                currentAngularSpeed <= fixedBlockMaxSpeed)
            {
                stableFrameCount++;
            }
            else
            {
                stableFrameCount = 0;
            }
        }

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.useFullKinematicContacts = true;
    }

    private void ReleaseLandingRotation()
    {
        if (!rotationUnlockTime.HasValue)
            return;

        rotationUnlockTime = null;
        if (rb != null)
            rb.freezeRotation = originalFreezeRotation;
    }

    private IEnumerator RequestNextSelectionLater()
    {
        yield return new WaitForSeconds(normalBlockLandingDelay);
        RequestNextSelection();
    }

    private void RequestNextSelection()
    {
        // 教学成功后，暂缓普通落地导致的选牌
        // チュートリアル成功後は通常着地による次の選択を保留する
        if (BlockOperationTutorial.Instance != null &&
            BlockOperationTutorial.Instance.BlocksNextSelection(this))
        {
            return;
        }

        if (flowManager != null)
        {
            flowManager.OnCurrentBlockLanded();
        }
        else
        {
            Debug.LogWarning(
                "Flow Manager is missing. / " +
                "フローマネージャーが設定されていません。",
                this
            );
        }
    }
}
