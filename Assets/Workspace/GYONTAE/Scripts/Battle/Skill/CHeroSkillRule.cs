using UnityEngine;

/// <summary>
/// 영웅 스킬 수치 / 범위 규칙. 전투 발동(CHeroSkillCaster), 설명(CSkillDescription), 범위 표시(CHeroRangeView)가 같은 계산을 쓴다.
/// ㄴ 위력 = 별 단계 보너스 + 주문력, 강화 스킬은 여기에 강화 배율을 곱한다.
/// ㄴ 근거리 영웅의 공격 스킬은 자신 앞쪽 1 ~ 전방 칸, 위아래 반경 칸
/// ㄴ 원거리 영웅의 공격 스킬은 기본 공격하던 적의 칸이 중심 (가로 = 전방 칸 수, 위아래 반경 칸, 단일 대상 스킬은 그 칸만)
/// ㄴ 지원 스킬(회복, 보호막)은 자신 기준 사방 전방 칸
/// </summary>
public static class CHeroSkillRule
{
    // 강화 스킬의 기절 시간 배율
    private const float EvolvedStunScale = 1.5f;

    // 기본 공격 1회당 얻는 마나
    public const float ManaPerAttack = 10f;

    // 기본 공격 후 스킬을 쓰기까지 최소 시간 (초) → 기본 공격과 스킬이 한꺼번에 나가지 않게
    public const float DelayAfterAttack = 0.3f;

    // 마나가 가득 찬 뒤 기본 공격을 멈추는 시간 (초) → 스킬 대기(DelayAfterAttack)보다 길어야 공격이 빨라도 스킬 차례가 온다
    public const float AttackHoldBeforeSkill = 0.45f;

    // 스킬을 쓴 뒤 기본 공격을 멈추는 시간 (초) → 스킬 동작 / 이펙트가 보이게
    public const float AttackHoldAfterSkill = 0.7f;

    /// <summary>
    /// 아군에게 쓰는 지원 스킬인지 (회복 / 보호막)
    /// </summary>
    public static bool IsSupport(ESkillEffect effect)
    {
        return effect == ESkillEffect.Heal || effect == ESkillEffect.Shield;
    }

    /// <summary>
    /// 별 단계별 값 배열에서 레벨에 맞는 값을 고른다. (레벨 1 → 0번, 배열보다 높으면 마지막 값)
    /// </summary>
    public static float GetByLevel(float[] values, int level)
    {
        if (values == null || values.Length == 0)
        {
            return 0f;
        }

        return values[Mathf.Clamp(level - 1, 0, values.Length - 1)];
    }

    /// <summary>
    /// 스킬 위력 (피해 / 회복량 / 보호막량). 강화 스킬이면 강화 배율을 곱한다.
    /// </summary>
    public static float GetPower(CDataSO_Object_Skill skill, float magic, int level, bool evolved)
    {
        float power = GetByLevel(skill.BonusPowerByStar, level) + Mathf.Max(0f, magic);

        if (evolved)
        {
            power *= Mathf.Max(1f, GetByLevel(skill.EvolvedMultiplierByStar, level));
        }

        return power;
    }

    /// <summary>
    /// 기절 시간 (초). 강화 스킬이면 EvolvedStunScale 배
    /// </summary>
    public static float GetStunSeconds(CDataSO_Object_Skill skill, bool evolved)
    {
        return skill.DurationSeconds * (evolved ? EvolvedStunScale : 1f);
    }

    /// <summary>
    /// 마나로 스킬을 쓰는지 (최대 마나가 없으면 스킬 SO 의 주기로 쓴다)
    /// </summary>
    public static bool UsesMana(SStatData stat)
    {
        return stat.MpMax > 0f;
    }

    /// <summary>
    /// 강화 스킬을 쓸 차례인지 (일반 스킬을 CastsToEvolve 번 쓴 다음 한 번)
    /// </summary>
    public static bool IsEvolvedTurn(CDataSO_Object_Skill skill, int castCount)
    {
        return skill.CastsToEvolve > 0 && castCount >= skill.CastsToEvolve;
    }

    /// <summary>
    /// 기본 공격하던 적의 칸을 중심으로 쓰는 스킬인지 (원거리 영웅의 공격 스킬)
    /// </summary>
    public static bool IsAimedAtTarget(CDataSO_Object_Skill skill, float attackRange)
    {
        return attackRange > 1f && !IsSupport(skill.Effect);
    }

    /// <summary>
    /// 스킬 범위 (기준 칸에서의 칸 차이, 양 끝 포함). 앞쪽은 +x
    /// ㄴ 기준 칸은 aimed 면 기본 공격하던 적의 칸, 아니면 시전자 칸
    /// </summary>
    public static void GetArea(CDataSO_Object_Skill skill, bool evolved, bool aimed, out Vector2Int min, out Vector2Int max)
    {
        int forward = Mathf.Max(1, evolved ? skill.EvolvedForwardRange : skill.ForwardRange);
        int radius = Mathf.Max(0, evolved ? skill.EvolvedAreaRadius : skill.AreaRadius);

        if (IsSupport(skill.Effect))
        {
            min = new Vector2Int(-forward, -forward);
            max = new Vector2Int(forward, forward);
            return;
        }

        if (aimed)
        {
            // 단일 대상 스킬은 공격하던 적의 칸만
            if (skill.Effect == ESkillEffect.DirectHit)
            {
                min = Vector2Int.zero;
                max = Vector2Int.zero;
                return;
            }

            // 적의 칸이 가운데 (가로가 짝수면 뒤쪽으로 한 칸 더)
            int left = (forward - 1) / 2;
            min = new Vector2Int(-left, -radius);
            max = new Vector2Int(forward - 1 - left, radius);
            return;
        }

        min = new Vector2Int(1, -radius);
        max = new Vector2Int(forward, radius);
    }

    /// <summary>
    /// 칸(또는 칸 차이)이 min ~ max 안인지 (양 끝 포함)
    /// </summary>
    public static bool IsInArea(Vector2Int cell, Vector2Int min, Vector2Int max)
    {
        return cell.x >= min.x && cell.x <= max.x && cell.y >= min.y && cell.y <= max.y;
    }
}
