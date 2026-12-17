using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class BlockMoveController : MonoBehaviour
{
    [Header("Move Settings")]

    // 摇杆死区
    // スティックのデッドゾーン
    public float deadZone = 0.2f;

    // 水平移动速度
    // 水平方向の移動速度
    public float moveSpeed = 0.01f;

    [Header("Rotate Settings")]

    // 平滑旋转速度（度/秒）
    // スムーズ回転速度（度/秒）
    public float rotateSpeed = 180f;

    [Header("Fall Settings")]

    // 正常下落速度
    // 通常の落下速度
    public float fallSpeed = 2f;

    // 快速下落倍率
    // 高速落下倍率
    public float fastFallMultiplier = 3f;

    [Header("Gap Assist")]
    [Tooltip("横向对齐最大偏差（世界单位），设为 0 关闭。 / 許容する横ずれ。0 で無効。")]
    [Min(0f)] [SerializeField] private float gapTolerance = 0.12f;
    [Tooltip("槽宽可比方块多出的最大距离。 / 隙間の余裕幅の上限。")]
    [Min(0f)] [SerializeField] private float maxGapClearance = 0.12f;

    private BlockLanding landing;
    private ContactFilter2D solidFilter;
    private bool usedContactMargin;
    private readonly List<Collider2D> hits = new List<Collider2D>(16);

    [Header("Dead Zone")]

    // 越界判定Y坐标
    // 範囲外判定Y座標
    public float deadLineY = -8f;

    private Gamepad gamepad;
    private Rigidbody2D rb;

    private float moveInput;
    private bool fastFallInput;
    private bool waitingForFastFallRelease = true;
    private bool isDead = false;

    private BlockSelectionFlowManager flowManager;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        landing = GetComponent<BlockLanding>();
        if (landing != null)
        {
            solidFilter.SetLayerMask(landing.LandingLayer);
            solidFilter.useTriggers = false;
        }

        if (flowManager == null)
        {
            flowManager =
                FindFirstObjectByType<BlockSelectionFlowManager>();
        }

        if (flowManager == null)
        {
            Debug.LogWarning(
                $"{gameObject.name}: BlockSelectionFlowManager " +
                "没有找到，请确认场景中存在并处于启用状态。" +
                "\nBlockSelectionFlowManagerが見つかりません。",
                gameObject
            );
        }
    }

    private void Start()
    {
        // 新生成的方块自动登记到当前场景的教学
        // 新しく生成されたブロックをチュートリアルへ登録する
        BlockOperationTutorial.Instance?.RegisterBlock(this);
    }

    private void Update()
    {
        gamepad = Gamepad.current;

        // 暂停或对话期间禁止操作
        // ポーズ中または会話中は操作を禁止する
        if (GameStateManager.IsPaused ||
            DialogueManager.IsInputBlocked)
        {
            moveInput = 0f;
            fastFallInput = false;

            // 教学中，对话后需要先松开快速下落键
            // チュートリアル中は会話後に高速落下ボタンを離す必要がある
            if (BlockOperationTutorial.Instance != null)
            {
                waitingForFastFallRelease = true;
            }

            return;
        }

        ReadMoveInput();
        ReadFallInput();
        HandleRotate();
        HandleDeadZone();
    }

    private void FixedUpdate()
    {
        if (GameStateManager.IsPaused ||
            DialogueManager.IsInputBlocked)
        {
            return;
        }

        if (isDead)
            return;

        HandleMovement();
    }

    private void ReadMoveInput()
    {
        moveInput = 0f;

        // 手柄左摇杆
        // ゲームパッドの左スティック
        if (gamepad != null)
        {
            moveInput = gamepad.leftStick.x.ReadValue();
        }

        // 键盘A/D
        // キーボードA/D
        if (Keyboard.current != null)
        {
            bool leftPressed =
                Keyboard.current.aKey.isPressed;

            bool rightPressed =
                Keyboard.current.dKey.isPressed;

            if (leftPressed && !rightPressed)
            {
                moveInput = -1f;
            }
            else if (rightPressed && !leftPressed)
            {
                moveInput = 1f;
            }
            else if (leftPressed && rightPressed)
            {
                moveInput = 0f;
            }
        }

        // 摇杆死区处理
        // スティックのデッドゾーン処理
        if (Mathf.Abs(moveInput) < deadZone)
        {
            moveInput = 0f;
        }
    }

    private void ReadFallInput()
    {
        // 手柄A键
        // ゲームパッドAボタン
        bool gamepadPressed =
            gamepad != null &&
            gamepad.buttonSouth.isPressed;

        // 键盘S键
        // キーボードSキー
        bool keyboardPressed =
            Keyboard.current != null &&
            Keyboard.current.sKey.isPressed;

        bool isPressed = gamepadPressed || keyboardPressed;

        // 新方块生成后，先等待快速下落键松开
        // 新しいブロック生成後は高速落下ボタンが離されるのを待つ
        if (waitingForFastFallRelease)
        {
            if (!isPressed)
            {
                waitingForFastFallRelease = false;
            }

            fastFallInput = false;
            return;
        }

        fastFallInput = isPressed;
    }

    private void HandleMovement()
    {
        float currentFallSpeed = fallSpeed;

        if (fastFallInput)
        {
            currentFallSpeed *= fastFallMultiplier;
        }

        Vector2 movement = new Vector2(
            moveInput * moveSpeed,
            -currentFallSpeed
        );

        // 记录输入对应的实际位移
        // 入力に対応する実移動量を記録する
        BlockOperationTutorial.Instance?.RecordMovementStep(
            this,
            rb,
            moveInput,
            fastFallInput &&
            fastFallMultiplier > 1f &&
            fallSpeed > 0f
        );

        Vector2 step = movement * Time.fixedDeltaTime;
        if (TryGetGapOffset(-step.y, out float offset))
        {
            // 最多用两步对齐。快速下降也要在碰到槽口之前完成横移。
            // 急降下でも入口に触れる前に、最大2ステップで位置を合わせる。
            step.x = Mathf.Clamp(offset, -gapTolerance * 0.5f, gapTolerance * 0.5f);
            if (Mathf.Abs(step.x) < Mathf.Abs(offset))
                step.y *= 0.5f;
        }
        rb.MovePosition(rb.position + step);
    }

    private bool TryGetGapOffset(float drop, out float offset)
    {
        offset = 0f;
        if (gapTolerance <= 0f || drop <= 0f || landing == null || landing.IsLanded)
            return false;

        var cells = landing.Solids;
        Bounds whole = default;
        bool hasShape = false;
        for (int i = 0; i < cells.Count; i++)
        {
            if (cells[i] == null || !cells[i].enabled)
                continue;

            Bounds shape = BlockLanding.ContactBounds(cells[i]);
            if (hasShape)
                whole.Encapsulate(shape);
            else
                whole = shape;
            hasShape = true;
        }
        if (!hasShape)
            return false;

        float lookAhead = Mathf.Max(gapTolerance, drop * 2f);
        float reach = gapTolerance + maxGapClearance;
        Vector2 center = (Vector2)whole.center + Vector2.down * (lookAhead * 0.5f);
        Vector2 size = (Vector2)whole.size + new Vector2(reach * 2f, lookAhead);
        gameObject.scene.GetPhysicsScene2D().OverlapBox(center, size, 0f, solidFilter, hits);

        // 子格共同可用的横移区间。L 形底排缺一侧时，另看整块能否进入直槽。
        // 各セルの許容範囲を交差させる。L字などは全体の幅でも入口を調べる。
        float left = float.NegativeInfinity, right = float.PositiveInfinity;
        float outerLeft = left, outerRight = right;
        foreach (Collider2D hit in hits)
        {
            if (hit.attachedRigidbody == rb)
                continue;

            Bounds wall = BlockLanding.ContactBounds(hit);
            if (wall.max.y < whole.min.y - lookAhead || wall.min.y >= whole.max.y)
                continue;

            LimitOffset(whole, wall, ref outerLeft, ref outerRight);
            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i] == null || !cells[i].enabled)
                    continue;

                Bounds cell = BlockLanding.ContactBounds(cells[i]);
                if (wall.max.y >= cell.min.y - lookAhead && wall.min.y < cell.max.y)
                    LimitOffset(cell, wall, ref left, ref right);
            }
        }

        if (right - left > maxGapClearance)
        {
            left = outerLeft;
            right = outerRight;
        }

        float clearance = right - left;
        if (clearance < -0.0001f || clearance > maxGapClearance)
            return false;

        offset = (left + right) * 0.5f;
        if (Mathf.Abs(offset) > gapTolerance)
            return false;

        // 几何上放得下但两侧接触余量不足时，只给本实例的圆角让出一次余量。
        // 入口で両壁に接触する場合のみ、角丸を一度縮める。穴の中では戻さない。
        // 每侧两块碰撞体各有一层接触偏移，再留少量数值余量。
        // 左右それぞれの接触マージンと数値誤差を見込む。
        float margin = Physics2D.defaultContactOffset;
        float inset = (5f * margin - clearance) * 0.5f;
        if (!usedContactMargin && inset > 0f)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i] is BoxCollider2D box && box.edgeRadius > margin)
                    box.edgeRadius = Mathf.Max(margin, box.edgeRadius - inset);
            }
            usedContactMargin = true;
        }
        return true;
    }

    private static void LimitOffset(Bounds shape, Bounds wall, ref float left, ref float right)
    {
        if (wall.center.x < shape.center.x)
            left = Mathf.Max(left, wall.max.x - shape.min.x);
        else
            right = Mathf.Min(right, wall.min.x - shape.max.x);
    }

    private bool CanRotateTo(float angle)
    {
        // 直接改 Transform 之前检测目标姿态，避免把方块旋进塔内。
        // 回転先が既存のブロックにめり込まないようにする。
        return landing == null || rb.Overlap(rb.position, angle, solidFilter, hits) == 0;
    }

    private void HandleRotate()
    {
        // 手柄LB：平滑逆时针旋转
        // ゲームパッドLB：反時計回りにスムーズ回転
        bool smoothCounterClockwise =
            gamepad != null &&
            gamepad.leftShoulder.isPressed;

        // 手柄RB：平滑顺时针旋转
        // ゲームパッドRB：時計回りにスムーズ回転
        bool smoothClockwise =
            gamepad != null &&
            gamepad.rightShoulder.isPressed;

        // 鼠标左键：平滑逆时针旋转
        // マウス左ボタン：反時計回りにスムーズ回転
        if (Mouse.current != null &&
            Mouse.current.leftButton.isPressed)
        {
            smoothCounterClockwise = true;
        }

        // 鼠标右键：平滑顺时针旋转
        // マウス右ボタン：時計回りにスムーズ回転
        if (Mouse.current != null &&
            Mouse.current.rightButton.isPressed)
        {
            smoothClockwise = true;
        }

        // 只按一个方向时执行平滑旋转
        // 一方向のみ押されている場合にスムーズ回転する
        if (smoothCounterClockwise && !smoothClockwise)
        {
            SmoothRotateCounterClockwise();
        }
        else if (smoothClockwise && !smoothCounterClockwise)
        {
            SmoothRotateClockwise();
        }

        // 手柄Y键：固定为顺时针90度旋转
        // ゲームパッドYボタン：時計回り90度回転に固定
        bool gamepadRotatePressed =
            gamepad != null &&
            gamepad.buttonNorth.wasPressedThisFrame;

        // 键盘Space：顺时针90度旋转
        // キーボードSpace：時計回り90度回転
        bool keyboardRotatePressed =
            Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame;

        if (gamepadRotatePressed || keyboardRotatePressed)
        {
            RotateClockwise();
        }
    }

    private void RotateClockwise()
    {
        float previousAngle = transform.eulerAngles.z;

        // 保留原有的90度档位旋转规则
        // 元の90度刻みの回転処理を維持する
        float currentAngle = transform.eulerAngles.z;

        currentAngle =
            Mathf.Round(currentAngle * 100f) / 100f;

        float targetAngle =
            Mathf.Ceil(currentAngle / 90f) * 90f - 90f;

        targetAngle =
            Mathf.Repeat(targetAngle, 360f);

        if (!CanRotateTo(targetAngle))
            return;

        transform.rotation =
            Quaternion.Euler(0f, 0f, targetAngle);

        // 离散旋转单独记录，不计入平滑旋转
        // 段階回転を個別に記録し、スムーズ回転には含めない
        BlockOperationTutorial.Instance?.RecordSnapRotation(
            this,
            Mathf.DeltaAngle(
                previousAngle,
                transform.eulerAngles.z
            )
        );
    }

    private void SmoothRotateClockwise()
    {
        float previousAngle = transform.eulerAngles.z;

        float delta = -rotateSpeed * Time.deltaTime;
        if (!CanRotateTo(previousAngle + delta))
            return;

        transform.Rotate(0f, 0f, delta);

        // 记录平滑旋转实际产生的角度
        // スムーズ回転で実際に発生した角度を記録する
        BlockOperationTutorial.Instance?.RecordSmoothRotation(
            this,
            Mathf.DeltaAngle(
                previousAngle,
                transform.eulerAngles.z
            )
        );
    }

    private void SmoothRotateCounterClockwise()
    {
        float previousAngle = transform.eulerAngles.z;

        float delta = rotateSpeed * Time.deltaTime;
        if (!CanRotateTo(previousAngle + delta))
            return;

        transform.Rotate(0f, 0f, delta);

        // 记录平滑旋转实际产生的角度
        // スムーズ回転で実際に発生した角度を記録する
        BlockOperationTutorial.Instance?.RecordSmoothRotation(
            this,
            Mathf.DeltaAngle(
                previousAngle,
                transform.eulerAngles.z
            )
        );
    }

    public void SetFlowManager(BlockSelectionFlowManager manager)
    {
        flowManager = manager;
    }

    private void HandleDeadZone()
    {
        if (isDead)
            return;

        if (transform.position.y < deadLineY)
        {
            isDead = true;

            // 教学期间越界，由教学统一销毁、清零并重试
            // チュートリアル中の範囲外は削除・リセット・再試行する
            if (BlockOperationTutorial.Instance != null &&
                BlockOperationTutorial.Instance.TryHandleLostBlock(this))
            {
                return;
            }

            if (flowManager != null)
            {
                Debug.Log("next selection");
                flowManager.OnCurrentBlockLanded();
            }

            Destroy(gameObject);
        }
    }
}
