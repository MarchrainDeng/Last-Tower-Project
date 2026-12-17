using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// ラボに並ぶ特殊ブロック1つ分の情報（インスペクターで編集できる）
/// </summary>
[System.Serializable]
public class LabBlockEntry
{
    [Tooltip("保存とステージ側の判定に使うID（LabInventory.IsCrafted に渡す）")]
    public string id;
    public string displayName;
    [TextArea(2, 4)] public string description;

    [Tooltip("ベルトコンベアの上に乗る絵")]
    public Sprite icon;

    [Header("説明の映像")]
    [Tooltip("入れると右上の画面で再生する。空なら下の絵を出す")]
    public VideoClip demoVideo;
    [Tooltip("映像が無い時に出す説明の絵")]
    public Sprite demoImage;

    [Header("必要な素材")]
    public int gearCost;
    public int ingotCost;
}
