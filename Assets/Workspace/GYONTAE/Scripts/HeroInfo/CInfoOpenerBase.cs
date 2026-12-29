using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 월드 오브젝트를 클릭(누른 자리에서 그대로 뗌)하면 정보창을 여는 공통 처리. (영웅 / 몬스터 / 아이템)
/// ㄴ 정보창 생성 / 클릭과 드래그 구분 / UI 위 클릭 무시를 맡고, 무엇을 찾고 어떻게 열지는 자식이 정한다.
/// </summary>
public abstract class CInfoOpenerBase<TTarget, TPanel> : MonoBehaviour
    where TTarget : Component
    where TPanel : MonoBehaviour, IInfoPanel
{
    [Header("정보창")]
    [SerializeField] private TPanel _panelPrefab;
    [SerializeField] private Canvas _canvas;          // 정보창을 만들 캔버스

    [Header("클릭 판정")]
    [SerializeField] private float _clickMoveLimit = 10f;     // 이 거리(px)보다 움직이면 드래그로 본다
    [SerializeField] private bool _closeOnEmptyClick = true;  // 빈 곳 클릭 시 닫기

    // 만들어 둔 정보창 (프리팹 / 캔버스가 비어 있으면 null)
    protected TPanel Panel => _panel;

    private TPanel _panel;
    private TTarget _pressedTarget;
    private Vector2 _pressPosition;
    private bool _isPressed;

    // UI 위 클릭 판정 결과 버퍼
    private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

    /// <summary>
    /// 정보창을 미리 만들어 숨겨 둔다.
    /// </summary>
    protected virtual void Awake()
    {
        if (_panelPrefab == null || _canvas == null)
        {
            Debug.LogWarning($"[{GetType().Name}] 정보창 프리팹 / 캔버스 참조가 비어 있습니다.", this);
            return;
        }

        _panel = Instantiate(_panelPrefab, _canvas.transform, false);
        _panel.Hide();
    }

    /// <summary>
    /// 클릭을 판정하고, 자식의 매 프레임 처리를 부른다.
    /// </summary>
    private void Update()
    {
        if (_panel == null)
        {
            return;
        }

        HandleClick();
        OnTick();
    }

    /// <summary>
    /// 누를 때 대상을 기억하고, 같은 대상 위에서 거의 움직이지 않고 떼면 클릭으로 본다.
    /// </summary>
    private void HandleClick()
    {
        if (Input.GetMouseButtonDown(0))
        {
            // UI 위(정보창, 버튼 등) 클릭은 무시
            _isPressed = !IsPointerOverUI(Input.mousePosition);
            _pressedTarget = _isPressed ? FindTarget(Input.mousePosition) : null;
            _pressPosition = Input.mousePosition;
        }

        if (!Input.GetMouseButtonUp(0) || !_isPressed)
        {
            return;
        }

        _isPressed = false;

        if (Vector2.Distance(_pressPosition, Input.mousePosition) > _clickMoveLimit)
        {
            return;
        }

        TTarget target = FindTarget(Input.mousePosition);

        if (target == null || target != _pressedTarget)
        {
            if (_closeOnEmptyClick)
            {
                OnEmptyClicked();
            }

            return;
        }

        OnTargetClicked(target);
    }

    /// <summary>
    /// 화면 위치 아래의 클릭 대상을 찾는다. 없으면 null
    /// </summary>
    protected abstract TTarget FindTarget(Vector2 screenPosition);

    /// <summary>
    /// 대상을 클릭했을 때 정보창을 연다.
    /// </summary>
    protected abstract void OnTargetClicked(TTarget target);

    /// <summary>
    /// 빈 곳을 클릭했을 때. 기본은 정보창을 닫는다.
    /// </summary>
    protected virtual void OnEmptyClicked()
    {
        _panel.Hide();
    }

    /// <summary>
    /// 정보창이 있을 때 매 프레임 추가로 할 일 (열린 창 갱신 등)
    /// </summary>
    protected virtual void OnTick()
    {
        // Do Nothing
    }

    /// <summary>
    /// 화면 위치로 2D 콜라이더를 모두 찾는다. (카메라가 없으면 빈 배열)
    /// </summary>
    protected static RaycastHit2D[] RaycastAll(Vector2 screenPosition, LayerMask layer)
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            return System.Array.Empty<RaycastHit2D>();
        }

        return Physics2D.GetRayIntersectionAll(camera.ScreenPointToRay(screenPosition), 100f, layer);
    }

    /// <summary>
    /// 포인터 아래 맨 앞에 UI(캔버스 그래픽)가 있는지 여부.
    /// ㄴ Physics2DRaycaster 가 있는 씬은 월드 오브젝트 위도 "EventSystem 오브젝트 위"로 잡히므로, 맨 앞 결과의 종류를 본다.
    /// </summary>
    private bool IsPointerOverUI(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null)
        {
            return false;
        }

        PointerEventData pointer = new PointerEventData(eventSystem) { position = screenPosition };
        _uiHits.Clear();
        eventSystem.RaycastAll(pointer, _uiHits);

        // 결과는 앞에 보이는 순서로 정렬된다 → 맨 앞이 UI 일 때만 UI 클릭 (뒤에 깔린 배경 UI 는 무시)
        return _uiHits.Count > 0 && _uiHits[0].module is GraphicRaycaster;
    }
}
