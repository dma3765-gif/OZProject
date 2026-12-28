/// <summary>
/// 정보창에 띄운 몬스터. 스탯은 소환될 때 정해지므로 체력만 계속 갱신한다.
/// </summary>
public class CMonsterInfoTarget : IBattleInfoTarget
{
    // 아직 전투 중인 그 몬스터인지 (쓰러짐 / 정리 / 풀 재사용이면 false)
    public bool IsValid => _unitRef.IsValid;

    // 스탯이 도중에 바뀌지 않는다
    public bool NeedsRefill => false;

    private readonly CMonster _monster;
    private readonly SBattleUnitRef _unitRef;

    /// <summary>
    /// 띄울 몬스터를 기억한다.
    /// </summary>
    public CMonsterInfoTarget(CMonster monster)
    {
        _monster = monster;
        _unitRef = new SBattleUnitRef(monster);
    }

    /// <summary>
    /// 몬스터 정보를 채운다.
    /// </summary>
    public void Fill(CHeroInfoPanelUI panel)
    {
        panel.ShowMonster(_monster);
    }

    /// <summary>
    /// 체력 바를 지금 값으로 맞춘다.
    /// </summary>
    public void RefreshBars(CHeroInfoPanelUI panel)
    {
        panel.SetHp(_monster.Hp, _monster.MaxHp);
    }
}
