using UnityEngine;

/// <summary>
/// 영웅 본체. 자기 데이터 / 레벨과 현재 위치(칸)만 알고, 위치 변경은 그리드가 해 준다.
/// </summary>
public class CHero : MonoBehaviour
{
    // 이 영웅의 데이터
    public CDataSO_Object_Player Data => _data;

    // 레벨 (성) → 같은 영웅 + 같은 레벨 2개를 합성하면 +1
    public int Level => _level;

    // 이 영웅을 관리하는 보드
    public CHeroBoard Board => _board;

    // 현재 놓여 있는 칸
    public SCellRef CurrentCell => _currentCell;

    // 기본 그림 윗변 높이 (영웅 로컬 단위) → 별 / 아이템 슬롯이 영웅 종류, 애니메이션과 상관없이 같은 높이에 놓이게
    public float VisualTop => _footOffset + _visualHeight;

    // 드래그 중인지 여부 (사거리 표시 등)
    public bool IsDragging => _isDragging;

    [Header("참조")]
    [SerializeField] private SpriteRenderer _renderer;
    [SerializeField] private CHeroStarView _starView;    // 머리 위 별 표시 (없으면 별 없이 동작)

    [Header("배치")]
    [SerializeField] private float _footOffset = -0.15f;    // 칸 중앙 기준 발 위치 (음수 = 중앙보다 아래, 영웅 로컬 단위)
    [SerializeField] private float _visualHeight = 2.3f;    // 기본 그림 높이 (영웅 로컬 단위) → 이미지 크기가 달라도 모든 영웅을 같은 키로

    private CDataSO_Object_Player _data;
    private int _level;
    private CHeroBoard _board;
    private SCellRef _currentCell;
    private Vector3 _scaleBeforeDrag;
    private bool _isDragging;

    // 기본 그림을 _visualHeight 로 맞춘 배율 → 애니메이션 프레임도 같은 배율을 써서 크기가 튀지 않게
    private float _visualScale = 1f;

    // 프리팹에 원래 들어 있던 스프라이트 → 데이터에 스프라이트가 없을 때 사용
    private Sprite _defaultSprite;

    // 클릭 / 드래그 판정 영역 → 스프라이트 크기에 맞춘다
    private BoxCollider2D _collider;

    /// <summary>
    /// 스프라이트 렌더러가 비어 있으면 자식에서 찾고, 기본 스프라이트를 기억합니다.
    /// </summary>
    private void Awake()
    {
        if (_renderer == null)
        {
            _renderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (_renderer != null)
        {
            _defaultSprite = _renderer.sprite;
        }

        if (_starView == null)
        {
            _starView = GetComponent<CHeroStarView>();
        }

        _collider = GetComponent<BoxCollider2D>();
    }

    /// <summary>
    /// 생성 직후 데이터 / 레벨 / 보드를 연결하고 스프라이트와 별을 적용한다.
    /// </summary>
    public void Init(CDataSO_Object_Player data, int level, CHeroBoard board)
    {
        _data = data;
        _level = Mathf.Max(1, level);
        _board = board;

        ApplySprite();

        // 스프라이트를 먼저 바꿔야 별이 새 스프라이트 머리 위에 놓인다
        if (_starView != null)
        {
            _starView.SetLevel(_level);
        }
    }

    /// <summary>
    /// 현재 칸 정보를 갱신한다. CHeroGrid 에서만 호출
    /// </summary>
    public void SetCell(SCellRef cell)
    {
        _currentCell = cell;
        UpdateSortingOrder();
        FitColliderToCell();
    }

    /// <summary>
    /// 드래그 연출을 켜고 끕니다. (맨 위로 + 확대)
    /// </summary>
    public void SetDragging(bool isDragging)
    {
        _isDragging = isDragging;

        if (isDragging)
        {
            // 레벨별 크기 등이 이미 적용되어 있을 수 있으니 시작 시점의 크기를 기억
            _scaleBeforeDrag = transform.localScale;
            transform.localScale = _scaleBeforeDrag * CBoardSorting.DragScale;

            if (_renderer != null)
            {
                _renderer.sortingOrder = CBoardSorting.HeroDragOrder;
            }

            return;
        }

        transform.localScale = _scaleBeforeDrag;
        UpdateSortingOrder();
    }

    /// <summary>
    /// 애니메이션 프레임처럼 다른 그림을 잠시 표시한다. 발 위치는 그림마다 다시 맞춘다.
    /// </summary>
    public void SetDisplaySprite(Sprite sprite, bool flipX)
    {
        if (_renderer == null || sprite == null)
        {
            return;
        }

        _renderer.sprite = sprite;
        _renderer.flipX = flipX;
        AlignToFoot();
    }

    /// <summary>
    /// 데이터 기본 그림(정면, 반전 없음)으로 되돌린다.
    /// </summary>
    public void ResetDisplaySprite()
    {
        ApplySprite();
    }

    /// <summary>
    /// 데이터에 스프라이트가 있으면 그것을, 없으면 프리팹 기본 스프라이트를 표시한다.
    /// </summary>
    private void ApplySprite()
    {
        if (_renderer == null)
        {
            return;
        }

        // 풀에서 재사용될 수 있다 → 매번 데이터 기준으로 다시 넣는다
        _renderer.sprite = _data != null && _data.Sprite != null ? _data.Sprite : _defaultSprite;
        _renderer.flipX = false;

        UpdateVisualScale();

        AlignToFoot();
    }

    /// <summary>
    /// 기본 그림 높이가 _visualHeight 가 되도록 그림 배율을 정한다. (그림이 자식(Visual)일 때만)
    /// </summary>
    private void UpdateVisualScale()
    {
        if (_renderer.sprite == null || _renderer.transform == transform)
        {
            return;
        }

        float spriteHeight = _renderer.sprite.bounds.size.y;
        _visualScale = spriteHeight > 0f ? Mathf.Max(0.01f, _visualHeight) / spriteHeight : 1f;
        _renderer.transform.localScale = new Vector3(_visualScale, _visualScale, 1f);
    }

    /// <summary>
    /// 스프라이트 발(아랫변)이 칸 중앙보다 살짝 아래에 오도록 그림 위치를 맞춘다.
    /// </summary>
    private void AlignToFoot()
    {
        if (_renderer == null || _renderer.sprite == null)
        {
            return;
        }

        // 렌더러가 영웅 자신에 붙어 있으면 그림만 옮길 수 없다 → 자식(Visual)에 있을 때만
        if (_renderer.transform == transform)
        {
            return;
        }

        Bounds bounds = _renderer.sprite.bounds;

        // 피벗 위치와 상관없이 아랫변이 _footOffset 에 오도록 올린다 (그림 배율 포함)
        _renderer.transform.localPosition = new Vector3(0f, _footOffset - bounds.min.y * _visualScale, 0f);
    }

    /// <summary>
    /// 클릭 판정 영역을 놓인 칸 크기에 맞춘다.
    /// ㄴ 그림 크기(투명 여백 포함)로 잡으면 옆 / 위 칸과 겹쳐서 엉뚱한 영웅이 잡히거나 칸 아래쪽이 안 잡힌다.
    /// </summary>
    private void FitColliderToCell()
    {
        if (_collider == null || !_currentCell.IsValid)
        {
            return;
        }

        float cellSize = _currentCell.Grid.CellSize;
        _collider.size = new Vector2(cellSize, cellSize);
        _collider.offset = Vector2.zero;
    }

    /// <summary>
    /// 아래 줄(작은 y)일수록 앞에 보이도록 정렬 순서를 정합니다.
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