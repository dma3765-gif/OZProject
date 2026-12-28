using System;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

[Serializable]
public struct SStatData
{
    [Header("레벨 배율 적용 스탯")]
    public float Hp;
    public float Attack;
    public float Magic;
    public float Defense;
    public float MagicDefense;
    public float AttackSpeed;
    [Header("레벨 배율 미적용 스탯")]
    public float MpStart;
    public float MpMax;
    public float MpRegen;
    public float MoveSpeed;
    public int AttackRange;
}

public static class CStatCalculator
{
    /// <summary>
    /// 스탯 구조체 2가지의 합계를 반환
    /// </summary>
    /// <param name="stat1">더할 스탯 1</param>
    /// <param name="stat2">더할 스탯 2</param>
    /// <returns></returns>
    public static SStatData StatPlus(SStatData stat1, SStatData stat2)
    {
        SStatData stat = default;

        // 배율 적용 스탯
        stat.Attack = stat1.Attack + stat2.Attack;
        stat.Hp = stat1.Hp + stat2.Hp;
        stat.Magic = stat1.Magic + stat2.Magic;
        stat.Defense = stat1.Defense + stat2.Defense;
        stat.MagicDefense = stat1.MagicDefense + stat2.MagicDefense;
        stat.AttackSpeed = stat1.AttackSpeed + stat2.AttackSpeed;

        // 배율 미적용 스탯
        stat.AttackRange = stat1.AttackRange + stat2.AttackRange;
        stat.MoveSpeed = stat1.MoveSpeed + stat2.MoveSpeed;
        stat.MpMax = Mathf.Max(stat1.MpMax, stat2.MpMax);
        stat.MpStart = stat1.MpStart + stat2.MpStart;
        stat.MpRegen = stat1.MpRegen + stat2.MpRegen;

        return stat;
    }


    /// <summary>
    /// 스탯에 아이템 배율 적용 
    /// 계산식 : 스탯 + (스탯 * 아이템배율)
    /// </summary>
    /// <param name="stat">캐릭터 스탯</param>
    /// <param name="item">아이템 배율 0이상</param>
    /// <returns></returns>
    public static SStatData ItemStatAply(SStatData stat, SStatData item)
    {
        stat.Attack += stat.Attack * item.Attack;
        stat.Hp += stat.Hp * item.Hp;
        stat.Magic += stat.Magic * item.Magic;
        stat.AttackSpeed += stat.AttackSpeed * item.AttackSpeed;

        return stat;
    }

    /// <summary>
    /// 스탯에 곱하기 적용
    /// </summary>
    /// <param name="statData">곱할 스탯</param>
    /// <param name="multyply">배율</param>
    /// <returns></returns>
    public static SStatData StatMultiply(SStatData statData, float multyply)
    {
        // 레벨 배율 적용 스탯
        statData.Attack *= multyply;
        statData.Hp *= multyply;
        statData.Magic *= multyply;
        statData.Defense *= multyply;
        statData.MagicDefense *= multyply;
        statData.AttackSpeed *= multyply;

        return statData;
    }
}


public class CAllDataBase : PersistentSingleton<CAllDataBase>
{
    [SerializeField] private CDataBaseSO_Enemys _enemys;
    [SerializeField] private CDataBaseSO_Players _players;
    [SerializeField] private CDataBaseSO_Items _items;

    public CDataBaseSO_Enemys Enemys => _enemys;
    public CDataBaseSO_Players Players => _players;
    public CDataBaseSO_Items Items => _items;

    #region public 메소드
    /// <summary>
    /// 검색할 데이터베이스 타입, ID, 레벨 입력시 스탯정보 out
    /// </summary>
    /// <param name="type">적, 유저, 아이템</param>
    /// <param name="id">검색할 ID</param>
    /// <param name="level">배율 적용할 레벨</param>
    /// <param name="stat">출력되는 스탯정보</param>
    /// <returns></returns>
    public bool TryGetStatData(EObjectType type, string id, int level, out SStatData stat)
    {
        stat = default;
        switch (type)
        {
            case EObjectType.None:
                return false;

            case EObjectType.Player:
                if (Players.TryGetData(id, out var player))
                {
                    stat = GetPlayerLevelStat(player, level); 
                    return true;
                }
                break;

            case EObjectType.Enemy:
                if (Enemys.TryGetData(id, out var enemy))
                {
                    stat = GetEnemyLevelStat(enemy, level);
                    return true;
                }
                break;

            case EObjectType.Item:
                if (Items.TryGetData(id, out var item))
                {
                    stat = GetItemLevelStat(item, level);
                    return true;
                }
                break;

            case EObjectType.Wall:
                break;
        }
        Debug.LogWarning($"{id} : 데이터 베이스에 없음");
        return false;
    }
    #endregion


    #region private 메소드
    private SStatData GetEnemyLevelStat(CDataSO_Object_Enemy enemy, int level)
    {
        SStatData stat = enemy.StatData;

        for (int i = 0; i < level - 1; i++)
        {
            CStatCalculator.StatMultiply(stat, enemy.Multiply);
        }
        stat.AttackSpeed = enemy.StatData.AttackSpeed + (level - 1) * 0.1f;

        return stat;
    }

    private SStatData GetPlayerLevelStat(CDataSO_Object_Player player, int level)
    {
        SStatData stat = player.StatData;

        for (int i = 0; i < level - 1; i++)
        {
            CStatCalculator.StatMultiply(stat, player.Multiply);
        }
        stat.AttackSpeed = player.StatData.AttackSpeed + (level - 1) * 0.1f;

        return stat;
    }

    private SStatData GetItemLevelStat(CDataSO_Object_Item item, int level)
    {
        SStatData stat = item.StatData;

        for (int i = 0; i < level - 1; i++)
        {
            CStatCalculator.StatMultiply(stat, item.Multiply);
        }

        return stat;
    }
    #endregion
}
