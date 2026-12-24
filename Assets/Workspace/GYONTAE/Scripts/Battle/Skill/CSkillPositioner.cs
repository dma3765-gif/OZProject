using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스킬 범위에 적이 없을 때, 적이 범위에 들어오는 칸으로 가는 길을 찾는다. (근거리 공격 스킬용)
/// ㄴ 언제 옮길지는 CHeroSkillCaster 가 정하고, 길 찾기는 CBattlePathFinder 에 맡긴다.
/// </summary>
public class CSkillPositioner
{
    // 그 칸에 서면 적이 범위에 들어오는 칸 목록 → 매번 새로 만들지 않게
    private readonly List<Vector2Int> _castCells = new List<Vector2Int>();

    /// <summary>
    /// 가장 가까운 시전 칸으로 가는 길의 첫 칸을 찾는다. min / max 는 시전자 칸에서의 칸 차이 (양 끝 포함)
    /// ㄴ 이미 범위 안에 적이 있거나 갈 수 있는 칸이 없으면 false
    /// </summary>
    public bool TryFindStep
        (
        CBattleUnitBase owner,
        IReadOnlyList<CBattleUnitBase> enemies,
        Vector2Int min,
        Vector2Int max,
        out Vector2Int step
        )
    {
        step = owner.Cell;
        _castCells.Clear();

        for (int i = 0; i < enemies.Count; i++)
        {
            CBattleUnitBase enemy = enemies[i];

            if (enemy == null || !enemy.CanBeTargeted)
            {
                continue;
            }

            if (CHeroSkillRule.IsInArea(enemy.Cell - owner.Cell, min, max))
            {
                return false;
            }

            AddCastCells(owner.Field, enemy.Cell, min, max);
        }

        // 거리 0 = 목록에 있는 칸에 정확히 도착
        return owner.Field.PathFinder.TryFindFirstStep(owner.Cell, _castCells, 0, out step);
    }

    /// <summary>
    /// 그 칸에 서면 enemyCell 이 범위에 들어오는 빈 칸을 모두 목록에 넣는다. (전투 그리드 밖은 제외)
    /// </summary>
    private void AddCastCells(CBattleField field, Vector2Int enemyCell, Vector2Int min, Vector2Int max)
    {
        for (int y = min.y; y <= max.y; y++)
        {
            for (int x = min.x; x <= max.x; x++)
            {
                Vector2Int cell = enemyCell - new Vector2Int(x, y);

                if (field.IsEmpty(cell))
                {
                    _castCells.Add(cell);
                }
            }
        }
    }
}
