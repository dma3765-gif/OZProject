using UnityEngine;

/// <summary>
/// 전투용 논리 그리드. 아군 필드 + 몬스터 영역을 가로로 이어 붙인 칸 배열이며, 한 칸에 유닛 하나만 설 수 있다.
/// (몬스터 영역이 아군 필드 바로 오른쪽에 붙어 있다고 가정)
/// </summary>
public class CBattleField
{
    // 몬스터 영역이 시작되는 x (= 아군 필드 가로 칸 수)
    public int MonsterStartX => _monsterStartX;

    // 전체 가로 / 세로 칸 수
    public int Width => _width;
    public int Height => _height;

    // 칸의 기울기 / 월드 크기 (칸을 바닥에 그릴 때)
    public Quaternion CellRotation => _fieldGrid.transform.rotation;
    public Vector2 CellWorldSize => _fieldGrid.CellWorldSize;

    // 빈 칸으로 이어진 길 찾기 (유닛 이동용)
    public CBattlePathFinder PathFinder => _pathFinder;

    // 유닛 배치가 바뀔 때마다 1씩 커지는 번호 → 번호가 같으면 길 찾기 결과도 같다
    public int LayoutVersion => _layoutVersion;

    private readonly CHeroGrid _fieldGrid;
    private readonly int _width;
    private readonly int _height;
    private readonly int _monsterStartX;
    private readonly int _fieldHeight;     // 아군 필드 세로 칸 수
    private readonly int _monsterHeight;   // 몬스터 영역 세로 칸 수
    private readonly CBattleUnitBase[,] _units;
    private readonly CBattlePathFinder _pathFinder;
    private int _layoutVersion;

    /// <summary>
    /// 아군 필드 좌하단을 원점으로 두 그리드를 이어 붙인다.
    /// </summary>
    public CBattleField(CHeroGrid fieldGrid, CHeroGrid monsterArea)
    {
        _fieldGrid = fieldGrid;
        _monsterStartX = fieldGrid.Width;
        _width = fieldGrid.Width + monsterArea.Width;
        _height = Mathf.Max(fieldGrid.Height, monsterArea.Height);
        _fieldHeight = fieldGrid.Height;
        _monsterHeight = monsterArea.Height;
        _units = new CBattleUnitBase[_width, _height];
        _pathFinder = new CBattlePathFinder(this);
    }

    /// <summary>
    /// 칸 좌표가 전투 그리드 안인지 확인
    /// ㄴ 두 그리드 세로 칸 수가 다르면 낮은 쪽 위 칸은 없는 칸 → 바깥으로 본다 (그쪽으로 걷지 않게)
    /// </summary>
    public bool IsInside(Vector2Int cell)
    {
        if (cell.x < 0 || cell.x >= _width || cell.y < 0)
        {
            return false;
        }

        int columnHeight = cell.x < _monsterStartX ? _fieldHeight : _monsterHeight;
        return cell.y < columnHeight;
    }

    /// <summary>
    /// 그리드 안이면서 아무도 서 있지 않은 칸인지 확인
    /// </summary>
    public bool IsEmpty(Vector2Int cell)
    {
        return IsInside(cell) && _units[cell.x, cell.y] == null;
    }

    /// <summary>
    /// 칸에 유닛을 세운다.
    /// </summary>
    public void SetUnit(Vector2Int cell, CBattleUnitBase unit)
    {
        if (!IsInside(cell))
        {
            return;
        }

        _units[cell.x, cell.y] = unit;
        _layoutVersion++;
    }

    /// <summary>
    /// 칸을 비운다. 다른 유닛이 이미 들어온 칸이면 건드리지 않는다.
    /// </summary>
    public void ClearCell(Vector2Int cell, CBattleUnitBase unit)
    {
        if (!IsInside(cell) || _units[cell.x, cell.y] != unit)
        {
            return;
        }

        _units[cell.x, cell.y] = null;
        _layoutVersion++;
    }

    /// <summary>
    /// 칸 중앙의 월드 좌표를 구한다.
    /// </summary>
    public Vector3 CellToWorld(Vector2Int cell)
    {
        // 몬스터 영역은 필드 오른쪽에 이어진다 → 필드 그리드 기준(기울기 포함)으로 계산
        return _fieldGrid.CellToWorld(cell);
    }

    /// <summary>
    /// 몬스터 영역 기준 칸을 전투 그리드 칸으로 바꾼다.
    /// </summary>
    public Vector2Int MonsterCellToBattle(Vector2Int monsterCell)
    {
        return new Vector2Int(monsterCell.x + _monsterStartX, monsterCell.y);
    }

    /// <summary>
    /// minX 이상 영역에서 기준 칸과 가장 가까운 빈 칸을 찾는다. 없으면 false
    /// </summary>
    public bool TryFindNearestEmpty(Vector2Int from, int minX, out Vector2Int result)
    {
        result = from;
        int bestSqr = int.MaxValue;

        for (int y = 0; y < _height; y++)
        {
            for (int x = Mathf.Max(0, minX); x < _width; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);

                if (!IsEmpty(cell))
                {
                    continue;
                }

                int sqr = (cell - from).sqrMagnitude;

                if (sqr >= bestSqr)
                {
                    continue;
                }

                bestSqr = sqr;
                result = cell;
            }
        }

        return bestSqr != int.MaxValue;
    }
}