using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 필드 + 대기석 그리드를 묶어 영웅 드래그 판정(Evaluate)과 실행(Execute)을 처리한다.
/// 아이템은 CItemBoard 가 맡고, 보드는 칸 찾기 / 하이라이트 / 드래그 잠금 / 영웅 이벤트만 공유한다.
/// 싱글톤이 아니므로 프리팹으로 어느 씬에나 배치할 수 있다.
/// </summary>
public class CHeroBoard : MonoBehaviour
{
    // 전투 중 여부 (전투 중엔 필드 잠금)
    public bool IsBattle => _isBattle;

    // 현재 필드 배치 수
    public int FieldCount => _fieldGrid != null ? _fieldGrid.HeroCount : 0;

    // 필드 최대 배치 수
    public int MaxFieldCount => _maxFieldCount;

    // 드래그 중인 영웅 (없으면 null)
    public CHero DraggingHero => _draggingHero;

    // 대기석 그리드 (아이템 보드 등 다른 시스템이 빈 칸을 찾을 때 사용)
    public CHeroGrid BenchGrid => _benchGrid;

    // 풀 사용 여부 (같은 보드에 붙은 시스템이 같은 규칙으로 생성 / 반환하도록)
    public bool UsePool => _usePool;

    // 영웅 / 아이템 중 무언가를 드래그 중인지
    public bool IsDragLocked => _dragLockOwner != null;

    // 소환으로 대기석에 영웅이 배치됨
    public event Action<CHero> OnHeroPlaced;

    // 드래그 시작
    public event Action<CHero> OnDragStarted;

    // 드래그 종료 (합성된 경우 영웅은 이미 파괴 / 풀 반납 처리됨)
    public event Action<CHero, EDropResult> OnDragEnded;

    // 이동 (영웅, 이전 칸, 새 칸)
    public event Action<CHero, SCellRef, SCellRef> OnHeroMoved;

    // 교체 (드래그한 영웅, 밀려난 영웅)
    public event Action<CHero, CHero> OnHeroSwapped;

    // 합성 (새로 생성된 영웅)
    public event Action<CHero> OnHeroMerged;

    // 필드 최대 배치 수 변경 (진영 확장)
    public event Action<int> OnMaxFieldCountChanged;

    // 최대 레벨 (이 레벨끼리는 합성 불가)
    public int MaxLevel => _maxLevel;

    // 전투 상태가 바뀜 (전투 중 여부)
    public event Action<bool> OnBattleChanged;

    // 합성 직전 (드래그한 영웅, 대상 영웅) → 두 영웅이 사라지기 전에 붙어 있는 것을 챙길 기회
    public event Action<CHero, CHero> OnHeroMerging;

    // 영웅 제거 직전 (사망, 판매 등) → 영웅이 사라지기 전에 붙어 있는 것을 챙길 기회
    public event Action<CHero> OnHeroRemoving;

    [Header("참조")]
    [SerializeField] private Camera _camera;
    [SerializeField] private CHeroGrid _fieldGrid;
    [SerializeField] private CHeroGrid _benchGrid;
    [SerializeField] private CDropHighlight _highlight;

    [Header("배치 규칙")]
    [SerializeField] private int _maxFieldCount = 4;

    [Header("합성")]
    [SerializeField] private int _maxLevel = 3;

    [Header("기본 프리팹 (데이터에 CHero 프리팹이 없을 때)")]
    [SerializeField] private CHero _defaultHeroPrefab;

    [Header("공용 기능 (Common)")]
    // CObjectPoolManager 가 씬에 있으면 영웅 생성 / 제거에 풀을 쓴다 (없으면 Instantiate / Destroy)
    [SerializeField] private bool _usePool = true;

    // AudioManager 효과음 ID (비워 두면 재생하지 않음)
    [SerializeField] private string _moveSfxId = "";
    [SerializeField] private string _swapSfxId = "";
    [SerializeField] private string _mergeSfxId = "";

    [Header("디버그")]
    [SerializeField] private bool _logDrop = true;

    private CHero _draggingHero;
    private bool _isBattle;

    // 지금 드래그 중인 대상 (영웅 / 아이템) → 한 번에 하나만 드래그
    private object _dragLockOwner;

    // 영웅 합성을 막을 수 있는 추가 규칙 (아이템 보드 등이 등록)
    private readonly List<IHeroMergeRule> _mergeRules = new List<IHeroMergeRule>();

    /// <summary>
    /// 카메라를 찾고 씬 준비 상태를 확인한다.
    /// </summary>
    private void Start()
    {
        if (_camera == null)
        {
            _camera = Camera.main;
        }

        CheckSceneSetup();
        HideHighlight();
    }

    /// <summary>
    /// 대기석 빈 칸에 영웅을 생성한다. 꽉 차면 false
    /// </summary>
    public bool TryPlaceToBench(CDataSO_Object_Player data, int level = 1)
    {
        if (data == null || GetHeroPrefab(data) == null || _benchGrid == null)
        {
            return false;
        }

        if (!_benchGrid.TryFindEmptyCell(out Vector2Int cell))
        {
            return false;
        }

        CHero hero = CreateHero(data, level, _benchGrid, cell);
        OnHeroPlaced?.Invoke(hero);
        return true;
    }

    /// <summary>
    /// 영웅을 보드에서 제거하고 파괴한다. (사망, 판매 등)
    /// </summary>
    public void RemoveHero(CHero hero)
    {
        if (hero == null)
        {
            return;
        }

        if (hero == _draggingHero)
        {
            _draggingHero = null;
            ReleaseDragLock(hero);
            HideHighlight();
        }

        SCellRef cell = hero.CurrentCell;

        if (cell.IsValid && cell.Grid.GetHero(cell.Cell) == hero)
        {
            cell.Grid.ClearCell(cell.Cell);
        }

        // 영웅이 사라지기 전에 알린다 (장착 아이템 회수 등)
        OnHeroRemoving?.Invoke(hero);
        CPoolSpawner.Despawn(hero.gameObject);
    }

    /// <summary>
    /// 전투 상태를 바꾼다. 전투 시작 시 필드 영웅 드래그는 강제로 취소하고, 다른 시스템에도 알린다.
    /// </summary>
    public void SetBattle(bool isBattle)
    {
        _isBattle = isBattle;

        if (_isBattle && _draggingHero != null && IsOnField(_draggingHero))
        {
            CancelDrag(_draggingHero);
        }

        OnBattleChanged?.Invoke(_isBattle);
    }

    /// <summary>
    /// 드래그 잠금을 잡는다. 다른 드래그가 진행 중이면 false (영웅 / 아이템 동시 드래그 방지)
    /// </summary>
    public bool TryAcquireDragLock(object owner)
    {
        if (owner == null || _dragLockOwner != null)
        {
            return false;
        }

        _dragLockOwner = owner;
        return true;
    }

    /// <summary>
    /// 잡고 있던 드래그 잠금을 푼다. 다른 대상이 잡은 잠금은 건드리지 않는다.
    /// </summary>
    public void ReleaseDragLock(object owner)
    {
        if (_dragLockOwner == owner)
        {
            _dragLockOwner = null;
        }
    }

    /// <summary>
    /// 영웅 합성 규칙을 추가한다. (아이템이 넘칠 때 합성 막기 등)
    /// </summary>
    public void RegisterMergeRule(IHeroMergeRule rule)
    {
        if (rule != null && !_mergeRules.Contains(rule))
        {
            _mergeRules.Add(rule);
        }
    }

    /// <summary>
    /// 영웅 합성 규칙을 뺀다.
    /// </summary>
    public void UnregisterMergeRule(IHeroMergeRule rule)
    {
        _mergeRules.Remove(rule);
    }

    /// <summary>
    /// 드래그를 시작할 수 있으면 시작한다.
    /// </summary>
    public bool TryBeginDrag(CHero hero)
    {
        if (hero == null || _camera == null)
        {
            return false;
        }

        if (!hero.CurrentCell.IsValid)
        {
            return false;
        }

        // 전투 중에는 필드 영웅을 들 수 없다
        if (_isBattle && IsOnField(hero))
        {
            return false;
        }

        if (!TryAcquireDragLock(hero))
        {
            return false;
        }

        _draggingHero = hero;
        hero.SetDragging(true);
        OnDragStarted?.Invoke(hero);
        return true;
    }

    /// <summary>
    /// 드래그 중 영웅이 포인터를 따라가게 하고, 놓을 칸의 결과를 미리 보여 준다.
    /// </summary>
    public void UpdateDrag(CHero hero, Vector2 screenPosition)
    {
        if (hero == null || hero != _draggingHero)
        {
            return;
        }
        
        Vector3 world = GetPointerWorld(screenPosition);

        // z는 유지 (2D 정렬은 sortingOrder로 처리)
        hero.transform.position = new Vector3(world.x, world.y, hero.transform.position.z);

        SCellRef target = FindCell(world);
        ShowHighlight(target, Evaluate(hero, target));
    }

    /// <summary>
    /// 포인터를 놓은 칸 기준으로 판정 후 실행한다.
    /// </summary>
    public void EndDrag(CHero hero, Vector2 screenPosition)
    {
        if (hero == null || hero != _draggingHero)
        {
            return;
        }

        SCellRef target = FindCell(GetPointerWorld(screenPosition));
        FinishDrag(hero, target, Evaluate(hero, target));
    }

    /// <summary>
    /// 드래그를 취소하고 원래 칸으로 되돌린다.
    /// </summary>
    public void CancelDrag(CHero hero)
    {
        if (hero == null || hero != _draggingHero)
        {
            return;
        }

        FinishDrag(hero, default, EDropResult.Return);
    }

    /// <summary>
    /// 영웅을 대상 칸에 놓았을 때의 결과를 판정한다. (미리보기와 실제 실행이 같은 판정을 쓴다)
    /// </summary>
    public EDropResult Evaluate(CHero hero, SCellRef target)
    {
        if (hero == null || !target.IsValid)
        {
            return EDropResult.Return;
        }

        SCellRef from = hero.CurrentCell;

        if (target.IsSame(from))
        {
            return EDropResult.Return;
        }

        bool isToField = target.Grid.GridType == EGridType.Field;

        // 전투 중엔 필드에 놓을 수 없다
        if (_isBattle && isToField)
        {
            return EDropResult.Return;
        }

        CHero other = target.Grid.GetHero(target.Cell);
        CItem otherItem = target.Grid.GetItem(target.Cell);

        if (other == null && otherItem == null)
        {
            // 대기석 → 필드 이동만 필드 수가 늘어난다 → 제한 확인
            bool isFromField = from.Grid.GridType == EGridType.Field;

            if (isToField && !isFromField && FieldCount >= _maxFieldCount)
            {
                return EDropResult.Return;
            }

            return EDropResult.Move;
        }

        // 아이템이 놓인 칸 (항상 대기석) → 대기석끼리만 자리 교체 (아이템은 필드에 놓을 수 없다)
        if (other == null)
        {
            return from.Grid.GridType == EGridType.Bench ? EDropResult.Swap : EDropResult.Return;
        }

        // 같은 영웅 + 같은 레벨 + 최대 레벨 미만 → 합성 (추가 규칙이 막으면 되돌림)
        if (other.Data == hero.Data && other.Level == hero.Level && hero.Level < _maxLevel)
        {
            return PassesMergeRules(hero, other) ? EDropResult.Merge : EDropResult.Return;
        }

        // 다른 영웅 / 다른 레벨 / 최대 레벨 → 교체 (필드 수는 그대로)
        return EDropResult.Swap;
    }

    /// <summary>
    /// 드래그 상태를 정리하고 결과를 실행한다.
    /// </summary>
    private void FinishDrag(CHero hero, SCellRef target, EDropResult result)
    {
        _draggingHero = null;
        ReleaseDragLock(hero);
        HideHighlight();
        hero.SetDragging(false);

        Execute(hero, target, result);

        if (_logDrop)
        {
            Debug.Log($"[CHeroBoard] {hero.Data.Id} → {result}");
        }

        OnDragEnded?.Invoke(hero, result);
    }

    /// <summary>
    /// 판정 결과대로 그리드 데이터와 오브젝트를 바꾼다.
    /// </summary>
    private void Execute(CHero hero, SCellRef target, EDropResult result)
    {
        SCellRef from = hero.CurrentCell;

        // 씬 종료 등으로 원래 그리드가 사라졌으면 처리하지 않는다
        if (!from.IsValid)
        {
            return;
        }

        CHero other = target.IsValid ? target.Grid.GetHero(target.Cell) : null;

        switch (result)
        {
            case EDropResult.Move:
                from.Grid.ClearCell(from.Cell);
                target.Grid.SetHero(target.Cell, hero);
                CSfxPlayer.Play(_moveSfxId);
                OnHeroMoved?.Invoke(hero, from, target);
                break;

            case EDropResult.Swap:
                if (other == null)
                {
                    // 아이템과 자리 교체 → 아이템이 영웅의 원래 칸으로 간다
                    CItem otherItem = target.Grid.GetItem(target.Cell);
                    target.Grid.ClearItem(target.Cell);
                    from.Grid.ClearCell(from.Cell);
                    from.Grid.SetItem(from.Cell, otherItem);
                    target.Grid.SetHero(target.Cell, hero);
                }
                else
                {
                    from.Grid.SetHero(from.Cell, other);
                    target.Grid.SetHero(target.Cell, hero);
                }

                CSfxPlayer.Play(_swapSfxId);
                // 아이템과 교체한 경우 other 는 null
                OnHeroSwapped?.Invoke(hero, other);
                break;

            case EDropResult.Merge:
                CDataSO_Object_Player mergedData = hero.Data;
                int mergedLevel = hero.Level + 1;

                // 두 영웅이 사라지기 전에 알린다 (장착 아이템 회수 등)
                OnHeroMerging?.Invoke(hero, other);

                from.Grid.ClearCell(from.Cell);
                target.Grid.ClearCell(target.Cell);
                CPoolSpawner.Despawn(hero.gameObject);
                CPoolSpawner.Despawn(other.gameObject);

                // 결과는 놓인 칸에 생성 (아이템 이전은 OnHeroMerged 를 받은 쪽에서)
                CHero mergedHero = CreateHero(mergedData, mergedLevel, target.Grid, target.Cell);

                CSfxPlayer.Play(_mergeSfxId);
                OnHeroMerged?.Invoke(mergedHero);
                break;

            default:
                // Return → 원래 칸 중앙으로 되돌린다
                from.Grid.SetHero(from.Cell, hero);
                break;
        }
    }

    /// <summary>
    /// 영웅을 생성해 칸에 배치한다.
    /// </summary>
    private CHero CreateHero(CDataSO_Object_Player data, int level, CHeroGrid grid, Vector2Int cell)
    {
        CHero hero = CPoolSpawner.Spawn(GetHeroPrefab(data), grid.CellToWorld(cell), transform, _usePool);
        hero.Init(data, level, this);
        grid.SetHero(cell, hero);
        return hero;
    }

    /// <summary>
    /// 데이터 프리팹에 CHero 가 있으면 그 프리팹, 없으면 기본 영웅 프리팹을 쓴다.
    /// </summary>
    private CHero GetHeroPrefab(CDataSO_Object_Player data)
    {
        if (data.Prefab != null && data.Prefab.TryGetComponent(out CHero prefab))
        {
            return prefab;
        }

        return _defaultHeroPrefab;
    }

    /// <summary>
    /// 월드 좌표가 속한 그리드(필드 → 대기석 순)의 칸을 찾는다. 없으면 IsValid == false
    /// </summary>
    public SCellRef FindCell(Vector3 world)
    {
        if (TryFindCellInGrid(_fieldGrid, world, out SCellRef cell))
        {
            return cell;
        }

        if (TryFindCellInGrid(_benchGrid, world, out cell))
        {
            return cell;
        }

        return default;
    }

    /// <summary>
    /// 그리드 하나에서 월드 좌표가 속한 칸을 찾는다.
    /// </summary>
    private bool TryFindCellInGrid(CHeroGrid grid, Vector3 world, out SCellRef cellRef)
    {
        cellRef = default;

        if (grid == null)
        {
            return false;
        }

        if (!grid.TryWorldToCell(world, out Vector2Int cell))
        {
            return false;
        }

        cellRef = new SCellRef(grid, cell);
        return true;
    }

    /// <summary>
    /// 대상 칸에 결과 색으로 하이라이트를 표시한다.
    /// </summary>
    public void ShowHighlight(SCellRef target, EDropResult result)
    {
        if (_highlight == null)
        {
            return;
        }

        if (!target.IsValid)
        {
            _highlight.Hide();
            return;
        }

        _highlight.Show(target.Grid.CellToWorld(target.Cell), target.Grid.CellSize, result);
    }

    /// <summary>
    /// 하이라이트를 숨긴다.
    /// </summary>
    public void HideHighlight()
    {
        if (_highlight == null)
        {
            return;
        }

        _highlight.Hide();
    }

    /// <summary>
    /// 다른 씬에 배치해도 동작하도록 필요한 준비물을 확인한다.
    /// </summary>
    private void CheckSceneSetup()
    {
        if (_camera == null)
        {
            Debug.LogWarning("[CHeroBoard] 카메라가 없습니다.", this);
        }
        else if (_camera.GetComponent<Physics2DRaycaster>() == null)
        {
            Debug.LogWarning("[CHeroBoard] 카메라에 Physics2DRaycaster 가 없어 드래그가 동작하지 않습니다.", this);
        }

        if (EventSystem.current == null)
        {
            Debug.LogWarning("[CHeroBoard] 씬에 EventSystem 이 없습니다.", this);
        }

        if (_fieldGrid == null || _benchGrid == null)
        {
            Debug.LogWarning("[CHeroBoard] 필드 / 대기석 그리드 참조가 비어 있습니다.", this);
        }
    }

    /// <summary>
    /// 영웅이 필드 칸에 배치되어 있는지 여부
    /// </summary>
    public bool IsOnField(CHero hero)
    {
        return hero != null && hero.CurrentCell.IsValid && hero.CurrentCell.Grid.GridType == EGridType.Field;
    }

    /// <summary>
    /// 등록된 합성 규칙을 모두 통과하는지 확인한다.
    /// </summary>
    private bool PassesMergeRules(CHero hero, CHero other)
    {
        for (int i = 0; i < _mergeRules.Count; i++)
        {
            if (!_mergeRules[i].CanMerge(hero, other))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// 진영을 확장합니다. 배치 가능 인원만 늘어나며 아군 그리드 칸 수를 넘지 않는다.
    /// </summary>
    public bool TryExpandField(int amount)
    {
        if (amount <= 0 || _fieldGrid == null)
        {
            return false;
        }

        int maxCells = _fieldGrid.Width * _fieldGrid.Height;

        if (_maxFieldCount >= maxCells)
        {
            return false;
        }

        _maxFieldCount = Mathf.Min(_maxFieldCount + amount, maxCells);
        OnMaxFieldCountChanged?.Invoke(_maxFieldCount);
        return true;
    }

    /// <summary>
    /// 화면 좌표를 그리드 평면(z = 0) 위의 월드 좌표로 바꿉니다.
    /// </summary>
    public Vector3 GetPointerWorld(Vector2 screenPosition)
    {
        // 카메라에서 z = 0 평면까지의 거리 → Orthographic / Perspective 모두 동작
        float distance = -_camera.transform.position.z;
        Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, distance));
        world.z = 0f;
        return world;
    }  
}
