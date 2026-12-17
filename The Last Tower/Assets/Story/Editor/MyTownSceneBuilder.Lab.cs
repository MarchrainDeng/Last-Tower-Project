using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// マイタウンの「ラボ」画面を組み立てる（仕様書「ラボ」シートの例イメージの配置）
/// - 真ん中：ベルトコンベアに乗った特殊ブロックと左右の矢印
/// - 右上：説明の文章と映像（映像が無い間は説明の絵）
/// - 下：名前、所持数/必要数、制作ボタン
///
/// Build から呼ばれるほか、メニュー Tools/Story/Add Lab To MyTown Scene で
/// 今の MyTownScene にラボ画面だけを足し直せる（町の他の部分は触らない）
/// </summary>
public static partial class MyTownSceneBuilder
{
    const string LabArtDir = "Assets/Story/Lab/Art";

    struct LabArt
    {
        public Sprite room, belt, slat, roller, panel, frame, arrow, gear, ingot;
    }

    [MenuItem("Tools/Story/Add Lab To MyTown Scene")]
    public static void AddLabToScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var canvasGo = GameObject.Find("Canvas");
        var ctrl = Object.FindFirstObjectByType<MyTownController>();
        if (canvasGo == null || ctrl == null)
        {
            Debug.LogError("[MyTownSceneBuilder] MyTownScene に Canvas か MyTownController が見つかりません");
            return;
        }

        // 前に足したラボがあれば作り直す
        var oldView = canvasGo.transform.Find("LabView");
        if (oldView != null) Object.DestroyImmediate(oldView.gameObject);
        var oldLab = Object.FindFirstObjectByType<MyTownLab>();
        if (oldLab != null) Object.DestroyImmediate(oldLab.gameObject);

        circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        ctrl.lab = BuildLab((RectTransform)canvasGo.transform, font);
        EditorUtility.SetDirty(ctrl);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[MyTownSceneBuilder] MyTownScene にラボを追加しました");
    }

    static LabArt MakeLabArt()
    {
        Directory.CreateDirectory(LabArtDir);
        return new LabArt
        {
            room = LabInkArt.MakeRoom(LabArtDir),
            belt = LabInkArt.MakeBelt(LabArtDir),
            slat = LabInkArt.MakeBeltSlat(LabArtDir),
            roller = LabInkArt.MakeRoller(LabArtDir),
            panel = LabInkArt.MakePanel(LabArtDir),
            frame = LabInkArt.MakeFrame(LabArtDir),
            arrow = LabInkArt.MakeArrow(LabArtDir),
            gear = LabInkArt.MakeGearIcon(LabArtDir),
            ingot = LabInkArt.MakeIngotIcon(LabArtDir),
        };
    }

    static MyTownLab BuildLab(RectTransform canvas, TMP_FontAsset font)
    {
        var art = MakeLabArt();
        var ink = WorldMapInkArt.InkC;

        var labGo = new GameObject("MyTownLab", typeof(AudioSource), typeof(VideoPlayer), typeof(MyTownLab));
        var lab = labGo.GetComponent<MyTownLab>();
        lab.audioSource = labGo.GetComponent<AudioSource>();
        lab.audioSource.playOnAwake = false;
        lab.videoPlayer = labGo.GetComponent<VideoPlayer>();
        lab.videoPlayer.playOnAwake = false;
        lab.openSE = LoadSound("UI Decis.mp3");
        lab.slideSE = LoadSound("Lab/lab_slide.wav");
        lab.craftSE = LoadSound("Lab/lab_craft.wav");
        lab.failSE = LoadSound("Lab/lab_fail.wav");

        // 絵はゲームで使っている特殊ブロックの画像。説明の画像は LabShotCapture で撮ったゲーム画面
        lab.blocks = new[]
        {
            LabBlock("sticky", "接着ブロック", "周りのブロックとくっつき、\nひとつの塊になる。", "Assets/Sprites/SpecialBlock/StickyBlock.png", 5, 3),
            LabBlock("fixed", "固定ブロック", "置いた場所から動かない。\n崩れにくい土台になる。", "Assets/Sprites/SpecialBlock/FixedBlock.png", 3, 5),
            LabBlock("boost", "強化ブロック", "隣にある攻撃ブロックの\n攻撃速度が2倍になる。", "Assets/Sprites/SpecialBlock/強化ブロック.png", 6, 6),
            LabBlock("core", "コアブロック", "タワーの土台になるブロック。\nここから積み上げていく。", "Assets/Sprites/SpecialBlock/CoreBlock.png", 8, 4),
        };

        // 画面全体（一番手前）
        var viewGo = new GameObject("LabView", typeof(RectTransform), typeof(CanvasGroup));
        var view = viewGo.GetComponent<RectTransform>();
        view.SetParent(canvas, false);
        view.SetAsLastSibling();
        Stretch(view);
        lab.view = viewGo.GetComponent<CanvasGroup>();

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        fill.SetParent(view, false);
        Stretch(fill);
        fill.GetComponent<Image>().color = new Color(0.40f, 0.39f, 0.38f);   // 画面比が16:9でない時のすき間
        Center(view, "Room", Vector2.zero, new Vector2(1920f, 1080f), Color.white, art.room);

        // ─── ベルトコンベア ───
        var belt = Box(view, "Belt", new Vector2(0f, -126f), new Vector2(1920f, 140f), Color.white);
        belt.GetComponent<Image>().sprite = art.belt;

        var slatsGo = new GameObject("BeltSlats", typeof(RectTransform), typeof(RawImage));
        var slats = slatsGo.GetComponent<RectTransform>();
        slats.SetParent(view, false);
        slats.anchorMin = slats.anchorMax = slats.pivot = new Vector2(0.5f, 0.5f);
        slats.sizeDelta = new Vector2(1640f, 58f);
        slats.anchoredPosition = new Vector2(0f, -26f);
        lab.beltSlats = slatsGo.GetComponent<RawImage>();
        lab.beltSlats.texture = art.slat.texture;
        lab.beltSlats.raycastTarget = false;
        lab.slatWidth = 32f;
        lab.beltSlats.uvRect = new Rect(0f, 0f, 1640f / lab.slatWidth, 1f);

        lab.rollerRadius = 56f;
        lab.rollers = new[]
        {
            Center(view, "RollerL", new Vector2(-886f, -56f), new Vector2(120f, 120f), Color.white, art.roller),
            Center(view, "RollerR", new Vector2(886f, -56f), new Vector2(120f, 120f), Color.white, art.roller),
        };

        // ─── ブロック ───
        var holder = Layer(view, "BlockHolder");
        holder.anchoredPosition = new Vector2(0f, 4f);
        lab.blockHolder = holder;
        var icon = Center(holder, "BlockIcon", Vector2.zero, new Vector2(430f, 300f), Color.white, lab.blocks[0].icon);
        icon.pivot = new Vector2(0.5f, 0f);
        icon.anchoredPosition = Vector2.zero;
        lab.blockIcon = icon.GetComponent<Image>();

        // 「制作済み」のハンコ
        var stamp = Center(holder, "CraftedStamp", new Vector2(10f, 160f), new Vector2(320f, 104f), new Color(1f, 1f, 1f, 0.92f), art.frame);
        stamp.GetComponent<Image>().type = Image.Type.Sliced;
        stamp.localRotation = Quaternion.Euler(0f, 0f, 12f);
        stamp.gameObject.AddComponent<CanvasGroup>();
        var stampText = MakeText(stamp, "Label", "制作済み", font, 56f, new Vector2(0.5f, 0.5f), new Vector2(300f, 90f));
        stampText.color = ink;
        stampText.fontStyle = FontStyles.Bold;
        stampText.raycastTarget = false;
        stamp.gameObject.SetActive(false);
        lab.craftedStamp = stamp.gameObject;

        // 左右の矢印
        var prev = MakeLabButton(view, "PrevArrow", new Vector2(-290f, 150f), new Vector2(140f, 122f), art.arrow, false, out _);
        prev.transform.GetChild(0).localScale = new Vector3(-1f, 1f, 1f);
        var next = MakeLabButton(view, "NextArrow", new Vector2(290f, 150f), new Vector2(140f, 122f), art.arrow, false, out _);
        lab.prevArrow = (RectTransform)prev.transform;
        lab.nextArrow = (RectTransform)next.transform;
        UnityEventTools.AddPersistentListener(prev.onClick, lab.ClickPrev);
        UnityEventTools.AddPersistentListener(next.onClick, lab.ClickNext);

        // ─── 説明（右上） ───
        var info = Center(view, "InfoPanel", new Vector2(650f, 270f), new Vector2(560f, 480f), Color.white, art.panel);
        info.GetComponent<Image>().type = Image.Type.Sliced;
        var desc = MakeText(info, "Description", "", font, 34f, new Vector2(0.5f, 0.5f), new Vector2(470f, 116f));
        desc.rectTransform.anchoredPosition = new Vector2(0f, 162f);
        desc.alignment = TextAlignmentOptions.TopLeft;
        desc.fontStyle = FontStyles.Bold;
        desc.color = ink;
        desc.raycastTarget = false;
        lab.descriptionLabel = desc;

        var frame = Center(info, "VideoFrame", new Vector2(0f, -30f), new Vector2(512f, 302f), Color.white, art.frame);
        frame.GetComponent<Image>().type = Image.Type.Sliced;
        var mask = frame.gameObject.AddComponent<RectMask2D>();
        mask.padding = new Vector4(6f, 6f, 6f, 6f);
        var demo = Center(frame, "DemoImage", Vector2.zero, new Vector2(500f, 290f), Color.white, lab.blocks[0].demoImage);
        lab.demoImage = demo.GetComponent<Image>();
        var videoGo = new GameObject("Video", typeof(RectTransform), typeof(RawImage));
        var video = videoGo.GetComponent<RectTransform>();
        video.SetParent(frame, false);
        video.anchorMin = video.anchorMax = video.pivot = new Vector2(0.5f, 0.5f);
        video.sizeDelta = new Vector2(500f, 290f);
        lab.videoImage = videoGo.GetComponent<RawImage>();
        lab.videoImage.raycastTarget = false;
        lab.videoImage.enabled = false;
        // 枠線を映像の上に重ねる
        var frameLine = Center(frame, "FrameLine", Vector2.zero, new Vector2(512f, 302f), Color.white, art.frame);
        var frameLineImage = frameLine.GetComponent<Image>();
        frameLineImage.type = Image.Type.Sliced;
        frameLineImage.fillCenter = false;

        // 再生バー（一時停止マーク・線・丸）
        Center(info, "Pause_0", new Vector2(-232f, -205f), new Vector2(8f, 26f), ink, null);
        Center(info, "Pause_1", new Vector2(-218f, -205f), new Vector2(8f, 26f), ink, null);
        var track = Center(info, "ProgressTrack", new Vector2(18f, -205f), new Vector2(440f, 6f), WorldMapInkArt.Shade, null);
        lab.progressTrack = track;
        var progressFill = Center(track, "Fill", Vector2.zero, new Vector2(440f, 6f), ink, circle);
        var fillImage = progressFill.GetComponent<Image>();
        fillImage.sprite = null;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillAmount = 0.3f;
        lab.progressFill = fillImage;
        lab.progressKnob = Center(track, "Knob", new Vector2(-88f, 0f), new Vector2(24f, 24f), ink, circle);

        // ─── 名前・素材・制作（下） ───
        var namePlate = Center(view, "NamePlate", new Vector2(0f, -150f), new Vector2(620f, 96f), Color.white, art.panel);
        namePlate.GetComponent<Image>().type = Image.Type.Sliced;
        var nameText = MakeText(namePlate, "Label", "", font, 58f, new Vector2(0.5f, 0.5f), new Vector2(500f, 84f));
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 36f;
        nameText.fontSizeMax = 58f;
        nameText.fontStyle = FontStyles.Bold;
        nameText.color = ink;
        nameText.raycastTarget = false;
        lab.nameLabel = nameText;

        var cost = Center(view, "CostPanel", new Vector2(0f, -294f), new Vector2(680f, 150f), Color.white, art.panel);
        cost.GetComponent<Image>().type = Image.Type.Sliced;
        lab.costPanel = cost;
        var costTitle = MakeText(cost, "Title", "所持数 / 必要数", font, 28f, new Vector2(0.5f, 0.5f), new Vector2(400f, 40f));
        costTitle.rectTransform.anchoredPosition = new Vector2(0f, 40f);
        costTitle.fontStyle = FontStyles.Bold;
        costTitle.color = ink;
        costTitle.raycastTarget = false;
        Center(cost, "GearIcon", new Vector2(-248f, -20f), new Vector2(78f, 78f), Color.white, art.gear);
        lab.gearLabel = CostLabel(cost, "GearLabel", new Vector2(-100f, -20f), font, ink);
        Center(cost, "IngotIcon", new Vector2(72f, -20f), new Vector2(100f, 73f), Color.white, art.ingot);
        lab.ingotLabel = CostLabel(cost, "IngotLabel", new Vector2(215f, -20f), font, ink);

        var craft = MakeLabButton(view, "CraftButton", new Vector2(0f, -450f), new Vector2(460f, 120f), art.panel, true, out var craftImage);
        lab.craftButton = craft;
        lab.craftButtonImage = craftImage;
        var craftText = MakeText((RectTransform)craftImage.transform, "Label", "制作", font, 72f, new Vector2(0.5f, 0.5f), new Vector2(420f, 110f));
        craftText.fontStyle = FontStyles.Bold;
        craftText.color = ink;
        craftText.raycastTarget = false;
        lab.craftLabel = craftText;
        UnityEventTools.AddPersistentListener(craft.onClick, lab.ClickCraft);

        // 戻るボタン（左上）
        var back = MakeLabButton(view, "BackButton", Vector2.zero, new Vector2(220f, 80f), art.panel, true, out var backImage);
        var backRect = (RectTransform)back.transform;
        backRect.anchorMin = backRect.anchorMax = new Vector2(0f, 1f);
        backRect.anchoredPosition = new Vector2(150f, -70f);
        var backText = MakeText((RectTransform)backImage.transform, "Label", "戻る", font, 40f, new Vector2(0.5f, 0.5f), new Vector2(200f, 70f));
        backText.fontStyle = FontStyles.Bold;
        backText.color = ink;
        backText.raycastTarget = false;
        UnityEventTools.AddPersistentListener(back.onClick, lab.ClickBack);

        // 操作の案内（右下）
        var hint = MakeText(view, "Hint", "A / D  選ぶ　　Enter  制作　　Esc  戻る", font, 26f, new Vector2(1f, 0f), new Vector2(700f, 40f));
        hint.rectTransform.pivot = new Vector2(1f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(-36f, 26f);
        hint.alignment = TextAlignmentOptions.BottomRight;
        hint.color = ink;
        hint.raycastTarget = false;

        lab.ShowBlock(0);
        viewGo.SetActive(false);
        return lab;
    }

    static LabBlockEntry LabBlock(string id, string name, string description, string iconPath, int gear, int ingot)
    {
        var icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        if (icon == null) Debug.LogWarning("[MyTownSceneBuilder] ラボのブロック画像が見つかりません: " + iconPath);
        return new LabBlockEntry
        {
            id = id, displayName = name, description = description, icon = icon,
            demoImage = AssetDatabase.LoadAssetAtPath<Sprite>(LabArtDir + "/Shot_" + id + ".png"),
            gearCost = gear, ingotCost = ingot,
        };
    }

    // 画像つきのボタン。見た目は子の Image（矢印の反転や拡大をボタン本体と分けるため）
    static Button MakeLabButton(RectTransform parent, string name, Vector2 position, Vector2 size, Sprite sprite, bool sliced, out Image image)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = position;

        var imageRect = Center(rt, "Image", Vector2.zero, size, Color.white, sprite);
        image = imageRect.GetComponent<Image>();
        image.raycastTarget = true;
        if (sliced) image.type = Image.Type.Sliced;

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color(0.86f, 0.86f, 0.86f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        return button;
    }

    static TMP_Text CostLabel(RectTransform parent, string name, Vector2 position, TMP_FontAsset font, Color color)
    {
        var t = MakeText(parent, name, "0 / 0", font, 54f, new Vector2(0.5f, 0.5f), new Vector2(200f, 70f));
        t.rectTransform.anchoredPosition = position;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }
}
