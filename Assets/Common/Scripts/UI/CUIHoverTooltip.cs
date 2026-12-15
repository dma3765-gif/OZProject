using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 포인터 진입 시 공용 툴팁 표시
/// </summary>
public sealed class CUIHoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    #region 인스펙터

    [SerializeField] private CUIHoverTooltipView _tooltipView;
    [SerializeField, TextArea] private string _content;

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 동적으로 제공할 툴팁 데이터 설정
    /// </summary>
    public void SetTooltip(CUIHoverTooltipView tooltipView)
    {
        _tooltipView = tooltipView;
    }

    /// <summary>
    /// 고정 툴팁 문구 설정
    /// </summary>
    public void SetContent(string content)
    {
        _content = content;
        if (_tooltipView != null && _tooltipView.gameObject.activeSelf)
        {
            _tooltipView.SetContent(_content);
        }
    }

    /// <summary>
    /// 포인터 진입 시 툴팁 표시
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        RefreshAndShow(eventData);
    }

    /// <summary>
    /// 포인터 이탈 시 툴팁 숨김
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (_tooltipView != null)
        {
            _tooltipView.Hide();
        }
    }

    #endregion

    #region 커스텀 메소드 (Private)

    /// <summary>
    /// 파생 클래스가 동적 문구를 제공
    /// </summary>
    private string GetTooltipContent()
    {
        return _content;
    }

    #endregion

    #region 커스텀 메소드 (Private)

    private void RefreshAndShow(PointerEventData eventData)
    {
        if (_tooltipView == null)
        {
            return;
        }

        string content = GetTooltipContent();
        _tooltipView.Show(content, eventData.position, eventData.enterEventCamera);
    }

    #endregion
}
