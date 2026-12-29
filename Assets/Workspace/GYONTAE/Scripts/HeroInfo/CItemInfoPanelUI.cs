using System;
using UnityEngine;

/// <summary>
/// 아이템 정보창. 내용 표시는 영웅 정보창의 아이템 줄(CHeroInfoItemRowUI)을 그대로 쓰고, 창 위치와 여닫기만 맡는다.
/// </summary>
[RequireComponent(typeof(CHeroInfoItemRowUI))]
public class CItemInfoPanelUI : MonoBehaviour, IInfoPanel
{
    // 빼기 버튼 클릭 → 실제 해제는 창을 연 쪽(CBattleItemInfoOpener)이 처리
    public event Action OnUnequipClicked;

    [Header("내용")]
    [SerializeField] private CHeroInfoItemRowUI _content;

    [Header("위치")]
    [SerializeField] private float _sideGap = 10f;    // 클릭한 아이템과 창 사이 간격 (캔버스 단위)

    /// <summary>
    /// 빼기 버튼 알림을 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (_content != null)
        {
            _content.OnUnequipClicked += HandleUnequip;
        }
    }

    /// <summary>
    /// 빼기 버튼 알림 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_content != null)
        {
            _content.OnUnequipClicked -= HandleUnequip;
        }
    }

    /// <summary>
    /// 아이템 정보를 채우고, 아이템의 화면 영역 옆에 창을 연다.
    /// </summary>
    public void Show(CItem item, bool canUnequip, Rect screenRect)
    {
        if (_content == null || item == null || item.Data == null)
        {
            return;
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        _content.Show(item, canUnequip);

        RectTransform panel = (RectTransform)transform;
        CPanelPlacement.PlaceBeside(panel, panel.rect.width, screenRect, _sideGap);
    }

    /// <summary>
    /// 창을 닫는다.
    /// </summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 빼기 버튼 클릭을 밖으로 알린다.
    /// </summary>
    private void HandleUnequip(CHeroInfoItemRowUI row)
    {
        OnUnequipClicked?.Invoke();
    }
}
