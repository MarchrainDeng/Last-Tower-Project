using UnityEngine;

/// <summary>
/// ラボで使う素材の所持数と、特殊ブロックの制作（解放）状況を保存する
///
/// 素材は今のところ仮の2種類（歯車・鉄インゴット）
/// 入手はあとで倉庫やステージ側から LabInventory.AddMaterial(LabMaterial.Gear, 3) のように呼ぶ
/// ステージ側で使えるかどうかは LabInventory.IsCrafted("sticky") で調べる
/// </summary>
public enum LabMaterial
{
    Gear,   // 歯車
    Ingot,  // 鉄インゴット
}

public static class LabInventory
{
    const string MaterialPrefix = "Lab_Material_";
    const string CraftedPrefix = "Lab_Crafted_";

    // ─── 素材 ───────────────────────────────────────────────────
    public static int GetMaterial(LabMaterial material)
    {
        return PlayerPrefs.GetInt(MaterialPrefix + material, 0);
    }

    public static void AddMaterial(LabMaterial material, int amount)
    {
        PlayerPrefs.SetInt(MaterialPrefix + material, Mathf.Max(0, GetMaterial(material) + amount));
        PlayerPrefs.Save();
    }

    public static bool HasMaterials(int gear, int ingot)
    {
        return GetMaterial(LabMaterial.Gear) >= gear && GetMaterial(LabMaterial.Ingot) >= ingot;
    }

    // ─── 特殊ブロック ────────────────────────────────────────────
    public static bool IsCrafted(string blockId)
    {
        return PlayerPrefs.GetInt(CraftedPrefix + blockId, 0) == 1;
    }

    /// <summary>素材を使って制作する。素材が足りない・制作済みなら何もせず false</summary>
    public static bool TryCraft(string blockId, int gear, int ingot)
    {
        if (IsCrafted(blockId) || !HasMaterials(gear, ingot)) return false;

        PlayerPrefs.SetInt(MaterialPrefix + LabMaterial.Gear, GetMaterial(LabMaterial.Gear) - gear);
        PlayerPrefs.SetInt(MaterialPrefix + LabMaterial.Ingot, GetMaterial(LabMaterial.Ingot) - ingot);
        PlayerPrefs.SetInt(CraftedPrefix + blockId, 1);
        PlayerPrefs.Save();
        return true;
    }

    // ─── デバッグ用 ──────────────────────────────────────────────
    public static void ResetAll(string[] blockIds)
    {
        foreach (LabMaterial m in System.Enum.GetValues(typeof(LabMaterial)))
            PlayerPrefs.DeleteKey(MaterialPrefix + m);
        foreach (var id in blockIds)
            PlayerPrefs.DeleteKey(CraftedPrefix + id);
        PlayerPrefs.Save();
    }
}
