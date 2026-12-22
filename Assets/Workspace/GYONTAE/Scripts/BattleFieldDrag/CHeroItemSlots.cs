using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영웅 머리 위 아이템 슬롯 (최대 3개). 장착 / 해제 / 같은 아이템 찾기와 아이콘 위치만 맡는다.
/// ㄴ 판정은 CItemBoard(CItemDropRule), 슬롯 배경 / 테두리 그리기는 CHeroItemSlotView 가 한다.
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroItemSlots : MonoBehaviour
{
    // 최대 장착 개수
    public const int MaxSlotCount = 3;

    // 슬롯 테두리 정렬 = 영웅 + 이 값, 배경 +1, 아이콘 +2 → 별(+1)보다 위
    public const int SortingOffset = 2;

    // 장착한 아이템 수
    public int Count => _count;

    // 빈 슬롯이 있는지 여부
    public bool HasEmptySlot => _count < MaxSlotCount;

    // 슬롯 한 칸 크기 (영웅 로컬 단위) → 슬롯 화면(CHeroItemSlotView)이 같은 크기로 그린다
    public float SlotSize => _slotSize;

    // 정렬 기준이 되는 영웅 렌더러
    public SpriteRenderer HeroRenderer => _heroRenderer;
    [Header("참조")]
    [SerializeField] private SpriteRenderer _heroRenderer;

    [Header("배치 (영웅 로컬 단위)")]
    [SerializeField] private float _slotSize = 0.5f;      // 슬롯 한 칸 크기 (테두리 포함)
    [SerializeField] private float _slotSpacing = 0.04f;  // 슬롯 사이 간격
    [SerializeField] private float _iconPadding = 0.06f;  // 슬롯 바깥선에서 아이콘까지 여백
    [SerializeField] private float _topMargin = 0.05f;    // 영웅 그림 윗변과의 간격

    private readonly CItem[] _items = new CItem[MaxSlotCount];
    private CHero _hero;
    private CHeroHeadLayout _headLayout;   // 머리 위 표시 시작 높이 (없으면 그림 윗변)
    private int _count;

    /// <summary>
    /// 영웅 / 렌더러를 캐싱하고 슬롯 크기를 보정한다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _headLayout = GetComponent<CHeroHeadLayout>();

        if (_heroRenderer == null)
        {
            _heroRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        _slotSize = Mathf.Max(0.05f, _slotSize);
    }

    /// <summary>
    /// 영웅 정렬 순서 / 그림 크기가 바뀌어도 장착 아이콘이 머리 위 슬롯에 맞게 보이도록 매 프레임 맞춘다.
    /// </summary>
    private void LateUpdate()
    {
        if (_heroRenderer == null)
        {
            return;
        }

        int order = _heroRenderer.sortingOrder + SortingOffset;
        int layerId = _heroRenderer.sortingLayerID;

        for (int i = 0; i < MaxSlotCount; i++)
        {
            CItem item = _items[i];

            // 드래그로 꺼낸 아이템은 보드 아래로 옮겨져 있다 → 건드리지 않는다
            if (item == null || item.transform.parent != transform)
            {
                continue;
            }

            item.transform.localPosition = GetSlotPosition(i);
            item.SetSortingOrder(layerId, order + 2);
        }
    }

    /// <summary>
    /// 슬롯 번호의 아이템. 없으면 null
    /// </summary>
    public CItem GetItem(int index)
    {
        if (index < 0 || index >= MaxSlotCount)
        {
            return null;
        }

        return _items[index];
    }

    /// <summary>
    /// item 과 합성할 수 있는 장착 아이템(같은 데이터 + 같은 레벨 + 최대 레벨 미만)을 찾는다. 없으면 null
    /// </summary>
    public CItem FindMergeTarget(CItem item, int maxLevel)
    {
        if (item == null)
        {
            return null;
        }

        for (int i = 0; i < MaxSlotCount; i++)
        {
            if (item.CanMergeWith(_items[i], maxLevel))
            {
                return _items[i];
            }
        }

        return null;
    }

    /// <summary>
    /// 장착하지 않은 아이템을 같은 장착 아이템에 합친다. (item 은 사라지고 장착 아이템 레벨업) 합칠 대상이 없으면 null
    /// ㄴ 레벨이 오른 아이템이 다른 장착 아이템과 또 같아지면 이어서 합친다.
    /// </summary>
    public CItem TryMergeIn(CItem item, int maxLevel)
    {
        CItem target = FindMergeTarget(item, maxLevel);

        if (target == null)
        {
            return null;
        }

        CPoolSpawner.Despawn(item.gameObject);
        target.SetLevel(target.Level + 1);
        MergeChain(target, maxLevel);
        return target;
    }

    /// <summary>
    /// 레벨이 오른 장착 아이템이 다른 장착 아이템과 또 같아지면 이어서 합성한다. (같은 등급 아이템이 두 개 남지 않게)
    /// ㄴ 예: Lv2 + Lv1 + Lv1 → Lv1 두 개가 Lv2 가 되면 기존 Lv2 와 다시 합쳐 Lv3
    /// </summary>
    private void MergeChain(CItem upgraded, int maxLevel)
    {
        CItem partner = FindMergeTarget(upgraded, maxLevel);

        while (partner != null)
        {
            Unequip(partner);
            CPoolSpawner.Despawn(partner.gameObject);
            upgraded.SetLevel(upgraded.Level + 1);
            partner = FindMergeTarget(upgraded, maxLevel);
        }
    }

    /// <summary>
    /// 첫 번째 빈 슬롯에 장착한다. 꽉 차면 false
    /// </summary>
    public bool TryEquip(CItem item)
    {
        if (item == null || !HasEmptySlot)
        {
            return false;
        }

        for (int i = 0; i < MaxSlotCount; i++)
        {
            if (_items[i] != null)
            {
                continue;
            }

            _items[i] = item;
            _count++;
            Attach(item, i);
            return true;
        }

        return false;
    }

    /// <summary>
    /// 슬롯에서 뺀다. (아이템 오브젝트 위치는 건드리지 않음)
    /// </summary>
    public void Unequip(CItem item)
    {
        int index = IndexOf(item);

        if (index < 0)
        {
            return;
        }

        _items[index] = null;
        _count--;
    }

    /// <summary>
    /// 드래그를 취소한 아이템을 원래 슬롯 자리에 다시 붙인다.
    /// </summary>
    public void Reattach(CItem item)
    {
        int index = IndexOf(item);

        if (index < 0)
        {
            return;
        }

        Attach(item, index);
    }

    /// <summary>
    /// 장착한 아이템을 모두 빼서 result 에 담는다. (영웅 합성 / 제거 전)
    /// </summary>
    public void TakeAll(List<CItem> result)
    {
        for (int i = 0; i < MaxSlotCount; i++)
        {
            if (_items[i] == null)
            {
                continue;
            }

            result.Add(_items[i]);
            _items[i] = null;
        }

        _count = 0;
    }

    /// <summary>
    /// 아이템을 슬롯 자리에 붙인다.
    /// </summary>
    private void Attach(CItem item, int index)
    {
        item.AttachTo(_hero, GetSlotPosition(index), _slotSize - _iconPadding * 2f);
    }

    /// <summary>
    /// 아이템이 들어 있는 슬롯 번호. 없으면 -1
    /// </summary>
    private int IndexOf(CItem item)
    {
        if (item == null)
        {
            return -1;
        }

        for (int i = 0; i < MaxSlotCount; i++)
        {
            if (_items[i] == item)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// 슬롯 중앙 위치 (영웅 로컬). 3칸을 머리 위 가운데에 나란히 놓는다. (아이콘 / 슬롯 화면 공용)
    /// </summary>
    public Vector3 GetSlotPosition(int index)
    {
        // 머리 위 표시 시작 높이 (전투 밖: 기본 그림 윗변 / 전투 중: 체력·마나 바 위)
        float baseY = _headLayout != null ? _headLayout.HeadBase : _hero.VisualTop;
        float y = baseY + _topMargin + _slotSize * 0.5f;

        float totalWidth = _slotSize * MaxSlotCount + _slotSpacing * (MaxSlotCount - 1);
        float x = -totalWidth * 0.5f + _slotSize * 0.5f + (_slotSize + _slotSpacing) * index;

        return new Vector3(x, y, 0f);
    }
}
