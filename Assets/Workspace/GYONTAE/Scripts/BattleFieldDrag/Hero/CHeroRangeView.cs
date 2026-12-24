using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 지금 표시 중인 사거리 종류
/// </summary>
public enum ERangeViewType
{
    None = 0,
    Attack = 1,    // 공격 사거리 (붉은 영역)
    Skill = 2      // 스킬 사거리 (파란 영역)
}

/// <summary>
/// 영웅 공격 / 스킬 사거리를 언제 / 어느 범위로 보여 줄지 정한다. (그리기는 CRangeRectRenderer)
/// ㄴ 칸에 놓인 영웅에 마우스를 올리면 → 공격 사거리(붉은 영역)
/// ㄴ 드래그 중 놓기 전 필드 칸 위에 있으면 → 공격 사거리(N초) ↔ 스킬 사거리(N초) 를 번갈아 반복
/// 공격 사거리 판정이 "가로 / 세로 차이 중 큰 값" 이라 사거리 N 칸 = 영웅 칸 중심 (2N + 1) × (2N + 1) 칸.
/// 스킬 사거리는 영웅 앞(몬스터 쪽, +x) ForwardRange 칸 × 위아래 AreaRadius 칸.
/// ㄴ 원거리 영웅의 공격 스킬은 공격하던 적의 칸이 중심이라, 정면 사거리 끝의 적을 공격할 때를 예로 보여 준다.
/// </summary>
[RequireComponent(typeof(CHero))]
[RequireComponent(typeof(CHeroCombat))]
public class CHeroRangeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    // 바닥 타일(0)보다 위, 드롭 하이라이트(5)와 영웅(10 이상)보다 아래
    private const int SortingOrder = 3;

    [Header("표시 조건")]
    [SerializeField] private bool _showOnHover = true;     // 칸에 놓인 영웅에 마우스를 올리면 공격 사거리 표시
    [SerializeField] private bool _showOnDrag = true;      // 드래그 중 놓을 칸 기준으로 공격 / 스킬 사거리 반복 표시
    [SerializeField] private bool _showAlways = false;     // 필드에 있으면 항상 공격 사거리 표시 (테스트용)

    [Header("반복 시간 (드래그 중)")]
    [SerializeField] private float _attackShowSeconds = 1f;    // 붉은 영역(공격 사거리) 표시 시간
    [SerializeField] private float _skillShowSeconds = 1f;     // 파란 영역(스킬 사거리) 표시 시간

    [Header("공격 사거리 색상 (붉은 영역)")]
    [SerializeField] private Color _attackFillColor = new Color(1f, 0.35f, 0.25f, 0.18f);
    [SerializeField] private Color _attackBorderColor = new Color(1f, 0.45f, 0.3f, 0.85f);

    [Header("스킬 사거리 색상 (파란 영역)")]
    [SerializeField] private Color _skillFillColor = new Color(0.25f, 0.5f, 1f, 0.2f);
    [SerializeField] private Color _skillBorderColor = new Color(0.35f, 0.6f, 1f, 0.9f);

    [Header("테두리")]
    [SerializeField] private float _borderWidth = 0.06f;    // 테두리 두께 (월드 단위)

    private CHero _hero;
    private CHeroCombat _combat;
    private SpriteRenderer _heroRenderer;
    private CRangeRectRenderer _rect;
    private bool _isHovered;

    // 드래그 중 반복 상태 → 놓을 칸이 바뀌면 공격 사거리부터 다시
    private SCellRef _loopCell;
    private float _loopTimer;

    /// <summary>
    /// 영웅 / 전투 컴포넌트를 캐싱하고 표시용 렌더러를 만든다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _combat = GetComponent<CHeroCombat>();

        // 사거리 렌더러를 만들기 전에 찾아야 영웅 그림을 잡는다
        _heroRenderer = GetComponentInChildren<SpriteRenderer>();
        _rect = new CRangeRectRenderer(transform, "AttackRange", SortingOrder, _borderWidth);
    }

    /// <summary>
    /// 표시 조건을 확인하고, 보이면 사거리 사각형의 위치 / 크기 / 색을 맞춘다.
    /// </summary>
    private void LateUpdate()
    {
        ERangeViewType type = DecideView(out Vector3 center, out Quaternion rotation, out Vector2 cellSize);

        if (type == ERangeViewType.None)
        {
            _rect.SetVisible(false);
            return;
        }

        // 영웅과 같은 정렬 레이어
        int layerId = _heroRenderer != null ? _heroRenderer.sortingLayerID : 0;

        if (type == ERangeViewType.Skill)
        {
            GetSkillArea(out Vector2Int min, out Vector2Int max);
            _rect.Draw(center, rotation, cellSize, min, max, _skillFillColor, _skillBorderColor, layerId);
            return;
        }

        GetAttackArea(out Vector2Int attackMin, out Vector2Int attackMax);
        _rect.Draw(center, rotation, cellSize, attackMin, attackMax, _attackFillColor, _attackBorderColor, layerId);
    }

    /// <summary>
    /// 풀에 반납되면 표시를 끄고 마우스 / 반복 상태를 지운다.
    /// </summary>
    private void OnDisable()
    {
        _isHovered = false;
        _loopCell = default;
        _rect?.SetVisible(false);
    }

    /// <summary>
    /// 마우스가 영웅 위로 올라옴
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
    }

    /// <summary>
    /// 마우스가 영웅에서 벗어남
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
    }

    /// <summary>
    /// 지금 보여 줄 사거리 종류와 기준 칸 중앙 / 칸 크기를 정한다.
    /// </summary>
    private ERangeViewType DecideView(out Vector3 center, out Quaternion rotation, out Vector2 cellSize)
    {
        center = default;
        rotation = Quaternion.identity;
        cellSize = Vector2.zero;

        // 드래그 중 → 놓으려는 필드 칸 기준으로 공격 / 스킬 사거리 반복 (대기석 / 칸 밖이면 숨김)
        if (_hero.IsDragging)
        {
            if (!_showOnDrag || _hero.Board == null)
            {
                return ERangeViewType.None;
            }

            SCellRef target = _hero.Board.FindCell(transform.position);

            if (!target.IsValid || target.Grid.GridType != EGridType.Field)
            {
                _loopCell = default;
                return ERangeViewType.None;
            }

            center = target.Grid.CellToWorld(target.Cell);
            rotation = target.Grid.transform.rotation;
            cellSize = target.Grid.CellWorldSize;
            return TickLoop(target);
        }

        _loopCell = default;

        // 필드에 배치된 영웅만 (전투 중에도 배치 칸은 필드) → 현재 위치 기준 공격 사거리
        SCellRef cell = _hero.CurrentCell;

        if (!cell.IsValid || cell.Grid.GridType != EGridType.Field)
        {
            return ERangeViewType.None;
        }

        if (!_showAlways && !(_showOnHover && _isHovered))
        {
            return ERangeViewType.None;
        }

        center = transform.position;
        rotation = cell.Grid.transform.rotation;
        cellSize = cell.Grid.CellWorldSize;
        return ERangeViewType.Attack;
    }

    /// <summary>
    /// 드래그 중 반복: 공격(N초) → 스킬(N초) → 공격 ... 스킬이 없으면 공격만
    /// </summary>
    private ERangeViewType TickLoop(SCellRef target)
    {
        // 새 칸에 올라오면 공격 사거리부터 다시
        if (!target.IsSame(_loopCell))
        {
            _loopCell = target;
            _loopTimer = 0f;
        }

        if (!HasSkill())
        {
            return ERangeViewType.Attack;
        }

        float attackSeconds = Mathf.Max(0.1f, _attackShowSeconds);
        float cycle = attackSeconds + Mathf.Max(0.1f, _skillShowSeconds);

        _loopTimer = (_loopTimer + Time.deltaTime) % cycle;
        return _loopTimer < attackSeconds ? ERangeViewType.Attack : ERangeViewType.Skill;
    }

    /// <summary>
    /// 스킬 데이터가 있는지 여부
    /// </summary>
    private bool HasSkill()
    {
        return _hero.Data != null && _hero.Data.Skill != null;
    }

    /// <summary>
    /// 공격 사거리 영역 (기준 칸에서의 칸 차이, 양 끝 포함): 같은 열 ~ 앞쪽(+x) range 칸, 위아래 range 칸
    /// ㄴ 영웅은 뒤쪽을 공격하지 않으므로 뒤쪽 반은 그리지 않는다
    /// </summary>
    private void GetAttackArea(out Vector2Int min, out Vector2Int max)
    {
        int range = Mathf.FloorToInt(_combat.GetPreviewAttackRange());
        min = new Vector2Int(0, -range);
        max = new Vector2Int(range, range);
    }

    /// <summary>
    /// 스킬 사거리 영역: 앞쪽(+x) 1 ~ ForwardRange 칸, 위아래 AreaRadius 칸 (원거리는 정면 사거리 끝 칸 중심)
    /// </summary>
    private void GetSkillArea(out Vector2Int min, out Vector2Int max)
    {
        // 전투 발동과 같은 범위 규칙 (일반 스킬 기준)
        int range = Mathf.FloorToInt(_combat.GetPreviewAttackRange());
        bool aimed = CHeroSkillRule.IsAimedAtTarget(_hero.Data.Skill, range);
        CHeroSkillRule.GetArea(_hero.Data.Skill, false, aimed, out min, out max);

        if (aimed)
        {
            min.x += range;
            max.x += range;
        }
    }
}
