using UnityEngine;

/// <summary>
/// 아이템 본체. 대기석 칸에 놓이거나 영웅 슬롯에 장착된다. 위치 변경은 그리드 / 슬롯이 해 준다.
/// </summary>
public class CItem : MonoBehaviour
{
    // 이 아이템의 데이터
    public CDataSO_Object_Item Data => _data;

    // 레벨 → 같은 아이템 + 같은 레벨 2개를 합성하면 +1
    public int Level => _level;

    // 이 아이템을 관리하는 보드
    public CItemBoard Board => _board;

    // 대기석에 놓인 칸 (장착 중이면 IsValid == false)
    public SCellRef CurrentCell => _currentCell;

    // 장착한 영웅 (대기석에 있으면 null)
    public CHero Owner => _owner;

    // 영웅에게 장착되어 있는지 여부
    public bool IsEquipped => _owner != null;

    // 그림이 차지하는 월드 범위 (정보창 위치용)
    public Bounds VisualBounds => _renderer != null ? _renderer.bounds : new Bounds(transform.position, Vector3.zero);

    // 그림 정렬 순서 (겹쳐 있을 때 맨 앞 아이템 고르기)
    public int SortingOrder => _renderer != null ? _renderer.sortingOrder : 0;

    [Header("참조")]
    [SerializeField] private SpriteRenderer _renderer;

    [Header("크기")]
    [SerializeField] private float _benchSize = 0.9f;    // 대기석에 놓였을 때 긴 변 길이 (칸 크기 1 기준 → 칸이 커지면 같은 비율로 커짐)

    private CDataSO_Object_Item _data;
    private int _level;
    private CItemBoard _board;
    private SCellRef _currentCell;
    private CHero _owner;
    private BoxCollider2D _collider;
    private CGroundShadow _shadow;    // 칸에 놓였을 때 발밑 그림자 (없어도 동작)

    // 마지막으로 놓였던 칸의 크기 → 슬롯에서 꺼내 드래그할 때도 대기석 크기로 보이게
    private Vector2 _cellSize = Vector2.one;

    /// <summary>
    /// 렌더러 / 콜라이더를 캐싱하고 크기 값을 보정한다.
    /// </summary>
    private void Awake()
    {
        if (_renderer == null)
        {
            _renderer = GetComponentInChildren<SpriteRenderer>();
        }

        _collider = GetComponent<BoxCollider2D>();
        _shadow = GetComponent<CGroundShadow>();
        _benchSize = Mathf.Max(0.05f, _benchSize);
    }

    /// <summary>
    /// 생성 직후 데이터 / 레벨 / 보드를 연결한다. 풀에서 재사용돼도 처음 상태로 돌린다.
    /// </summary>
    public void Init(CDataSO_Object_Item data, int level, CItemBoard board)
    {
        _data = data;
        _board = board;
        _owner = null;
        _currentCell = default;
        HideShadow();

        SetLevel(level);
    }

    /// <summary>
    /// 레벨에 맞는 아이템 그림 (1레벨 = 0번, 목록보다 크면 마지막). 그림이 없으면 null → 정보창 등에서도 같은 규칙으로
    /// </summary>
    public static Sprite GetLevelSprite(CDataSO_Object_Item data, int level)
    {
        if (data == null || data.Sprites == null || data.Sprites.Length == 0)
        {
            return null;
        }

        return data.Sprites[Mathf.Clamp(level - 1, 0, data.Sprites.Length - 1)];
    }

    /// <summary>
    /// other 와 합성할 수 있는지 (다른 아이템 + 같은 데이터 + 같은 레벨 + 최대 레벨 미만)
    /// </summary>
    public bool CanMergeWith(CItem other, int maxLevel)
    {
        return other != null && other != this && other.Data == _data && other.Level == _level && _level < maxLevel;
    }

    /// <summary>
    /// 레벨을 바꾸고 레벨에 맞는 스프라이트로 교체한다. (합성)
    /// </summary>
    public void SetLevel(int level)
    {
        _level = Mathf.Max(1, level);
        ApplySprite();
    }

    /// <summary>
    /// 대기석 칸 정보를 갱신한다. CHeroGrid 에서만 호출
    /// </summary>
    public void SetCell(SCellRef cell)
    {
        _owner = null;
        _currentCell = cell;

        // 영웅 슬롯에서 빠져나왔을 수 있다 → 보드 아래로 되돌린다
        if (_board != null)
        {
            transform.SetParent(_board.transform, true);
        }

        if (cell.Grid != null)
        {
            _cellSize = cell.Grid.CellWorldSize;
        }

        transform.localRotation = Quaternion.identity;
        FitSize(GetBenchSize());
        FitColliderToCell();
        UpdateSortingOrder();
        ShowShadow();
    }

    /// <summary>
    /// 영웅 슬롯에 붙인다. 위치 / 크기는 영웅 기준 로컬 값. CHeroItemSlots 에서만 호출
    /// </summary>
    public void AttachTo(CHero owner, Vector3 localPosition, float localSize)
    {
        _owner = owner;
        _currentCell = default;
        HideShadow();

        transform.SetParent(owner.transform, false);
        transform.localPosition = localPosition;
        transform.localRotation = Quaternion.identity;
        FitSize(localSize);
        FitColliderToSprite();
    }

    /// <summary>
    /// 정렬 순서를 직접 지정한다. (장착 중에는 슬롯이 영웅 위로 맞춰 준다)
    /// </summary>
    public void SetSortingOrder(int sortingLayerId, int order)
    {
        if (_renderer == null)
        {
            return;
        }

        _renderer.sortingLayerID = sortingLayerId;
        _renderer.sortingOrder = order;
    }

    /// <summary>
    /// 드래그 연출을 켭니다. 슬롯에서 꺼낸 아이템도 대기석 크기로 보이게 보드 아래로 옮긴다.
    /// </summary>
    public void SetDragging(bool isDragging)
    {
        if (!isDragging)
        {
            // 놓은 뒤의 위치 / 크기는 그리드나 슬롯이 다시 정해 준다
            return;
        }

        if (_board != null)
        {
            transform.SetParent(_board.transform, true);
        }

        HideShadow();
        FitSize(GetBenchSize() * CBoardSorting.DragScale);

        if (_renderer != null)
        {
            _renderer.sortingOrder = CBoardSorting.ItemDragOrder;
        }
    }

    /// <summary>
    /// 그림 아랫변에 칸 크기에 맞춘 그림자를 보여 준다.
    /// </summary>
    private void ShowShadow()
    {
        if (_shadow == null || _renderer == null || _renderer.sprite == null)
        {
            return;
        }

        // 아이템 배율은 그림마다 다르다 → 그만큼 나눠서 그림자는 항상 칸 기준 크기로 보이게
        float unit = Mathf.Min(_cellSize.x, _cellSize.y) / Mathf.Max(0.0001f, transform.lossyScale.x);
        _shadow.Show(_renderer.sprite.bounds.min.y, unit);
    }

    /// <summary>
    /// 발밑 그림자를 숨긴다. (장착 / 드래그 중에는 칸 위에 없으므로)
    /// </summary>
    private void HideShadow()
    {
        if (_shadow != null)
        {
            _shadow.Hide();
        }
    }

    /// <summary>
    /// 레벨에 맞는 스프라이트를 넣고 판정 영역을 그림에 맞춘다.
    /// </summary>
    private void ApplySprite()
    {
        Sprite sprite = GetLevelSprite(_data, _level);

        if (_renderer == null || sprite == null)
        {
            return;
        }

        _renderer.sprite = sprite;

        if (_currentCell.IsValid)
        {
            FitColliderToCell();
            ShowShadow();
            return;
        }

        FitColliderToSprite();
    }

    /// <summary>
    /// 대기석에서는 화면에 보이는 칸 전체를 클릭 판정으로 쓴다. (아이템 그림은 칸보다 작게 그려지므로)
    /// ㄴ 아이템 크기 / 그리드 기울기는 그리드가 계산해서 맞춘다.
    /// </summary>
    private void FitColliderToCell()
    {
        if (_collider == null || !_currentCell.IsValid)
        {
            return;
        }

        Camera viewCamera = _board != null ? _board.ViewCamera : null;
        CCellColliderFitter.FitToCell(_collider, _currentCell.Grid, _currentCell.Cell, viewCamera);
    }

    /// <summary>
    /// 영웅 슬롯에 장착된 동안은 아이콘 그림만큼만 판정한다. (슬롯끼리 겹치지 않게)
    /// </summary>
    private void FitColliderToSprite()
    {
        if (_collider == null || _renderer == null || _renderer.sprite == null)
        {
            return;
        }

        _collider.size = _renderer.sprite.bounds.size;
        _collider.offset = _renderer.sprite.bounds.center;
    }

    /// <summary>
    /// 칸 크기에 맞춘 대기석 표시 길이
    /// </summary>
    private float GetBenchSize()
    {
        return _benchSize * Mathf.Min(_cellSize.x, _cellSize.y);
    }

    /// <summary>
    /// 스프라이트의 긴 변이 size 가 되도록 크기를 맞춘다. (부모 기준 로컬 단위)
    /// </summary>
    private void FitSize(float size)
    {
        if (_renderer == null || _renderer.sprite == null)
        {
            return;
        }

        Vector3 spriteSize = _renderer.sprite.bounds.size;
        float longSide = Mathf.Max(spriteSize.x, spriteSize.y);

        if (longSide <= 0f)
        {
            return;
        }

        transform.localScale = Vector3.one * (size / longSide);
    }

    /// <summary>
    /// 아래 줄(작은 y)일수록 앞에 보이도록 정렬 순서를 정한다.
    /// </summary>
    private void UpdateSortingOrder()
    {
        if (_renderer == null || !_currentCell.IsValid)
        {
            return;
        }

        _renderer.sortingOrder = CBoardSorting.GetRowOrder(_currentCell);
    }
}
