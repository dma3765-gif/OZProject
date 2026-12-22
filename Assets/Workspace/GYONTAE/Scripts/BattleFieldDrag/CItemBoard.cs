using System;
using UnityEngine;

/// <summary>
/// 아이템 배치를 처리한다. (생성, 드래그 흐름, 판정 결과 실행)
/// ㄴ 판정은 CItemDropRule, 영웅 합성 / 제거 때 아이템 옮기기는 CHeroItemTransfer 에 맡긴다.
/// 영웅 보드는 IBoardServices(칸 찾기 / 하이라이트 / 잠금)와 IHeroBoardEvents(영웅 이벤트)로만 안다.
/// </summary>
public class CItemBoard : MonoBehaviour
{
    // 대기석에 아이템이 생성됨
    public event Action<CItem> OnItemPlaced;

    // 아이템 합성 (레벨이 오른 아이템)
    public event Action<CItem> OnItemMerged;

    // 아이템 장착 (아이템, 장착한 영웅)
    public event Action<CItem, CHero> OnItemEquipped;

    // 아이템 드래그 종료 (합성된 경우 드래그한 아이템은 이미 파괴 / 풀 반납 처리됨)
    public event Action<CItem, EDropResult> OnItemDragEnded;

    // 보드를 비추는 카메라 (영웅 보드와 같은 카메라) → 아이템 클릭 판정 영역을 칸에 맞출 때
    public Camera ViewCamera => _board != null ? _board.ViewCamera : null;

    [Header("아이템")]
    [SerializeField] private CItem _itemPrefab;
    [SerializeField] private int _maxItemLevel = 3;    // 아이템 스프라이트가 동 / 은 / 금 3단계

    [Header("효과음 (AudioManager SFX id, 비우면 재생 안 함)")]
    [SerializeField] private string _dragStartSfxId = "BattleDragStartHero";
    [SerializeField] private string _moveSfxId = "BattleDropHero";
    [SerializeField] private string _swapSfxId = "BattleDropHero";
    [SerializeField] private string _unequipSfxId = "BattleUnEquip";

    // 아이템 레벨별 (0번 = 1레벨): 동 / 은 / 금. 합성은 결과 레벨, 장착은 장착한 아이템 레벨
    [SerializeField] private string[] _mergeSfxIds = { "BattleEquip_Bronze", "BattleEquip_Silver", "BattleEquip_Gold" };
    [SerializeField] private string[] _equipSfxIds = { "BattleEquip_Bronze", "BattleEquip_Silver", "BattleEquip_Gold" };

    [Header("디버그")]
    [SerializeField] private bool _logDrop = true;

    private IBoardServices _board;
    private IHeroBoardEvents _heroEvents;
    private CItemDropRule _dropRule;
    private CHeroItemTransfer _transfer;
    private CItem _draggingItem;

    /// <summary>
    /// 같은 오브젝트의 보드 기능을 찾는다. 없으면 이 컴포넌트를 끈다.
    /// </summary>
    private void Awake()
    {
        if (!TryBindBoard())
        {
            Debug.LogError("[CItemBoard] 같은 오브젝트에 영웅 보드(IBoardServices / IHeroBoardEvents)가 없습니다.", this);
            enabled = false;
        }
    }

    /// <summary>
    /// 영웅 보드 이벤트 구독 + 합성 규칙 등록
    /// </summary>
    private void OnEnable()
    {
        // 플레이 중 스크립트가 다시 컴파일되면 Awake 없이 OnEnable 만 다시 불린다 → 참조를 다시 찾는다
        if (_heroEvents == null && !TryBindBoard())
        {
            return;
        }

        _heroEvents.OnHeroMerging += HandleHeroMerging;
        _heroEvents.OnHeroMerged += HandleHeroMerged;
        _heroEvents.OnHeroRemoving += HandleHeroRemoving;
        _heroEvents.OnBattleChanged += HandleBattleChanged;
        _heroEvents.RegisterMergeRule(_transfer);
    }

    /// <summary>
    /// 영웅 보드 이벤트 구독 해제 + 합성 규칙 해제
    /// </summary>
    private void OnDisable()
    {
        if (_heroEvents == null)
        {
            return;
        }

        _heroEvents.OnHeroMerging -= HandleHeroMerging;
        _heroEvents.OnHeroMerged -= HandleHeroMerged;
        _heroEvents.OnHeroRemoving -= HandleHeroRemoving;
        _heroEvents.OnBattleChanged -= HandleBattleChanged;
        _heroEvents.UnregisterMergeRule(_transfer);

        if (_draggingItem != null)
        {
            CancelItemDrag(_draggingItem);
        }
    }

    /// <summary>
    /// 같은 오브젝트의 보드 기능을 인터페이스로 찾고, 판정 / 아이템 이전 담당을 만든다.
    /// </summary>
    private bool TryBindBoard()
    {
        _board = GetComponent<IBoardServices>();
        _heroEvents = GetComponent<IHeroBoardEvents>();
        _maxItemLevel = Mathf.Max(1, _maxItemLevel);

        if (_board == null || _heroEvents == null)
        {
            return false;
        }

        _dropRule = new CItemDropRule(_board, _maxItemLevel);
        _transfer = new CHeroItemTransfer(_board, transform, _maxItemLevel);
        return true;
    }

    /// <summary>
    /// 대기석 빈 칸에 아이템을 생성한다. 꽉 차면 false
    /// </summary>
    public bool TryPlaceItemToBench(CDataSO_Object_Item data, int level = 1)
    {
        if (!CanPlaceItemToBench(data))
        {
            return false;
        }

        CHeroGrid bench = _board.BenchGrid;

        if (!bench.TryFindEmptyCell(out Vector2Int cell))
        {
            return false;
        }

        CItem item = CPoolSpawner.Spawn(_itemPrefab, bench.CellToWorld(cell), transform, _board.UsePool);
        item.Init(data, Mathf.Clamp(level, 1, _maxItemLevel), this);
        bench.SetItem(cell, item);
        OnItemPlaced?.Invoke(item);
        return true;
    }

    /// <summary>
    /// 장비 보상을 대기석에 배치할 수 있는지 확인
    /// </summary>
    public bool CanPlaceItemToBench(CDataSO_Object_Item data)
    {
        return data != null && _itemPrefab != null && _board != null && _board.BenchGrid != null && _board.BenchGrid.TryFindEmptyCell(out _);
    }

    /// <summary>
    /// 장착 중인 아이템을 대기석으로 뺄 수 있는지 (드래그 중 / 전투 중 필드 영웅 / 대기석 가득 → false)
    /// </summary>
    public bool CanUnequipToBench(CItem item)
    {
        // 영웅 / 아이템을 드래그 중이면 하지 않는다
        if (item == null || !item.IsEquipped || _board == null || _board.BenchGrid == null || _board.IsDragLocked)
        {
            return false;
        }

        // 전투 중에는 필드 영웅의 아이템을 뺄 수 없다 (드래그와 같은 규칙)
        if (_board.IsBattle && _board.IsOnField(item.Owner))
        {
            return false;
        }

        return _board.BenchGrid.TryFindEmptyCell(out _);
    }

    /// <summary>
    /// 장착 중인 아이템을 영웅 슬롯에서 빼서 대기석 빈 칸에 놓는다. (영웅 정보창의 빼기 버튼)
    /// </summary>
    public bool TryUnequipToBench(CItem item)
    {
        if (!CanUnequipToBench(item))
        {
            return false;
        }

        _board.BenchGrid.TryFindEmptyCell(out Vector2Int cell);

        DetachItem(item);
        _board.BenchGrid.SetItem(cell, item);
        CSfxPlayer.Play(_unequipSfxId);

        if (_logDrop)
        {
            Debug.Log($"[CItemBoard] 아이템 {item.Data.Id} Lv{item.Level} → 대기석으로 해제");
        }

        return true;
    }

    /// <summary>
    /// 아이템 드래그를 시작할 수 있으면 시작한다. (대기석 / 영웅 슬롯 모두)
    /// </summary>
    public bool TryBeginItemDrag(CItem item)
    {
        if (item == null || _board == null)
        {
            return false;
        }

        if (!item.IsEquipped && !item.CurrentCell.IsValid)
        {
            return false;
        }

        // 전투 중에는 필드 영웅의 아이템을 뺄 수 없다
        if (_board.IsBattle && _board.IsOnField(item.Owner))
        {
            return false;
        }

        // 영웅 / 다른 아이템을 드래그 중이면 시작하지 않는다
        if (!_board.TryAcquireDragLock(item))
        {
            return false;
        }

        _draggingItem = item;
        item.SetDragging(true);
        CSfxPlayer.Play(_dragStartSfxId);
        return true;
    }

    /// <summary>
    /// 드래그 중 아이템이 포인터를 따라가게 하고, 놓을 칸의 결과를 미리 보여 준다.
    /// </summary>
    public void UpdateItemDrag(CItem item, Vector2 screenPosition)
    {
        if (item == null || item != _draggingItem)
        {
            return;
        }

        Vector3 world = _board.GetPointerWorld(screenPosition);
        // 화면의 포인터 위치에 그대로 따라오게 (카메라 광선 위의 점)
        item.transform.position = world;

        SCellRef target = _board.FindCell(world);
        _board.ShowHighlight(target, _dropRule.Evaluate(item, target));
    }

    /// <summary>
    /// 포인터를 놓은 칸 기준으로 아이템 결과를 판정 후 실행한다.
    /// </summary>
    public void EndItemDrag(CItem item, Vector2 screenPosition)
    {
        if (item == null || item != _draggingItem)
        {
            return;
        }

        SCellRef target = _board.FindCell(_board.GetPointerWorld(screenPosition));
        FinishItemDrag(item, target, _dropRule.Evaluate(item, target));
    }

    /// <summary>
    /// 아이템 드래그를 취소하고 원래 자리(칸 / 슬롯)로 되돌린다.
    /// </summary>
    public void CancelItemDrag(CItem item)
    {
        if (item == null || item != _draggingItem)
        {
            return;
        }

        FinishItemDrag(item, default, EDropResult.Return);
    }

    /// <summary>
    /// 합성 직전: 드래그 중인 아이템을 정리하고 두 영웅의 아이템을 빼 둔다.
    /// </summary>
    private void HandleHeroMerging(CHero hero, CHero other)
    {
        CancelDragOf(hero);
        CancelDragOf(other);
        _transfer.HoldItemsForMerge(hero, other);
    }

    /// <summary>
    /// 합성 결과 영웅에게 빼 둔 아이템을 모아 준다.
    /// </summary>
    private void HandleHeroMerged(CHero mergedHero)
    {
        _transfer.GiveHeldItems(mergedHero);
    }

    /// <summary>
    /// 영웅 제거 직전: 장착 아이템을 대기석으로 돌려보낸다.
    /// </summary>
    private void HandleHeroRemoving(CHero hero)
    {
        CancelDragOf(hero);
        _transfer.ReturnItemsOf(hero);
    }

    /// <summary>
    /// 전투 시작 시 필드 영웅에게서 빼던 아이템 드래그는 취소한다.
    /// </summary>
    private void HandleBattleChanged(bool isBattle)
    {
        if (isBattle && _draggingItem != null && _board.IsOnField(_draggingItem.Owner))
        {
            CancelItemDrag(_draggingItem);
        }
    }

    /// <summary>
    /// 사라질 영웅의 아이템을 드래그 중이면 먼저 제자리로 돌려놓는다.
    /// </summary>
    private void CancelDragOf(CHero hero)
    {
        if (_draggingItem != null && hero != null && _draggingItem.Owner == hero)
        {
            CancelItemDrag(_draggingItem);
        }
    }

    /// <summary>
    /// 아이템 드래그 상태를 정리하고 결과를 실행한다.
    /// </summary>
    private void FinishItemDrag(CItem item, SCellRef target, EDropResult result)
    {
        _draggingItem = null;
        _board.ReleaseDragLock(item);
        _board.HideHighlight();
        item.SetDragging(false);

        ExecuteItem(item, target, result);

        if (_logDrop)
        {
            Debug.Log($"[CItemBoard] 아이템 {item.Data.Id} Lv{item.Level} → {result}");
        }

        OnItemDragEnded?.Invoke(item, result);
    }

    /// <summary>
    /// 판정 결과대로 아이템을 옮기거나 합성 / 장착한다.
    /// </summary>
    private void ExecuteItem(CItem item, SCellRef target, EDropResult result)
    {
        CHero hero = target.IsValid ? target.Grid.GetHero(target.Cell) : null;
        CItem other = target.IsValid ? target.Grid.GetItem(target.Cell) : null;

        switch (result)
        {
            case EDropResult.Move:
                DetachItem(item);
                target.Grid.SetItem(target.Cell, item);
                CSfxPlayer.Play(_moveSfxId);
                break;

            case EDropResult.Swap:
                SCellRef from = item.CurrentCell;
                target.Grid.ClearItem(target.Cell);
                from.Grid.SetItem(from.Cell, other);
                target.Grid.SetItem(target.Cell, item);
                CSfxPlayer.Play(_swapSfxId);
                break;

            case EDropResult.Merge:
                DetachItem(item);
                CItem merged = hero != null ? MergeIntoHero(item, hero) : MergeIntoItem(item, other);

                CSfxPlayer.PlayByStep(_mergeSfxIds, merged != null ? merged.Level - 1 : 0);
                OnItemMerged?.Invoke(merged);
                break;

            case EDropResult.Equip:
                DetachItem(item);
                hero.GetComponent<CHeroItemSlots>().TryEquip(item);
                CSfxPlayer.PlayByStep(_equipSfxIds, item.Level - 1);
                OnItemEquipped?.Invoke(item, hero);
                break;

            default:
                ReturnItem(item);
                break;
        }
    }

    /// <summary>
    /// 영웅에게 장착된 같은 아이템과 합성한다. (이어서 합성될 수 있음)
    /// </summary>
    private CItem MergeIntoHero(CItem item, CHero hero)
    {
        return hero.GetComponent<CHeroItemSlots>().TryMergeIn(item, _maxItemLevel);
    }

    /// <summary>
    /// 대기석에 놓인 같은 아이템과 합성한다. (놓은 칸의 아이템이 레벨업, 대기석은 이어서 합성하지 않음)
    /// </summary>
    private static CItem MergeIntoItem(CItem item, CItem target)
    {
        CPoolSpawner.Despawn(item.gameObject);
        target.SetLevel(target.Level + 1);
        return target;
    }

    /// <summary>
    /// 아이템을 원래 자리(영웅 슬롯 / 대기석 칸)에서 뺀다. (오브젝트는 건드리지 않음)
    /// </summary>
    private void DetachItem(CItem item)
    {
        if (item.IsEquipped)
        {
            if (item.Owner.TryGetComponent(out CHeroItemSlots slots))
            {
                slots.Unequip(item);
            }

            return;
        }

        SCellRef cell = item.CurrentCell;

        if (cell.IsValid && cell.Grid.GetItem(cell.Cell) == item)
        {
            cell.Grid.ClearItem(cell.Cell);
        }
    }

    /// <summary>
    /// 드래그를 취소한 아이템을 원래 자리로 되돌린다.
    /// </summary>
    private void ReturnItem(CItem item)
    {
        if (item.IsEquipped)
        {
            if (item.Owner.TryGetComponent(out CHeroItemSlots slots))
            {
                slots.Reattach(item);
            }

            return;
        }

        SCellRef cell = item.CurrentCell;

        if (cell.IsValid)
        {
            cell.Grid.SetItem(cell.Cell, item);
        }
    }
}
