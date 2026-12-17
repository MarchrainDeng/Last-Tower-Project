using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// マイタウンの「ラボ」画面
/// ベルトコンベアに乗った特殊ブロックを左右に送って選び、右上で説明（文章と映像）を見て、素材を使って制作する
/// 制作は一度だけ（制作済みになったらステージで使える扱い。判定は LabInventory.IsCrafted）
///
/// 【操作】
/// - キーボード: A / D / ← / → で選択、Enter / Space で制作、Esc / Backspace で戻る
/// - パッド  : Dpad(またはスティック)で選択、Aで制作、Bで戻る
/// - マウス  : 矢印をクリックで選択、「制作」をクリックで制作、「戻る」か右クリックで戻る
/// - デバッグ（エディタと開発ビルドのみ）: F9 で素材を10個ずつ増やす、F10 で素材と制作済みをリセット
/// </summary>
public class MyTownLab : MonoBehaviour
{
    [Header("── 特殊ブロック ──────────────────")]
    public LabBlockEntry[] blocks;

    [Header("── 画面 ───────────────────────")]
    public CanvasGroup view;
    public float fadeDuration = 0.25f;

    [Header("── ベルトコンベア ─────────────────")]
    [Tooltip("ブロックを乗せて左右に動かす入れ物")]
    public RectTransform blockHolder;
    public Image blockIcon;
    [Tooltip("ブロックの絵が収まる最大の大きさ（縦横比はそのまま。足元をベルトに合わせる）")]
    public Vector2 iconMaxSize = new Vector2(430f, 300f);
    public GameObject craftedStamp;
    [Tooltip("ベルトの板（テクスチャを横に流す）")]
    public RawImage beltSlats;
    [Tooltip("ベルトの板1枚分の幅（Canvas座標）")]
    public float slatWidth = 32f;
    public RectTransform[] rollers;
    public float rollerRadius = 56f;
    public RectTransform prevArrow;
    public RectTransform nextArrow;

    [Header("── 説明 ───────────────────────")]
    public TMP_Text nameLabel;
    public TMP_Text descriptionLabel;
    public Image demoImage;
    public RawImage videoImage;
    public VideoPlayer videoPlayer;
    [Tooltip("再生バーの丸（左端〜右端を行き来する）")]
    public RectTransform progressKnob;
    public RectTransform progressTrack;
    public Image progressFill;
    [Tooltip("映像が無い時の再生バーの一周の長さ（秒）")]
    public float fakeVideoLength = 4f;

    [Header("── 素材と制作 ───────────────────")]
    public RectTransform costPanel;
    public TMP_Text gearLabel;
    public TMP_Text ingotLabel;
    public Button craftButton;
    public Image craftButtonImage;
    public TMP_Text craftLabel;
    public Color numberColor = new Color(0.11f, 0.10f, 0.10f);
    public Color shortageColor = new Color(0.75f, 0.12f, 0.10f);
    public Color craftButtonColor = Color.white;
    public Color craftedButtonColor = new Color(0.62f, 0.61f, 0.59f);

    [Header("── 動き ───────────────────────")]
    public float slideDuration = 0.38f;
    public float slideDistance = 760f;
    public float stickDeadZone = 0.5f;
    public float repeatDelay = 0.38f;
    public float repeatInterval = 0.16f;

    [Header("── SE ────────────────────────")]
    public AudioSource audioSource;
    public AudioClip openSE;
    public AudioClip slideSE;
    public AudioClip craftSE;
    public AudioClip failSE;

    public bool IsActive { get; private set; }
    /// <summary>ラボを閉じたフレームも町の操作を止める（戻るボタンと決定が同時に効かないように）</summary>
    public bool BlocksInput => IsActive || Time.frameCount <= closedFrame;

    int index;
    int closedFrame = -1;
    int openedFrame = -1;
    bool fading;
    bool sliding;
    int queuedStep;
    float videoTime;
    int heldDirection;
    float nextRepeatTime;
    float beltOffset;
    Coroutine punchRoutine, shakeRoutine, stampRoutine, arrowRoutine;
    Vector2 costPanelHome, prevArrowHome, nextArrowHome;
    System.Action onClosed;
    RenderTexture videoTexture;

    void Awake()
    {
        if (costPanel != null) costPanelHome = costPanel.anchoredPosition;
        if (prevArrow != null) prevArrowHome = prevArrow.anchoredPosition;
        if (nextArrow != null) nextArrowHome = nextArrow.anchoredPosition;
        if (view != null && !IsActive) HideImmediate();
    }

    void OnDestroy()
    {
        if (videoTexture != null) videoTexture.Release();
    }

    // ─── 開く / 閉じる ──────────────────────────────────────────
    public void Open(System.Action closed = null)
    {
        if (IsActive) return;
        onClosed = closed;
        IsActive = true;
        openedFrame = Time.frameCount;
        heldDirection = 0;
        ShowBlock(index);
        PlaySE(openSE);
        StartCoroutine(Fade(true));
    }

    public void Close()
    {
        if (!IsActive || fading) return;
        StopAllCoroutines();
        punchRoutine = shakeRoutine = stampRoutine = arrowRoutine = null;
        sliding = false;
        queuedStep = 0;
        if (blockHolder != null) blockHolder.anchoredPosition = new Vector2(0f, blockHolder.anchoredPosition.y);
        if (videoPlayer != null) videoPlayer.Stop();
        StartCoroutine(Fade(false));
    }

    IEnumerator Fade(bool open)
    {
        fading = true;
        view.gameObject.SetActive(true);
        view.interactable = false;
        view.blocksRaycasts = true;

        float from = open ? 0f : 1f, to = open ? 1f : 0f;
        for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            view.alpha = Mathf.Lerp(from, to, t / fadeDuration);
            yield return null;
        }
        view.alpha = to;
        fading = false;

        if (open)
        {
            view.interactable = true;
        }
        else
        {
            HideImmediate();
            IsActive = false;
            closedFrame = Time.frameCount;
            var callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }
    }

    void HideImmediate()
    {
        view.alpha = 0f;
        view.interactable = false;
        view.blocksRaycasts = false;
        view.gameObject.SetActive(false);
    }

    // ─── 毎フレーム ─────────────────────────────────────────────
    void Update()
    {
        if (!IsActive) return;

        UpdateVideoBar();

        // 開いたフレーム（町で押した決定）と、フェード中は操作しない
        if (fading || Time.frameCount == openedFrame) return;

        if (CancelPressed()) { Close(); return; }

        int step = ReadStep();
        if (step != 0) Step(step);

        if (ConfirmPressed()) Craft();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        var kb = Keyboard.current;
        if (kb != null && kb.f9Key.wasPressedThisFrame)
        {
            LabInventory.AddMaterial(LabMaterial.Gear, 10);
            LabInventory.AddMaterial(LabMaterial.Ingot, 10);
            RefreshCost();
        }
        if (kb != null && kb.f10Key.wasPressedThisFrame)
        {
            var ids = new string[blocks.Length];
            for (int i = 0; i < blocks.Length; i++) ids[i] = blocks[i].id;
            LabInventory.ResetAll(ids);
            ShowBlock(index);
        }
#endif
    }

    // ─── 入力 ───────────────────────────────────────────────────
    // 押した瞬間に1つ、押しっぱなしなら少し待ってから連続で送る
    int ReadStep()
    {
        int dir = 0;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += 1;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            float x = pad.dpad.ReadValue().x + pad.leftStick.ReadValue().x;
            if (x <= -stickDeadZone) dir -= 1;
            if (x >= stickDeadZone) dir += 1;
        }
        dir = System.Math.Sign(dir);

        if (dir == 0)
        {
            heldDirection = 0;
            return 0;
        }
        if (dir != heldDirection)
        {
            heldDirection = dir;
            nextRepeatTime = Time.unscaledTime + repeatDelay;
            return dir;
        }
        if (Time.unscaledTime >= nextRepeatTime)
        {
            nextRepeatTime = Time.unscaledTime + repeatInterval;
            return dir;
        }
        return 0;
    }

    static bool ConfirmPressed()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
        return MenuInput.ConfirmPressed();
    }

    static bool CancelPressed()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
        return MenuInput.CancelPressed();
    }

    // ─── ボタン（マウス） ───────────────────────────────────────
    public void ClickPrev() { ClearUISelection(); if (CanClick()) Step(-1); }
    public void ClickNext() { ClearUISelection(); if (CanClick()) Step(1); }
    public void ClickCraft() { ClearUISelection(); if (CanClick()) Craft(); }
    public void ClickBack() { ClearUISelection(); if (CanClick()) Close(); }

    bool CanClick() => IsActive && !fading;

    // クリックしたボタンが選択されたままだと、Enter でボタンも押されて二重に動くので外す
    static void ClearUISelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // ─── 選択（ベルトで送る） ───────────────────────────────────
    void Step(int dir)
    {
        if (blocks == null || blocks.Length < 2) return;
        if (sliding)
        {
            // 動いている途中の入力は、今の移動が終わったらすぐ続ける
            queuedStep = dir;
            return;
        }
        StartCoroutine(Slide(dir));
        NudgeArrow(dir);
    }

    // 右へ送る（dir=1）と、今のブロックは左へ流れていき、次のブロックが右から流れてくる
    IEnumerator Slide(int dir)
    {
        sliding = true;
        PlaySE(slideSE);
        float y = blockHolder.anchoredPosition.y;
        int next = (index + dir + blocks.Length) % blocks.Length;
        bool swapped = false;
        float prevX = 0f;

        for (float t = 0f; t < slideDuration; t += Time.unscaledDeltaTime)
        {
            float u = t / slideDuration;
            float x;
            if (u < 0.5f)
            {
                float k = u / 0.5f;
                x = -dir * slideDistance * k * k;               // 加速しながら出ていく
            }
            else
            {
                if (!swapped) { swapped = true; ShowBlock(next); prevX = dir * slideDistance; }
                float k = 1f - (u - 0.5f) / 0.5f;
                x = dir * slideDistance * k * k;                // 減速しながら止まる
            }
            MoveBelt(x - prevX);
            prevX = x;
            blockHolder.anchoredPosition = new Vector2(x, y);
            yield return null;
        }

        if (!swapped) ShowBlock(next);
        MoveBelt(-prevX);
        blockHolder.anchoredPosition = new Vector2(0f, y);
        sliding = false;

        if (queuedStep != 0)
        {
            int q = queuedStep;
            queuedStep = 0;
            Step(q);
        }
    }

    // ベルトの板とローラーをブロックと同じだけ動かす
    void MoveBelt(float dx)
    {
        beltOffset += dx;
        if (beltSlats != null)
        {
            var uv = beltSlats.uvRect;
            uv.x = -beltOffset / slatWidth;
            beltSlats.uvRect = uv;
        }
        if (rollers != null)
        {
            float deg = -dx / rollerRadius * Mathf.Rad2Deg;
            foreach (var r in rollers)
                if (r != null) r.Rotate(0f, 0f, deg);
        }
    }

    void NudgeArrow(int dir)
    {
        var arrow = dir < 0 ? prevArrow : nextArrow;
        if (arrow == null) return;
        if (arrowRoutine != null)
        {
            StopCoroutine(arrowRoutine);
            if (prevArrow != null) prevArrow.anchoredPosition = prevArrowHome;
            if (nextArrow != null) nextArrow.anchoredPosition = nextArrowHome;
        }
        arrowRoutine = StartCoroutine(NudgeRoutine(arrow, dir < 0 ? prevArrowHome : nextArrowHome, dir));
    }

    IEnumerator NudgeRoutine(RectTransform arrow, Vector2 home, int dir)
    {
        const float duration = 0.18f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Sin(t / duration * Mathf.PI);
            arrow.anchoredPosition = home + new Vector2(dir * 22f * k, 0f);
            arrow.localScale = Vector3.one * (1f + 0.12f * k);
            yield return null;
        }
        arrow.anchoredPosition = home;
        arrow.localScale = Vector3.one;
        arrowRoutine = null;
    }

    // ─── 表示 ───────────────────────────────────────────────────
    /// <summary>指定したブロックを表示する（エディタからの確認用にも使う）</summary>
    public void ShowBlock(int newIndex)
    {
        if (blocks == null || blocks.Length == 0) return;
        index = (newIndex % blocks.Length + blocks.Length) % blocks.Length;
        var b = blocks[index];

        if (blockIcon != null)
        {
            blockIcon.sprite = b.icon;
            blockIcon.enabled = b.icon != null;
            blockIcon.rectTransform.localScale = Vector3.one;
            FitIcon(b.icon);
        }
        if (nameLabel != null) nameLabel.text = b.displayName;
        if (descriptionLabel != null) descriptionLabel.text = b.description;

        ShowDemo(b);
        RefreshCost();
    }

    // ブロックの形（横長・L字・正方形）に合わせて、枠に収まる大きさにする
    void FitIcon(Sprite sprite)
    {
        if (sprite == null) return;
        float aspect = sprite.rect.width / sprite.rect.height;
        float w = iconMaxSize.x, h = w / aspect;
        if (h > iconMaxSize.y) { h = iconMaxSize.y; w = h * aspect; }
        var rt = blockIcon.rectTransform;
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = Vector2.zero;

        // 「制作済み」のハンコはブロックの真ん中あたりに押す
        if (craftedStamp != null)
            ((RectTransform)craftedStamp.transform).anchoredPosition = new Vector2(10f, h * 0.5f);
    }

    void ShowDemo(LabBlockEntry b)
    {
        videoTime = 0f;
        bool hasVideo = b.demoVideo != null && videoPlayer != null && videoImage != null;

        if (demoImage != null)
        {
            demoImage.sprite = b.demoImage;
            demoImage.enabled = !hasVideo && b.demoImage != null;
        }
        if (videoImage != null) videoImage.enabled = hasVideo;

        if (videoPlayer == null) return;
        if (!hasVideo || !Application.isPlaying)
        {
            videoPlayer.Stop();
            return;
        }

        if (videoTexture == null)
        {
            videoTexture = new RenderTexture(640, 360, 0);
            videoTexture.Create();
        }
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoTexture;
        videoPlayer.isLooping = true;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
        videoPlayer.clip = b.demoVideo;
        videoImage.texture = videoTexture;
        videoPlayer.Play();
    }

    void UpdateVideoBar()
    {
        float progress;
        if (videoPlayer != null && videoImage != null && videoImage.enabled && videoPlayer.length > 0.0)
        {
            progress = (float)(videoPlayer.time / videoPlayer.length);
        }
        else
        {
            videoTime += Time.unscaledDeltaTime;
            progress = Mathf.Repeat(videoTime / fakeVideoLength, 1f);

            // 映像が無い時は、説明の絵をゆっくり揺らして動きを付ける
            if (demoImage != null && demoImage.enabled)
            {
                float s = 1f + 0.025f * Mathf.Sin(videoTime * Mathf.PI * 2f / fakeVideoLength * 2f);
                demoImage.rectTransform.localScale = new Vector3(s, s, 1f);
            }
        }

        if (progressFill != null) progressFill.fillAmount = progress;
        if (progressKnob != null && progressTrack != null)
        {
            float w = progressTrack.rect.width;
            progressKnob.anchoredPosition = new Vector2(-w * 0.5f + w * progress, progressKnob.anchoredPosition.y);
        }
    }

    void RefreshCost()
    {
        if (blocks == null || blocks.Length == 0) return;
        var b = blocks[index];
        int gear = LabInventory.GetMaterial(LabMaterial.Gear);
        int ingot = LabInventory.GetMaterial(LabMaterial.Ingot);
        bool crafted = LabInventory.IsCrafted(b.id);

        SetCostLabel(gearLabel, gear, b.gearCost, crafted);
        SetCostLabel(ingotLabel, ingot, b.ingotCost, crafted);

        if (craftedStamp != null) craftedStamp.SetActive(crafted);
        if (craftLabel != null) craftLabel.text = crafted ? "制作済み" : "制作";
        if (craftButtonImage != null) craftButtonImage.color = crafted ? craftedButtonColor : craftButtonColor;
    }

    void SetCostLabel(TMP_Text label, int have, int need, bool crafted)
    {
        if (label == null) return;
        bool shortage = !crafted && have < need;
        string haveText = shortage ? $"<color=#{ColorUtility.ToHtmlStringRGB(shortageColor)}>{have}</color>" : have.ToString();
        label.text = $"{haveText} / {need}";
        label.color = numberColor;
    }

    // ─── 制作 ───────────────────────────────────────────────────
    void Craft()
    {
        if (sliding || blocks == null || blocks.Length == 0) return;
        var b = blocks[index];

        if (LabInventory.IsCrafted(b.id))
        {
            PlaySE(failSE);
            Punch(blockIcon != null ? blockIcon.rectTransform : null, 0.06f);
            return;
        }

        if (!LabInventory.TryCraft(b.id, b.gearCost, b.ingotCost))
        {
            PlaySE(failSE);
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeRoutine = StartCoroutine(Shake(costPanel, costPanelHome));
            return;
        }

        PlaySE(craftSE);
        RefreshCost();
        Punch(blockIcon != null ? blockIcon.rectTransform : null, 0.18f);
        if (craftedStamp != null)
        {
            if (stampRoutine != null) StopCoroutine(stampRoutine);
            stampRoutine = StartCoroutine(StampIn(craftedStamp.transform));
        }
    }

    void Punch(RectTransform target, float amount)
    {
        if (target == null) return;
        if (punchRoutine != null) StopCoroutine(punchRoutine);
        punchRoutine = StartCoroutine(PunchRoutine(target, amount));
    }

    IEnumerator PunchRoutine(RectTransform target, float amount)
    {
        const float duration = 0.3f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float u = t / duration;
            float s = 1f + amount * Mathf.Sin(u * Mathf.PI * 2.5f) * (1f - u);
            target.localScale = new Vector3(s, 2f - s, 1f);
            yield return null;
        }
        target.localScale = Vector3.one;
        punchRoutine = null;
    }

    IEnumerator Shake(RectTransform target, Vector2 home)
    {
        if (target == null) yield break;
        const float duration = 0.35f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float u = t / duration;
            target.anchoredPosition = home + new Vector2(Mathf.Sin(u * Mathf.PI * 9f) * 16f * (1f - u), 0f);
            yield return null;
        }
        target.anchoredPosition = home;
        shakeRoutine = null;
    }

    // 「制作済み」のハンコを上から押す
    IEnumerator StampIn(Transform stamp)
    {
        const float duration = 0.22f;
        var cg = stamp.GetComponent<CanvasGroup>();
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float u = t / duration;
            stamp.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, u * u);
            if (cg != null) cg.alpha = u;
            yield return null;
        }
        stamp.localScale = Vector3.one;
        if (cg != null) cg.alpha = 1f;
        stampRoutine = null;
    }

    void PlaySE(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
}
