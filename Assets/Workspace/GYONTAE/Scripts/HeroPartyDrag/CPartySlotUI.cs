using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 파티 슬롯 하나. 드롭을 받고, 슬롯에 있는 영웅도 드래그할 수 있다. (드래그 / 우클릭 전달은 CPartyDragSourceUI)
/// </summary>
public class CPartySlotUI : CPartyDragSourceUI, IDropHandler
{
    // 슬롯 번호
    public int SlotIndex => _slotIndex;

    [Header("UI 참조")]
    [SerializeField] private Image _icon;
    [SerializeField] private Text _nameText;

    private int _slotIndex = -1;

    // 슬롯에서 든 영웅 → 이 슬롯에서 출발
    protected override int DragFromSlot => _slotIndex;

    /// <summary>
    /// 이 슬롯에 놓임 → 매니저에 전달 (OnEndDrag 보다 먼저 호출된다)
    /// </summary>
    public void OnDrop(PointerEventData eventData)
    {
        // 우클릭 드래그로 놓은 건 무시 (드래그는 좌클릭만)
        if (Manager == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        Manager.DropOnSlot(_slotIndex);
    }

    /// <summary>
    /// 매니저와 슬롯 번호를 설정한다.
    /// </summary>
    public void Init(CPartyManagerUI manager, int slotIndex)
    {
        SetManager(manager);
        _slotIndex = slotIndex;
    }

    /// <summary>
    /// 슬롯에 표시할 영웅을 설정한다. null 이면 빈 슬롯
    /// </summary>
    public void SetData(CDataSO_Object_Player data)
    {
        SetHeroData(data);

        if (_icon != null)
        {
            _icon.sprite = CSpriteUtil.GetHeroIcon(data);
            _icon.enabled = data != null;
        }

        if (_nameText != null)
        {
            _nameText.text = data != null ? data.Id : "Slot";
        }
    }
}
