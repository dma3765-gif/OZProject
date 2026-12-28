using UnityEngine;

/// <summary>
/// XY 평면(2D) 그리드. transform.position 이 좌하단 꼭짓점이다. (그리드가 기울어져도 칸 계산은 그리드 기준 좌표로 한다)
/// </summary>
public class CHeroGrid : MonoBehaviour
{
    // 그리드 종류 (필드 / 대기석)
    public EGridType GridType => _gridType;

    // 가로 칸 수
    public int Width => _width;

    // 세로 칸 수
    public int Height => _height;

    // 월드에서 한 칸의 가로 / 세로 길이 (그리드 배율 포함 → 바닥 그림 칸이 정사각형이 아니어도 맞출 수 있다)
    public Vector2 CellWorldSize => new Vector2(_cellSize * transform.lossyScale.x, _cellSize * transform.lossyScale.y);

    // 현재 배치된 영웅 수
    public int HeroCount => _heroCount;

    [Header("그리드 설정")]
    [SerializeField] private EGridType _gridType = EGridType.Field;
    [SerializeField] private int _width = 7;
    [SerializeField] private int _height = 4;
    [SerializeField] private float _cellSize = 1.0f;

    [Header("디버그")]
    [SerializeField] private Color _gizmoColor = Color.cyan;

    // 칸별 영웅 → 배치 정보의 기준 데이터
    private CHero[,] _heroes;
    private int _heroCount;

    // 칸별 아이템 → 한 칸에는 영웅과 아이템 중 하나만 놓인다
    private CItem[,] _items;
    private int _itemCount;

    /// <summary>
    /// 인스펙터 값을 보정하고 칸 배열을 만든다.
    /// </summary>
    private void Awake()
    {
        _width = Mathf.Max(1, _width);
        _height = Mathf.Max(1, _height);
        _cellSize = Mathf.Max(0.1f, _cellSize);

        _heroes = new CHero[_width, _height];
        _heroCount = 0;

        _items = new CItem[_width, _height];
        _itemCount = 0;
    }

    /// <summary>
    /// 씬 뷰에 그리드 선을 그린다.
    /// </summary>
    private void OnDrawGizmos()
    {
        Gizmos.color = _gizmoColor;

        // 그리드 위치 / 회전(기울기) / 배율까지 반영해서 그린다
        Gizmos.matrix = transform.localToWorldMatrix;
        float sizeX = _width * _cellSize;
        float sizeY = _height * _cellSize;

        for (int x = 0; x <= _width; x++)
        {
            Vector3 start = new Vector3(x * _cellSize, 0f, 0f);
            Gizmos.DrawLine(start, start + new Vector3(0f, sizeY, 0f));
        }

        for (int y = 0; y <= _height; y++)
        {
            Vector3 start = new Vector3(0f, y * _cellSize, 0f);
            Gizmos.DrawLine(start, start + new Vector3(sizeX, 0f, 0f));
        }

        Gizmos.matrix = Matrix4x4.identity;
    }

    /// <summary>
    /// 칸 좌표가 그리드 안인지 확인
    /// </summary>
    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < _width && cell.y >= 0 && cell.y < _height;
    }

    /// <summary>
    /// 월드 좌표를 칸 좌표로 바꾼다. 그리드 밖이면 false (그리드 평면 위의 점이어야 한다 → TryRayToCell 참고)
    /// </summary>
    private bool TryWorldToCell(Vector3 world, out Vector2Int cell)
    {
        // 그리드가 기울어져 있거나 배율이 있어도 그리드 기준 좌표로 계산
        Vector3 local = transform.InverseTransformPoint(world);

        cell = new Vector2Int
            (
            Mathf.FloorToInt(local.x / _cellSize),
            Mathf.FloorToInt(local.y / _cellSize)
            );

        return IsInside(cell);
    }

    /// <summary>
    /// 칸 중앙의 월드 좌표를 구한다.
    /// </summary>
    public Vector3 CellToWorld(Vector2Int cell)
    {
        return transform.TransformPoint(new Vector3((cell.x + 0.5f) * _cellSize, (cell.y + 0.5f) * _cellSize, 0f));
    }

    /// <summary>
    /// 칸 네 꼭짓점의 월드 좌표를 corners 에 담는다. (좌하 → 우하 → 우상 → 좌상)
    /// </summary>
    public void GetCellCorners(Vector2Int cell, Vector3[] corners)
    {
        if (corners == null || corners.Length < 4)
        {
            return;
        }

        float left = cell.x * _cellSize;
        float bottom = cell.y * _cellSize;
        float right = left + _cellSize;
        float top = bottom + _cellSize;

        corners[0] = transform.TransformPoint(new Vector3(left, bottom, 0f));
        corners[1] = transform.TransformPoint(new Vector3(right, bottom, 0f));
        corners[2] = transform.TransformPoint(new Vector3(right, top, 0f));
        corners[3] = transform.TransformPoint(new Vector3(left, top, 0f));
    }

    /// <summary>
    /// 광선이 그리드 평면과 만나는 칸을 구한다. 평면과 만나지 않거나 그리드 밖이면 false
    /// ㄴ 그리드가 기울어져 있으면 화면 좌표 → 칸 변환은 이 방법으로 해야 보이는 칸과 맞는다.
    /// </summary>
    public bool TryRayToCell(Ray ray, out Vector2Int cell)
    {
        cell = default;
        Plane plane = new Plane(transform.rotation * Vector3.forward, transform.position);

        if (!plane.Raycast(ray, out float enter))
        {
            return false;
        }

        return TryWorldToCell(ray.GetPoint(enter), out cell);
    }

    /// <summary>
    /// 칸에 있는 영웅을 반환 없으면 null
    /// </summary>
    public CHero GetHero(Vector2Int cell)
    {
        if (!IsInside(cell))
        {
            return null;
        }

        return _heroes[cell.x, cell.y];
    }

    /// <summary>
    /// 칸에 영웅을 배치하고 위치를 칸 중앙으로 맞춘다.
    /// </summary>
    public void SetHero(Vector2Int cell, CHero hero)
    {
        if (!IsInside(cell) || hero == null)
        {
            return;
        }

        if (_heroes[cell.x, cell.y] == null)
        {
            _heroCount++;
        }

        _heroes[cell.x, cell.y] = hero;
        // 위치를 먼저 옮긴다 → SetCell 에서 판정 영역을 이 위치 기준으로 맞춘다
        hero.transform.position = CellToWorld(cell);
        hero.SetCell(new SCellRef(this, cell));
    }

    /// <summary>
    /// 칸을 비운다 (영웅 오브젝트는 건드리지 않음)
    /// </summary>
    public void ClearCell(Vector2Int cell)
    {
        if (!IsInside(cell) || _heroes[cell.x, cell.y] == null)
        {
            return;
        }

        _heroes[cell.x, cell.y] = null;
        _heroCount--;
    }

    /// <summary>
    /// 칸에 있는 아이템을 반환 없으면 null
    /// </summary>
    public CItem GetItem(Vector2Int cell)
    {
        if (!IsInside(cell))
        {
            return null;
        }

        return _items[cell.x, cell.y];
    }

    /// <summary>
    /// 칸에 아이템을 놓고 위치를 칸 중앙으로 맞춘다.
    /// </summary>
    public void SetItem(Vector2Int cell, CItem item)
    {
        if (!IsInside(cell) || item == null)
        {
            return;
        }

        if (_items[cell.x, cell.y] == null)
        {
            _itemCount++;
        }

        _items[cell.x, cell.y] = item;
        // 위치를 먼저 옮긴다 → SetCell 에서 판정 영역을 이 위치 기준으로 맞춘다
        item.transform.position = CellToWorld(cell);
        item.SetCell(new SCellRef(this, cell));
    }

    /// <summary>
    /// 칸의 아이템을 비운다 (아이템 오브젝트는 건드리지 않음)
    /// </summary>
    public void ClearItem(Vector2Int cell)
    {
        if (!IsInside(cell) || _items[cell.x, cell.y] == null)
        {
            return;
        }

        _items[cell.x, cell.y] = null;
        _itemCount--;
    }

    /// <summary>
    /// 영웅도 아이템도 없는 칸 수
    /// </summary>
    public int GetEmptyCellCount()
    {
        return _width * _height - _heroCount - _itemCount;
    }

    /// <summary>
    /// 앞쪽(아래 줄, 왼쪽)부터 빈 칸(영웅 / 아이템 모두 없음)을 찾는다.
    /// </summary>
    public bool TryFindEmptyCell(out Vector2Int cell)
    {
        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                if (_heroes[x, y] != null || _items[x, y] != null)
                {
                    continue;
                }

                cell = new Vector2Int(x, y);
                return true;
            }
        }

        cell = default;
        return false;
    }
}