using UnityEngine;
using UnityEngine.Events;

public class TwoBlocksPoweredDialogue : MonoBehaviour
{
    [Header("Target Blocks")]

    // 需要同时通电的两个方块
    // 同時に通電する必要がある2つのブロック
    [SerializeField] private PowerBlock firstBlock;
    [SerializeField] private PowerBlock secondBlock;

    [Header("Dialogue")]

    // 达成条件后播放的对话
    // 条件達成後に再生する会話
    [SerializeField] private DialogueTrigger dialogueTrigger;

    [Header("Events")]

    // 本次对话完全结束后执行
    // 今回の会話が完全に終了した後に実行する
    [SerializeField]
    private UnityEvent onDialogueFinished = new UnityEvent();

    private bool hasTriggered;
    private bool isWatchingDialogue;

    private void LateUpdate()
    {
        // 只监听本脚本成功开启的这段对话
        // このスクリプトが開始した会話のみ監視する
        if (isWatchingDialogue)
        {
            // 等待出场动画及结束帧的输入锁定结束
            // 退場演出と終了フレームの入力ロック解除を待つ
            if (DialogueManager.IsInputBlocked)
                return;

            isWatchingDialogue = false;

            // 先清除监听状态，再执行后续事件，避免重复触发
            // 重複実行を防ぐため、監視状態を解除してからイベントを実行する
            onDialogueFinished?.Invoke();
            return;
        }

        if (hasTriggered)
            return;

        if (firstBlock == null ||
            secondBlock == null ||
            dialogueTrigger == null)
        {
            return;
        }

        if (!firstBlock.isActiveAndEnabled ||
            !secondBlock.isActiveAndEnabled ||
            !dialogueTrigger.isActiveAndEnabled)
        {
            return;
        }

        // 两个方块必须同时处于通电状态
        // 両方のブロックが同時に通電している必要がある
        if (!firstBlock.isPowered ||
            !secondBlock.isPowered)
        {
            return;
        }

        if (GameStateManager.IsPaused ||
            DialogueManager.IsInputBlocked ||
            DialogueManager.Instance == null)
        {
            return;
        }

        dialogueTrigger.TriggerDialogue();

        if (DialogueManager.IsDialogueActive)
        {
            hasTriggered = true;
            isWatchingDialogue = true;
        }
        else
        {
            Debug.LogWarning(
                "TwoBlocksPoweredDialogue: 对话未能开始，请检查Dialogue Data。" +
                "\n会話を開始できません。Dialogue Dataを確認してください。",
                this
            );

            enabled = false;
        }
    }
}