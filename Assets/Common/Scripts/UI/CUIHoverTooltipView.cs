using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 위치에 툴팁을 표시
/// </summary>
public sealed class CUIHoverTooltipView : MonoBehaviour
{
    #region 인스펙터

    [SerializeField] private RectTransform _panelRect;
    [SerializeField] private TMP_Text _contentText;
    [SerializeField] private RectTransform _canvasRect;
    [SerializeField] private Vector2 _pointerOffset = new Vector2(18f, 18f);
    [SerializeField] private Vector2 _edgePadding = new Vector2(12f, 12f);
    private bool _requestedVisible;

    #endregion

    #region 이벤트 함수

    private void Awake()
    {
        if (_panelRect == null)
        {
            _panelRect = transform as RectTransform;
        }

        if (_canvasRect == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            _canvasRect = canvas != null ? canvas.transform as RectTransform : null;
        }

        if (!_requestedVisible)
        {
            Hide();
        }
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 화면 좌표에 툴팁을 표시
    /// </summary>
    public void Show(string content, Vector2 screenPosition, Camera eventCamera)
    {
        if (_panelRect == null || _contentText == null || string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        _contentText.text = content;
        _requestedVisible = true;
        _panelRect.gameObject.SetActive(true);
        _panelRect.SetAsLastSibling();

        Canvas tooltipCanvas = _canvasRect != null ? _canvasRect.GetComponentInParent<Canvas>() : null;
        Canvas rootCanvas = tooltipCanvas != null ? tooltipCanvas.rootCanvas : null;
        Camera projectionCamera = rootCanvas == null ? eventCamera :
            rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera ?? eventCamera;

        if (_canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPosition, projectionCamera, out Vector2 localPosition))
        {
            Vector2 desiredPosition = localPosition + _pointerOffset;
            Vector2 panelSize = _panelRect.rect.size;
            Rect canvasBounds = _canvasRect.rect;

            // 경계를 벗어나지 않도록 피벗과 여백(_edgePadding)을 고려
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, canvasBounds.xMin + panelSize.x * _panelRect.pivot.x + _edgePadding.x, canvasBounds.xMax - panelSize.x * (1f - _panelRect.pivot.x) - _edgePadding.x);
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, canvasBounds.yMin + panelSize.y * _panelRect.pivot.y + _edgePadding.y, canvasBounds.yMax - panelSize.y * (1f - _panelRect.pivot.y) - _edgePadding.y);
            _panelRect.anchoredPosition = desiredPosition;
        }
    }

    /// <summary>
    /// 툴팁 내용을 변경
    /// </summary>
    public void SetContent(string content)
    {
        if (_contentText != null)
        {
            _contentText.text = content;
        }
    }

    /// <summary>
    /// 툴팁 숨김
    /// </summary>
    public void Hide()
    {
        _requestedVisible = false;
        if (_panelRect != null)
        {
            _panelRect.gameObject.SetActive(false);
        }
    }

    #endregion
}
