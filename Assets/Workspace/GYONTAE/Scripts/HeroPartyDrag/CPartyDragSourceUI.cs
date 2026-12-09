using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 파티 화면에서 영웅을 끌 수 있는 UI(영웅 카드 / 파티 슬롯) 공통 처리.
/// 좌클릭 드래그와 우클릭 해제를 CPartyManagerUI 에 전달만 한다.
/// </summary>
public abstract class CPartyDragSourceUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    #region 속성

    // 표시 중인 영웅 (없으면 null)
    public CDataSO_Object_Player Data => _data;

    // 입력을 전달할 매니저
    protected CPartyManagerUI Manager => _manager;

    // 드래그를 시작한 슬롯 번호 (영웅 목록이면 -1)
    protected abstract int DragFromSlot { get; }

    #endregion

    #region 내부 변수

    private CPartyManagerUI _manager;
    private CDataSO_Object_Player _data;

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 영웅이 있을 때 좌클릭 드래그를 시작한다.
    /// </summary>
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_manager == null || _data == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        _manager.BeginDrag(_data, DragFromSlot, eventData);
    }

    /// <summary>
    /// 드래그 중 → 매니저에 전달
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (_manager == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        _manager.UpdateDrag(eventData);
    }

    /// <summary>
    /// 드래그 종료 → 매니저에 전달
    /// </summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (_manager == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        _manager.EndDrag();
    }

    /// <summary>
    /// 우클릭 → 이 영웅을 파티에서 해제한다.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (_manager == null || _data == null || eventData.button != PointerEventData.InputButton.Right)
        {
            return;
        }

        _manager.RemoveFromParty(_data);
    }

    #endregion

    #region 커스텀 메소드 (Private)

    /// <summary>
    /// 입력을 전달할 매니저를 연결한다.
    /// </summary>
    protected void SetManager(CPartyManagerUI manager)
    {
        _manager = manager;
    }

    /// <summary>
    /// 표시 / 드래그할 영웅을 바꾼다.
    /// </summary>
    protected void SetHeroData(CDataSO_Object_Player data)
    {
        _data = data;
    }

    #endregion
}
