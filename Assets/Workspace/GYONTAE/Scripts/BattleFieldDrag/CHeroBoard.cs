using System;
using UnityEngine;

/// <summary>
/// 필드 + 대기석에서 영웅 배치를 처리한다. (드래그 흐름, 판정 결과 실행, 생성 / 제거, 진영 확장, 전투 잠금)
/// ㄴ 판정은 CHeroDropRule, 칸 찾기 / 하이라이트 / 드래그 잠금은 CBoardServices 에 맡긴다.
/// 다른 시스템(아이템 보드)에는 IBoardServices / IHeroBoardEvents 로만 노출한다.
/// 싱글톤이 아니므로 프리팹으로 어느 씬에나 배치할 수 있다.
/// </summary>
public class CHeroBoard : MonoBehaviour, IBoardServices, IHeroBoardEvents
{
    // 전투 중 여부 (전투 중엔 필드 잠금)
    public bool IsBattle => _isBattle;

    // 현재 필드 배치 수
    public int FieldCount => _fieldGrid != null ? _fieldGrid.HeroCount : 0;

    // 필드 최대 배치 수
    public int MaxFieldCount => _maxFieldCount;

    // 대기석 그리드 (아이템 보드 등 다른 시스템이 빈 칸을 찾을 때 사용)
    public CHeroGrid BenchGrid => _benchGrid;

    // 대기석에 있는 영웅 수
    public int BenchHeroCount => _benchGrid != null ? _benchGrid.HeroCount : 0;

    // 풀 사용 여부 (같은 보드에 붙은 시스템이 같은 규칙으로 생성 / 반환하도록)
    public bool UsePool => _usePool;

    // 보드를 비추는 카메라 → 영웅 / 아이템 클릭 판정 영역을 화면에 보이는 칸에 맞출 때 쓴다
    public Camera ViewCamera => _camera;

    // 소환으로 대기석에 영웅이 배치됨
    public event Action<CHero> OnHeroPlaced;

    // 드래그 종료 (합성된 경우 영웅은 이미 파괴 / 풀 반납 처리됨)
    public event Action<CHero, EDropResult> OnDragEnded;

    // 합성 (새로 생성된 영웅)
    public event Action<CHero> OnHeroMerged;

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

    [Header("효과음 (AudioManager SFX id, 비우면 재생 안 함)")]
    [SerializeField] private string _dragStartSfxId = "BattleDragStartHero";
    [SerializeField] private string _moveSfxId = "BattleDropHero";
    [SerializeField] private string _enterFieldSfxId = "BattleEnterField";    // 대기석 → 필드로 올렸을 때
    [SerializeField] private string _swapSfxId = "BattleDropHero";
    [SerializeField] private string _expandSfxId = "BattleExpandFaction";

    // 합성 결과 레벨별 (0번 = 2레벨). 2~3 동, 4~5 은, 6 금
    [SerializeField] private string[] _mergeSfxIds =
    {
        "BattleMergeHero_Bronze", "BattleMergeHero_Silver", "BattleMergeHero_Silver", "BattleMergeHero_Gold", "BattleMergeHero_Gold"
    };

    [Header("디버그")]
    [SerializeField] private bool _logDrop = true;

    // 판정 규칙 → 아이템 보드가 OnEnable 에서 합성 규칙을 등록하므로 필드 초기화로 바로 만든다
    private readonly CHeroDropRule _dropRule = new CHeroDropRule();

    private CBoardServices _services;

    // 처음 쓸 때 만든다 → 플레이 중 스크립트가 다시 컴파일돼 비어도 다시 만들어진다
    private CBoardServices Services => _services ??= new CBoardServices(_camera, _fieldGrid, _benchGrid, _highlight);
    private CHero _draggingHero;

    // 칸이 아닌 드롭 구역 (판매 휴지통 등) → 칸보다 먼저 판정
    private readonly CHeroDropZones _dropZones = new CHeroDropZones();
    private bool _isBattle;

    /// <summary>
    /// 카메라를 찾는다. (보드 공용 기능은 처음 쓸 때 이 카메라로 만든다)
    /// </summary>
    private void Awake()
    {
        if (_camera == null)
        {
            _camera = Camera.main;
        }
    }

    /// <summary>
    /// 씬 준비 상태를 확인하고 하이라이트를 숨긴다.
    /// </summary>
    private void Start()
    {
        Services.CheckSceneSetup(this);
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
    /// 진영을 확장한다. 배치 가능 인원만 늘어나며 아군 그리드 칸 수를 넘지 않는다.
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
        CSfxPlayer.Play(_expandSfxId);
        return true;
    }

    /// <summary>
    /// 자동 출정 기능 구현
    /// </summary>
    public int AutoDeployBenchHeroes()
    {
        if (_fieldGrid == null || _benchGrid == null || _isBattle || FieldCount >= _maxFieldCount)
        {
            return 0;
        }

        int deployed = 0;
        for (int y = 0; y < _benchGrid.Height && FieldCount < _maxFieldCount; y++)
        {
            for (int x = 0; x < _benchGrid.Width && FieldCount < _maxFieldCount; x++)
            {
                Vector2Int benchCell = new Vector2Int(x, y);
                CHero hero = _benchGrid.GetHero(benchCell);
                if (hero == null)
                {
                    continue;
                }

                if (!_fieldGrid.TryFindEmptyCell(out Vector2Int fieldCell))
                {
                    return deployed;
                }

                _benchGrid.ClearCell(benchCell);
                _fieldGrid.SetHero(fieldCell, hero);
                CSfxPlayer.Play(_enterFieldSfxId);
                deployed++;
            }
        }

        return deployed;
    }

    /// <summary>
    /// 드래그를 시작할 수 있으면 시작한다.
    /// </summary>
    public bool TryBeginDrag(CHero hero)
    {
        if (hero == null || !Services.HasCamera || !hero.CurrentCell.IsValid)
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
        CSfxPlayer.Play(_dragStartSfxId);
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
        // 화면의 포인터 위치에 그대로 따라오게 (카메라 광선 위의 점)
        hero.transform.position = world;

        // 드롭 구역 위면 칸 하이라이트 대신 구역이 표시한다
        if (_dropZones.UpdateHover(hero, screenPosition) != null)
        {
            HideHighlight();
            return;
        }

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

        IHeroDropZone zone = _dropZones.Find(screenPosition);

        // 드롭 구역에 놓았다 → 영웅을 원래 칸으로 돌려놓은 뒤 구역에 넘긴다 (판매 등)
        if (zone != null)
        {
            FinishDrag(hero, default, EDropResult.Return);

            if (zone.CanAccept(hero))
            {
                zone.Accept(hero);
            }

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
    /// 영웅이 필드 칸에 배치되어 있는지 여부
    /// </summary>
    public bool IsOnField(CHero hero)
    {
        return CBoardServices.IsOnField(hero);
    }

    /// <summary>
    /// 화면 좌표를 그리드 평면(z = 0) 위의 월드 좌표로 바꾼다.
    /// </summary>
    public Vector3 GetPointerWorld(Vector2 screenPosition)
    {
        return Services.GetPointerWorld(screenPosition);
    }

    /// <summary>
    /// 월드 좌표가 속한 그리드(필드 → 대기석 순)의 칸을 찾는다.
    /// </summary>
    public SCellRef FindCell(Vector3 world)
    {
        return Services.FindCell(world);
    }

    /// <summary>
    /// 대상 칸에 결과 색으로 하이라이트를 표시한다.
    /// </summary>
    public void ShowHighlight(SCellRef target, EDropResult result)
    {
        Services.ShowHighlight(target, result);
    }

    /// <summary>
    /// 하이라이트를 숨긴다.
    /// </summary>
    public void HideHighlight()
    {
        Services.HideHighlight();
    }

    /// <summary>
    /// 영웅 / 아이템 드래그가 진행 중이라 잠금이 잡혀 있는지
    /// </summary>
    public bool IsDragLocked => Services.IsDragLocked;

    /// <summary>
    /// 드래그 잠금을 잡는다. 다른 드래그가 진행 중이면 false (영웅 / 아이템 동시 드래그 방지)
    /// </summary>
    public bool TryAcquireDragLock(object owner)
    {
        return Services.TryAcquireDragLock(owner);
    }

    /// <summary>
    /// 잡고 있던 드래그 잠금을 푼다.
    /// </summary>
    public void ReleaseDragLock(object owner)
    {
        Services.ReleaseDragLock(owner);
    }

    /// <summary>
    /// 영웅 합성 규칙을 추가한다. (아이템이 넘칠 때 합성 막기 등)
    /// </summary>
    public void RegisterMergeRule(IHeroMergeRule rule)
    {
        _dropRule.AddMergeRule(rule);
    }

    /// <summary>
    /// 영웅 합성 규칙을 뺀다.
    /// </summary>
    public void UnregisterMergeRule(IHeroMergeRule rule)
    {
        _dropRule.RemoveMergeRule(rule);
    }

    /// <summary>
    /// 칸이 아닌 드롭 구역(판매 휴지통 등)을 추가한다. (같은 구역은 한 번만)
    /// </summary>
    public void RegisterDropZone(IHeroDropZone zone)
    {
        _dropZones.Add(zone);
    }

    /// <summary>
    /// 드롭 구역을 뺀다.
    /// </summary>
    public void UnregisterDropZone(IHeroDropZone zone)
    {
        _dropZones.Remove(zone);
    }

    /// <summary>
    /// 현재 보드 상태로 드롭 결과를 판정한다. (판정 규칙은 CHeroDropRule)
    /// </summary>
    private EDropResult Evaluate(CHero hero, SCellRef target)
    {
        return _dropRule.Evaluate(hero, target, _isBattle, FieldCount, _maxFieldCount, _maxLevel);
    }

    /// <summary>
    /// 드래그 상태를 정리하고 결과를 실행한다.
    /// </summary>
    private void FinishDrag(CHero hero, SCellRef target, EDropResult result)
    {
        _draggingHero = null;
        ReleaseDragLock(hero);
        HideHighlight();
        _dropZones.ClearHover();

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
                CSfxPlayer.Play(IsEnteringField(from, target) ? _enterFieldSfxId : _moveSfxId);
                break;

            case EDropResult.Swap:
                ExecuteSwap(hero, from, target, other);
                break;

            case EDropResult.Merge:
                ExecuteMerge(hero, from, target, other);
                break;

            default:
                // Return → 원래 칸 중앙으로 되돌린다
                from.Grid.SetHero(from.Cell, hero);
                break;
        }
    }

    /// <summary>
    /// 자리 교체. 상대가 아이템이면 아이템이 영웅의 원래 칸으로 간다.
    /// </summary>
    private void ExecuteSwap(CHero hero, SCellRef from, SCellRef target, CHero other)
    {
        if (other == null)
        {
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
    }

    /// <summary>
    /// 두 영웅을 없애고 놓인 칸에 한 단계 높은 영웅을 만든다.
    /// </summary>
    private void ExecuteMerge(CHero hero, SCellRef from, SCellRef target, CHero other)
    {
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

        CSfxPlayer.PlayByStep(_mergeSfxIds, mergedLevel - 2);
        OnHeroMerged?.Invoke(mergedHero);
    }

    /// <summary>
    /// 필드 밖(대기석)에서 필드로 들어가는 이동인지
    /// </summary>
    private static bool IsEnteringField(SCellRef from, SCellRef target)
    {
        return target.Grid.GridType == EGridType.Field && from.Grid.GridType != EGridType.Field;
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
}
