using UnityEngine;

/// <summary>
/// 전투 유닛의 상태 효과 (기절 / 보호막) 남은 시간과 양을 관리한다.
/// ㄴ 이동 / 공격(CBattleUnitBase)과 상태 효과를 나눠 각자 한 가지 일만 하게 했다.
/// </summary>
public class CUnitStatusEffects
{
    // 기절 중인지
    public bool IsStunned => _stunTimer > 0f;

    // 남은 보호막
    public int Shield => _shield;

    private float _stunTimer;
    private int _shield;
    private float _shieldTimer;

    /// <summary>
    /// 모든 상태 효과를 지운다. (전투 시작)
    /// </summary>
    public void Clear()
    {
        _stunTimer = 0f;
        _shield = 0;
        _shieldTimer = 0f;
    }

    /// <summary>
    /// 남은 시간을 줄인다. 보호막은 시간이 끝나면 사라진다.
    /// </summary>
    public void Tick(float deltaTime)
    {
        if (_stunTimer > 0f)
        {
            _stunTimer -= deltaTime;
        }

        if (_shieldTimer <= 0f)
        {
            return;
        }

        _shieldTimer -= deltaTime;

        if (_shieldTimer <= 0f)
        {
            _shield = 0;
        }
    }

    /// <summary>
    /// 기절시킨다. 이미 기절 중이면 남은 시간이 긴 쪽을 쓴다.
    /// </summary>
    public void ApplyStun(float seconds)
    {
        if (seconds <= 0f)
        {
            return;
        }

        _stunTimer = Mathf.Max(_stunTimer, seconds);
    }

    /// <summary>
    /// 보호막을 준다. 이미 있으면 큰 값으로 바꾸고 시간은 새로 센다. (겹쳐 쌓이지 않게)
    /// </summary>
    public void AddShield(int amount, float seconds)
    {
        if (amount <= 0 || seconds <= 0f)
        {
            return;
        }

        _shield = Mathf.Max(_shield, amount);
        _shieldTimer = seconds;
    }

    /// <summary>
    /// 피해를 보호막으로 먼저 막고, 남은 피해를 돌려준다.
    /// </summary>
    public int AbsorbDamage(int damage)
    {
        int absorbed = Mathf.Min(_shield, damage);
        _shield -= absorbed;
        return damage - absorbed;
    }
}
