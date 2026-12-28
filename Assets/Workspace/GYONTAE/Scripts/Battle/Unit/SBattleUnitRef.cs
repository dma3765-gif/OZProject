/// <summary>
/// 전투 유닛 하나를 기억해 둔다. 나중에 봤을 때 아직 싸우고 있는 그 유닛인지 확인할 수 있다.
/// ㄴ 몬스터는 풀에서 재사용되므로 오브젝트만 기억하면 다른 몬스터를 가리킬 수 있다 → 기억할 때의 투입 횟수도 비교한다.
/// </summary>
public readonly struct SBattleUnitRef
{
    // 기억한 유닛 (없으면 null)
    public readonly CBattleUnitBase Unit;

    // 기억할 때의 투입 횟수
    private readonly int _battleCount;

    // 아직 살아서 전투 중인 그 유닛인지 (쓰러짐 / 정리 / 풀 재사용이면 false)
    public bool IsValid => Unit != null
        && Unit.CanBeTargeted
        && Unit.BattleCount == _battleCount
        && Unit.gameObject.activeInHierarchy;

    /// <summary>
    /// 유닛과 지금 투입 횟수를 기억한다.
    /// </summary>
    public SBattleUnitRef(CBattleUnitBase unit)
    {
        Unit = unit;
        _battleCount = unit != null ? unit.BattleCount : 0;
    }
}
