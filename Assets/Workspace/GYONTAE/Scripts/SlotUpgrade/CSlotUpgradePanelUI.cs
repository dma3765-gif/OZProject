using UnityEngine;

/// <summary>
/// 메인 씬 슬롯강화 창. 강화 칸들을 채우고, 강화 버튼을 누르면 골드를 내고 레벨을 올린다.
/// </summary>
public class CSlotUpgradePanelUI : MonoBehaviour
{
    [Header("강화 칸")]
    [SerializeField] private CSlotUpgradeCardUI[] _cards;

    [Header("강화 설정")]
    [SerializeField] private int _maxLevel = 10;
    [SerializeField] private int _baseCost = 100;
    [SerializeField] private int _costPerLevel = 100;

    /// <summary>
    /// 인스펙터 값 범위를 보정한다.
    /// </summary>
    private void Awake()
    {
        _maxLevel = Mathf.Max(1, _maxLevel);
        _baseCost = Mathf.Max(0, _baseCost);
        _costPerLevel = Mathf.Max(0, _costPerLevel);
    }

    /// <summary>
    /// 창이 열리면 칸 버튼과 골드 변화를 구독하고 다시 채운다.
    /// </summary>
    private void OnEnable()
    {
        for (int i = 0; _cards != null && i < _cards.Length; i++)
        {
            if (_cards[i] != null)
            {
                _cards[i].OnUpgradeClicked += HandleUpgradeClicked;
            }
        }

        if (CSaveLoad.HasInstance)
        {
            CSaveLoad.Instance.OnChangedGold += HandleGoldChanged;
        }

        Refresh();
    }

    /// <summary>
    /// 창이 닫히면 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        for (int i = 0; _cards != null && i < _cards.Length; i++)
        {
            if (_cards[i] != null)
            {
                _cards[i].OnUpgradeClicked -= HandleUpgradeClicked;
            }
        }

        if (CSaveLoad.HasInstance)
        {
            CSaveLoad.Instance.OnChangedGold -= HandleGoldChanged;
        }
    }

    /// <summary>
    /// 강화 비용 (지금 레벨 기준)
    /// </summary>
    private int GetCost(int level)
    {
        return _baseCost + _costPerLevel * Mathf.Max(0, level);
    }

    /// <summary>
    /// 모든 칸의 레벨 / 비용 / 버튼 상태를 다시 채운다.
    /// </summary>
    private void Refresh()
    {
        int gold = CSaveLoad.HasInstance ? CSaveLoad.Instance.SaveInfo.Gold : 0;

        for (int i = 0; _cards != null && i < _cards.Length; i++)
        {
            if (_cards[i] == null)
            {
                continue;
            }

            int level = CSlotUpgrade.GetLevel(_cards[i].Type);
            int cost = GetCost(level);
            _cards[i].Refresh(level, _maxLevel, cost, CSaveLoad.HasInstance && gold >= cost);
        }
    }

    /// <summary>
    /// 강화 버튼 → 골드를 내고 레벨을 올린다.
    /// </summary>
    private void HandleUpgradeClicked(ESlotUpgradeType type)
    {
        int cost = GetCost(CSlotUpgrade.GetLevel(type));

        if (!CSlotUpgrade.TryUpgrade(type, cost, _maxLevel))
        {
            Debug.LogWarning($"[CSlotUpgradePanelUI] {type} 강화 실패 (골드 부족 / 최대 레벨 / 세이브 매니저 없음)", this);
        }

        Refresh();
    }

    /// <summary>
    /// 골드가 바뀌면 버튼 상태를 다시 정한다.
    /// </summary>
    private void HandleGoldChanged(int gold)
    {
        Refresh();
    }
}
