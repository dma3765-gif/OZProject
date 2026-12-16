/// <summary>
/// 세이브 파일(CSaveLoad 의 선택 영웅 ID)에서 파티를 불러오는 곳. (전투 씬 소환기가 사용)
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
}
