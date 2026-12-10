/// <summary>
/// 파티 편성과 세이브 파일(CSaveLoad 의 선택 영웅 ID)을 주고받는 곳을 한 군데로 모은다.
/// 관리 화면과 전투 씬 소환기가 같은 규칙으로 불러오고 저장한다.
/// </summary>
public static class CPartySave
{
    /// <summary>
    /// 파티가 비어 있으면 세이브 파일의 선택 영웅으로 채운다. (같은 실행 중에 편성한 파티는 유지)
    /// </summary>
    public static bool TryLoad(CPartyData party, CDataBaseSO_Players database)
    {
        if (party == null || database == null || party.HeroCount > 0 || !CSaveLoad.HasInstance)
        {
            return false;
        }

        return party.TryLoadFromIds(CSaveLoad.Instance.SaveInfo.SelectHeros, database);
    }

    /// <summary>
    /// 현재 파티를 세이브 데이터에 넣는다. writeFile 이면 파일까지 저장한다.
    /// </summary>
    public static void Store(CPartyData party, bool writeFile = false)
    {
        if (party == null || !CSaveLoad.HasInstance)
        {
            return;
        }

        CSaveLoad.Instance.SetHeros(party.GetHeroIds());

        if (writeFile)
        {
            CSaveLoad.Instance.Save();
        }
    }
}
