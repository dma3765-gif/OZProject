using System;
using UnityEngine;

/// <summary>
/// 파티 편성 데이터. 전투 씬 소환기가 세이브의 선택 영웅으로 채워 소환 후보로 쓴다. (실행 중에만 유지)
/// </summary>
[CreateAssetMenu(fileName = "PartyData", menuName = "Party Data/Test")]
public class CPartyData : ScriptableObject
{
    // 파티에 등록된 영웅 수
    public int HeroCount
    {
        get
        {
            int count = 0;

            for (int i = 0; _slots != null && i < _slots.Length; i++)
            {
                if (_slots[i] != null)
                {
                    count++;
                }
            }

            return count;
        }
    }

    [Header("슬롯 설정")]
    [SerializeField] private int _slotCount = 4;

    // 런타임 값 → 에셋 파일에 저장되지 않는다
    [NonSerialized] private CDataSO_Object_Player[] _slots;

    /// <summary>
    /// 에셋이 로드될 때 파티를 초기화한다.
    /// </summary>
    private void OnEnable()
    {
        ResetParty();
    }

    /// <summary>
    /// 파티를 비운다.
    /// </summary>
    private void ResetParty()
    {
        _slotCount = Mathf.Max(1, _slotCount);
        _slots = new CDataSO_Object_Player[_slotCount];
    }

    /// <summary>
    /// 같은 영웅(Id 기준, 레벨 무관)이 있는 슬롯 번호. 없으면 -1
    /// </summary>
    private int IndexOf(CDataSO_Object_Player data)
    {
        if (data == null || _slots == null)
        {
            return -1;
        }

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] == null)
            {
                continue;
            }

            // 공용 StringExtension → 대소문자 무시 비교
            if (_slots[i].Id.EqualsIC(data.Id))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// 파티에 등록된 영웅 중 하나를 같은 확률로 뽑는다. 파티가 비었으면 null
    /// </summary>
    public CDataSO_Object_Player GetRandomHero()
    {
        int count = HeroCount;

        if (count == 0)
        {
            return null;
        }

        // System 과 이름이 겹치므로 UnityEngine.Random 을 명시
        int pick = UnityEngine.Random.Range(0, count);

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] == null)
            {
                continue;
            }

            if (pick == 0)
            {
                return _slots[i];
            }

            pick--;
        }

        return null;
    }

    /// <summary>
    /// 파티를 비우고 저장된 영웅 ID 로 다시 채운다. 데이터베이스에 없는 ID 는 건너뛴다.
    /// </summary>
    public bool TryLoadFromIds(string[] ids, CDataBaseSO_Players database)
    {
        if (ids == null || database == null || _slots == null)
        {
            return false;
        }

        ResetParty();
        bool loaded = false;

        for (int i = 0; i < ids.Length && i < _slots.Length; i++)
        {
            if (string.IsNullOrEmpty(ids[i]) || !database.TryGetData(ids[i], out CDataSO_Object_Player data))
            {
                continue;
            }

            if (IndexOf(data) >= 0)
            {
                continue;
            }

            _slots[i] = data;
            loaded = true;
        }

        return loaded;
    }
}
