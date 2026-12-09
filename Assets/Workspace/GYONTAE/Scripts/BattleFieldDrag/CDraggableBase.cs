using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 보드 위 오브젝트(영웅 / 아이템) 드래그 입력 공통 처리.
/// EventSystem 드래그 입력을 받아 보드에 전달만 하고, 판정 / 실행은 각 보드가 한다.
/// </summary>
public abstract class CDraggableBase : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    #region 내부 변수

    // 이 오브젝트가 드래그를 시작했는지 (보드가 시작을 허락했을 때만 true)
    private bool _isDragging;

    #endregion

    #region 이벤트

    /// <summary>
    /// 드래그 중 비활성화되면 (포커스 상실, 파괴 등) 드래그를 취소한다.
    /// </summary>
    protected virtual void OnDisable()
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;

        if (HasBoard)
        {
            CancelDrag();
        }
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 드래그 시작. 왼쪽 버튼만 허용한다.
    /// </summary>
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !HasBoard)
        {
            return;
        }

        _isDragging = TryBeginDrag();
    }

    /// <summary>
    /// 드래그 중 포인터 위치를 보드에 전달한다.
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging)
        {
            return;
        }

        UpdateDrag(eventData.position);
    }

    /// <summary>
    /// 드래그 종료 위치를 보드에 전달한다.
    /// </summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        EndDrag(eventData.position);
    }

    #endregion

    #region 커스텀 메소드 (Private)

    // 입력을 전달할 보드가 연결되어 있는지
    protected abstract bool HasBoard { get; }

    /// <summary>
    /// 보드에 드래그 시작을 요청한다. 거절되면 false
    /// </summary>
    protected abstract bool TryBeginDrag();

    /// <summary>
    /// 보드에 드래그 중 포인터 위치를 전달한다.
    /// </summary>
    protected abstract void UpdateDrag(Vector2 screenPosition);

    /// <summary>
    /// 보드에 드래그 종료 위치를 전달한다.
    /// </summary>
    protected abstract void EndDrag(Vector2 screenPosition);

    /// <summary>
    /// 보드에 드래그 취소를 요청한다.
    /// </summary>
    protected abstract void CancelDrag();

    #endregion
}
