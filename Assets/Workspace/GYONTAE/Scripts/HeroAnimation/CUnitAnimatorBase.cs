using UnityEngine;

/// <summary>
/// 유닛 애니메이션 상태
/// </summary>
public enum EUnitAnimState
{
    /// <summary>
    /// 가만히 서 있는 그림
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
/// 전투 중 이동 / 공격에 맞춰 유닛 그림을 프레임 단위로 바꾸는 공통 흐름.
/// ㄴ 같은 오브젝트의 전투 유닛(CBattleUnitBase)이 알려 주는 이동 / 공격 상태만 읽는다.
/// ㄴ 그림을 어디에 넣는지, 대기 그림이 무엇인지는 자식이 정한다.
/// </summary>
public abstract class CUnitAnimatorBase : MonoBehaviour
{
    // 공격 애니메이션이 공격 간격 중 차지하는 최대 비율 → 다음 공격 전에 끝나도록
    private const float MaxAttackRatio = 0.9f;

    // 현재 애니메이션 상태
    public EUnitAnimState State => _state;

    // 지금 유닛의 데이터 → 바뀌면 애니메이션을 다시 찾는다
    protected abstract ScriptableObject UnitData { get; }

    // 처음에 왼쪽을 보고 있는지
    protected virtual bool StartsFacingLeft => false;

    // 지금 유닛의 애니메이션 데이터 (없으면 null)
    protected CUnitAnimClipsBase Anim => _anim;

    [Header("데이터")]
    [SerializeField] private CUnitAnimDatabase _database;

    [Header("디버그")]
    [SerializeField] private bool _logState = false;

    private CBattleUnitBase _unit;
    private CUnitAnimClipsBase _anim;
    private ScriptableObject _animOwner;

    private EUnitAnimState _state = EUnitAnimState.Idle;
    private float _frameTimer;
    private int _frameIndex;
    private float _attackFps;
    private bool _faceLeft;

    /// <summary>
    /// 전투 컴포넌트를 캐싱한다.
    /// </summary>
    protected virtual void Awake()
    {
        _unit = GetComponent<CBattleUnitBase>();

        if (_unit == null)
        {
            Debug.LogWarning($"[{GetType().Name}] 같은 오브젝트에 전투 유닛(CBattleUnitBase)이 없어 기본 그림만 표시합니다.", this);
        }
    }

    /// <summary>
    /// 공격 알림을 구독하고, 풀에서 다시 꺼내질 때 기본 그림부터 시작한다.
    /// </summary>
    protected virtual void OnEnable()
    {
        _state = EUnitAnimState.Idle;
        _faceLeft = StartsFacingLeft;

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

        if (_state == EUnitAnimState.Attack)
        {
            TickAttack(Time.deltaTime);
            return;
        }

        if (_unit.IsMoving && _anim.HasWalk)
        {
            TickWalk(Time.deltaTime);
            return;
        }

        SetState(EUnitAnimState.Idle);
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

        SetState(EUnitAnimState.Idle);
    }

    /// <summary>
    /// 유닛 데이터가 바뀌었으면(풀 재사용 / 합성) 애니메이션 데이터를 다시 찾는다.
    /// </summary>
    private void RefreshAnimData()
    {
        if (UnitData == _animOwner)
        {
            return;
        }

        _animOwner = UnitData;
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

        _state = EUnitAnimState.Attack;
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
            SetState(EUnitAnimState.Idle);
            ShowIdle();
            return;
        }

        ShowFrame(_anim.AttackFrames[_frameIndex]);
    }

    /// <summary>
    /// 이동 방향을 보고 걷기 프레임을 반복 재생한다.
    /// </summary>
    private void TickWalk(float deltaTime)
    {
        Face(_unit.MoveDirection.x);

        if (_state != EUnitAnimState.Walk)
        {
            SetState(EUnitAnimState.Walk);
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
    /// 상태를 바꾼다. 기본 상태로 돌아가면 자식에게 알린다.
    /// </summary>
    private void SetState(EUnitAnimState next)
    {
        if (_state == next)
        {
            return;
        }

        EUnitAnimState prev = _state;
        _state = next;

        if (_logState)
        {
            Debug.Log($"[{GetType().Name}] {name} {prev} → {_state}", this);
        }

        if (_state == EUnitAnimState.Idle)
        {
            OnReturnedToIdle();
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
    /// 처음에 보던 쪽으로 되돌린다.
    /// </summary>
    protected void ResetFacing()
    {
        _faceLeft = StartsFacingLeft;
    }

    /// <summary>
    /// 프레임 한 장을 지금 바라보는 쪽으로 표시한다.
    /// </summary>
    protected void ShowFrame(Sprite frame)
    {
        if (frame != null)
        {
            Display(frame, _faceLeft);
        }
    }

    /// <summary>
    /// 가만히 서 있는 동안 매 프레임 불린다. 대기 그림을 보여 준다.
    /// </summary>
    protected abstract void ShowIdle();

    /// <summary>
    /// 유닛 그림을 바꾼다. 그림이 원래 보는 쪽에 맞춰 좌우 반전도 여기서 정한다.
    /// </summary>
    protected abstract void Display(Sprite frame, bool faceLeft);

    /// <summary>
    /// 걷기 / 공격이 끝나 기본 상태로 돌아왔을 때 처리
    /// </summary>
    protected virtual void OnReturnedToIdle()
    {
        // Do Nothing
    }
}
