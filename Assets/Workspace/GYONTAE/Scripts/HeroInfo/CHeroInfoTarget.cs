/// <summary>
/// 정보창에 띄운 영웅. 레벨 / 장착 아이템 / 판매 가능 여부가 바뀌면 다시 채우고, 판매와 아이템 빼기를 처리한다.
/// </summary>
public class CHeroInfoTarget : IBattleInfoTarget
{
    // 아직 보드 위에 살아 있는지
    public bool IsValid => IsAlive(_combat);

    // 마지막으로 채운 뒤 내용이 바뀌었는지
    public bool NeedsRefill => GetSignature() != _shownSignature;

    private readonly CHeroCombat _combat;
    private readonly CHero _hero;
    private readonly CHeroItemSlots _slots;    // 없으면 null
    private readonly CHeroSeller _seller;      // 없으면 null → 판매 불가
    private readonly CItemBoard _itemBoard;    // 없으면 null → 아이템 빼기 불가
    private int _shownSignature;               // 마지막으로 채운 상태

    /// <summary>
    /// 띄울 영웅과 판매 / 아이템 빼기 담당을 받는다.
    /// </summary>
    public CHeroInfoTarget(CHeroCombat combat, CHeroSeller seller, CItemBoard itemBoard)
    {
        _combat = combat;
        _hero = combat.Hero;
        _slots = combat.GetComponent<CHeroItemSlots>();
        _seller = seller;
        _itemBoard = itemBoard;
    }

    /// <summary>
    /// 영웅이 보드 위에 살아 있는지 (풀로 돌아갔거나 쓰러졌으면 false)
    /// </summary>
    public static bool IsAlive(CHeroCombat combat)
    {
        return combat != null && combat.gameObject.activeInHierarchy && combat.Hero.Data != null && !combat.IsFallen;
    }

    /// <summary>
    /// 영웅 정보를 채우고 지금 상태를 기억한다.
    /// </summary>
    public void Fill(CHeroInfoPanelUI panel)
    {
        int price = _seller != null ? _seller.GetSellPrice(_hero) : 0;

        _shownSignature = GetSignature();
        panel.ShowHero(_hero, _combat.GetPreviewStat(), CanSell(), price, CanUnequip());
    }

    /// <summary>
    /// 전투 중이면 체력 / 마나 바를 지금 값으로 맞춘다. (전투 밖에서는 정보창이 최대 체력 / 시작 마나로 채워 둔다)
    /// </summary>
    public void RefreshBars(CHeroInfoPanelUI panel)
    {
        if (!_combat.IsInBattle)
        {
            return;
        }

        panel.SetHp(_combat.Hp, _combat.MaxHp);
        panel.SetMana(_combat.Mana, _combat.MaxMana);
    }

    /// <summary>
    /// 영웅을 판매한다. 판매에 성공하면 true
    /// </summary>
    public bool TrySell()
    {
        return _seller != null && _seller.TrySell(_hero);
    }

    /// <summary>
    /// 해당 슬롯 아이템을 대기석으로 뺀다.
    /// </summary>
    public void Unequip(int slotIndex)
    {
        if (_itemBoard != null && _slots != null)
        {
            _itemBoard.TryUnequipToBench(_slots.GetItem(slotIndex));
        }
    }

    /// <summary>
    /// 지금 판매할 수 있는지
    /// </summary>
    private bool CanSell()
    {
        return _seller != null && _seller.CanSell(_hero);
    }

    /// <summary>
    /// 지금 아이템을 대기석으로 뺄 수 있는지 (전투 중 필드 영웅 / 대기석 가득이면 false)
    /// </summary>
    private bool CanUnequip()
    {
        if (_itemBoard == null || _slots == null)
        {
            return false;
        }

        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            CItem item = _slots.GetItem(i);

            if (item != null)
            {
                return _itemBoard.CanUnequipToBench(item);
            }
        }

        return false;
    }

    /// <summary>
    /// 정보창 내용이 달라지는 값(데이터 / 레벨 / 장착 아이템 / 판매·빼기 가능)을 하나로 묶은 값
    /// </summary>
    private int GetSignature()
    {
        int hash = _hero.Data != null ? _hero.Data.GetInstanceID() : 0;
        hash = hash * 31 + _hero.Level;
        hash = hash * 31 + (CanSell() ? 1 : 0);
        hash = hash * 31 + (CanUnequip() ? 1 : 0);

        if (_slots == null)
        {
            return hash;
        }

        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            CItem item = _slots.GetItem(i);
            hash = hash * 31 + (item != null && item.Data != null ? item.Data.GetInstanceID() : 0);
            hash = hash * 31 + (item != null ? item.Level : 0);
        }

        return hash;
    }
}
