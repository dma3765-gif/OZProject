using UnityEngine;

/// <summary>
/// 전투 한 번 동안 몬스터에 적용할 강화 (추가 몬스터 수, 스탯 비율). 악마의 제안 위험을 소환 수치로 바꾼다.
/// </summary>
public struct SMonsterModifier
{
    // 이번 전투에 추가로 소환할 몬스터 수 (웨이브에 나눠 넣음)
    public int ExtraCount;

    // 몬스터 레벨 스탯에 곱할 비율 보너스 (0.2 = 20%)
    public SStatData StatRatio;

    /// <summary>
    /// 악마의 제안 위험을 몬스터 강화로 바꾼다. (체력 / 공격력은 % 값 → 비율)
    /// </summary>
    public static SMonsterModifier FromRisk(SRolledRisk risk)
    {
        SMonsterModifier modifier = default;

        switch (risk.Type)
        {
            case EMonsterRiskType.MonsterCount:
                modifier.ExtraCount = Mathf.Max(0, risk.Value);
                break;

            case EMonsterRiskType.MonsterHp:
                modifier.StatRatio.Hp = risk.Value * 0.01f;
                break;

            case EMonsterRiskType.MonsterAttack:
                modifier.StatRatio.Attack = risk.Value * 0.01f;
                break;
        }

        return modifier;
    }
}
