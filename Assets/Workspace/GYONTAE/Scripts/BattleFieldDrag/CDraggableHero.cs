using UnityEngine;

/// <summary>
/// 영웅 드래그 입력을 보드에 전달한다. (입력 공통 처리는 CDraggableBase, 판정 / 실행은 CHeroBoard)
/// </summary>
[RequireComponent(typeof(CHero))]
public class CDraggableHero : CDraggableBase
{
    private CHero _hero;

    // 입력을 전달할 보드가 연결되어 있는지
    protected override bool HasBoard => _hero.Board != null;

    /// <summary>
    /// 영웅 컴포넌트를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
    }

    /// <summary>
    /// 보드에 드래그 시작을 요청한다.
    /// </summary>
    protected override bool TryBeginDrag()
    {
        return _hero.Board.TryBeginDrag(_hero);
    }

    /// <summary>
    /// 보드에 드래그 중 포인터 위치를 전달한다.
    /// </summary>
    protected override void UpdateDrag(Vector2 screenPosition)
    {
        _hero.Board.UpdateDrag(_hero, screenPosition);
    }

    /// <summary>
    /// 보드에 드래그 종료 위치를 전달한다.
    /// </summary>
    protected override void EndDrag(Vector2 screenPosition)
    {
        _hero.Board.EndDrag(_hero, screenPosition);
    }

    /// <summary>
    /// 보드에 드래그 취소를 요청한다.
    /// </summary>
    protected override void CancelDrag()
    {
        _hero.Board.CancelDrag(_hero);
    }
}
