using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영웅 한 명의 스킬 발동 담당. 마나가 가득 차면 범위 안 대상에게 효과를 주고, 일반 스킬을 정해진 횟수 쓰면 강화 스킬을 한 번 쓴다.
/// ㄴ 마나는 시작 마나에서 출발해 초당 회복 + 기본 공격마다 차고, 스킬을 쓰면 0 이 된다.
/// ㄴ 최대 마나가 0 인 영웅은 스킬 SO 의 주기(초)로 쓴다.
/// ㄴ 대상이 없으면 쓰지 않고 가득 찬 채로 기다린다. (이동 / 기절 중에도 대기)
/// </summary>
public class CHeroSkillCaster
{
    private readonly CBattleUnitBase _owner;

    // 한 번에 여러 대상에게 효과를 줄 때 쓰는 목록 → 피해로 적 목록이 줄어들어도 안전하게
    private readonly List<CBattleUnitBase> _targets = new List<CBattleUnitBase>();

    private float _timer;
    private float _mana;
    private float _maxMana;
    private int _castCount;
    private CBattleUnitBase _lastTarget;

    // 현재 마나 / 최대 마나 (마나를 쓰지 않으면 0)
    public float Mana => _mana;
    public float MaxMana => _maxMana;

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
    /// 전투 시작 시 마나(시작 마나) / 쿨타임 / 강화 횟수를 초기화한다.
    /// </summary>
    public void Reset(CDataSO_Object_Skill skill, SStatData stat)
    {
        _maxMana = CHeroSkillRule.UsesMana(stat) ? stat.MpMax : 0f;
        _mana = Mathf.Clamp(stat.MpStart, 0f, _maxMana);
        _timer = skill != null ? skill.IntervalSeconds : 0f;
        _castCount = 0;
    }

    /// <summary>
    /// 마나를 얻는다. (최대 마나까지)
    /// </summary>
    public void AddMana(float amount)
    {
        if (_maxMana <= 0f || amount <= 0f)
        {
            return;
        }

        _mana = Mathf.Min(_maxMana, _mana + amount);
    }

    /// <summary>
    /// 쿨타임을 진행하고, 준비되었으면 스킬을 쓴다. 썼으면 true
    /// </summary>
    public bool Tick
        (
        CDataSO_Object_Skill skill,
        int level,
        float deltaTime,
        IReadOnlyList<CBattleUnitBase> enemies,
        IReadOnlyList<CBattleUnitBase> allies
        )
    {
        if (skill == null || _owner.IsDead || !_owner.IsInBattle || _owner.IsStunned)
        {
            return false;
        }

        if (!TickReady(deltaTime) || _owner.IsMoving)
        {
            return false;
        }

        bool evolved = CHeroSkillRule.IsEvolvedTurn(skill, _castCount);

        if (!TryCast(skill, level, evolved, enemies, allies))
        {
            return false;
        }

        _timer = skill.IntervalSeconds;
        _mana = 0f;
        _castCount = evolved ? 0 : _castCount + 1;
        return true;
    }

    /// <summary>
    /// 마나(초당 회복) 또는 주기 쿨타임을 진행하고, 스킬을 쓸 준비가 되었는지 돌려준다.
    /// </summary>
    private bool TickReady(float deltaTime)
    {
        if (_maxMana <= 0f)
        {
            _timer -= deltaTime;
            return _timer <= 0f;
        }

        AddMana(_owner.Stat.MpRegen * deltaTime);
        return _mana >= _maxMana;
    }

    /// <summary>
    /// 효과 종류에 맞는 시전 함수로 넘긴다. 대상이 없으면 false
    /// ㄴ 효과를 추가할 때는 ESkillEffect 항목 + Cast 함수 하나 + 아래 case 한 줄만 늘린다.
    /// </summary>
    private bool TryCast(CDataSO_Object_Skill skill, int level, bool evolved, IReadOnlyList<CBattleUnitBase> enemies, IReadOnlyList<CBattleUnitBase> allies)
    {
        _lastTarget = null;
        CHeroSkillRule.GetArea(skill, evolved, out Vector2Int min, out Vector2Int max);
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

        for (int i = 0; i < _targets.Count; i++)
        {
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

        for (int i = 0; i < _targets.Count; i++)
        {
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
    /// 살아서 전투 중이고, 시전자 기준 범위 안인지
    /// </summary>
    private bool IsTargetable(CBattleUnitBase unit, Vector2Int min, Vector2Int max)
    {
        return unit != null && !unit.IsDead && unit.IsInBattle && CHeroSkillRule.IsInArea(unit.Cell - _owner.Cell, min, max);
    }
}
