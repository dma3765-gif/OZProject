using UnityEngine;

/// <summary>
/// 스킬을 쓸 차례를 센다. (마나 / 주기 쿨타임 / 강화 스킬까지 쓴 횟수)
/// ㄴ 최대 마나가 0 이면 스킬 SO 의 주기(초)로 센다.
/// </summary>
public class CSkillGauge
{
    // 현재 마나 / 최대 마나 (마나를 쓰지 않으면 0)
    public float Mana => _mana;
    public float MaxMana => _maxMana;

    // 마나가 가득 찼는지 (마나를 쓰지 않으면 false)
    public bool IsManaFull => _maxMana > 0f && _mana >= _maxMana;

    // 스킬을 쓸 준비가 됐는지 (마나가 가득 참 / 마나를 쓰지 않으면 주기가 됨)
    public bool IsReady => _maxMana > 0f ? IsManaFull : _timer <= 0f;

    // 마지막 강화 스킬 뒤로 일반 스킬을 쓴 횟수
    public int CastCount => _castCount;

    private float _mana;
    private float _maxMana;
    private float _timer;
    private int _castCount;

    /// <summary>
    /// 전투 시작 시 마나(시작 마나) / 쿨타임 / 횟수를 초기화한다.
    /// </summary>
    public void Reset(CDataSO_Object_Skill skill, SStatData stat)
    {
        _maxMana = CHeroSkillRule.UsesMana(stat) ? stat.MpMax : 0f;
        _mana = Mathf.Clamp(stat.MpStart, 0f, _maxMana);
        _timer = skill != null ? skill.IntervalSeconds : 0f;
        _castCount = 0;
    }

    /// <summary>
    /// 마나(초당 회복) 또는 주기 쿨타임을 진행한다.
    /// </summary>
    public void Tick(float deltaTime, float manaRegen)
    {
        if (_maxMana <= 0f)
        {
            _timer -= deltaTime;
            return;
        }

        AddMana(manaRegen * deltaTime);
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
    /// 스킬을 썼다. 마나 / 쿨타임을 처음으로 돌리고 횟수를 센다. (강화 스킬이었으면 횟수를 0 으로)
    /// </summary>
    public void Spend(CDataSO_Object_Skill skill, bool evolved)
    {
        _timer = skill.IntervalSeconds;
        _mana = 0f;
        _castCount = evolved ? 0 : _castCount + 1;
    }
}
