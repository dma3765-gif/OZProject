using UnityEngine;

/// <summary>
/// 전투 씬에서 캐릭터를 클릭하면 그 왼쪽에 정보창을 연다.
/// ㄴ 무엇을 채우고 언제 닫을지는 대상 종류별 클래스(CHeroInfoTarget / CMonsterInfoTarget)가 정한다.
/// ㄴ 드래그는 CDraggableHero 가 처리하므로, 움직임이 거의 없는 클릭만 정보창으로 본다.
/// </summary>
public class CBattleHeroInfoOpener : CInfoOpenerBase<CBattleUnitBase, CHeroInfoPanelUI>
{
    [Header("대상")]
    [SerializeField] private LayerMask _heroLayer = ~0;   // 영웅 클릭 판정 레이어
    [SerializeField] private CHeroSeller _seller;         // 비어 있으면 씬에서 찾음
    [SerializeField] private CItemBoard _itemBoard;       // 아이템 빼기 담당 (비어 있으면 씬에서 찾음)
    [SerializeField] private CWaveSpawner _spawner;       // 클릭할 몬스터 목록 (비어 있으면 씬에서 찾음)

    private IBattleInfoTarget _target;    // 지금 정보창에 띄운 대상 (없으면 null)
    private Rect _targetRect;             // 클릭했을 때 캐릭터의 화면 영역 → 창을 다시 채워도 같은 자리 옆에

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
    /// 판매 / 아이템 / 몬스터 담당이 비어 있으면 씬에서 찾는다.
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

        if (_spawner == null)
        {
            _spawner = FindFirstObjectByType<CWaveSpawner>();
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
    /// 화면 위치 아래의 영웅을 찾고, 없으면 몬스터를 찾는다. 아이템 위면 아이템 정보창(CBattleItemInfoOpener)에 맡기고 찾지 않는다.
    /// </summary>
    protected override CBattleUnitBase FindTarget(Vector2 screenPosition)
    {
        RaycastHit2D[] hits = RaycastAll(screenPosition, _heroLayer);

        if (CItemPicker.FindFront(hits) != null)
        {
            return null;
        }

        CHeroCombat hero = FindHero(hits);

        if (hero != null)
        {
            return hero;
        }

        return FindMonster(screenPosition);
    }

    /// <summary>
    /// 클릭 판정에 걸린 것 중 살아 있는 영웅을 찾는다.
    /// </summary>
    private static CHeroCombat FindHero(RaycastHit2D[] hits)
    {
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == null)
            {
                continue;
            }

            CHeroCombat combat = hits[i].collider.GetComponent<CHeroCombat>();

            if (CHeroInfoTarget.IsAlive(combat))
            {
                return combat;
            }
        }

        return null;
    }

    /// <summary>
    /// 화면 위치가 그림 안에 들어오는 몬스터를 찾는다. 겹쳐 있으면 그림 가운데가 가장 가까운 몬스터
    /// ㄴ 몬스터에는 콜라이더가 없다 → 영웅 드래그 판정에 끼어들지 않게 그림 영역으로 찾는다
    /// </summary>
    private CMonster FindMonster(Vector2 screenPosition)
    {
        Camera camera = Camera.main;

        if (camera == null || _spawner == null)
        {
            return null;
        }

        CMonster nearest = null;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < _spawner.Monsters.Count; i++)
        {
            CMonster monster = _spawner.Monsters[i];

            if (monster == null || !monster.CanBeTargeted)
            {
                continue;
            }

            Rect rect = CPanelPlacement.GetScreenRect(camera, monster.BodyBounds);
            float sqr = (rect.center - screenPosition).sqrMagnitude;

            if (rect.Contains(screenPosition) && sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = monster;
            }
        }

        return nearest;
    }

    /// <summary>
    /// 클릭한 캐릭터의 화면 영역을 기억하고, 종류에 맞는 정보창을 연다.
    /// </summary>
    protected override void OnTargetClicked(CBattleUnitBase unit)
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            return;
        }

        _targetRect = CPanelPlacement.GetScreenRect(camera, unit.BodyBounds);

        _target = CreateTarget(unit);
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
    /// 띄운 대상이 사라졌으면 닫고, 내용이 바뀌었으면 다시 채운 뒤 체력 / 마나 바를 맞춘다.
    /// </summary>
    protected override void OnTick()
    {
        if (_target == null)
        {
            return;
        }

        // 닫기 버튼으로 닫혔으면 연결만 끊는다
        if (!Panel.gameObject.activeSelf)
        {
            _target = null;
            return;
        }

        if (!_target.IsValid)
        {
            Close();
            return;
        }

        if (_target.NeedsRefill)
        {
            Fill();
        }

        _target.RefreshBars(Panel);
    }

    /// <summary>
    /// 유닛 종류에 맞는 정보창 대상을 만든다.
    /// </summary>
    private IBattleInfoTarget CreateTarget(CBattleUnitBase unit)
    {
        if (unit is CMonster monster)
        {
            return new CMonsterInfoTarget(monster);
        }

        return new CHeroInfoTarget((CHeroCombat)unit, _seller, _itemBoard);
    }

    /// <summary>
    /// 정보창을 채우고 클릭한 캐릭터 옆에 놓는다. (아이템 목록이 켜지고 꺼지면 너비가 달라져서 채울 때마다)
    /// </summary>
    private void Fill()
    {
        _target.Fill(Panel);
        Panel.PlaceBeside(_targetRect);
    }

    /// <summary>
    /// 정보창을 닫고 대상 연결을 끊는다.
    /// </summary>
    private void Close()
    {
        _target = null;
        Panel.Hide();
    }

    /// <summary>
    /// 판매 버튼 → 판매에 성공하면 창을 닫는다. (버튼은 영웅일 때만 보인다)
    /// </summary>
    private void HandleSellClicked()
    {
        if (_target is CHeroInfoTarget hero && hero.TrySell())
        {
            Close();
        }
    }

    /// <summary>
    /// 빼기 버튼 → 해당 슬롯 아이템을 대기석으로 뺀다. (창은 OnTick 에서 장착 변화를 보고 다시 채운다)
    /// </summary>
    private void HandleUnequipClicked(int slotIndex)
    {
        if (_target is CHeroInfoTarget hero)
        {
            hero.Unequip(slotIndex);
        }
    }
}
