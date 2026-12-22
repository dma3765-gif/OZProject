/// <summary>
/// 세이브 파일(CSaveLoad 의 선택 영웅 ID)에서 파티를 불러오는 곳. (전투 씬 소환기가 사용)
/// </summary>
public static class CPartySave
{
    /// <summary>
    /// 세이브 파일의 선택 영웅으로 파티를 다시 채운다. (메인 화면에서 바꾼 편성이 항상 반영되게)
    /// </summary>
    public static bool TryLoad(CPartyData party, CDataBaseSO_Players database)
    {
        if (party == null || database == null || !CSaveLoad.HasInstance)
        {
            return false;
        }

        return party.TryLoadFromIds(CSaveLoad.Instance.SaveInfo.SelectHeros, database);
    }
}
