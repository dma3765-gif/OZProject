using UnityEngine;

/// <summary>
/// 몬스터 본체. 능력치는 Enemy SO + 레벨로 계산하고, 이동 / 공격은 CBattleUnitBase 가 처리한다.
/// </summary>
public class CMonster : CBattleUnitBase
{
    // 몬스터 데이터 (팀 공용 Enemy SO)
    public CDataSO_Object_Enemy Data => _data;

    // 레벨
    public int Level => _level;

    // 레벨이 적용된 현재 스탯
    public override SStatData Stat => _stat;

    // 몬스터 아이디 (투사체 모양 고르기)
    public override string UnitId => _data != null ? _data.Id : null;

    // 몬스터 그림이 차지하는 월드 범위
    public override Bounds BodyBounds => _renderer != null && _renderer.sprite != null ? _renderer.bounds : base.BodyBounds;

    // 발 월드 위치 (그림 피벗이 발이다)
    public override Vector3 FootPosition => _renderer != null ? _renderer.transform.position : base.FootPosition;

    [Header("참조")]
    [SerializeField] private SpriteRenderer _renderer;    // 자식(Visual)에 있어야 발 위치를 옮길 수 있다

    [Header("배치")]
    [SerializeField] private float _footOffset = -0.375f;   // 칸 중앙 기준 발 위치 (음수 = 중앙보다 아래, 몬스터 로컬 단위) → 스프라이트 피벗이 여기에 놓인다

    private CDataSO_Object_Enemy _data;
    private int _level;
    private SStatData _stat;
    private Sprite _defaultSprite;
    private CGroundShadow _shadow;    // 발밑 그림자 (없어도 동작)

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

        _shadow = GetComponent<CGroundShadow>();
    }

    /// <summary>
    /// 생성 직후 데이터 / 레벨 / 스프라이트를 넣고 전투 그리드에 올린다. (풀 재사용 대비)
    /// ㄴ statRatio : 레벨 스탯에 곱할 비율 보너스 (악마의 제안 체력 / 공격력 증가, 0.2 = 20%)
    /// </summary>
    public void Init(CDataSO_Object_Enemy data, int level, CBattleField field, Vector2Int cell, SStatData statRatio)
    {
        _data = data;
        _level = Mathf.Max(1, level);
        _stat = CLevelStat.ApplyRatio(CLevelStat.Apply(data.StatData, data.Multiply, _level), statRatio);

        ResetDisplaySprite();
        PlaceAtFoot();
        BeginBattle(field, cell);
    }

    /// <summary>
    /// 애니메이션 프레임처럼 다른 그림을 표시한다. 발 위치는 각 프레임의 스프라이트 피벗을 그대로 따른다.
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
    /// 데이터 기본 그림(반전 없음)으로 되돌린다. 데이터에 그림이 없으면 프리팹 그림을 쓴다.
    /// </summary>
    public void ResetDisplaySprite()
    {
        SetDisplaySprite(_data != null && _data.Sprite != null ? _data.Sprite : _defaultSprite, false);
    }

    /// <summary>
    /// 그림(자식 Visual)과 그림자를 발 위치에 놓는다. 스프라이트 피벗이 발이므로 그림마다 따로 맞추지 않는다.
    /// </summary>
    private void PlaceAtFoot()
    {
        // 렌더러가 몬스터 자신에 붙어 있으면 그림만 옮길 수 없다 → 칸 중앙에 그대로 둔다
        bool canMove = _renderer != null && _renderer.transform != transform;
        float footY = canMove ? _footOffset : 0f;

        if (canMove)
        {
            _renderer.transform.localPosition = new Vector3(0f, footY, 0f);
        }

        if (_shadow != null)
        {
            _shadow.Show(footY, 1f);
        }
    }
}