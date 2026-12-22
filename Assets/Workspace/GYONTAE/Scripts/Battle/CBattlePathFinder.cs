using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 그리드에서 빈 칸으로 이어진 가장 짧은 길을 찾는다. (너비 우선 탐색, BFS)
/// ㄴ 전투 그리드(CBattleField)는 칸에 누가 서 있는지만 알고, 길 찾기 규칙은 여기서 맡는다.
/// </summary>
public class CBattlePathFinder
{
    // 한 칸씩 넘어가는 상하좌우 4방향
    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.right,
        Vector2Int.left,
        Vector2Int.up,
        Vector2Int.down
    };

    private readonly CBattleField _field;

    // 탐색 버퍼 (매번 새로 만들지 않게)
    //  ㄴ _visitMark : 이번 탐색 번호와 같으면 이미 지나간 칸
    //  ㄴ _firstStep : 출발 칸에서 그 칸까지 가는 길의 첫 칸
    private readonly int[,] _visitMark;
    private readonly Vector2Int[,] _firstStep;
    private readonly Queue<Vector2Int> _searchQueue = new Queue<Vector2Int>();
    private int _searchId;

    /// <summary>
    /// 전투 그리드 크기에 맞춰 탐색 버퍼를 만든다.
    /// </summary>
    public CBattlePathFinder(CBattleField field)
    {
        _field = field;
        _visitMark = new int[field.Width, field.Height];
        _firstStep = new Vector2Int[field.Width, field.Height];
    }

    /// <summary>
    /// 빈 칸만 밟고 가서 goals 중 하나와의 거리(가로 / 세로 차이 중 큰 값)가 range 이하인 칸까지 가는 가장 짧은 길을 찾고,
    /// 그 길의 첫 칸을 돌려준다. 갈 수 있는 길이 없으면 false
    /// ㄴ 가까운 칸부터 퍼져 나가므로 처음 만난 도착 칸이 가장 짧은 길이다.
    /// ㄴ 아군 / 적이 서 있는 칸은 벽으로 본다 → 앞이 막히면 옆으로 돌아가는 길을 찾는다.
    /// </summary>
    public bool TryFindFirstStep(Vector2Int from, IReadOnlyList<Vector2Int> goals, int range, out Vector2Int firstStep)
    {
        firstStep = from;

        if (goals == null || goals.Count == 0 || !_field.IsInside(from))
        {
            return false;
        }

        _searchId++;
        _searchQueue.Clear();
        _visitMark[from.x, from.y] = _searchId;

        // 출발 칸의 이웃은 자기 자신이 첫 칸
        for (int i = 0; i < Directions.Length; i++)
        {
            Vector2Int next = from + Directions[i];

            if (!_field.IsEmpty(next))
            {
                continue;
            }

            Visit(next, next);
        }

        while (_searchQueue.Count > 0)
        {
            Vector2Int cell = _searchQueue.Dequeue();

            if (IsNearAny(cell, goals, range))
            {
                firstStep = _firstStep[cell.x, cell.y];
                return true;
            }

            for (int i = 0; i < Directions.Length; i++)
            {
                Vector2Int next = cell + Directions[i];

                if (!_field.IsEmpty(next) || _visitMark[next.x, next.y] == _searchId)
                {
                    continue;
                }

                Visit(next, _firstStep[cell.x, cell.y]);
            }
        }

        return false;
    }

    /// <summary>
    /// 칸을 지나간 것으로 표시하고, 그 칸까지 가는 길의 첫 칸을 기록한 뒤 탐색 대기열에 넣는다.
    /// </summary>
    private void Visit(Vector2Int cell, Vector2Int firstStep)
    {
        _visitMark[cell.x, cell.y] = _searchId;
        _firstStep[cell.x, cell.y] = firstStep;
        _searchQueue.Enqueue(cell);
    }

    /// <summary>
    /// 칸이 goals 중 하나와 range 칸 이내인지 (대각선도 1칸)
    /// </summary>
    private static bool IsNearAny(Vector2Int cell, IReadOnlyList<Vector2Int> goals, int range)
    {
        for (int i = 0; i < goals.Count; i++)
        {
            Vector2Int diff = goals[i] - cell;

            if (Mathf.Max(Mathf.Abs(diff.x), Mathf.Abs(diff.y)) <= range)
            {
                return true;
            }
        }

        return false;
    }
}
