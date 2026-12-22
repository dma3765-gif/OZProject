using UnityEngine;

/// <summary>
/// 전투 씬에서 보드 위 영웅을 클릭하면 영웅 정보창(레벨 / 아이템 적용 스탯, 장착 아이템 빼기, 판매)을 연다.
/// ㄴ 드래그는 CDraggableHero 가 처리하므로, 움직임이 거의 없는 클릭만 정보창으로 본다.
/// ㄴ 창이 열려 있는 동안 레벨 / 장착 아이템 / 판매 가능 여부가 바뀌면 다시 채운다.
/// </summary>
public class CBattleHeroInfoOpener : CHeroInfoOpenerBase<CHero>
{
    [Header("대상")]
    [SerializeField] private LayerMask _heroLayer = ~0;   // 영웅 클릭 판정 레이어
    [SerializeField] private CHeroSeller _seller;         // 비어 있으면 씬에서 찾음
    [SerializeField] private CItemBoard _itemBoard;       // 아이템 빼기 담당 (비어 있으면 씬에서 찾음)

    private CHero _hero;               // 지금 정보창에 띄운 영웅
    private int _shownSignature;       // 마지막으로 채운 상태 → 바뀌었을 때만 다시 채운다

    /// <summary>
    /// 판매 / 아이템 빼기 버튼을 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (Panel != null)
        {
            Panel.OnSellClicked += HandleSellClicked;
            Panel.OnUnequipClicked += HandleUnequipClicked;
        }
    }

    /// <summary>
    /// 판매 / 아이템 담당이 비어 있으면 씬에서 찾는다.
    /// </summary>
    private void Start()
    {
        if (_seller == null)
        {
            _seller = FindFirstObjectByType<CHeroSeller>();
        }

        if (_itemBoard == null)
        {
            _itemBoard = FindFirstObjectByType<CItemBoard>();
        }
    }

    /// <summary>
    /// 판매 / 아이템 빼기 버튼 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (Panel != null)
        {
            Panel.OnSellClicked -= HandleSellClicked;
            Panel.OnUnequipClicked -= HandleUnequipClicked;
        }
    }

    /// <summary>
    /// 화면 위치 아래의 살아 있는 영웅을 찾는다. (머리 위 아이템 아이콘처럼 영웅이 아닌 판정은 건너뜀)
    /// </summary>
    protected override CHero FindTarget(Vector2 screenPosition)
    {
        RaycastHit2D[] hits = RaycastAll(screenPosition, _heroLayer);

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == null)
            {
                continue;
            }

            CHero hero = hits[i].collider.GetComponent<CHero>();

            if (IsAlive(hero))
            {
                return hero;
            }
        }

        return null;
    }

    /// <summary>
    /// 클릭한 영웅으로 정보창을 연다.
    /// </summary>
    protected override void OnTargetClicked(CHero hero)
    {
        Open(hero);
    }

    /// <summary>
    /// 빈 곳 클릭 → 창을 닫고 영웅 연결을 끊는다.
    /// </summary>
    protected override void OnEmptyClicked()
    {
        Close();
    }

    /// <summary>
    /// 띄운 영웅이 사라졌으면(합성 / 판매 / 쓰러짐) 닫고, 상태가 바뀌었으면 다시 채운다.
    /// </summary>
    protected override void OnTick()
    {
        if (_hero == null)
        {
            return;
        }

        // 닫기 버튼으로 닫혔으면 연결만 끊는다
        if (!Panel.gameObject.activeSelf)
        {
            _hero = null;
            return;
        }

        if (!IsAlive(_hero))
        {
            Close();
            return;
        }

        if (GetSignature(_hero) != _shownSignature)
        {
            Open(_hero);
        }

        ShowLiveBars(_hero);
    }

    /// <summary>
    /// 전투 중인 영웅이면 체력 / 마나 바를 지금 값으로 채운다. (전투 밖에서는 정보창이 최대 체력 / 시작 마나로 채워 둔다)
    /// </summary>
    private void ShowLiveBars(CHero hero)
    {
        if (!hero.TryGetComponent(out CHeroCombat combat) || !combat.IsInBattle)
        {
            return;
        }

        Panel.SetHp(combat.Hp, combat.MaxHp);
        Panel.SetMana(combat.Mana, combat.MaxMana);
    }

    /// <summary>
    /// 영웅 정보창을 열고 지금 상태를 기억한다.
    /// </summary>
    private void Open(CHero hero)
    {
        bool canSell = _seller != null && _seller.CanSell(hero);
        int price = _seller != null ? _seller.GetSellPrice(hero) : 0;

        _hero = hero;
        _shownSignature = GetSignature(hero);
        Panel.ShowHero(hero, GetStat(hero), canSell, price, CanUnequip(hero));
    }

    /// <summary>
    /// 정보창을 닫고 영웅 연결을 끊는다.
    /// </summary>
    private void Close()
    {
        _hero = null;
        Panel.Hide();
    }

    /// <summary>
    /// 판매 버튼 → 판매에 성공하면 창을 닫는다.
    /// </summary>
    private void HandleSellClicked()
    {
        if (_hero != null && _seller != null && _seller.TrySell(_hero))
        {
            Close();
        }
    }

    /// <summary>
    /// 빼기 버튼 → 해당 슬롯 아이템을 대기석으로 뺀다. (창은 OnTick 에서 장착 변화를 보고 다시 채운다)
    /// </summary>
    private void HandleUnequipClicked(int slotIndex)
    {
        if (_hero == null || _itemBoard == null || !_hero.TryGetComponent(out CHeroItemSlots slots))
        {
            return;
        }

        _itemBoard.TryUnequipToBench(slots.GetItem(slotIndex));
    }

    /// <summary>
    /// 지금 이 영웅의 아이템을 대기석으로 뺄 수 있는지 (전투 중 필드 영웅 / 대기석 가득이면 false)
    /// </summary>
    private bool CanUnequip(CHero hero)
    {
        if (_itemBoard == null || !hero.TryGetComponent(out CHeroItemSlots slots))
        {
            return false;
        }

        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            CItem item = slots.GetItem(i);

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
    private int GetSignature(CHero hero)
    {
        int hash = hero.Data != null ? hero.Data.GetInstanceID() : 0;
        hash = hash * 31 + hero.Level;
        hash = hash * 31 + (_seller != null && _seller.CanSell(hero) ? 1 : 0);
        hash = hash * 31 + (CanUnequip(hero) ? 1 : 0);

        if (!hero.TryGetComponent(out CHeroItemSlots slots))
        {
            return hash;
        }

        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            CItem item = slots.GetItem(i);
            hash = hash * 31 + (item != null && item.Data != null ? item.Data.GetInstanceID() : 0);
            hash = hash * 31 + (item != null ? item.Level : 0);
        }

        return hash;
    }

    /// <summary>
    /// 정보창에 보여 줄 스탯. 전투 담당이 있으면 레벨 + 아이템 적용, 없으면 데이터 기본값
    /// </summary>
    private static SStatData GetStat(CHero hero)
    {
        return hero.TryGetComponent(out CHeroCombat combat) ? combat.GetPreviewStat() : hero.Data.StatData;
    }

    /// <summary>
    /// 영웅이 아직 보드 위에 살아 있는지 (풀로 돌아갔거나 쓰러졌으면 false)
    /// </summary>
    private static bool IsAlive(CHero hero)
    {
        if (hero == null || !hero.gameObject.activeInHierarchy || hero.Data == null)
        {
            return false;
        }

        return !(hero.TryGetComponent(out CHeroCombat combat) && combat.IsFallen);
    }
}
