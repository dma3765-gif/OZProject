using UnityEngine;

/// <summary>
/// 영웅 판매. 판매 가능 여부 / 가격을 정하고, 보드에서 영웅을 빼고 은화를 돌려준다.
/// ㄴ 장착 아이템은 보드가 영웅을 지우기 전에 대기석으로 돌려보낸다. (CItemBoard)
/// </summary>
public class CHeroSeller : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private CHeroBoard _board;
    [SerializeField] private CItemBoard _itemBoard;   // 장착 아이템을 돌려놓을 자리 확인용 (비어 있으면 씬에서 찾음)

    [Header("가격")]
    // 1레벨 영웅 판매 가격 (은화). 레벨이 1 오를 때마다 2배 → 합성에 들어간 영웅 수만큼
    [SerializeField] private int _baseSellPrice = 1;

    [Header("효과음 (AudioManager SFX id, 비우면 재생 안 함)")]
    [SerializeField] private string _sellSfxId = "BattleSellHero";

    [Header("디버그")]
    [SerializeField] private bool _logSell = true;

    /// <summary>
    /// 가격 값을 보정한다.
    /// </summary>
    private void Awake()
    {
        _baseSellPrice = Mathf.Max(0, _baseSellPrice);
    }

    /// <summary>
    /// 보드 참조가 비어 있으면 씬에서 찾는다.
    /// </summary>
    private void Start()
    {
        if (_board == null)
        {
            _board = FindFirstObjectByType<CHeroBoard>();
        }

        if (_itemBoard == null)
        {
            _itemBoard = FindFirstObjectByType<CItemBoard>();
        }
    }

    /// <summary>
    /// 영웅 판매 가격 (은화). 기본 가격 × 2^(레벨 - 1)
    /// </summary>
    public int GetSellPrice(CHero hero)
    {
        if (hero == null)
        {
            return 0;
        }

        int upCount = Mathf.Clamp(hero.Level - 1, 0, 20);
        return _baseSellPrice * (1 << upCount);
    }

    /// <summary>
    /// 지금 판매할 수 있는지
    /// </summary>
    public bool CanSell(CHero hero)
    {
        return GetBlockReason(hero) == null;
    }

    /// <summary>
    /// 판매할 수 없는 이유. 판매할 수 있으면 null
    /// ㄴ 전투 중 필드에 나가 있는 영웅, 장착 아이템을 돌려놓을 대기석 칸이 모자란 영웅은 팔 수 없다.
    /// </summary>
    public string GetBlockReason(CHero hero)
    {
        if (_board == null || hero == null || hero.Board != _board || !hero.CurrentCell.IsValid)
        {
            return "팔 수 없는 영웅";
        }

        if (_board.IsBattle && _board.IsOnField(hero))
        {
            return "전투 중인 영웅";
        }

        if (_itemBoard != null && !_itemBoard.CanReturnItemsOf(hero))
        {
            return "아이템 둘 칸 부족";
        }

        return null;
    }

    /// <summary>
    /// 영웅을 판매한다. 보드에서 제거하고 은화를 지급한다. 팔 수 없으면 false
    /// </summary>
    public bool TrySell(CHero hero)
    {
        if (!CanSell(hero))
        {
            return false;
        }

        int price = GetSellPrice(hero);
        string id = hero.Data != null ? hero.Data.Id : hero.name;

        _board.RemoveHero(hero);
        CSfxPlayer.Play(_sellSfxId);

        if (price > 0)
        {
            if (CurrencyManager.HasInstance)
            {
                CurrencyManager.Instance.AddSilver(price);
            }
            else
            {
                Debug.LogWarning("[CHeroSeller] CurrencyManager 가 없어 은화를 지급하지 못했습니다.", this);
            }
        }

        if (_logSell)
        {
            Debug.Log($"[CHeroSeller] 판매: {id} (은화 +{price})");
        }

        return true;
    }
}
