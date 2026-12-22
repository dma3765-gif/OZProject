using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 영웅을 끌어다 놓으면 판매하는 UI 구역 (휴지통). 영웅 보드에 드롭 구역으로 등록하고, 판매 규칙 / 가격은 CHeroSeller 에 맡긴다.
/// ㄴ 휴지통 그림이 생기면 _icon 에 넣으면 된다. 지금은 글자로 임시 표시
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class CHeroSellZone : MonoBehaviour, IHeroDropZone
{
    [Header("참조 (비어 있으면 씬에서 찾음)")]
    [SerializeField] private CHeroBoard _board;
    [SerializeField] private CHeroSeller _seller;

    [Header("표시")]
    [SerializeField] private Image _background;
    [SerializeField] private Image _icon;               // 휴지통 그림 (없으면 숨김)
    [SerializeField] private TMP_Text _label;
    [SerializeField] private string _idleText = "판매\n<size=70%>영웅을 끌어다 놓기</size>";
    [SerializeField] private Color _idleColor = new Color(0.35f, 0.12f, 0.14f, 0.55f);
    [SerializeField] private Color _sellColor = new Color(0.85f, 0.2f, 0.22f, 0.85f);
    [SerializeField] private Color _blockedColor = new Color(0.3f, 0.3f, 0.3f, 0.85f);

    private RectTransform _rect;
    private Canvas _canvas;
    private bool _isRegistered;

    /// <summary>
    /// 영역 / 캔버스를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _rect = (RectTransform)transform;
        _canvas = GetComponentInParent<Canvas>();

        if (_background == null)
        {
            _background = GetComponent<Image>();
        }
    }

    /// <summary>
    /// 다시 켜질 때 보드에 등록한다. (처음 켜질 때는 참조를 찾은 뒤 Start 에서)
    /// </summary>
    private void OnEnable()
    {
        Register();
    }

    /// <summary>
    /// 비어 있는 참조를 찾고 보드에 등록한 뒤 기본 표시로 둔다.
    /// </summary>
    private void Start()
    {
        if (_board == null)
        {
            _board = FindFirstObjectByType<CHeroBoard>();
        }

        if (_seller == null)
        {
            _seller = FindFirstObjectByType<CHeroSeller>();
        }

        if (_board == null || _seller == null)
        {
            Debug.LogWarning("[CHeroSellZone] 영웅 보드 / 판매기를 찾지 못해 판매 구역이 동작하지 않습니다.", this);
        }

        if (_icon != null)
        {
            _icon.enabled = _icon.sprite != null;
        }

        Register();
        SetHover(null, false);
    }

    /// <summary>
    /// 꺼질 때 보드 등록을 푼다.
    /// </summary>
    private void OnDisable()
    {
        if (_board != null)
        {
            _board.UnregisterDropZone(this);
        }

        _isRegistered = false;
    }

    /// <summary>
    /// 화면 좌표가 이 구역 위인지
    /// </summary>
    public bool ContainsScreenPoint(Vector2 screenPosition)
    {
        // 오버레이 캔버스는 카메라 없이 판정한다
        Camera uiCamera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
        return isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint(_rect, screenPosition, uiCamera);
    }

    /// <summary>
    /// 지금 팔 수 있는 영웅인지 (전투 중 필드 영웅 등은 판매기가 막는다)
    /// </summary>
    public bool CanAccept(CHero hero)
    {
        return _seller != null && _seller.CanSell(hero);
    }

    /// <summary>
    /// 영웅을 판매한다.
    /// </summary>
    public void Accept(CHero hero)
    {
        if (_seller != null)
        {
            _seller.TrySell(hero);
        }
    }

    /// <summary>
    /// 드래그 중인 영웅이 올라오면 판매 가격 / 판매 불가를 보여 주고, 벗어나면 기본 표시로 돌린다.
    /// </summary>
    public void SetHover(CHero hero, bool isOver)
    {
        if (hero == null || !isOver)
        {
            SetView(_idleColor, _idleText);
            return;
        }

        if (CanAccept(hero))
        {
            SetView(_sellColor, $"판매\n<size=70%>은화 +{_seller.GetSellPrice(hero)}</size>");
            return;
        }

        string reason = _seller != null ? _seller.GetBlockReason(hero) : "판매기 없음";
        SetView(_blockedColor, $"판매 불가\n<size=70%>{reason}</size>");
    }

    /// <summary>
    /// 보드에 드롭 구역으로 등록한다. (한 번만)
    /// </summary>
    private void Register()
    {
        if (_isRegistered || _board == null)
        {
            return;
        }

        _board.RegisterDropZone(this);
        _isRegistered = true;
    }

    /// <summary>
    /// 배경색과 글자를 바꾼다.
    /// </summary>
    private void SetView(Color color, string text)
    {
        if (_background != null)
        {
            _background.color = color;
        }

        if (_label != null)
        {
            _label.SetText(text);
        }
    }
}
