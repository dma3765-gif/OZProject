using UnityEngine;

/// <summary>
/// 슬롯강화 종류. 값이 저장 배열(CSaveLoad.SaveInfo.SlotLevels)의 번호와 같다.
/// </summary>
public enum ESlotUpgradeType
{
    Hp = 0,
    Attack = 1,
    Magic = 2,
    AttackSpeed = 3
}

/// <summary>
/// 슬롯강화 규칙. 강화 레벨은 세이브(CSaveLoad)에 두고, 전투에서는 모든 영웅 스탯에 비율 보너스로 더한다.
/// ㄴ 레벨당 해당 스탯 +10% (체력 / 공격력 / 주문력 / 공격 속도)
/// </summary>
public static class CSlotUpgrade
{
    // 강화 1레벨당 스탯 증가율 (0.1 = 10%)
    public const float BonusPerLevel = 0.1f;

    /// <summary>
    /// 지금 강화 레벨. 세이브 매니저가 없으면(배틀 씬 단독 실행) 0
    /// </summary>
    public static int GetLevel(ESlotUpgradeType type)
    {
        return CSaveLoad.HasInstance ? CSaveLoad.Instance.GetSlotLevel((int)type) : 0;
    }

    /// <summary>
    /// 강화 레벨에 따른 증가율 (레벨 3 → 0.3)
    /// </summary>
    public static float GetBonus(int level)
    {
        return Mathf.Max(0, level) * BonusPerLevel;
    }

    /// <summary>
    /// 모든 강화를 합친 스탯 비율 보너스. 전투 스탯 계산(CHeroCombat)에서 아이템 비율과 더해 쓴다.
    /// </summary>
    public static SStatData GetStatRatio()
    {
        SStatData ratio = default;
        ratio.Hp = GetBonus(GetLevel(ESlotUpgradeType.Hp));
        ratio.Attack = GetBonus(GetLevel(ESlotUpgradeType.Attack));
        ratio.Magic = GetBonus(GetLevel(ESlotUpgradeType.Magic));
        ratio.AttackSpeed = GetBonus(GetLevel(ESlotUpgradeType.AttackSpeed));
        return ratio;
    }

    /// <summary>
    /// 골드를 내고 강화 레벨을 1 올린 뒤 저장한다. 최대 레벨이거나 골드가 부족하면 false
    /// </summary>
    public static bool TryUpgrade(ESlotUpgradeType type, int cost, int maxLevel)
    {
        if (!CSaveLoad.HasInstance)
        {
            return false;
        }

        CSaveLoad save = CSaveLoad.Instance;
        int level = save.GetSlotLevel((int)type);

        if (level >= maxLevel || save.SaveInfo.Gold < cost)
        {
            return false;
        }

        save.SetGold(save.SaveInfo.Gold - cost);
        save.SetSlotLevel((int)type, level + 1);
        save.Save();
        return true;
    }
}
