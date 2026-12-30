using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영웅 / 몬스터 공통 전투 유닛. 칸 단위로 이동하고, 사거리(칸) 안이면 공격한다.
/// 종류별로 다른 건 능력치 계산뿐이라 Stat 만 abstract 로 받고, 전투 수치는 Stat 에서 공통으로 만든다.
/// </summary>
public abstract class CBattleUnitBase : MonoBehaviour
{
    // 사망 여부
    public bool IsDead => _hp <= 0;

    // 전투 그리드에 올라가 있는지 (전투 중)
    public bool IsInBattle => _field != null;

    // 스킬 대상이 될 수 있는지 (살아서 전투 중)
    public bool CanBeTargeted => !IsDead && IsInBattle;

    // 올라가 있는 전투 그리드 (전투 중이 아니면 null)
    public CBattleField Field => _field;

    // 현재 월드 위치
    public Vector3 Position => transform.position;

    // 현재 체력
    public int Hp => _hp;

    // 현재 칸 (이동 중이면 도착할 칸)
    public Vector2Int Cell => _cell;

    // 칸 사이를 이동 중인지 (걷기 애니메이션 등)
    public bool IsMoving => _isMoving;

    // 기절 중인지 (이동 / 공격 / 스킬 정지)
    public bool IsStunned => _status.IsStunned;

    // 남은 보호막 (피해를 체력보다 먼저 받는다)
    public int Shield => _status.Shield;

    // 이동 중인 방향 (출발 → 도착, 이동 중이 아니면 마지막 이동 방향)
    public Vector3 MoveDirection => _moveTo - _moveFrom;

    // 레벨 등이 적용된 현재 스탯 (영웅 / 몬스터가 각자 계산)
    public abstract SStatData Stat { get; }

    // 최대 체력
    public int MaxHp => Mathf.Max(1, Mathf.RoundToInt(Stat.Hp));

    // 1회 공격력
    public int Attack => Mathf.RoundToInt(Stat.Attack);

    // 공격 간격 (초) = 1 / 공격 속도
    private float AttackInterval => CLevelStat.ToAttackInterval(Stat.AttackSpeed);

    // 다음 기본 공격까지 남은 시간 (초) → 공격 / 스킬 애니메이션이 쓸 수 있는 시간
    public float AttackCooldown => Mathf.Max(0f, _attackTimer);

    // 공격 사거리 (칸 수, 최소 1)
    public float AttackRange => Mathf.Max(1, Stat.AttackRange);

    // 이동 속도 (초당 칸 수)
    public float MoveSpeed => Stat.MoveSpeed;

    // 유닛 아이디 (데이터 _id, 투사체 모양 고르기 등). 없으면 null
    public virtual string UnitId => null;

    // 몸 그림이 차지하는 월드 범위 (클릭 판정 / 정보창 위치). 기본은 발 위치에서 조금 위의 한 칸 크기
    public virtual Bounds BodyBounds => new Bounds(transform.position + Vector3.up * 0.5f, Vector3.one);

    // 몸 가운데 월드 위치 (투사체 출발 / 도착점)
    public Vector3 BodyCenter => BodyBounds.center;

    // 발 월드 위치 (바닥에 까는 이펙트 자리). 기본은 칸 가운데
    public virtual Vector3 FootPosition => transform.position;

    // 앞쪽 방향 (x 부호, 영웅 +1). 0 이면 방향 구분 없이 사방을 공격 (몬스터)
    protected virtual int ForwardX => 0;

    // 사망했을 때
    public event Action<CBattleUnitBase> OnDied;

    // 체력이 바뀌었을 때 (현재, 최대)
    public event Action<int, int> OnHpChanged;

    // 체력이 깎였을 때 (보호막을 뺀 실제 피해량) → 피격음 / 연출
    public event Action<int> OnDamaged;

    // 기본 공격 / 스킬로 공격했을 때 (공격 대상) → 공격 애니메이션 등
    public event Action<CBattleUnitBase> OnAttacked;

    // 기본 공격을 했을 때만 → 기본 타격음 (스킬 소리는 따로 낸다)
    public event Action OnBasicAttacked;

    // 전투에 투입된 횟수 → 풀에서 재사용된 유닛을 구분하는 용도 (SBattleUnitRef)
    public int BattleCount => _battleCount;

    private CBattleField _field;
    private int _battleCount;
    private Vector2Int _cell;
    private int _hp;
    private float _attackTimer;

    // 원거리 기본 공격용 투사체 발사기 (없으면 바로 피해)
    private CUnitProjectile _projectileLauncher;
    private bool _projectileChecked;

    // 기절 / 보호막
    private readonly CUnitStatusEffects _status = new CUnitStatusEffects();

    private bool _isMoving;
    private Vector3 _moveFrom;
    private Vector3 _moveTo;
    private float _moveProgress;

    // 길 찾기 목적지(적 칸) 목록 → 매 프레임 새로 만들지 않게
    private readonly List<Vector2Int> _goalCells = new List<Vector2Int>();

    // 갈 수 있는 길이 없었을 때의 배치 번호 (-1 = 없음) → 배치가 바뀔 때까지 다시 찾지 않는다
    private int _blockedVersion = -1;

    /// <summary>
    /// 전투 그리드에 올리고 체력 / 쿨타임 / 이동 상태를 초기화한다. (풀 재사용 대비)
    /// </summary>
    protected void BeginBattle(CBattleField field, Vector2Int cell)
    {
        _field = field;
        _battleCount++;
        _cell = cell;
        _hp = MaxHp;
        _attackTimer = 0f;
        _isMoving = false;
        _blockedVersion = -1;
        _status.Clear();

        _field.SetUnit(_cell, this);
        transform.position = _field.CellToWorld(_cell);

        OnHpChanged?.Invoke(_hp, MaxHp);
    }

    /// <summary>
    /// 전투 그리드에서 내린다.
    /// </summary>
    public void EndBattle()
    {
        if (_field != null)
        {
            _field.ClearCell(_cell, this);
        }

        _field = null;
        _isMoving = false;
    }

    /// <summary>
    /// 이동 중이면 이동을 마저 하고, 아니면 가장 가까운 적을 공격하거나 한 칸 다가간다.
    /// </summary>
    public void TickCombat<T>(float deltaTime, IReadOnlyList<T> enemies) where T : CBattleUnitBase
    {
        if (IsDead || _field == null)
        {
            return;
        }

        _status.Tick(deltaTime);

        if (_isMoving)
        {
            TickMove(deltaTime);
            return;
        }

        // 기절 중에는 공격 쿨타임도 멈춘다
        if (IsStunned)
        {
            return;
        }

        _attackTimer -= deltaTime;

        // 스킬을 쓸 수 있는데 지금 칸에서 안 닿으면, 닿는 칸으로 먼저 옮긴다
        if (MoveSpeed > 0f && TryFindSkillStep(enemies, out Vector2Int skillStep))
        {
            StepTo(skillStep);
            return;
        }

        T target = FindNearest(enemies);

        if (target == null)
        {
            return;
        }

        if (IsInRange(target))
        {
            TryAttack(target);
            return;
        }

        TryStepToward(target, enemies);
    }

    /// <summary>
    /// 피해를 받고, 체력이 0 이 되면 칸을 비우고 사망을 알린다.
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
        {
            return;
        }

        // 보호막이 먼저 막는다
        damage = _status.AbsorbDamage(damage);

        if (damage <= 0)
        {
            return;
        }

        _hp = Mathf.Max(0, _hp - damage);
        OnDamaged?.Invoke(damage);
        OnHpChanged?.Invoke(_hp, MaxHp);

        if (!IsDead)
        {
            return;
        }

        EndBattle();
        OnDied?.Invoke(this);
    }

    /// <summary>
    /// 체력을 회복한다. (최대 체력까지)
    /// </summary>
    public void Heal(int amount)
    {
        if (IsDead || amount <= 0 || _hp >= MaxHp)
        {
            return;
        }

        _hp = Mathf.Min(MaxHp, _hp + amount);
        OnHpChanged?.Invoke(_hp, MaxHp);
    }

    /// <summary>
    /// 보호막을 준다. (겹쳐 쌓이지 않고 큰 값 / 새 시간)
    /// </summary>
    public void AddShield(int amount, float seconds)
    {
        if (IsDead)
        {
            return;
        }

        _status.AddShield(amount, seconds);
    }

    /// <summary>
    /// 기절시킨다. 이미 기절 중이면 남은 시간이 긴 쪽을 쓴다.
    /// </summary>
    public void ApplyStun(float seconds)
    {
        if (IsDead)
        {
            return;
        }

        _status.ApplyStun(seconds);
    }

    /// <summary>
    /// 공격 / 스킬을 썼다고 알린다. (애니메이션 방향 등)
    /// </summary>
    protected void NotifyAttacked(CBattleUnitBase target)
    {
        OnAttacked?.Invoke(target);
    }

    /// <summary>
    /// 다음 기본 공격을 최소 seconds 초 뒤로 미룬다. 이미 더 많이 남았으면 그대로 (스킬 동작이 안 덮이게)
    /// </summary>
    protected void HoldAttack(float seconds)
    {
        _attackTimer = Mathf.Max(_attackTimer, seconds);
    }

    /// <summary>
    /// 칸 거리 기준으로 가장 가까운 살아 있는 적을 찾는다. 앞쪽(같은 줄 포함)에 적이 있으면 뒤쪽 적은 고르지 않는다.
    /// ㄴ 앞쪽 적이 하나도 없을 때만 뒤쪽 적을 고른다 → 뒤로 빠진 적 때문에 전투가 멈추지 않게
    /// </summary>
    private T FindNearest<T>(IReadOnlyList<T> enemies) where T : CBattleUnitBase
    {
        T nearest = null;
        int bestSqr = int.MaxValue;
        T nearestFront = null;
        int bestFrontSqr = int.MaxValue;

        for (int i = 0; i < enemies.Count; i++)
        {
            T enemy = enemies[i];

            if (enemy == null || enemy.IsDead)
            {
                continue;
            }

            int sqr = (enemy.Cell - _cell).sqrMagnitude;

            if (!IsBehind(enemy) && sqr < bestFrontSqr)
            {
                bestFrontSqr = sqr;
                nearestFront = enemy;
            }

            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = enemy;
            }
        }

        return nearestFront != null ? nearestFront : nearest;
    }

    /// <summary>
    /// 대상이 내 뒤쪽 칸에 있는지 (앞쪽 방향이 없으면 항상 false)
    /// </summary>
    private bool IsBehind(CBattleUnitBase target)
    {
        return ForwardX != 0 && (target.Cell.x - _cell.x) * ForwardX < 0;
    }

    /// <summary>
    /// 사거리 판정. 대각선도 1칸으로 친다. (가로/세로 차이 중 큰 값)
    /// ㄴ 영웅은 앞쪽 적을 먼저 고르므로 실제 사거리는 앞쪽 반 사각형 (뒤쪽은 앞쪽 적이 없을 때만)
    /// </summary>
    private bool IsInRange(CBattleUnitBase target)
    {
        Vector2Int diff = target.Cell - _cell;
        int distance = Mathf.Max(Mathf.Abs(diff.x), Mathf.Abs(diff.y));

        return distance <= AttackRange;
    }

    /// <summary>
    /// 쿨타임이 찼으면 공격한다.
    /// </summary>
    private void TryAttack(CBattleUnitBase target)
    {
        if (_attackTimer > 0f)
        {
            return;
        }

        _attackTimer = AttackInterval;

        // 대상이 죽기 전에 알린다 → 대상 위치로 방향을 잡을 수 있게
        OnAttacked?.Invoke(target);
        OnBasicAttacked?.Invoke();

        // 원거리(사거리 2칸 이상)는 투사체가 닿을 때 피해, 근거리는 바로 피해
        CUnitProjectile launcher = GetProjectileLauncher();

        if (launcher != null && AttackRange > 1f)
        {
            launcher.Launch(target, Attack);
        }
        else
        {
            target.TakeDamage(Attack);
        }

        OnBasicAttack(target);
    }

    /// <summary>
    /// 투사체 발사기 (처음 한 번만 찾는다). 프리팹에 없으면 null → 원거리도 바로 피해
    /// </summary>
    private CUnitProjectile GetProjectileLauncher()
    {
        if (!_projectileChecked)
        {
            _projectileLauncher = GetComponent<CUnitProjectile>();
            _projectileChecked = true;
        }

        return _projectileLauncher;
    }

    /// <summary>
    /// 기본 공격을 한 직후 (영웅: 마나 획득)
    /// </summary>
    protected virtual void OnBasicAttack(CBattleUnitBase target)
    {
        // Do Nothing
    }

    /// <summary>
    /// 스킬을 쓰기 위해 지금 옮겨야 할 다음 칸. 옮길 필요가 없거나 갈 수 없으면 false (영웅만 재정의)
    /// </summary>
    protected virtual bool TryFindSkillStep(IReadOnlyList<CBattleUnitBase> enemies, out Vector2Int step)
    {
        step = _cell;
        return false;
    }

    /// <summary>
    /// 목표를 사거리에 넣을 수 있는 칸까지 빈 칸으로 이어진 가장 짧은 길을 찾아 한 칸 움직인다.
    /// ㄴ 앞을 아군이 막고 있으면 옆으로 돌아간다. (예전: 거리가 줄어드는 칸만 골라서 막히면 그 자리에서 대기)
    /// ㄴ 목표까지 가는 길이 아예 없으면(둘러싸임) 갈 수 있는 다른 적에게 간다. 그것도 없으면 대기
    /// </summary>
    private void TryStepToward<T>(T target, IReadOnlyList<T> enemies) where T : CBattleUnitBase
    {
        if (MoveSpeed <= 0f || _blockedVersion == _field.LayoutVersion)
        {
            return;
        }

        int range = Mathf.Max(1, Mathf.FloorToInt(AttackRange));

        _goalCells.Clear();
        _goalCells.Add(target.Cell);

        if (_field.PathFinder.TryFindFirstStep(_cell, _goalCells, range, out Vector2Int step))
        {
            StepTo(step);
            return;
        }

        // 목표가 막혀 있다 → 다른 적 중 닿을 수 있는 가장 가까운 적에게
        _goalCells.Clear();

        for (int i = 0; i < enemies.Count; i++)
        {
            T enemy = enemies[i];

            if (enemy == null || enemy.IsDead || enemy == target)
            {
                continue;
            }

            _goalCells.Add(enemy.Cell);
        }

        if (_field.PathFinder.TryFindFirstStep(_cell, _goalCells, range, out step))
        {
            StepTo(step);
            return;
        }

        _blockedVersion = _field.LayoutVersion;
    }

    /// <summary>
    /// 옆 칸으로 한 칸 이동을 시작한다.
    /// </summary>
    private void StepTo(Vector2Int next)
    {
        // 도착할 칸을 먼저 차지해 둔다 → 두 유닛이 같은 칸으로 들어가지 않게
        _field.ClearCell(_cell, this);
        _field.SetUnit(next, this);

        _moveFrom = transform.position;
        _moveTo = _field.CellToWorld(next);
        _cell = next;
        _moveProgress = 0f;
        _isMoving = true;
    }

    /// <summary>
    /// 다음 칸까지 부드럽게 이동한다. (한 칸에 1 / MoveSpeed 초)
    /// </summary>
    private void TickMove(float deltaTime)
    {
        _moveProgress += deltaTime * MoveSpeed;
        transform.position = Vector3.Lerp(_moveFrom, _moveTo, Mathf.Clamp01(_moveProgress));

        if (_moveProgress >= 1f)
        {
            _isMoving = false;
        }
    }
}
