using UnityEngine;

/// <summary>
/// 영웅 머리 위 아이템 슬롯의 배경 / 테두리를 그린다. (빈 슬롯 회색, 아이템 레벨별 동 / 은 / 금 테두리)
/// ㄴ 장착 데이터와 아이콘 위치는 CHeroItemSlots 가 맡고, 여기서는 보이는 것만 맡는다.
/// ㄴ 전투 중에는 빈 슬롯을 숨긴다 → 머리 위 체력 / 마나 바와 겹치지 않게
/// </summary>
[RequireComponent(typeof(CHeroItemSlots))]
public class CHeroItemSlotView : MonoBehaviour
{
    /// <summary>
    /// 슬롯 모습을 정하는 값 모음 (이 값이 모두 같으면 화면도 같다)
    /// </summary>
    private struct SShownState
    {
        public int LayerId;
        public int Order;
        public float Height;      // 슬롯 줄 높이 (영웅 로컬 단위)
        public bool HideEmpty;
        public bool IsFallen;
        public Vector3Int Levels;    // 슬롯별 아이템 레벨 (0 = 빈 슬롯)

        /// <summary>
        /// 두 상태가 같은지
        /// </summary>
        public bool IsSame(in SShownState other)
        {
            return LayerId == other.LayerId && Order == other.Order && Height == other.Height
                && HideEmpty == other.HideEmpty && IsFallen == other.IsFallen && Levels == other.Levels;
        }
    }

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

    [Header("전투")]
    [SerializeField] private bool _hideEmptyInBattle = true;   // 전투 중 빈 슬롯 숨김 (체력 / 마나 바와 겹침 방지)

    private CHeroItemSlots _slots;
    private CHeroCombat _combat;   // 전투 중 / 쓰러짐 확인용 (없으면 항상 보임)
    private SpriteRenderer[] _backgrounds;
    private SpriteRenderer[] _borders;

    // 마지막으로 그린 상태 → 바뀐 것이 있을 때만 다시 맞춘다
    private SShownState _shown;
    private bool _hasShown;

    /// <summary>
    /// 슬롯 컴포넌트를 캐싱하고 배경 / 테두리 렌더러를 만든다.
    /// </summary>
    private void Awake()
    {
        _slots = GetComponent<CHeroItemSlots>();
        _combat = GetComponent<CHeroCombat>();
        CreateRenderers();
    }

    /// <summary>
    /// 영웅 정렬 순서 / 장착 상태가 바뀌었는지 매 프레임 확인하고, 바뀌었을 때만 위치 / 정렬 / 색을 맞춘다.
    /// </summary>
    private void LateUpdate()
    {
        SpriteRenderer heroRenderer = _slots.HeroRenderer;

        if (_backgrounds == null || heroRenderer == null)
        {
            return;
        }

        SShownState state = new SShownState
        {
            LayerId = heroRenderer.sortingLayerID,
            Order = heroRenderer.sortingOrder + CHeroItemSlots.SortingOffset,
            Height = _slots.GetSlotPosition(0).y,
            HideEmpty = _hideEmptyInBattle && _combat != null && _combat.IsInBattle,
            IsFallen = _combat != null && _combat.IsFallen,
            Levels = GetItemLevels()
        };

        if (_hasShown && state.IsSame(_shown))
        {
            return;
        }

        _shown = state;
        _hasShown = true;
        Refresh(state);
    }

    /// <summary>
    /// 슬롯별 아이템 레벨 (0 = 빈 슬롯)
    /// </summary>
    private Vector3Int GetItemLevels()
    {
        Vector3Int levels = Vector3Int.zero;

        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            CItem item = _slots.GetItem(i);
            levels[i] = item != null ? item.Level : 0;
        }

        return levels;
    }

    /// <summary>
    /// 모든 슬롯의 위치 / 정렬 / 색 / 표시 여부를 상태에 맞춘다.
    /// </summary>
    private void Refresh(in SShownState state)
    {
        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            CItem item = _slots.GetItem(i);
            Vector3 position = _slots.GetSlotPosition(i);

            // 테두리 = 영웅 + SortingOffset, 배경 +1 (아이콘은 +2 로 CHeroItemSlots 가 맞춘다)
            UpdateSlotRenderer(_borders[i], position, state.LayerId, state.Order, GetBorderColor(item));
            UpdateSlotRenderer(_backgrounds[i], position, state.LayerId, state.Order + 1, item != null ? _filledColor : _emptyColor);

            // 쓰러진 영웅은 통째로 숨겨져 있다 → 여기서 다시 켜지 않는다
            bool visible = !state.IsFallen && (item != null || !state.HideEmpty);
            _borders[i].enabled = visible;
            _backgrounds[i].enabled = visible;
        }
    }

    /// <summary>
    /// 슬롯 배경 / 테두리 렌더러를 자식으로 만든다. (풀 재사용 시 다시 만들지 않음)
    /// </summary>
    private void CreateRenderers()
    {
        if (_backgrounds != null || _slotBackground == null)
        {
            return;
        }

        _backgrounds = new SpriteRenderer[CHeroItemSlots.MaxSlotCount];
        _borders = new SpriteRenderer[CHeroItemSlots.MaxSlotCount];

        // 테두리는 슬롯 전체 크기, 배경은 테두리 두께만큼 안쪽 → 배경 뒤로 테두리가 보인다
        float slotSize = _slots.SlotSize;
        float innerSize = Mathf.Max(0.01f, slotSize - _borderWidth * 2f);

        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            _borders[i] = CreateSlotRenderer($"ItemSlotBorder_{i}", slotSize);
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
    private static void UpdateSlotRenderer(SpriteRenderer slotRenderer, Vector3 position, int layerId, int order, Color color)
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
}
