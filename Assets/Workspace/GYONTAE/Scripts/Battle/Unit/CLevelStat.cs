using UnityEngine;

/// <summary>
/// 팀 공용 SStatData 에 레벨 배율을 적용하는 헬퍼.
/// 레벨 1 은 기본 스탯 그대로, 레벨이 1 오를 때마다 multiply 배.
/// </summary>
public static class CLevelStat
{
    /// <summary>
    /// 영웅 / 몬스터의 레벨 스탯. 기본 스탯 × multiply^(level - 1), 공격 속도는 레벨당 +0.1 (Mp / 이동속도 / 사거리는 그대로)
    /// </summary>
    public static SStatData Apply(SStatData baseStat, float multiply, int level)
    {
        int upCount = Mathf.Max(0, level - 1);

        if (upCount == 0 || multiply <= 0f)
        {
            return baseStat;
        }

        float scale = GetScale(multiply, level);

        SStatData stat = baseStat;
        stat.Hp *= scale;
        stat.Attack *= scale;
        stat.Magic *= scale;
        stat.Defense *= scale;
        stat.MagicDefense *= scale;
        // 공속 레벨 배율에서 제외
        //stat.AttackSpeed *= scale;

        // 레벨 당 공속 0.1증가
        stat.AttackSpeed += (level - 1) * 0.1f;

        return stat;
    }

    /// <summary>
    /// 아이템의 레벨 보너스 비율. 공격 속도도 다른 스탯처럼 배율로 커진다.
    /// ㄴ 아이템 수치는 비율이라 레벨당 +0.1 을 더하면 공격 속도가 없는 아이템까지 +10% 가 붙는다
    /// </summary>
    public static SStatData ApplyItem(SStatData baseStat, float multiply, int level)
    {
        SStatData stat = Apply(baseStat, multiply, level);
        stat.AttackSpeed = baseStat.AttackSpeed * GetScale(multiply, level);

        return stat;
    }

    /// <summary>
    /// 두 스탯을 더한다. (Hp / 공격 / 마법 / 방어 / 마법 방어 / 공격 속도만)
    /// </summary>
    public static SStatData Add(SStatData a, SStatData b)
    {
        SStatData stat = a;
        stat.Hp += b.Hp;
        stat.Attack += b.Attack;
        stat.Magic += b.Magic;
        stat.Defense += b.Defense;
        stat.MagicDefense += b.MagicDefense;
        stat.AttackSpeed += b.AttackSpeed;

        return stat;
    }

    /// <summary>
    /// 비율 보너스를 곱한다. stat × (1 + ratio) → ratio 0.3 이면 30% 증가
    /// </summary>
    public static SStatData ApplyRatio(SStatData stat, SStatData ratio)
    {
        SStatData result = stat;
        result.Hp *= 1f + ratio.Hp;
        result.Attack *= 1f + ratio.Attack;
        result.Magic *= 1f + ratio.Magic;
        result.Defense *= 1f + ratio.Defense;
        result.MagicDefense *= 1f + ratio.MagicDefense;
        result.AttackSpeed *= 1f + ratio.AttackSpeed;

        return result;
    }

    /// <summary>
    /// 공격 속도(초당 공격 횟수)를 공격 간격(초)으로 바꾼다. 0 이하면 1초.
    /// </summary>
    public static float ToAttackInterval(float attackSpeed)
    {
        if (attackSpeed <= 0f)
        {
            return 1f;
        }

        return 1f / attackSpeed;
    }

    /// <summary>
    /// 레벨 배율 multiply^(level - 1). 레벨 1 이하이거나 multiply 가 0 이하면 1
    /// </summary>
    private static float GetScale(float multiply, int level)
    {
        return multiply > 0f ? Mathf.Pow(multiply, Mathf.Max(0, level - 1)) : 1f;
    }
}
