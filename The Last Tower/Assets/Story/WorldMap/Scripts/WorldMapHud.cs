using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// ステージマップの常時表示UI
///
/// - 上の真ん中：World（ワールド番号）と、その下にワールド名
/// - 右上      ：マイタウンボタンと設定ボタン
///   マイタウン → 「マイタウンに移動しますか？」の確認 → はいでフェードしてマイタウンへ
///   設定       → 設定画面（SettingsMenu）を開く。Esc／Start でも開ける（SettingsMenu 側で受けている）
///
/// 【操作】
/// - マウス    : ボタンに乗せると光る、クリックで決定
/// - キーボード: Tab でマイタウン。確認中は A/D・←→ で選択、Space/Enter で決定、Backspace で閉じる
/// - パッド    : Select(View) でマイタウン。確認中は Dpad 左右で選択、A で決定、B で閉じる
///
/// WorldMapController が毎フレーム Tick を呼ぶ。true を返したフレームは乗り物を動かさない
/// </summary>
public class WorldMapHud : MonoBehaviour
{
    [Header("── ワールド表示 ──────────────────")]
    [Tooltip("このステージマップのワールド。空なら最後に入ったワールドを探して出す")]
    public WorldData world;
    public TMP_Text worldNumberLabel;
    public TMP_Text worldNameLabel;

    [Header("── 右上のボタン ──────────────────")]
    public RectTransform townButton;
    public Image townButtonFace;
    public RectTransform settingsButton;
    public Image settingsButtonFace;

    [Header("── マイタウン確認 ─────────────────")]
    public GameObject confirmRoot;
    public RectTransform confirmFrame;
    public RectTransform yesButton;
    public Image yesButtonFace;
    public RectTransform noButton;
    public Image noButtonFace;

    [Header("── 設定画面 ─────────────────────")]
    [Tooltip("SettingsMenu がまだ無いとき（このシーンから直接始めたとき）に出す設定画面のプレハブ")]
    public GameObject settingsPrefab;

    [Header("── 色 ────────────────────────")]
    public Color normalColor = new Color(0.97f, 0.96f, 0.93f);
    public Color hoverColor = new Color(0.80f, 0.79f, 0.76f);

    [Header("── SE ────────────────────────")]
    public AudioSource audioSource;
    public AudioClip moveSE;
    public AudioClip confirmSE;
    public AudioClip cancelSE;

    public bool IsConfirmOpen => confirmRoot != null && confirmRoot.activeSelf;

    bool yesSelected;
    bool leaving;
    int openedFrame = -1;

    void Start()
    {
        if (confirmRoot != null) confirmRoot.SetActive(false);
        ShowWorld();

        // このシーンから直接始めたときは設定画面が無いので用意しておく
        // （SettingsMenu の Start で中身が初期化されるので、押されてからではなく先に作る）
        if (SettingsMenu.Instance == null && settingsPrefab != null)
            Instantiate(settingsPrefab);

        RefreshButtons(-1);
    }

    void ShowWorld()
    {
        var w = world != null ? world : FindLastWorld();
        if (worldNumberLabel != null) worldNumberLabel.text = w != null ? "World " + w.worldNumber : "World";
        if (worldNameLabel != null) worldNameLabel.text = w != null ? w.worldName : "";
    }

    static WorldData FindLastWorld()
    {
        string id = WorldMapProgress.LastWorldId;
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var w in Resources.FindObjectsOfTypeAll<WorldData>())
            if (w != null && w.worldId == id) return w;
        return null;
    }

    /// <summary>
    /// 毎フレーム呼ぶ。HUD が入力を使ったフレーム（確認中・ボタンを押した）は true
    /// </summary>
    public bool Tick()
    {
        if (leaving) return true;
        if (IsConfirmOpen) return UpdateConfirm();

        // ─ 右上のボタン ─
        bool overTown = MenuInput.IsPointerOver(townButton);
        bool overSettings = MenuInput.IsPointerOver(settingsButton);
        RefreshButtons(overTown ? 0 : overSettings ? 1 : -1);

        if (MenuInput.LeftClicked())
        {
            if (overTown) { OpenConfirm(); return true; }
            if (overSettings) { OpenSettings(); return true; }
        }

        if (TownShortcutPressed())
        {
            OpenConfirm();
            return true;
        }
        return false;
    }

    // ─── マイタウン確認 ─────────────────────────────────────────────
    public void OpenConfirm()
    {
        if (confirmRoot == null) return;
        PlaySE(confirmSE);
        yesSelected = false; // 誤って移動しないよう「いいえ」から
        openedFrame = Time.frameCount;
        confirmRoot.SetActive(true);
        RefreshConfirm();
        RefreshButtons(-1);
    }

    void CloseConfirm()
    {
        PlaySE(cancelSE);
        confirmRoot.SetActive(false);
    }

    bool UpdateConfirm()
    {
        if (Time.frameCount == openedFrame) return true;

        // マウス
        bool overYes = MenuInput.IsPointerOver(yesButton);
        bool overNo = MenuInput.IsPointerOver(noButton);
        if (MenuInput.PointerMoved() && (overYes || overNo) && overYes != yesSelected)
        {
            yesSelected = overYes;
            PlaySE(moveSE);
            RefreshConfirm();
        }
        if (MenuInput.LeftClicked())
        {
            if (overYes) { GoToTown(); return true; }
            if (overNo || !MenuInput.IsPointerOver(confirmFrame)) { CloseConfirm(); return true; }
        }

        // キー・パッド
        if (MenuInput.CancelPressed() || TownShortcutPressed())
        {
            CloseConfirm();
            return true;
        }

        int h = HorizontalTap();
        if (h != 0 && (h < 0) != yesSelected)
        {
            yesSelected = h < 0; // 左が「はい」
            PlaySE(moveSE);
            RefreshConfirm();
        }

        if (ConfirmPressed())
        {
            if (yesSelected) GoToTown();
            else CloseConfirm();
        }
        return true;
    }

    void GoToTown()
    {
        PlaySE(confirmSE);
        leaving = true;
        WorldMapProgress.GoToTown(); // SceneFadeManager があればフェードして移動
    }

    void RefreshConfirm()
    {
        if (yesButtonFace != null) yesButtonFace.color = yesSelected ? hoverColor : normalColor;
        if (noButtonFace != null) noButtonFace.color = yesSelected ? normalColor : hoverColor;
    }

    // ─── 設定 ───────────────────────────────────────────────────
    public void OpenSettings()
    {
        if (SettingsMenu.Instance == null)
        {
            Debug.LogWarning("[WorldMapHud] SettingsMenu が見つかりません");
            return;
        }
        if (GameStateManager.IsPaused) return; // もう開いている
        PlaySE(confirmSE);
        SettingsMenu.Instance.Toggle();
    }

    // ─── 共通 ───────────────────────────────────────────────────
    // hovered: 0 = マイタウン, 1 = 設定, -1 = なし
    void RefreshButtons(int hovered)
    {
        if (townButtonFace != null) townButtonFace.color = hovered == 0 ? hoverColor : normalColor;
        if (settingsButtonFace != null) settingsButtonFace.color = hovered == 1 ? hoverColor : normalColor;
    }

    static bool TownShortcutPressed()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.tabKey.wasPressedThisFrame) return true;
        var pad = Gamepad.current;
        return pad != null && pad.selectButton.wasPressedThisFrame;
    }

    static int HorizontalTap()
    {
        int h = 0;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) h -= 1;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) h += 1;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) h -= 1;
            if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) h += 1;
        }
        return h;
    }

    static bool ConfirmPressed()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
        return MenuInput.ConfirmPressed();
    }

    void PlaySE(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
}
