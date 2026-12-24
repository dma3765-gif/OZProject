/// <summary>
/// 아이템을 칸에 놓았을 때의 결과를 판정한다. (이동 / 교체 / 합성 / 장착 / 되돌림)
/// ㄴ 미리보기(하이라이트)와 실제 실행이 같은 판정을 쓰도록 판정만 따로 모았다.
/// </summary>
public class CItemDropRule
{
    private readonly IBoardServices _board;
    private readonly int _maxItemLevel;

    /// <summary>
    /// 보드 공용 기능(전투 여부 / 필드 여부)과 최대 아이템 레벨을 받는다.
    /// </summary>
    public CItemDropRule(IBoardServices board, int maxItemLevel)
    {
        _board = board;
        _maxItemLevel = maxItemLevel;
    }

    /// <summary>
    /// 아이템을 대상 칸에 놓았을 때의 결과를 판정한다.
    /// </summary>
    public EDropResult Evaluate(CItem item, SCellRef target)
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
}
