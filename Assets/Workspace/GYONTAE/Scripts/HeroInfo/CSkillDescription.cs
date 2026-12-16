using UnityEngine;

/// <summary>
/// 스킬 데이터로 설명 문장(TMP 리치 텍스트)을 만든다.
/// ㄴ 정보창 / 툴팁 등 어디서든 같은 문장을 쓰도록 UI 에서 분리했다.
/// </summary>
public static class CSkillDescription
{
    // 설명 숫자 색 (기본 피해 / 마법 계수)
    private const string BonusColor = "#FFD84A";
    private const string MagicColor = "#4FC3FF";

    /// <summary>
    /// 스킬 데이터로 설명 문장을 만든다. (범위 + 효과 + 진화 조건) level 은 별 단계 보너스를 고를 때 쓴다.
    /// </summary>
    public static string Build(CDataSO_Object_Skill skill, float magic, int level)
    {
        int star = Mathf.Clamp(level - 1, 0, Mathf.Max(0, (skill.BonusPowerByStar?.Length ?? 1) - 1));
        float bonus = skill.BonusPowerByStar != null && skill.BonusPowerByStar.Length > 0 ? skill.BonusPowerByStar[star] : 0f;
        string power = $"<color={BonusColor}>{Mathf.RoundToInt(bonus)}</color>+<color={MagicColor}>{Mathf.RoundToInt(magic)}</color>";

        string area = $"전방 가로 <color={BonusColor}>{skill.ForwardRange}</color>";

        if (skill.AreaRadius > 0)
        {
            area += $" 세로 <color={BonusColor}>{skill.AreaRadius * 2 + 1}</color>";
        }

        string text = $"{area} 범위에 {GetEffectText(skill, power)}";

        if (skill.CastsToEvolve > 0 && !string.IsNullOrEmpty(skill.EvolvedDisplayName))
        {
            text += $" {Bracket(skill.DisplayName)} <color={BonusColor}>{skill.CastsToEvolve}</color>회 사용 후 "
                + $"{Bracket(skill.EvolvedDisplayName)}{GetObjectParticle(skill.EvolvedDisplayName)} 사용합니다.";
        }

        return text;
    }

    /// <summary>
    /// 스킬 효과 종류별 문장
    /// </summary>
    private static string GetEffectText(CDataSO_Object_Skill skill, string power)
    {
        switch (skill.Effect)
        {
            case ESkillEffect.Stun:
                return $"<color={BonusColor}>{skill.DurationSeconds:0.#}</color>초 기절을 겁니다.";
            case ESkillEffect.Heal:
                return $"{power}만큼 회복합니다.";
            case ESkillEffect.Shield:
                return $"{power}의 보호막을 줍니다.";
            default:
                return $"{power}의 피해를 줍니다.";
        }
    }

    /// <summary>
    /// 스킬 이름을 &lt;이름&gt; 으로 감싼다. (TMP 태그로 읽히지 않게 noparse)
    /// </summary>
    private static string Bracket(string name)
    {
        return $"<noparse><{name}></noparse>";
    }

    /// <summary>
    /// 마지막 글자 받침에 맞는 목적격 조사 (을 / 를)
    /// </summary>
    private static string GetObjectParticle(string word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return "을";
        }

        char last = word[word.Length - 1];

        if (last < 0xAC00 || last > 0xD7A3)
        {
            return "을(를)";
        }

        return (last - 0xAC00) % 28 == 0 ? "를" : "을";
    }
}
