using UnityEngine;

/// <summary>
/// 아이템 드래그 입력을 보드에 전달한다. (입력 공통 처리는 CDraggableBase, 판정 / 실행은 CItemBoard)
/// </summary>
[RequireComponent(typeof(CItem))]
public class CDraggableItem : CDraggableBase
{
    private CItem _item;

    // 입력을 전달할 보드가 연결되어 있는지
    protected override bool HasBoard => _item.Board != null;

    /// <summary>
    /// 아이템 컴포넌트를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _item = GetComponent<CItem>();
    }

    /// <summary>
    /// 보드에 드래그 시작을 요청한다.
    /// </summary>
    protected override bool TryBeginDrag()
    {
        return _item.Board.TryBeginItemDrag(_item);
    }

    /// <summary>
    /// 보드에 드래그 중 포인터 위치를 전달한다.
    /// </summary>
    protected override void UpdateDrag(Vector2 screenPosition)
    {
        _item.Board.UpdateItemDrag(_item, screenPosition);
    }

    /// <summary>
    /// 보드에 드래그 종료 위치를 전달한다.
    /// </summary>
    protected override void EndDrag(Vector2 screenPosition)
    {
        _item.Board.EndItemDrag(_item, screenPosition);
    }

    /// <summary>
    /// 보드에 드래그 취소를 요청한다.
    /// </summary>
    protected override void CancelDrag()
    {
        _item.Board.CancelItemDrag(_item);
    }
}
