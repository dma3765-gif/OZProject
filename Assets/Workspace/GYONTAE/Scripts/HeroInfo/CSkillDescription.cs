using UnityEngine;

/// <summary>
/// 스킬 데이터로 텍스트를 만든다.
/// ㄴ 정보창 / 툴팁 등 어디서든 같은 문장을 쓰도록 UI 에서 분리했다.
/// </summary>
public static class CSkillDescription
{
    // 설명 숫자 색 (기본 피해 / 마법 계수)
    private const string BonusColor = "#FFD84A";
    private const string MagicColor = "#4FC3FF";

    /// <summary>
    /// 스킬 데이터로 텍스트를 만든다. (발동 조건 + 범위 + 효과 + 강화 스킬) level 은 별 단계 수치를 고를 때 쓴다.
    /// </summary>
    public static string Build(CDataSO_Object_Skill skill, SStatData stat, int level)
    {
        float magic = stat.Magic;
        bool aimed = CHeroSkillRule.IsAimedAtTarget(skill, stat.AttackRange);
        string text = $"{GetTriggerText(skill, stat)} "
            + $"{GetAreaText(skill, false, aimed)}{GetEffectText(skill, GetPowerText(skill, magic, level), false, aimed)}";

        if (!CHeroSkillRule.IsEvolvedTurn(skill, skill.CastsToEvolve) || string.IsNullOrEmpty(skill.EvolvedDisplayName))
        {
            return text;
        }

        float multiplier = CHeroSkillRule.GetByLevel(skill.EvolvedMultiplierByStar, level);
        string evolvedPower = $"<color={BonusColor}>{Mathf.RoundToInt(CHeroSkillRule.GetPower(skill, magic, level, true))}</color>"
            + $"(x{multiplier:0.#})";

        text += $"\n{Bracket(skill.DisplayName)} <color={BonusColor}>{skill.CastsToEvolve}</color>회 사용 후 "
            + $"{Bracket(skill.EvolvedDisplayName)}: {GetAreaText(skill, true, aimed)}{GetEffectText(skill, evolvedPower, true, aimed)}";

        return text;
    }

    /// <summary>
    /// 발동 조건 문장. 마나를 쓰면 "마나가 N 차면", 아니면 "N초마다"
    /// </summary>
    private static string GetTriggerText(CDataSO_Object_Skill skill, SStatData stat)
    {
        if (CHeroSkillRule.UsesMana(stat))
        {
            return $"마나가 <color={MagicColor}>{Mathf.RoundToInt(stat.MpMax)}</color> 차면";
        }

        return $"<color={BonusColor}>{skill.IntervalSeconds:0.#}</color>초마다";
    }

    /// <summary>
    /// 일반 스킬 위력 문장 (별 단계 보너스 + 주문력)
    /// </summary>
    private static string GetPowerText(CDataSO_Object_Skill skill, float magic, int level)
    {
        float bonus = CHeroSkillRule.GetByLevel(skill.BonusPowerByStar, level);
        return $"<color={BonusColor}>{Mathf.RoundToInt(bonus)}</color>+<color={MagicColor}>{Mathf.RoundToInt(magic)}</color>";
    }

    /// <summary>
    /// 범위 문장. 공격 스킬은 전방 가로 x 세로 (원거리는 공격 중인 적 중심), 지원 스킬은 자신 주변 칸 수
    /// </summary>
    private static string GetAreaText(CDataSO_Object_Skill skill, bool evolved, bool aimed)
    {
        CHeroSkillRule.GetArea(skill, evolved, aimed, out Vector2Int min, out Vector2Int max);

        if (CHeroSkillRule.IsSupport(skill.Effect))
        {
            return $"주변 <color={BonusColor}>{max.x}</color>칸 ";
        }

        if (aimed)
        {
            // 단일 대상은 효과 문장에서 대상을 알려 준다
            return skill.Effect == ESkillEffect.DirectHit
                ? string.Empty
                : $"공격 중인 적 중심 가로 <color={BonusColor}>{max.x - min.x + 1}</color>칸 x 세로 <color={BonusColor}>{max.y - min.y + 1}</color>칸 ";
        }

        string area = $"전방 <color={BonusColor}>{max.x}</color>칸";

        if (max.y > 0)
        {
            area += $" x 세로 <color={BonusColor}>{max.y * 2 + 1}</color>칸";
        }

        return area + " ";
    }

    /// <summary>
    /// 스킬 효과 종류별 문장
    /// </summary>
    private static string GetEffectText(CDataSO_Object_Skill skill, string power, bool evolved, bool aimed)
    {
        switch (skill.Effect)
        {
            case ESkillEffect.DirectHit:
                return $"{(aimed ? "공격 중인" : "가장 가까운")} 적 하나에게 {power}의 피해를 줍니다.";
            case ESkillEffect.Stun:
                return $"모든 적에게 {power}의 피해와 "
                    + $"<color={BonusColor}>{CHeroSkillRule.GetStunSeconds(skill, evolved):0.#}</color>초 기절을 겁니다.";
            case ESkillEffect.Heal:
                return $"가장 다친 아군을 {power}만큼 회복합니다.";
            case ESkillEffect.Shield:
                return $"모든 아군에게 <color={BonusColor}>{skill.DurationSeconds:0.#}</color>초간 {power}의 보호막을 줍니다.";
            default:
                return $"모든 적에게 {power}의 피해를 줍니다.";
        }
    }

    /// <summary>
    /// 스킬 이름을 &lt;이름&gt; 으로 감싼다.
    /// </summary>
    private static string Bracket(string name)
    {
        return $"<noparse><{name}></noparse>";
    }
}
