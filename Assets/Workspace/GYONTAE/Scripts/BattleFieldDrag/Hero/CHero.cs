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
    public float VisualTop => _footOffset + _visualTopFromFoot;

    // 드래그 중인지 여부 (사거리 표시 등)
    public bool IsDragging => _isDragging;

    [Header("참조")]
    [SerializeField] private SpriteRenderer _renderer;
    [SerializeField] private CHeroStarView _starView;    // 머리 위 별 표시 (없으면 별 없이 동작)

    [Header("배치")]
    [SerializeField] private float _footOffset = -0.5f;   // 칸 중앙 기준 발 위치 (음수 = 중앙보다 아래, 영웅 로컬 단위) → 스프라이트 피벗이 여기에 놓인다
    [SerializeField] private float _visualHeight = 2.3f;    // 기본 그림 높이 (영웅 로컬 단위) → 이미지 크기가 달라도 모든 영웅을 같은 키로

    private CDataSO_Object_Player _data;
    private int _level;
    private CHeroBoard _board;
    private SCellRef _currentCell;
    private Vector3 _scaleBeforeDrag;
    private bool _isDragging;

    // 기본 그림을 _visualHeight 로 맞춘 배율 → 애니메이션 프레임도 같은 배율을 써서 크기가 튀지 않게
    private float _visualScale = 1f;

    // 연출로 잠시 키우는 비율 (1 = 원래 크기) → 그림에만 곱해서 별 / 체력바 / 클릭 판정은 그대로 둔다
    private float _effectScale = 1f;

    // 위로만 늘이는 비율 (1 = 원래 높이) → 숨쉬기 연출용
    private float _stretchY = 1f;

    // 기본 그림의 피벗(발)에서 윗변까지 높이 (영웅 로컬 단위) → 머리 위 별 / 아이템 슬롯 위치용
    private float _visualTopFromFoot = 2.3f;

    // 프리팹에 원래 들어 있던 스프라이트 → 데이터에 스프라이트가 없을 때 사용
    private Sprite _defaultSprite;

    // 클릭 / 드래그 판정 영역 → 스프라이트 크기에 맞춘다
    private BoxCollider2D _collider;

    // 발밑 그림자 (없어도 동작)
    private CGroundShadow _shadow;

    // 클릭 판정 영역을 맞춘 시점의 크기 → 크기가 바뀌면(배치 후 크기 고정, 드래그 확대 해제) 다시 맞춘다
    private Vector3 _fittedScale;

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
        _shadow = GetComponent<CGroundShadow>();
    }

    /// <summary>
    /// 칸에 놓인 뒤 영웅 크기가 바뀌었으면 클릭 판정 영역을 다시 칸에 맞춘다.
    /// </summary>
    private void LateUpdate()
    {
        if (_isDragging || transform.lossyScale == _fittedScale)
        {
            return;
        }

        FitColliderToCell();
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
        ShowShadow();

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

            // 들고 있는 동안은 바닥에 서 있지 않다
            if (_shadow != null)
            {
                _shadow.Hide();
            }

            return;
        }

        transform.localScale = _scaleBeforeDrag;
        UpdateSortingOrder();
        ShowShadow();
    }

    /// <summary>
    /// 발 위치에 그림자를 보여 준다. 영웅의 자식이라 전투 중에도 따라다닌다.
    /// </summary>
    private void ShowShadow()
    {
        if (_shadow != null)
        {
            _shadow.Show(_footOffset, 1f);
        }
    }

    /// <summary>
    /// 애니메이션 프레임처럼 다른 그림을 잠시 표시한다. 발 위치는 각 프레임의 스프라이트 피벗을 그대로 따른다.
    /// </summary>
    public void SetDisplaySprite(Sprite sprite, bool flipX)
    {
        if (_renderer == null || sprite == null)
        {
            return;
        }

        _renderer.sprite = sprite;
        _renderer.flipX = flipX;
    }

    /// <summary>
    /// 그림만 잠시 키우거나 되돌린다. (합성 연출 등, 1 = 원래 크기) 발 위치를 기준으로 커진다.
    /// </summary>
    public void SetEffectScale(float ratio)
    {
        _effectScale = Mathf.Max(0.01f, ratio);
        ApplyVisualScale();
    }

    /// <summary>
    /// 그림을 위로만 잠시 늘이거나 되돌린다. (숨쉬기 연출, 1 = 원래 높이) 발 위치는 그대로다.
    /// </summary>
    public void SetStretchY(float ratio)
    {
        _stretchY = Mathf.Max(0.01f, ratio);
        ApplyVisualScale();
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
        PlacePivotAtFoot();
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

        Bounds bounds = _renderer.sprite.bounds;
        _visualScale = bounds.size.y > 0f ? Mathf.Max(0.01f, _visualHeight) / bounds.size.y : 1f;
        _visualTopFromFoot = bounds.max.y * _visualScale;
        ApplyVisualScale();
    }

    /// <summary>
    /// 그림 배율에 연출 비율을 곱해 넣는다. (그림이 자식(Visual)일 때만)
    /// </summary>
    private void ApplyVisualScale()
    {
        if (_renderer == null || _renderer.transform == transform)
        {
            return;
        }

        float scale = _visualScale * _effectScale;
        _renderer.transform.localScale = new Vector3(scale, scale * _stretchY, 1f);
    }

    /// <summary>
    /// 그림(자식 Visual)을 발 위치에 놓는다. 스프라이트 피벗이 발이므로 그림마다 따로 맞추지 않는다.
    /// </summary>
    private void PlacePivotAtFoot()
    {
        // 렌더러가 영웅 자신에 붙어 있으면 그림만 옮길 수 없다 → 자식(Visual)에 있을 때만
        if (_renderer == null || _renderer.transform == transform)
        {
            return;
        }

        _renderer.transform.localPosition = new Vector3(0f, _footOffset, 0f);
    }

    /// <summary>
    /// 클릭 판정 영역을 화면에 보이는 칸 크기에 맞춘다. (계산은 그리드가 한다)
    /// ㄴ 그림 크기(투명 여백 포함)로 잡으면 옆 / 위 칸과 겹쳐서 엉뚱한 영웅이 잡히거나 칸 아래쪽이 안 잡힌다.
    /// </summary>
    private void FitColliderToCell()
    {
        if (_collider == null || !_currentCell.IsValid)
        {
            return;
        }

        Camera viewCamera = _board != null ? _board.ViewCamera : null;
        CCellColliderFitter.FitToCell(_collider, _currentCell.Grid, _currentCell.Cell, viewCamera);
        _fittedScale = transform.lossyScale;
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