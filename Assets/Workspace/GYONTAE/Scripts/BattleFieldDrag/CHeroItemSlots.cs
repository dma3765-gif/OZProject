using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영웅 머리 위 아이템 슬롯 (최대 3개). 장착 / 해제 / 같은 아이템 찾기만 하고, 판정은 CItemBoard 가 한다.
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroItemSlots : MonoBehaviour
{
    // 최대 장착 개수
    public const int MaxSlotCount = 3;

    // 슬롯 테두리 정렬 = 영웅 + 이 값, 배경 +1, 아이콘 +2 → 별(+1)보다 위
    private const int SortingOffset = 2;

    // 장착한 아이템 수
    public int Count => _count;

    // 빈 슬롯이 있는지 여부
    public bool HasEmptySlot => _count < MaxSlotCount;

    [Header("참조")]
    [SerializeField] private SpriteRenderer _heroRenderer;

    [Header("슬롯 배경 (비워 두면 배경 없음)")]
    [SerializeField] private Sprite _slotBackground;
    [SerializeField] private Color _emptyColor = new Color(0.08f, 0.08f, 0.1f, 0.45f);     // 빈 슬롯 배경
    [SerializeField] private Color _filledColor = new Color(0.1f, 0.1f, 0.13f, 0.95f);     // 아이템이 든 슬롯 배경

    [Header("슬롯 테두리 (아이템 레벨 색)")]
    [SerializeField] private float _borderWidth = 0.05f;                                   // 테두리 두께 (영웅 로컬 단위)
    [SerializeField] private Color _emptyBorderColor = new Color(0.6f, 0.6f, 0.65f, 0.5f); // 빈 슬롯 테두리
    // 아이템 레벨별 테두리 (1 동 / 2 은 / 3 금)
    [SerializeField]
    private Color[] _levelBorderColors =
    {
        new Color(0.85f, 0.55f, 0.3f),
        new Color(0.85f, 0.9f, 0.95f),
        new Color(1f, 0.82f, 0.2f)
    };

    [Header("배치 (영웅 로컬 단위)")]
    [SerializeField] private float _slotSize = 0.5f;      // 슬롯 한 칸 크기 (테두리 포함)
    [SerializeField] private float _slotSpacing = 0.04f;  // 슬롯 사이 간격
    [SerializeField] private float _iconPadding = 0.06f;  // 슬롯 바깥선에서 아이콘까지 여백
    [SerializeField] private float _topMargin = 0.05f;    // 영웅 그림 윗변과의 간격

    private readonly CItem[] _items = new CItem[MaxSlotCount];
    private SpriteRenderer[] _backgrounds;
    private SpriteRenderer[] _borders;
    private CHero _hero;
    private int _count;

    /// <summary>
    /// 영웅 / 렌더러를 캐싱하고 슬롯 배경을 만든다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();

        if (_heroRenderer == null)
        {
            _heroRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        _slotSize = Mathf.Max(0.05f, _slotSize);
        CreateBackgrounds();
    }

    /// <summary>
    /// 영웅 정렬 순서 / 그림 크기가 바뀌어도 슬롯이 머리 위에 맞게 보이도록 매 프레임 맞춘다.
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
            Vector3 slotPosition = GetSlotPosition(i);

            if (_backgrounds != null)
            {
                UpdateSlotRenderer(_borders[i], slotPosition, layerId, order, GetBorderColor(item));
                UpdateSlotRenderer(_backgrounds[i], slotPosition, layerId, order + 1, item != null ? _filledColor : _emptyColor);
            }

            // 드래그로 꺼낸 아이템은 보드 아래로 옮겨져 있다 → 건드리지 않는다
            if (item == null || item.transform.parent != transform)
            {
                continue;
            }

            item.transform.localPosition = slotPosition;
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
    /// 슬롯 배경 렌더러를 자식으로 만든다. (풀 재사용 시 다시 만들지 않음)
    /// </summary>
    private void CreateBackgrounds()
    {
        if (_backgrounds != null || _slotBackground == null)
        {
            return;
        }

        _backgrounds = new SpriteRenderer[MaxSlotCount];
        _borders = new SpriteRenderer[MaxSlotCount];

        // 테두리는 슬롯 전체 크기, 배경은 테두리 두께만큼 안쪽 → 배경 뒤로 테두리가 보인다
        float innerSize = Mathf.Max(0.01f, _slotSize - _borderWidth * 2f);

        for (int i = 0; i < MaxSlotCount; i++)
        {
            _borders[i] = CreateSlotRenderer($"ItemSlotBorder_{i}", _slotSize);
            _backgrounds[i] = CreateSlotRenderer($"ItemSlot_{i}", innerSize);
        }
    }

    /// <summary>
    /// 슬롯용 사각형 렌더러를 자식으로 만든다. 배경 스프라이트 원본 크기와 상관없이 size 로 맞춘다.
    /// </summary>
    private SpriteRenderer CreateSlotRenderer(string objectName, float size)
    {
        Vector3 spriteSize = _slotBackground.bounds.size;

        GameObject slot = new GameObject(objectName);
        slot.transform.SetParent(transform, false);
        slot.transform.localScale = new Vector3(size / spriteSize.x, size / spriteSize.y, 1f);

        SpriteRenderer slotRenderer = slot.AddComponent<SpriteRenderer>();
        slotRenderer.sprite = _slotBackground;
        return slotRenderer;
    }

    /// <summary>
    /// 슬롯 렌더러 위치 / 정렬 / 색을 맞춘다.
    /// </summary>
    private void UpdateSlotRenderer(SpriteRenderer slotRenderer, Vector3 position, int layerId, int order, Color color)
    {
        slotRenderer.transform.localPosition = position;
        slotRenderer.sortingLayerID = layerId;
        slotRenderer.sortingOrder = order;
        slotRenderer.color = color;
    }

    /// <summary>
    /// 슬롯 테두리 색. 비었으면 회색, 아이템이 있으면 레벨 색 (동 / 은 / 금)
    /// </summary>
    private Color GetBorderColor(CItem item)
    {
        if (item == null || _levelBorderColors == null || _levelBorderColors.Length == 0)
        {
            return _emptyBorderColor;
        }

        int index = Mathf.Clamp(item.Level - 1, 0, _levelBorderColors.Length - 1);
        return _levelBorderColors[index];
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
    /// 슬롯 중앙 위치 (영웅 로컬). 3칸을 머리 위 가운데에 나란히 놓는다.
    /// </summary>
    private Vector3 GetSlotPosition(int index)
    {
        // 영웅 기본 그림 윗변 → 영웅 종류 / 애니메이션과 상관없이 같은 높이
        float top = _hero != null ? _hero.VisualTop : CSpriteUtil.GetTopLocalY(transform, _heroRenderer, 0.5f);
        float y = top + _topMargin + _slotSize * 0.5f;

        float totalWidth = _slotSize * MaxSlotCount + _slotSpacing * (MaxSlotCount - 1);
        float x = -totalWidth * 0.5f + _slotSize * 0.5f + (_slotSize + _slotSpacing) * index;

        return new Vector3(x, y, 0f);
    }
}
