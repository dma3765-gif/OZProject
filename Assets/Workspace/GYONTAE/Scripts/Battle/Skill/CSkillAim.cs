using UnityEngine;

/// <summary>
/// 기본 공격하던 적의 칸을 기억한다. (원거리 영웅의 공격 스킬 중심)
/// </summary>
public class CSkillAim
{
    // 기억한 칸이 있는지
    public bool HasCell => _hasCell;

    private CBattleUnitBase _target;
    private int _targetBattleCount;
    private Vector2Int _cell;
    private bool _hasCell;

    /// <summary>
    /// 기본 공격한 적과 그 칸을 기억한다.
    /// </summary>
    public void Set(CBattleUnitBase target)
    {
        _target = target;
        _targetBattleCount = target.BattleCount;
        _cell = target.Cell;
        _hasCell = true;
    }

    /// <summary>
    /// 기억한 적을 지운다. (전투 시작 / 자리를 옮길 때)
    /// </summary>
    public void Clear()
    {
        _target = null;
        _hasCell = false;
    }

    /// <summary>
    /// 기억한 적의 지금 칸. 쓰러졌으면 마지막으로 공격하던 칸
    /// </summary>
    public Vector2Int GetCell()
    {
        // 풀에서 재사용된 다른 몬스터를 따라가지 않게 투입 횟수도 비교한다
        if (_target != null && _target.IsInBattle && _target.BattleCount == _targetBattleCount)
        {
            _cell = _target.Cell;
        }

        return _cell;
    }
}
