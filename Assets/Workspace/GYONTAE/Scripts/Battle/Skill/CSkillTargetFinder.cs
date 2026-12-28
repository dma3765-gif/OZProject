using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스킬 범위 안에서 효과를 받을 유닛을 고른다. 범위(min ~ max)는 전투 그리드 칸이고 양 끝을 포함한다.
/// </summary>
public static class CSkillTargetFinder
{
    /// <summary>
    /// 범위 안의 살아 있는 유닛을 results 에 모은다. 하나도 없으면 false
    /// </summary>
    public static bool Collect(IReadOnlyList<CBattleUnitBase> units, Vector2Int min, Vector2Int max, List<CBattleUnitBase> results)
    {
        results.Clear();

        for (int i = 0; i < units.Count; i++)
        {
            if (IsTargetable(units[i], min, max))
            {
                results.Add(units[i]);
            }
        }

        return results.Count > 0;
    }

    /// <summary>
    /// 범위 안에서 from 칸과 가장 가까운 살아 있는 유닛 (없으면 null)
    /// </summary>
    public static CBattleUnitBase FindNearest(IReadOnlyList<CBattleUnitBase> units, Vector2Int from, Vector2Int min, Vector2Int max)
    {
        CBattleUnitBase nearest = null;
        int bestSqr = int.MaxValue;

        for (int i = 0; i < units.Count; i++)
        {
            if (!IsTargetable(units[i], min, max))
            {
                continue;
            }

            int sqr = (units[i].Cell - from).sqrMagnitude;

            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = units[i];
            }
        }

        return nearest;
    }

    /// <summary>
    /// 범위 안에서 체력 비율이 가장 낮은 다친 유닛 (모두 가득이면 null)
    /// </summary>
    public static CBattleUnitBase FindMostWounded(IReadOnlyList<CBattleUnitBase> units, Vector2Int min, Vector2Int max)
    {
        CBattleUnitBase wounded = null;
        float bestRatio = 1f;

        for (int i = 0; i < units.Count; i++)
        {
            if (!IsTargetable(units[i], min, max))
            {
                continue;
            }

            float ratio = (float)units[i].Hp / units[i].MaxHp;

            if (ratio < bestRatio)
            {
                bestRatio = ratio;
                wounded = units[i];
            }
        }

        return wounded;
    }

    /// <summary>
    /// 살아서 전투 중이고, min ~ max 칸 안에 있는지
    /// </summary>
    private static bool IsTargetable(CBattleUnitBase unit, Vector2Int min, Vector2Int max)
    {
        return unit != null && unit.CanBeTargeted && CHeroSkillRule.IsInArea(unit.Cell, min, max);
    }
}
