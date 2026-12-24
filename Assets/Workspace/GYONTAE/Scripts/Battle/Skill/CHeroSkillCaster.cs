using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영웅 한 명의 스킬 발동 담당. 마나가 가득 차면 범위 안 대상에게 효과를 주고, 일반 스킬을 정해진 횟수 쓰면 강화 스킬을 한 번 쓴다.
/// ㄴ 마나는 시작 마나에서 출발해 초당 회복 + 기본 공격마다 차고, 스킬을 쓰면 0 이 된다.
/// ㄴ 최대 마나가 0 인 영웅은 스킬 SO 의 주기(초)로 쓴다.
/// ㄴ 마나 / 쿨타임은 CSkillGauge, 공격하던 칸 기억은 CSkillAim, 스킬이 닿는 칸 찾기는 CSkillPositioner 에 맡기고 여기서는 효과를 준다.
/// ㄴ 대상이 없으면 쓰지 않고 가득 찬 채로 기다린다. (이동 / 기절 중에도 대기)
/// </summary>
public class CHeroSkillCaster
{
    private readonly CBattleUnitBase _owner;

    // 한 번에 여러 대상에게 효과를 줄 때 쓰는 목록 → 피해로 적 목록이 줄어들어도 안전하게
    private readonly List<CBattleUnitBase> _targets = new List<CBattleUnitBase>();

    private readonly CSkillGauge _gauge = new CSkillGauge();
    private readonly CSkillAim _aim = new CSkillAim();
    private readonly CSkillPositioner _positioner = new CSkillPositioner();

    private CBattleUnitBase _lastTarget;

    // 현재 마나 / 최대 마나 (마나를 쓰지 않으면 0)
    public float Mana => _gauge.Mana;
    public float MaxMana => _gauge.MaxMana;

    // 마나가 가득 찼는지 (마나를 쓰지 않으면 false)
    public bool IsManaFull => _gauge.IsManaFull;

    // 스킬 효과를 받을 대상마다, 효과를 주기 직전에 알린다 → 맞고 쓰러져 사라지기 전에 위치를 읽을 수 있게 (이펙트용)
    public event Action<CBattleUnitBase> OnTargetAffected;

    // 스킬을 쓴 전투 그리드 칸 (왼쪽 아래 칸, 오른쪽 위 칸, 양 끝 포함), 효과를 주기 직전 → 칸 표시용
    // ㄴ 범위 스킬은 범위 전체, 대상 하나만 고르는 스킬은 그 대상의 칸
    public event Action<Vector2Int, Vector2Int> OnCellsUsed;

    // 마지막 스킬의 대표 대상 (적 대상 스킬만, 방향 잡기용)
    public CBattleUnitBase LastTarget => _lastTarget;

    /// <summary>
    /// 시전할 유닛을 정한다. (영웅 전용 기능은 쓰지 않아 전투 유닛이면 된다)
    /// </summary>
    public CHeroSkillCaster(CBattleUnitBase owner)
    {
        _owner = owner;
    }

    /// <summary>
    /// 전투 시작 시 마나 / 쿨타임 / 강화 횟수와 기억한 적을 초기화한다.
    /// </summary>
    public void Reset(CDataSO_Object_Skill skill, SStatData stat)
    {
        _gauge.Reset(skill, stat);
        _aim.Clear();
    }

    /// <summary>
    /// 기본 공격을 했다. 공격한 적을 기억하고 마나를 얻는다.
    /// </summary>
    public void NotifyBasicAttack(CBattleUnitBase target)
    {
        _aim.Set(target);
        _gauge.AddMana(CHeroSkillRule.ManaPerAttack);
    }

    /// <summary>
    /// 쿨타임을 진행하고, 준비되었으면 스킬을 쓴다. 썼으면 true (canCast 가 false 면 마나 / 쿨타임만 진행)
    /// </summary>
    public bool Tick
        (
        CDataSO_Object_Skill skill,
        int level,
        float deltaTime,
        bool canCast,
        IReadOnlyList<CBattleUnitBase> enemies,
        IReadOnlyList<CBattleUnitBase> allies
        )
    {
        if (skill == null || _owner.IsDead || !_owner.IsInBattle || _owner.IsStunned)
        {
            return false;
        }

        // 자리를 옮기면 예전에 공격하던 칸은 버린다 → 멀리 떨어진 칸에 스킬이 나가지 않게
        if (_owner.IsMoving)
        {
            _aim.Clear();
        }

        _gauge.Tick(deltaTime, _owner.Stat.MpRegen);

        if (!_gauge.IsReady || !canCast || _owner.IsMoving)
        {
            return false;
        }

        bool evolved = CHeroSkillRule.IsEvolvedTurn(skill, _gauge.CastCount);

        if (!TryCast(skill, level, evolved, enemies, allies))
        {
            return false;
        }

        _gauge.Spend(skill, evolved);
        return true;
    }

    /// <summary>
    /// 근거리 공격 스킬이 준비됐는데 지금 칸에서 닿는 적이 없으면, 닿는 칸으로 가는 가장 짧은 길의 첫 칸을 찾는다.
    /// ㄴ 이미 닿는 적이 있거나 갈 수 있는 칸이 없으면 false → 평소처럼 공격 / 이동한다.
    /// ㄴ 원거리 공격 스킬(공격하던 적의 칸이 중심)과 지원 스킬은 자리를 옮기지 않는다.
    /// </summary>
    public bool TryFindCastStep(CDataSO_Object_Skill skill, IReadOnlyList<CBattleUnitBase> enemies, out Vector2Int step)
    {
        step = _owner.Cell;

        if (skill == null || !_owner.IsInBattle || !_gauge.IsReady)
        {
            return false;
        }

        if (CHeroSkillRule.IsSupport(skill.Effect) || CHeroSkillRule.IsAimedAtTarget(skill, _owner.AttackRange))
        {
            return false;
        }

        bool evolved = CHeroSkillRule.IsEvolvedTurn(skill, _gauge.CastCount);
        CHeroSkillRule.GetArea(skill, evolved, false, out Vector2Int min, out Vector2Int max);
        return _positioner.TryFindStep(_owner, enemies, min, max, out step);
    }

    /// <summary>
    /// 효과 종류에 맞는 시전 함수로 넘긴다. 대상이 없으면 false
    /// ㄴ 효과를 추가할 때는 ESkillEffect 항목 + Cast 함수 하나 + 아래 case 한 줄만 늘린다.
    /// </summary>
    private bool TryCast(CDataSO_Object_Skill skill, int level, bool evolved, IReadOnlyList<CBattleUnitBase> enemies, IReadOnlyList<CBattleUnitBase> allies)
    {
        _lastTarget = null;
        bool aimed = CHeroSkillRule.IsAimedAtTarget(skill, _owner.AttackRange);

        // 아직 공격한 적이 없으면 기본 공격을 할 때까지 기다린다
        if (aimed && !_aim.HasCell)
        {
            return false;
        }

        // 기준 칸을 더해 전투 그리드 칸 범위로 바꾼다
        Vector2Int origin = aimed ? _aim.GetCell() : _owner.Cell;
        CHeroSkillRule.GetArea(skill, evolved, aimed, out Vector2Int min, out Vector2Int max);
        min += origin;
        max += origin;

        int power = Mathf.RoundToInt(CHeroSkillRule.GetPower(skill, _owner.Stat.Magic, level, evolved));

        switch (skill.Effect)
        {
            case ESkillEffect.DirectHit:
                return CastDirectHit(enemies, min, max, power);
            case ESkillEffect.AreaDamage:
                return CastEnemyArea(enemies, min, max, power, 0f);
            case ESkillEffect.Stun:
                return CastEnemyArea(enemies, min, max, power, CHeroSkillRule.GetStunSeconds(skill, evolved));
            case ESkillEffect.Heal:
                return CastHeal(allies, min, max, power);
            case ESkillEffect.Shield:
                return CastShield(allies, min, max, power, skill.DurationSeconds);
        }

        return false;
    }

    /// <summary>
    /// 범위 안 가장 가까운 적 하나에게 피해
    /// </summary>
    private bool CastDirectHit(IReadOnlyList<CBattleUnitBase> enemies, Vector2Int min, Vector2Int max, int power)
    {
        CBattleUnitBase nearest = FindNearestInArea(enemies, min, max);

        if (nearest == null)
        {
            return false;
        }

        _lastTarget = nearest;
        OnCellsUsed?.Invoke(nearest.Cell, nearest.Cell);
        OnTargetAffected?.Invoke(nearest);
        nearest.TakeDamage(power);
        return true;
    }

    /// <summary>
    /// 범위 안 모든 적에게 피해 (stunSeconds 가 0 보다 크면 기절도)
    /// </summary>
    private bool CastEnemyArea(IReadOnlyList<CBattleUnitBase> enemies, Vector2Int min, Vector2Int max, int power, float stunSeconds)
    {
        if (!CollectInArea(enemies, min, max))
        {
            return false;
        }

        _lastTarget = _targets[0];
        OnCellsUsed?.Invoke(min, max);

        for (int i = 0; i < _targets.Count; i++)
        {
            OnTargetAffected?.Invoke(_targets[i]);
            _targets[i].ApplyStun(stunSeconds);
            _targets[i].TakeDamage(power);
        }

        return true;
    }

    /// <summary>
    /// 범위 안 가장 다친 아군 하나를 회복
    /// </summary>
    private bool CastHeal(IReadOnlyList<CBattleUnitBase> allies, Vector2Int min, Vector2Int max, int power)
    {
        CBattleUnitBase wounded = FindMostWoundedInArea(allies, min, max);

        if (wounded == null)
        {
            return false;
        }

        OnCellsUsed?.Invoke(wounded.Cell, wounded.Cell);
        OnTargetAffected?.Invoke(wounded);
        wounded.Heal(power);
        return true;
    }

    /// <summary>
    /// 범위 안 모든 아군에게 보호막
    /// </summary>
    private bool CastShield(IReadOnlyList<CBattleUnitBase> allies, Vector2Int min, Vector2Int max, int power, float seconds)
    {
        if (!CollectInArea(allies, min, max))
        {
            return false;
        }

        OnCellsUsed?.Invoke(min, max);

        for (int i = 0; i < _targets.Count; i++)
        {
            OnTargetAffected?.Invoke(_targets[i]);
            _targets[i].AddShield(power, seconds);
        }

        return true;
    }

    /// <summary>
    /// 범위 안의 살아 있는 유닛을 _targets 에 모은다. 하나도 없으면 false
    /// </summary>
    private bool CollectInArea(IReadOnlyList<CBattleUnitBase> units, Vector2Int min, Vector2Int max)
    {
        _targets.Clear();

        for (int i = 0; i < units.Count; i++)
        {
            if (IsTargetable(units[i], min, max))
            {
                _targets.Add(units[i]);
            }
        }

        return _targets.Count > 0;
    }

    /// <summary>
    /// 범위 안에서 가장 가까운 살아 있는 유닛
    /// </summary>
    private CBattleUnitBase FindNearestInArea(IReadOnlyList<CBattleUnitBase> units, Vector2Int min, Vector2Int max)
    {
        CBattleUnitBase nearest = null;
        int bestSqr = int.MaxValue;

        for (int i = 0; i < units.Count; i++)
        {
            if (!IsTargetable(units[i], min, max))
            {
                continue;
            }

            int sqr = (units[i].Cell - _owner.Cell).sqrMagnitude;

            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = units[i];
            }
        }

        return nearest;
    }

    /// <summary>
    /// 범위 안에서 체력 비율이 가장 낮은 다친 유닛 (모두 가득이면 null)
    /// </summary>
    private CBattleUnitBase FindMostWoundedInArea(IReadOnlyList<CBattleUnitBase> units, Vector2Int min, Vector2Int max)
    {
        CBattleUnitBase wounded = null;
        float bestRatio = 1f;

        for (int i = 0; i < units.Count; i++)
        {
            if (!IsTargetable(units[i], min, max))
            {
                continue;
            }

            float ratio = (float)units[i].Hp / units[i].MaxHp;

            if (ratio < bestRatio)
            {
                bestRatio = ratio;
                wounded = units[i];
            }
        }

        return wounded;
    }

    /// <summary>
    /// 살아서 전투 중이고, min ~ max 칸 안에 있는지
    /// </summary>
    private bool IsTargetable(CBattleUnitBase unit, Vector2Int min, Vector2Int max)
    {
        return unit != null && unit.CanBeTargeted && CHeroSkillRule.IsInArea(unit.Cell, min, max);
    }
}
