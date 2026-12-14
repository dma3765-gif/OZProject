using UnityEngine;

/// <summary>
/// 영웅 전투 담당. 능력치는 Player SO + 레벨 + 장착 아이템으로 계산하고, 이동 / 공격은 CBattleUnitBase 가 처리한다.
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroCombat : CBattleUnitBase
{
    // 연결된 영웅 본체
    public CHero Hero => _hero;

    // 레벨 + 아이템이 적용된 현재 스탯
    public override SStatData Stat => _stat;

    private CHero _hero;
    private CHeroItemSlots _itemSlots;
    private SStatData _stat;

    /// <summary>
    /// 영웅 본체를 캐싱합니다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _itemSlots = GetComponent<CHeroItemSlots>();
    }

    /// <summary>
    /// 전투 시작 시 레벨 + 아이템 스탯을 계산하고, 배치된 칸에서 전투 그리드에 올린다.
    /// </summary>
    public void ResetCombat(CBattleField field, Vector2Int cell)
    {
        _stat = CalculateStat();
        BeginBattle(field, cell);
    }

    /// <summary>
    /// 지금 레벨 / 장착 아이템 기준 공격 사거리 (칸 수, 최소 1). 전투 전 사거리 표시용
    /// </summary>
    public float GetPreviewAttackRange()
    {
        return Mathf.Max(1, CalculateStat().AttackRange);
    }

    /// <summary>
    /// 전투가 끝나면 전투 그리드에서 내리고 원래 배치 칸으로 돌아간다.
    /// </summary>
    public void ReturnToPlacement()
    {
        EndBattle();

        SCellRef placement = _hero.CurrentCell;

        if (!placement.IsValid)
        {
            return;
        }

        transform.position = placement.Grid.CellToWorld(placement.Cell);
    }

    /// <summary>
    /// 영웅 기본 스탯에 레벨 배율을 적용한 뒤, 장착 아이템의 비율 보너스를 곱한다.
    /// </summary>
    private SStatData CalculateStat()
    {
        CDataSO_Object_Player data = _hero.Data;

        if (data == null)
        {
            return default;
        }

        SStatData stat = CLevelStat.Apply(data.StatData, data.Multiply, _hero.Level);

        return CLevelStat.ApplyRatio(stat, CalculateItemRatio());
    }

    /// <summary>
    /// 장착 아이템 스탯(레벨 배율 적용)을 모두 더한 비율 보너스. (아이템 SO 의 "곱할 스탯" → 0.3 = 30%)
    /// </summary>
    private SStatData CalculateItemRatio()
    {
        SStatData ratio = default;

        if (_itemSlots == null)
        {
            return ratio;
        }

        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            CItem item = _itemSlots.GetItem(i);

            if (item == null || item.Data == null)
            {
                continue;
            }

            ratio = CLevelStat.Add(ratio, CLevelStat.Apply(item.Data.StatData, item.Data.Multiply, item.Level));
        }

        return ratio;
    }
}