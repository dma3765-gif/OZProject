using UnityEngine;

/// <summary>
/// 메인 화면에서 영웅 슬롯을 클릭하면 영웅 정보창(기본 스탯)을 연다.
/// ㄴ 드래그는 CHeroSelecter 가 처리하므로, 움직임이 거의 없는 클릭만 정보창으로 본다.
/// </summary>
public class CHeroInfoClickOpener : CInfoOpenerBase<CHeroSlot, CHeroInfoPanelUI>
{
    [Header("대상")]
    [SerializeField] private LayerMask _slotLayer;    // 영웅 슬롯 레이어 (CHeroSelecter 와 같게)
    [SerializeField] private CHeroSelecter _heroSelecter;

    private CDataSO_Object_Player _shownHero;

    private void OnEnable()
    {
        if (_heroSelecter != null)
        {
            _heroSelecter.OnSlotStatsApplied += RefreshOpenPanel;
        }
    }

    private void OnDisable()
    {
        if (_heroSelecter != null)
        {
            _heroSelecter.OnSlotStatsApplied -= RefreshOpenPanel;
        }
    }

    /// <summary>
    /// 화면 위치 아래의 영웅이 들어 있는 슬롯을 찾는다. (CHeroSelecter 와 같은 방식)
    /// </summary>
    protected override CHeroSlot FindTarget(Vector2 screenPosition)
    {
        RaycastHit2D[] hits = RaycastAll(screenPosition, _slotLayer);

        if (hits.Length == 0 || hits[0].collider == null)
        {
            return null;
        }

        CHeroSlot slot = hits[0].collider.GetComponent<CHeroSlot>();
        return slot != null && slot.SlotState == CHeroSlot.ESlotState.Has ? slot : null;
    }

    /// <summary>
    /// 슬롯 영웅의 데이터를 찾아 정보창을 연다.
    /// </summary>
    protected override void OnTargetClicked(CHeroSlot slot)
    {
        if (CAllDataBase.Instance != null && CAllDataBase.Instance.Players.TryGetData(slot.Id, out CDataSO_Object_Player data))
        {
            _shownHero = data;
            Panel.Show(data);
        }
    }

    private void RefreshOpenPanel()
    {
        if (_shownHero != null && Panel != null && Panel.gameObject.activeInHierarchy)
        {
            Panel.Show(_shownHero);
        }
    }
}
