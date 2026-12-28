using UnityEngine;

/// <summary>
/// 전투 유닛(영웅 / 몬스터) 머리 위 체력바. 전투 중이고 살아 있을 때만 보인다.
/// ㄴ 흰색 사각형 스프라이트를 코드로 만들어 쓰므로 프리팹에 그림을 넣지 않아도 된다.
/// </summary>
[RequireComponent(typeof(CBattleUnitBase))]
public class CUnitHpBar : MonoBehaviour
{
    // 체력바 정렬 순서 (모든 유닛 위, 드래그 중인 영웅 / 아이템보다는 아래)
    private const int BarSortingOrder = 900;

    [Header("참조 (비워 두면 자식에서 찾음)")]
    [SerializeField] private SpriteRenderer _bodyRenderer;    // 머리 위치를 잴 유닛 그림

    [Header("모양 (월드 단위)")]
    [SerializeField] private Vector2 _size = new Vector2(0.7f, 0.09f);
    [SerializeField] private float _gap = 0.08f;               // 그림 위쪽과 체력바 사이 간격
    [SerializeField] private float _border = 0.02f;            // 테두리 두께

    [Header("색")]
    [SerializeField] private Color _fillColor = new Color(0.3f, 0.85f, 0.35f, 1f);
    [SerializeField] private Color _backColor = new Color(0.08f, 0.08f, 0.1f, 0.85f);
    [SerializeField] private Color _damageColor = new Color(1f, 0.95f, 0.7f, 1f);   // 깎인 만큼 잠깐 남는 색

    [Header("연출")]
    [SerializeField] private float _damageFollowSpeed = 1.5f;  // 초당 줄어드는 비율 (0 이면 연출 없음)
    [SerializeField] private bool _hideWhenFull = false;       // 체력이 가득이면 숨김

    // 체력바 루트 (월드 단위 배율, 숨기면 자식도 같이 숨는다) → 마나바 등을 아래에 붙일 때 쓴다
    public Transform Root => _root;

    // 체력바 높이 (월드 단위)
    public float Height => _size.y;

    // 체력바 너비 (월드 단위)
    public float Width => _size.x;

    // 체력바 테두리 두께 (월드 단위)
    public float Border => _border;

    // 체력바 정렬 레이어 (유닛 그림과 같음)
    public int SortingLayerId => _back.sortingLayerID;

    // 체력바 정렬 순서 시작값
    public int SortingOrder => BarSortingOrder;

    // 지금 체력바가 보이는지 (전투 중 + 살아 있음)
    public bool IsVisible => _wasVisible;

    // 유닛 위치에서 체력바 윗변까지 높이 (월드 단위) → 머리 위 다른 표시를 이 위로 올릴 때 쓴다
    public float TopHeight => _headHeight + _size.y * 0.5f;

    private CBattleUnitBase _unit;
    private Transform _root;
    private SpriteRenderer _back;
    private SpriteRenderer _damage;
    private SpriteRenderer _fill;

    private float _ratio = 1f;
    private float _damageRatio = 1f;
    private float _headHeight = 1f;
    private bool _wasVisible;

    // 마지막으로 그린 비율 → 바뀌었을 때만 막대를 다시 맞춘다
    private float _shownRatio = -1f;
    private float _shownDamageRatio = -1f;

    /// <summary>
    /// 유닛 / 그림을 찾고 체력바 오브젝트를 만든다.
    /// </summary>
    private void Awake()
    {
        _unit = GetComponent<CBattleUnitBase>();

        if (_bodyRenderer == null)
        {
            _bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        _size.x = Mathf.Max(0.01f, _size.x);
        _size.y = Mathf.Max(0.01f, _size.y);
        _border = Mathf.Clamp(_border, 0f, _size.y * 0.5f);

        CreateBar();
        SetVisible(false);
    }

    /// <summary>
    /// 체력 변경을 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _unit.OnHpChanged += HandleHpChanged;
    }

    /// <summary>
    /// 표시 여부 / 위치 / 줄어드는 연출을 갱신한다. (유닛 이동 / 애니메이션 뒤에 맞추려고 LateUpdate)
    /// </summary>
    private void LateUpdate()
    {
        bool visible = _unit.IsInBattle && !_unit.IsDead && !(_hideWhenFull && _ratio >= 1f);

        if (visible != _wasVisible)
        {
            // 새로 보일 때 머리 높이를 잰다 → 애니메이션으로 그림이 바뀌어도 흔들리지 않게
            if (visible)
            {
                MeasureHeadHeight();
                _damageRatio = _ratio;
            }

            SetVisible(visible);
        }

        if (!visible)
        {
            return;
        }

        TickDamage(Time.deltaTime);
        UpdateTransform();
        UpdateBars();
    }

    /// <summary>
    /// 체력 변경 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _unit.OnHpChanged -= HandleHpChanged;

        // 풀에서 다른 몬스터로 재사용될 수 있다 → 다시 켜지면 머리 높이를 새로 잰다
        _wasVisible = false;
    }

    /// <summary>
    /// 체력 비율을 기억한다. 전투 시작(체력 가득)이면 연출 없이 바로 맞춘다.
    /// </summary>
    private void HandleHpChanged(int hp, int maxHp)
    {
        _ratio = maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f;

        if (_ratio >= 1f || _damageFollowSpeed <= 0f)
        {
            _damageRatio = _ratio;
        }
    }

    /// <summary>
    /// 깎인 부분이 천천히 따라 줄어들게 한다.
    /// </summary>
    private void TickDamage(float deltaTime)
    {
        if (_damageRatio <= _ratio)
        {
            _damageRatio = _ratio;
            return;
        }

        _damageRatio = Mathf.Max(_ratio, _damageRatio - _damageFollowSpeed * deltaTime);
    }

    /// <summary>
    /// 유닛 머리 위에 두고, 유닛 배율을 상쇄해 항상 같은 월드 크기로 보이게 한다.
    /// </summary>
    private void UpdateTransform()
    {
        _root.position = transform.position + Vector3.up * _headHeight;
        _root.rotation = Quaternion.identity;

        Vector3 parentScale = transform.lossyScale;
        _root.localScale = new Vector3
            (
            1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
            1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
            1f
            );
    }

    /// <summary>
    /// 깎인 부분 / 남은 체력 막대 크기를 비율에 맞춘다. (왼쪽 정렬, 비율이 그대로면 건너뜀)
    /// </summary>
    private void UpdateBars()
    {
        if (_ratio == _shownRatio && _damageRatio == _shownDamageRatio)
        {
            return;
        }

        _shownRatio = _ratio;
        _shownDamageRatio = _damageRatio;

        float innerWidth = _size.x - _border * 2f;
        float innerHeight = _size.y - _border * 2f;

        float left = -innerWidth * 0.5f;

        SetBar(_damage, left + innerWidth * _damageRatio * 0.5f, innerWidth * _damageRatio, innerHeight);
        SetBar(_fill, left + innerWidth * _ratio * 0.5f, innerWidth * _ratio, innerHeight);
    }

    /// <summary>
    /// 막대 하나를 가운데 x 와 크기로 배치한다.
    /// </summary>
    private static void SetBar(SpriteRenderer bar, float centerX, float width, float height)
    {
        bar.transform.localPosition = new Vector3(centerX, 0f, 0f);
        bar.transform.localScale = new Vector3(Mathf.Max(0f, width), height, 1f);
    }

    /// <summary>
    /// 유닛 위치에서 그림 위쪽까지 높이 + 간격
    /// </summary>
    private void MeasureHeadHeight()
    {
        if (_bodyRenderer == null || _bodyRenderer.sprite == null)
        {
            _headHeight = 1f;
            return;
        }

        _headHeight = _bodyRenderer.bounds.max.y - transform.position.y + _gap + _size.y * 0.5f;

        // 정렬 레이어는 유닛 그림과 같게
        int layerId = _bodyRenderer.sortingLayerID;
        _back.sortingLayerID = layerId;
        _damage.sortingLayerID = layerId;
        _fill.sortingLayerID = layerId;
    }

    /// <summary>
    /// 배경 / 깎인 부분 / 남은 체력 렌더러를 만든다.
    /// </summary>
    private void CreateBar()
    {
        GameObject root = new GameObject("HpBar");
        _root = root.transform;
        _root.SetParent(transform, false);

        _back = CSquareSprite.CreateRenderer(_root, "Back", _backColor, BarSortingOrder);
        _damage = CSquareSprite.CreateRenderer(_root, "Damage", _damageColor, BarSortingOrder + 1);
        _fill = CSquareSprite.CreateRenderer(_root, "Fill", _fillColor, BarSortingOrder + 2);

        // 배경은 크기가 바뀌지 않는다
        SetBar(_back, 0f, _size.x, _size.y);
    }

    /// <summary>
    /// 체력바 전체를 켜고 끈다.
    /// </summary>
    private void SetVisible(bool visible)
    {
        _wasVisible = visible;
        _root.gameObject.SetActive(visible);
    }
}
