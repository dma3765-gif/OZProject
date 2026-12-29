using UnityEngine;

public enum EGridType
{
    None = 0,
    Field,
    Bench
}

public enum EDropResult
{
    None = 0,
    Return,
    Move,
    Swap,
    Merge,
    Equip      // 아이템을 영웅 빈 슬롯에 장착
}

/// <summary>
/// 어느 그리드의 어느 칸인지 가리키는 값
/// </summary>
public struct SCellRef
{
    public CHeroGrid Grid;
    public Vector2Int Cell;

    // 그리드가 지정되어 있는지 여부
    public bool IsValid => Grid != null;

    /// <summary>
    /// 그리드와 칸 좌표로 생성
    /// </summary>
    public SCellRef(CHeroGrid grid, Vector2Int cell)
    {
        Grid = grid;
        Cell = cell;
    }

    /// <summary>
    /// 같은 그리드의 같은 칸인지 비교
    /// </summary>
    public bool IsSame(SCellRef other)
    {
        return Grid == other.Grid && Cell == other.Cell;
    }
}

/// <summary>
/// 보드 위 오브젝트(영웅 / 아이템) 정렬 / 드래그 연출 공용 값
/// </summary>
public static class CBoardSorting
{
    // 줄 하나당 정렬 차이 → 아래 줄일수록 앞에 보인다
    private const int SortingPerRow = 10;

    // 스킬 / 소환 이펙트 정렬 순서 → 유닛 위, 투사체(800) / 체력바(900) 아래
    public const int EffectOrder = 700;

    // 드래그 중 영웅 정렬 순서 (항상 맨 위)
    public const int HeroDragOrder = 1000;

    // 드래그 중 아이템 정렬 순서 (영웅 드래그보다도 위)
    public const int ItemDragOrder = 1100;

    // 드래그 중 확대 비율
    public const float DragScale = 1.15f;

    /// <summary>
    /// 칸 위치 기준 정렬 순서. 아래 줄(작은 y)일수록 큰 값
    /// </summary>
    public static int GetRowOrder(SCellRef cell)
    {
        return (cell.Grid.Height - cell.Cell.y) * SortingPerRow;
    }
}

/// <summary>
/// 영웅 합성을 추가로 막을 수 있는 규칙 (CHeroBoard.RegisterMergeRule 로 등록)
/// </summary>
public interface IHeroMergeRule
{
    /// <summary>
    /// dragged 를 target 에 합성해도 되는지
    /// </summary>
    bool CanMerge(CHero dragged, CHero target);
}

/// <summary>
/// 칸이 아닌 곳(판매 휴지통 등)에 영웅을 놓을 수 있게 하는 드롭 구역. 영웅 보드에 등록하면 칸보다 먼저 판정한다.
/// </summary>
public interface IHeroDropZone
{
    /// <summary>
    /// 화면 좌표가 이 구역 위인지
    /// </summary>
    bool ContainsScreenPoint(Vector2 screenPosition);

    /// <summary>
    /// 이 영웅을 받을 수 있는지
    /// </summary>
    bool CanAccept(CHero hero);

    /// <summary>
    /// 영웅을 놓았을 때 처리. 영웅은 원래 칸으로 돌아간 상태로 넘어온다.
    /// </summary>
    void Accept(CHero hero);

    /// <summary>
    /// 드래그 중인 영웅이 구역 위에 올라왔는지 표시한다. (hero 가 null 이면 표시 끄기)
    /// </summary>
    void SetHover(CHero hero, bool isOver);
}
