using UnityEngine;

/// <summary>
/// 영웅 애니메이션 상태
/// </summary>
public enum EHeroAnimState
{
    /// <summary>
    /// 가만히 서 있는 그림 (대기석 = 데이터 스프라이트, 배틀 그리드 = 걷기 첫 프레임)
    /// </summary>
    Idle = 0,

    /// <summary>
    /// 칸 이동 중 걷기 반복
    /// </summary>
    Walk,

    /// <summary>
    /// 공격 1회 재생
    /// </summary>
    Attack
}

/// <summary>
/// 전투 중 이동 / 공격에 맞춰 영웅 그림을 프레임 단위로 바꾼다.
/// 같은 오브젝트의 전투 유닛(CBattleUnitBase)이 알려 주는 이동 / 공격 상태만 읽는다. (영웅 전투 클래스에 묶이지 않음)
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroAnimator : MonoBehaviour
{
    // 공격 애니메이션이 공격 간격 중 차지하는 최대 비율 → 다음 공격 전에 끝나도록
    private const float MaxAttackRatio = 0.9f;

    // 현재 애니메이션 상태
    public EHeroAnimState State => _state;

    [Header("데이터")]
    [SerializeField] private CHeroAnimDatabase _database;

    [Header("디버그")]
    [SerializeField] private bool _logState = false;

    private CHero _hero;
    private CBattleUnitBase _unit;
    private CHeroAnimData _anim;
    private CDataSO_Object_Player _animOwner;

    private EHeroAnimState _state = EHeroAnimState.Idle;
    private float _frameTimer;
    private int _frameIndex;
    private float _attackFps;
    private bool _faceLeft;

    // 지금 배틀 그리드용 대기 그림을 보여 주는 중인지
    private bool _isFieldIdle;

    /// <summary>
    /// 영웅 본체 / 전투 컴포넌트를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _unit = GetComponent<CBattleUnitBase>();

        if (_unit == null)
        {
            Debug.LogWarning("[CHeroAnimator] 같은 오브젝트에 전투 유닛(CBattleUnitBase)이 없어 기본 그림만 표시합니다.", this);
        }
    }

    /// <summary>
    /// 공격 알림을 구독하고, 풀에서 다시 꺼내질 때 기본 그림부터 시작한다.
    /// </summary>
    private void OnEnable()
    {
        _state = EHeroAnimState.Idle;
        _faceLeft = false;
        _isFieldIdle = false;

        if (_unit != null)
        {
            _unit.OnAttacked += HandleAttacked;
        }
    }

    /// <summary>
    /// 전투 유닛 상태(이동 / 공격)를 보고 프레임을 넘긴다.
    /// </summary>
    private void Update()
    {
        RefreshAnimData();

        if (_anim == null || _unit == null)
        {
            return;
        }

        if (_state == EHeroAnimState.Attack)
        {
            TickAttack(Time.deltaTime);
            return;
        }

        if (_unit.IsMoving && _anim.HasWalk)
        {
            TickWalk(Time.deltaTime);
            return;
        }

        SetState(EHeroAnimState.Idle);
        ShowIdle();
    }

    /// <summary>
    /// 꺼질 때 공격 알림 구독을 풀고 기본 그림으로 돌린다.
    /// </summary>
    private void OnDisable()
    {
        if (_unit != null)
        {
            _unit.OnAttacked -= HandleAttacked;
        }

        SetState(EHeroAnimState.Idle);
    }

    /// <summary>
    /// 영웅 데이터가 바뀌었으면(풀 재사용 / 합성) 애니메이션 데이터를 다시 찾는다.
    /// </summary>
    private void RefreshAnimData()
    {
        if (_hero.Data == _animOwner)
        {
            return;
        }

        _animOwner = _hero.Data;
        _anim = _database != null ? _database.Find(_animOwner) : null;
    }

    /// <summary>
    /// 공격할 때 대상 쪽을 보고 공격 프레임을 처음부터 재생한다.
    /// </summary>
    private void HandleAttacked(CBattleUnitBase target)
    {
        if (_anim == null || !_anim.HasAttack)
        {
            return;
        }

        if (target != null)
        {
            Face(target.Position.x - transform.position.x);
        }

        // 다음 기본 공격 전에 끝나도록 필요하면 재생 속도를 올린다
        float maxDuration = _unit.AttackCooldown * MaxAttackRatio;
        float minFps = maxDuration > 0f ? _anim.AttackFrames.Length / maxDuration : _anim.AttackFps;
        _attackFps = Mathf.Max(_anim.AttackFps, minFps);

        _state = EHeroAnimState.Attack;
        _frameIndex = 0;
        _frameTimer = 0f;
        ShowFrame(_anim.AttackFrames[0]);
    }

    /// <summary>
    /// 공격 프레임을 한 번 재생하고, 끝나면 기본 상태로 돌아간다.
    /// </summary>
    private void TickAttack(float deltaTime)
    {
        _frameTimer += deltaTime * _attackFps;

        if (_frameTimer < 1f)
        {
            return;
        }

        _frameIndex += Mathf.FloorToInt(_frameTimer);
        _frameTimer %= 1f;

        if (_frameIndex >= _anim.AttackFrames.Length)
        {
            SetState(EHeroAnimState.Idle);
            ShowIdle();
            return;
        }

        ShowFrame(_anim.AttackFrames[_frameIndex]);
    }

    /// <summary>
    /// 배틀 그리드에 올라가 있으면 걷기 첫 프레임을, 대기석이면 데이터 그림을 보여 준다.
    /// ㄴ 합성 등으로 그림이 데이터 그림으로 되돌아갈 수 있어서 그리드 위에서는 매번 다시 넣는다.
    /// </summary>
    private void ShowIdle()
    {
        if (_anim.HasWalk && _hero.Board != null && _hero.Board.IsOnField(_hero))
        {
            _isFieldIdle = true;
            ShowFrame(_anim.WalkFrames[0]);
            return;
        }

        if (!_isFieldIdle)
        {
            return;
        }

        _isFieldIdle = false;
        _hero.ResetDisplaySprite();
    }

    /// <summary>
    /// 이동 방향을 보고 걷기 프레임을 반복 재생한다.
    /// </summary>
    private void TickWalk(float deltaTime)
    {
        Face(_unit.MoveDirection.x);

        if (_state != EHeroAnimState.Walk)
        {
            SetState(EHeroAnimState.Walk);
            _frameIndex = 0;
            _frameTimer = 0f;
            ShowFrame(_anim.WalkFrames[0]);
            return;
        }

        _frameTimer += deltaTime * _anim.WalkFps;

        if (_frameTimer < 1f)
        {
            return;
        }

        _frameIndex = (_frameIndex + Mathf.FloorToInt(_frameTimer)) % _anim.WalkFrames.Length;
        _frameTimer %= 1f;
        ShowFrame(_anim.WalkFrames[_frameIndex]);
    }

    /// <summary>
    /// 상태를 바꾼다. 기본 상태로 돌아갈 때는 데이터 그림으로 되돌린다.
    /// </summary>
    private void SetState(EHeroAnimState next)
    {
        if (_state == next)
        {
            return;
        }

        EHeroAnimState prev = _state;
        _state = next;

        if (_logState)
        {
            Debug.Log($"[CHeroAnimator] {name} {prev} → {_state}", this);
        }

        if (_state == EHeroAnimState.Idle && _hero != null)
        {
            _faceLeft = false;
            _hero.ResetDisplaySprite();
        }
    }

    /// <summary>
    /// 가로 방향 값으로 바라보는 쪽을 정한다. (0 이면 그대로)
    /// </summary>
    private void Face(float directionX)
    {
        if (Mathf.Approximately(directionX, 0f))
        {
            return;
        }

        _faceLeft = directionX < 0f;
    }

    /// <summary>
    /// 프레임 한 장을 영웅에게 표시한다.
    /// </summary>
    private void ShowFrame(Sprite frame)
    {
        if (frame == null)
        {
            return;
        }

        _hero.SetDisplaySprite(frame, _faceLeft);
    }
}
