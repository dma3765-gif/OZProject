using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영웅이 합성 / 제거될 때 장착 아이템을 옮긴다. (빼 두기 → 새 영웅에게 주기 / 대기석으로 돌려보내기)
/// 합성 후 넘치는 아이템을 둘 자리가 없으면 영웅 합성을 막는 규칙(IHeroMergeRule)도 맡는다.
/// </summary>
public class CHeroItemTransfer : IHeroMergeRule
{
    private readonly IBoardServices _board;
    private readonly Transform _itemRoot;
    private readonly int _maxItemLevel;

    // 영웅 합성 중 두 영웅에게서 뺀 아이템 (합성 직전 → 합성 완료 사이에 보관)
    private readonly List<CItem> _pendingItems = new List<CItem>();

    // 영웅 제거 때 잠시 쓰는 목록 (매번 새로 만들지 않도록 재사용)
    private readonly List<CItem> _buffer = new List<CItem>();

    /// <summary>
    /// 보드 공용 기능, 아이템을 잠시 맡길 부모, 최대 아이템 레벨을 받는다.
    /// </summary>
    public CHeroItemTransfer(IBoardServices board, Transform itemRoot, int maxItemLevel)
    {
        _board = board;
        _itemRoot = itemRoot;
        _maxItemLevel = maxItemLevel;
    }

    /// <summary>
    /// 영웅 합성 후 3개를 넘는 아이템을 둘 대기석 칸이 있는지 확인한다. (IHeroMergeRule)
    /// </summary>
    public bool CanMerge(CHero dragged, CHero target)
    {
        int overflow = GetItemCount(dragged) + GetItemCount(target) - CHeroItemSlots.MaxSlotCount;

        // 대기석에서 끌어온 영웅의 칸은 합성 후 비게 된다
        return HasBenchRoom(overflow, dragged);
    }

    /// <summary>
    /// 영웅이 사라질 때(판매) 장착 아이템을 모두 대기석에 둘 수 있는지 확인한다.
    /// </summary>
    public bool CanReturnItemsOf(CHero hero)
    {
        return HasBenchRoom(GetItemCount(hero), hero);
    }

    /// <summary>
    /// 대기석에 아이템을 count 개 둘 수 있는지. 사라질 영웅이 대기석에 있으면 그 칸도 빈칸으로 센다.
    /// </summary>
    private bool HasBenchRoom(int count, CHero leavingHero)
    {
        if (count <= 0)
        {
            return true;
        }

        CHeroGrid bench = _board.BenchGrid;

        if (bench == null)
        {
            return false;
        }

        int emptyCount = bench.GetEmptyCellCount();

        if (leavingHero.CurrentCell.Grid == bench)
        {
            emptyCount++;
        }

        return count <= emptyCount;
    }

    /// <summary>
    /// 합성 직전: 두 영웅의 아이템을 빼 둔다. (영웅을 풀에 반납하면 자식인 아이템도 같이 꺼지기 때문)
    /// </summary>
    public void HoldItemsForMerge(CHero hero, CHero other)
    {
        _pendingItems.Clear();
        TakeItems(hero, _pendingItems);
        TakeItems(other, _pendingItems);
    }

    /// <summary>
    /// 합성 결과 영웅에게 빼 둔 아이템을 모아 준다.
    /// </summary>
    public void GiveHeldItems(CHero mergedHero)
    {
        GiveItems(mergedHero, _pendingItems);
        _pendingItems.Clear();
    }

    /// <summary>
    /// 사라질 영웅의 장착 아이템을 빼서 대기석으로 돌려보낸다. (자리가 없으면 사라짐)
    /// </summary>
    public void ReturnItemsOf(CHero hero)
    {
        _buffer.Clear();
        TakeItems(hero, _buffer);

        for (int i = 0; i < _buffer.Count; i++)
        {
            ReturnItemToBench(_buffer[i]);
        }

        _buffer.Clear();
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
            result[i].transform.SetParent(_itemRoot, true);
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

            if (slots != null && (slots.TryMergeIn(item, _maxItemLevel) != null || slots.TryEquip(item)))
            {
                continue;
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

        Debug.LogWarning($"[CHeroItemTransfer] 대기석이 가득 차 아이템 {item.Data.Id} 이(가) 사라졌습니다.");
        CPoolSpawner.Despawn(item.gameObject);
    }

    /// <summary>
    /// 영웅이 장착한 아이템 수
    /// </summary>
    private static int GetItemCount(CHero hero)
    {
        return hero != null && hero.TryGetComponent(out CHeroItemSlots slots) ? slots.Count : 0;
    }
}
