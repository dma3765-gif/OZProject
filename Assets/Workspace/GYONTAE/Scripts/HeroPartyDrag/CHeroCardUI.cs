using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 영웅 목록 카드. 드래그 / 우클릭 전달은 CPartyDragSourceUI, 파티에 있는 영웅은 흐리게 표시한다.
/// </summary>
public class CHeroCardUI : CPartyDragSourceUI
{
    [Header("UI 참조")]
    [SerializeField] private Image _icon;
    [SerializeField] private Text _nameText;
    [SerializeField] private CanvasGroup _canvasGroup;

    [Header("표시 설정")]
    [SerializeField] private float _inPartyAlpha = 0.4f;

    // 목록에서 든 영웅 → 출발 슬롯 없음
    protected override int DragFromSlot => -1;

    /// <summary>
    /// 카드에 영웅 데이터를 설정한다.
    /// </summary>
    public void Init(CPartyManagerUI manager, CDataSO_Object_Player data)
    {
        SetManager(manager);
        SetHeroData(data);

        if (_icon != null)
        {
            _icon.sprite = CSpriteUtil.GetHeroIcon(data);
        }

        if (_nameText != null)
        {
            _nameText.text = data.Id;
        }
    }

    /// <summary>
    /// 파티 등록 여부에 따라 카드를 흐리게 표시한다.
    /// </summary>
    public void SetInParty(bool isInParty)
    {
        if (_canvasGroup == null)
        {
            return;
        }

        _canvasGroup.alpha = isInParty ? _inPartyAlpha : 1f;
    }
}
