using System;
using UnityEngine;

/// <summary>
/// 파티 편성 데이터. 관리 씬과 전투 씬이 같은 에셋을 참조해서 씬이 바뀌어도 파티가 유지된다.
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

    // 파티 구성이 바뀜 (등록 / 교체 / 이동 / 해제)
    public event Action OnPartyChanged;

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
    public void ResetParty()
    {
        _slotCount = Mathf.Max(1, _slotCount);
        _slots = new CDataSO_Object_Player[_slotCount];
        OnPartyChanged?.Invoke();
    }

    /// <summary>
    /// 슬롯의 영웅을 반환한다. 비었거나 범위 밖이면 null
    /// </summary>
    public CDataSO_Object_Player GetSlot(int index)
    {
        if (!IsValidIndex(index))
        {
            return null;
        }

        return _slots[index];
    }

    /// <summary>
    /// 같은 영웅(Id 기준, 레벨 무관)이 있는 슬롯 번호. 없으면 -1
    /// </summary>
    public int IndexOf(CDataSO_Object_Player data)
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
    /// 파티에 없는 영웅을 슬롯에 등록한다. 슬롯에 영웅이 있으면 교체된다.
    /// </summary>
    public bool TrySetSlot(int index, CDataSO_Object_Player data)
    {
        if (!IsValidIndex(index) || data == null || IndexOf(data) >= 0)
        {
            return false;
        }

        _slots[index] = data;
        OnPartyChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 두 슬롯을 맞바꾼다. 대상이 비어 있으면 이동이 된다.
    /// </summary>
    public bool TryMoveOrSwap(int fromIndex, int toIndex)
    {
        if (!IsValidIndex(fromIndex) || !IsValidIndex(toIndex) || fromIndex == toIndex)
        {
            return false;
        }

        CDataSO_Object_Player temp = _slots[toIndex];
        _slots[toIndex] = _slots[fromIndex];
        _slots[fromIndex] = temp;

        OnPartyChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 슬롯을 비운다.
    /// </summary>
    public void ClearSlot(int index)
    {
        if (!IsValidIndex(index) || _slots[index] == null)
        {
            return;
        }

        _slots[index] = null;
        OnPartyChanged?.Invoke();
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
    /// 슬롯 순서대로 영웅 ID 배열을 만든다. 빈 슬롯은 빈 문자열 (세이브 저장용)
    /// </summary>
    public string[] GetHeroIds()
    {
        string[] ids = new string[_slotCount];

        for (int i = 0; i < ids.Length; i++)
        {
            CDataSO_Object_Player data = GetSlot(i);
            ids[i] = data != null ? data.Id : "";
        }

        return ids;
    }

    /// <summary>
    /// 저장된 영웅 ID 로 파티를 다시 채운다. 데이터베이스에 없는 ID 는 건너뛴다.
    /// </summary>
    public bool TryLoadFromIds(string[] ids, CDataBaseSO_Players database)
    {
        if (ids == null || database == null || _slots == null)
        {
            return false;
        }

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

        if (loaded)
        {
            OnPartyChanged?.Invoke();
        }

        return loaded;
    }

    /// <summary>
    /// 슬롯 번호가 범위 안인지 확인한다.
    /// </summary>
    private bool IsValidIndex(int index)
    {
        return _slots != null && index >= 0 && index < _slots.Length;
    }
}
