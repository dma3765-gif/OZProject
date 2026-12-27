/// <summary>
/// 전투 정보창에 띄운 대상. 종류(영웅 / 몬스터)마다 무엇을 채우고 언제 닫을지를 정한다.
/// </summary>
public interface IBattleInfoTarget
{
    // 아직 정보창에 띄워 둘 수 있는지 (쓰러졌거나 사라졌으면 false)
    bool IsValid { get; }

    // 띄운 뒤 내용이 바뀌어 다시 채워야 하는지
    bool NeedsRefill { get; }

    /// <summary>
    /// 정보창 내용을 모두 채운다.
    /// </summary>
    void Fill(CHeroInfoPanelUI panel);

    /// <summary>
    /// 전투 중 계속 바뀌는 바(체력 / 마나)만 지금 값으로 맞춘다.
    /// </summary>
    void RefreshBars(CHeroInfoPanelUI panel);
}
