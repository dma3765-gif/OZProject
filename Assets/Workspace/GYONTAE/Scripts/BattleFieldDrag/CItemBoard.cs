using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 아이템 드래그 / 장착 / 합성을 담당한다. CHeroBoard 와 같은 오브젝트에 붙어 그리드 / 하이라이트 / 드래그 잠금을 함께 쓴다.
/// 영웅 쪽 일(합성 / 제거 / 전투 시작)은 CHeroBoard 이벤트를 구독해서 아이템을 챙긴다.
/// </summary>
[RequireComponent(typeof(CHeroBoard))]
public class CItemBoard : MonoBehaviour, IHeroMergeRule
{
    // 드래그 중인 아이템 (없으면 null)
    public CItem DraggingItem => _draggingItem;

    // 아이템 최대 레벨 (이 레벨끼리는 합성 불가)
    public int MaxItemLevel => _maxItemLevel;

    // 대기석에 아이템이 생성됨
    public event Action<CItem> OnItemPlaced;

    // 아이템 합성 (레벨이 오른 아이템)
    public event Action<CItem> OnItemMerged;

    // 아이템 장착 (아이템, 장착한 영웅)
    public event Action<CItem, CHero> OnItemEquipped;

    // 아이템 드래그 종료 (합성된 경우 드래그한 아이템은 이미 파괴 / 풀 반납 처리됨)
    public event Action<CItem, EDropResult> OnItemDragEnded;

    [Header("아이템")]
    [SerializeField] private CItem _itemPrefab;
    [SerializeField] private int _maxItemLevel = 3;    // 아이템 스프라이트가 동 / 은 / 금 3단계

    [Header("효과음 (CAudioManager SFX id, 비우면 재생 안 함)")]
    [SerializeField] private string _moveSfxId = "";
    [SerializeField] private string _swapSfxId = "";
    [SerializeField] private string _mergeSfxId = "";
    [SerializeField] private string _equipSfxId = "";

    [Header("디버그")]
    [SerializeField] private bool _logDrop = true;

    private CHeroBoard _board;
    private CItem _draggingItem;

    // 영웅 합성 중 두 영웅에게서 뺀 아이템 (OnHeroMerging → OnHeroMerged 사이에 보관)
    private readonly List<CItem> _pendingItems = new List<CItem>();

    // 영웅 제거 때 잠시 쓰는 목록 (매번 새로 만들지 않도록 재사용)
    private readonly List<CItem> _buffer = new List<CItem>();

    /// <summary>
    /// 같은 오브젝트의 보드를 캐싱하고 인스펙터 값을 보정한다.
    /// </summary>
    private void Awake()
    {
        _board = GetComponent<CHeroBoard>();
        _maxItemLevel = Mathf.Max(1, _maxItemLevel);
    }

    /// <summary>
    /// 보드 이벤트 구독 + 합성 규칙 등록
    /// </summary>
    private void OnEnable()
    {
        _board.OnHeroMerging += HandleHeroMerging;
        _board.OnHeroMerged += HandleHeroMerged;
        _board.OnHeroRemoving += HandleHeroRemoving;
        _board.OnBattleChanged += HandleBattleChanged;
        _board.RegisterMergeRule(this);
    }

    /// <summary>
    /// 보드 이벤트 구독 해제 + 합성 규칙 해제
    /// </summary>
    private void OnDisable()
    {
        _board.OnHeroMerging -= HandleHeroMerging;
        _board.OnHeroMerged -= HandleHeroMerged;
        _board.OnHeroRemoving -= HandleHeroRemoving;
        _board.OnBattleChanged -= HandleBattleChanged;
        _board.UnregisterMergeRule(this);

        if (_draggingItem != null)
        {
            CancelItemDrag(_draggingItem);
        }
    }

    /// <summary>
    /// 대기석 빈 칸에 아이템을 생성한다. 꽉 차면 false
    /// </summary>
    public bool TryPlaceItemToBench(CDataSO_Object_Item data, int level = 1)
    {
        if (data == null || _itemPrefab == null || _board.BenchGrid == null)
        {
            return false;
        }

        if (!_board.BenchGrid.TryFindEmptyCell(out Vector2Int cell))
        {
            return false;
        }

        CItem item = CPoolSpawner.Spawn(_itemPrefab, _board.BenchGrid.CellToWorld(cell), transform, _board.UsePool);
        item.Init(data, Mathf.Clamp(level, 1, _maxItemLevel), this);
        _board.BenchGrid.SetItem(cell, item);
        OnItemPlaced?.Invoke(item);
        return true;
    }

    /// <summary>
    /// 아이템 드래그를 시작할 수 있으면 시작한다. (대기석 / 영웅 슬롯 모두)
    /// </summary>
    public bool TryBeginItemDrag(CItem item)
    {
        if (item == null)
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
        item.transform.position = new Vector3(world.x, world.y, item.transform.position.z);

        SCellRef target = _board.FindCell(world);
        _board.ShowHighlight(target, EvaluateItem(item, target));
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
        FinishItemDrag(item, target, EvaluateItem(item, target));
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
    /// 아이템을 대상 칸에 놓았을 때의 결과를 판정한다. (미리보기와 실제 실행이 같은 판정을 쓴다)
    /// </summary>
    public EDropResult EvaluateItem(CItem item, SCellRef target)
    {
        if (item == null || !target.IsValid)
        {
            return EDropResult.Return;
        }

        if (!item.IsEquipped && target.IsSame(item.CurrentCell))
        {
            return EDropResult.Return;
        }

        // 영웅이 있는 칸 (필드 / 대기석) → 장착 또는 장착된 아이템과 합성
        CHero hero = target.Grid.GetHero(target.Cell);

        if (hero != null)
        {
            return EvaluateEquip(item, hero);
        }

        // 아이템은 필드 칸에 놓을 수 없다
        if (target.Grid.GridType == EGridType.Field)
        {
            return EDropResult.Return;
        }

        CItem other = target.Grid.GetItem(target.Cell);

        if (other == null)
        {
            return EDropResult.Move;
        }

        if (item.CanMergeWith(other, _maxItemLevel))
        {
            return EDropResult.Merge;
        }

        // 대기석끼리만 자리 교체 (슬롯에서 꺼낸 아이템이면 상대를 영웅에게 끼워야 해서 되돌림)
        return item.IsEquipped ? EDropResult.Return : EDropResult.Swap;
    }

    /// <summary>
    /// 영웅 합성 후 3개를 넘는 아이템을 둘 대기석 칸이 있는지 확인한다. (IHeroMergeRule)
    /// </summary>
    public bool CanMerge(CHero dragged, CHero target)
    {
        int overflow = GetItemCount(dragged) + GetItemCount(target) - CHeroItemSlots.MaxSlotCount;

        if (overflow <= 0)
        {
            return true;
        }

        CHeroGrid bench = _board.BenchGrid;

        if (bench == null)
        {
            return false;
        }

        int emptyCount = bench.GetEmptyCellCount();

        // 대기석에서 끌어온 영웅의 칸은 합성 후 비게 된다
        if (dragged.CurrentCell.Grid == bench)
        {
            emptyCount++;
        }

        return overflow <= emptyCount;
    }

    /// <summary>
    /// 합성 직전: 두 영웅의 아이템을 빼 둔다. (영웅을 풀에 반납하면 자식인 아이템도 같이 꺼지기 때문)
    /// </summary>
    private void HandleHeroMerging(CHero hero, CHero other)
    {
        CancelDragOf(hero);
        CancelDragOf(other);

        _pendingItems.Clear();
        TakeItems(hero, _pendingItems);
        TakeItems(other, _pendingItems);
    }

    /// <summary>
    /// 합성 결과 영웅에게 빼 둔 아이템을 모아 준다.
    /// </summary>
    private void HandleHeroMerged(CHero mergedHero)
    {
        GiveItems(mergedHero, _pendingItems);
        _pendingItems.Clear();
    }

    /// <summary>
    /// 영웅 제거 직전: 장착 아이템을 빼서 대기석으로 돌려보낸다. (자리가 없으면 사라짐)
    /// </summary>
    private void HandleHeroRemoving(CHero hero)
    {
        CancelDragOf(hero);

        _buffer.Clear();
        TakeItems(hero, _buffer);

        for (int i = 0; i < _buffer.Count; i++)
        {
            ReturnItemToBench(_buffer[i]);
        }

        _buffer.Clear();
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
    /// 영웅에게 아이템을 놓았을 때: 같은 아이템이 있으면 합성, 빈 슬롯이 있으면 장착, 아니면 되돌림
    /// </summary>
    private EDropResult EvaluateEquip(CItem item, CHero hero)
    {
        if (hero == item.Owner)
        {
            return EDropResult.Return;
        }

        // 전투 중에는 필드 영웅에게 장착할 수 없다
        if (_board.IsBattle && _board.IsOnField(hero))
        {
            return EDropResult.Return;
        }

        if (!hero.TryGetComponent(out CHeroItemSlots slots))
        {
            return EDropResult.Return;
        }

        if (slots.FindMergeTarget(item, _maxItemLevel) != null)
        {
            return EDropResult.Merge;
        }

        return slots.HasEmptySlot ? EDropResult.Equip : EDropResult.Return;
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
                // 영웅에게 놓았으면 장착된 같은 아이템, 대기석이면 놓은 칸의 아이템이 레벨업
                CItem mergeTarget = hero != null ? hero.GetComponent<CHeroItemSlots>().FindMergeTarget(item, _maxItemLevel) : other;

                DetachItem(item);
                CPoolSpawner.Despawn(item.gameObject);
                mergeTarget.SetLevel(mergeTarget.Level + 1);

                CSfxPlayer.Play(_mergeSfxId);
                OnItemMerged?.Invoke(mergeTarget);
                break;

            case EDropResult.Equip:
                DetachItem(item);
                hero.GetComponent<CHeroItemSlots>().TryEquip(item);
                CSfxPlayer.Play(_equipSfxId);
                OnItemEquipped?.Invoke(item, hero);
                break;

            default:
                ReturnItem(item);
                break;
        }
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

    /// <summary>
    /// 영웅의 장착 아이템을 모두 빼서 result 에 담는다. 영웅이 사라져도 같이 꺼지지 않게 보드 아래로 옮긴다.
    /// </summary>
    private void TakeItems(CHero hero, List<CItem> result)
    {
        if (hero == null || !hero.TryGetComponent(out CHeroItemSlots slots))
        {
            return;
        }

        int start = result.Count;
        slots.TakeAll(result);

        for (int i = start; i < result.Count; i++)
        {
            result[i].transform.SetParent(transform, true);
        }
    }

    /// <summary>
    /// 아이템들을 영웅에게 준다. 같은 아이템이 있으면 합성, 빈 슬롯이면 장착, 넘치면 대기석으로.
    /// </summary>
    private void GiveItems(CHero hero, List<CItem> items)
    {
        hero.TryGetComponent(out CHeroItemSlots slots);

        for (int i = 0; i < items.Count; i++)
        {
            CItem item = items[i];

            if (slots != null)
            {
                CItem mergeTarget = slots.FindMergeTarget(item, _maxItemLevel);

                if (mergeTarget != null)
                {
                    mergeTarget.SetLevel(mergeTarget.Level + 1);
                    CPoolSpawner.Despawn(item.gameObject);
                    continue;
                }

                if (slots.TryEquip(item))
                {
                    continue;
                }
            }

            ReturnItemToBench(item);
        }
    }

    /// <summary>
    /// 아이템을 대기석 빈 칸으로 보낸다. 빈 칸이 없으면 아이템이 사라진다.
    /// </summary>
    private void ReturnItemToBench(CItem item)
    {
        CHeroGrid bench = _board.BenchGrid;

        if (bench != null && bench.TryFindEmptyCell(out Vector2Int cell))
        {
            bench.SetItem(cell, item);
            return;
        }

        Debug.LogWarning($"[CItemBoard] 대기석이 가득 차 아이템 {item.Data.Id} 이(가) 사라졌습니다.", this);
        CPoolSpawner.Despawn(item.gameObject);
    }

    /// <summary>
    /// 영웅이 장착한 아이템 수
    /// </summary>
    private int GetItemCount(CHero hero)
    {
        return hero != null && hero.TryGetComponent(out CHeroItemSlots slots) ? slots.Count : 0;
    }
}
