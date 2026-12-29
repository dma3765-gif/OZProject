using UnityEngine;

/// <summary>
/// 전투 씬에서 아이템(대기석 / 영웅 머리 위)을 클릭하면 그 옆에 아이템 정보창을 연다.
/// ㄴ 드래그는 CDraggableItem 이 처리하므로, 움직임이 거의 없는 클릭만 정보창으로 본다.
/// </summary>
public class CBattleItemInfoOpener : CInfoOpenerBase<CItem, CItemInfoPanelUI>
{
    [Header("대상")]
    [SerializeField] private LayerMask _itemLayer = ~0;    // 아이템 클릭 판정 레이어
    [SerializeField] private CItemBoard _itemBoard;        // 아이템 빼기 담당 (비어 있으면 씬에서 찾음)

    private CItem _item;            // 지금 정보창에 띄운 아이템 (없으면 null)
    private int _shownSignature;    // 마지막으로 채운 상태

    /// <summary>
    /// 빼기 버튼을 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (Panel != null)
        {
            Panel.OnUnequipClicked += HandleUnequipClicked;
        }
    }

    /// <summary>
    /// 아이템 보드가 비어 있으면 씬에서 찾는다.
    /// </summary>
    private void Start()
    {
        if (_itemBoard == null)
        {
            _itemBoard = FindFirstObjectByType<CItemBoard>();
        }
    }

    /// <summary>
    /// 빼기 버튼 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (Panel != null)
        {
            Panel.OnUnequipClicked -= HandleUnequipClicked;
        }
    }

    /// <summary>
    /// 화면 위치 아래의 아이템을 찾는다.
    /// </summary>
    protected override CItem FindTarget(Vector2 screenPosition)
    {
        return CItemPicker.FindFront(RaycastAll(screenPosition, _itemLayer));
    }

    /// <summary>
    /// 클릭한 아이템의 정보창을 연다.
    /// </summary>
    protected override void OnTargetClicked(CItem item)
    {
        _item = item;
        Fill();
    }

    /// <summary>
    /// 빈 곳 클릭 → 창을 닫는다.
    /// </summary>
    protected override void OnEmptyClicked()
    {
        Close();
    }

    /// <summary>
    /// 띄운 아이템이 사라졌으면(합성 등) 닫고, 레벨 / 위치가 바뀌었으면 다시 채운다.
    /// </summary>
    protected override void OnTick()
    {
        // 창이 닫혀 있으면 할 일이 없다 (Unity 가 파괴한 아이템도 null 로 비교된다)
        if (!Panel.gameObject.activeSelf)
        {
            return;
        }

        if (_item == null || !_item.gameObject.activeInHierarchy || _item.Data == null)
        {
            Close();
            return;
        }

        if (GetSignature() != _shownSignature)
        {
            Fill();
        }
    }

    /// <summary>
    /// 정보창을 채우고 아이템 옆에 놓는다.
    /// </summary>
    private void Fill()
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            return;
        }

        _shownSignature = GetSignature();
        Panel.Show(_item, CanUnequip(), CPanelPlacement.GetScreenRect(camera, _item.VisualBounds));
    }

    /// <summary>
    /// 정보창을 닫고 아이템 연결을 끊는다.
    /// </summary>
    private void Close()
    {
        _item = null;
        Panel.Hide();
    }

    /// <summary>
    /// 빼기 버튼 → 아이템을 대기석으로 뺀다. (창은 OnTick 에서 자리 변화를 보고 옮겨 간다)
    /// </summary>
    private void HandleUnequipClicked()
    {
        if (_itemBoard != null)
        {
            _itemBoard.TryUnequipToBench(_item);
        }
    }

    /// <summary>
    /// 지금 대기석으로 뺄 수 있는지 (대기석 아이템 / 전투 중 필드 영웅 / 대기석 가득이면 false)
    /// </summary>
    private bool CanUnequip()
    {
        return _itemBoard != null && _itemBoard.CanUnequipToBench(_item);
    }

    /// <summary>
    /// 정보창 내용이나 자리가 달라지는 값(데이터 / 레벨 / 장착한 영웅 / 칸 / 빼기 가능)을 하나로 묶은 값
    /// </summary>
    private int GetSignature()
    {
        int hash = _item.Data.GetInstanceID();
        hash = hash * 31 + _item.Level;
        hash = hash * 31 + (_item.IsEquipped ? _item.Owner.GetInstanceID() : 0);
        hash = hash * 31 + _item.CurrentCell.Cell.GetHashCode();
        hash = hash * 31 + (CanUnequip() ? 1 : 0);

        return hash;
    }
}
