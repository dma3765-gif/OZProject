using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 슬롯강화 창의 강화 한 칸. 이름 / 레벨 / 증가율 / 비용을 표시하고 강화 버튼 클릭을 알린다.
/// </summary>
public class CSlotUpgradeCardUI : MonoBehaviour
{
    // 강화 버튼 클릭 → 실제 강화는 창(CSlotUpgradePanelUI)이 처리
    public event Action<ESlotUpgradeType> OnUpgradeClicked;

    // 이 칸이 강화하는 스탯
    public ESlotUpgradeType Type => _type;

    [Header("강화 종류")]
    [SerializeField] private ESlotUpgradeType _type = ESlotUpgradeType.Hp;
    [SerializeField] private string _displayName = "체력";

    [Header("표시")]
    [SerializeField] private TMP_Text _infoText;        // "체력 Lv 3\n+30%"
    [SerializeField] private Button _upgradeButton;
    [SerializeField] private TMP_Text _costText;        // "강화 400G" / "최대"

    /// <summary>
    /// 강화 버튼을 연결한다.
    /// </summary>
    private void OnEnable()
    {
        if (_upgradeButton != null)
        {
            _upgradeButton.onClick.AddListener(HandleUpgradeButton);
        }
    }

    /// <summary>
    /// 강화 버튼 연결을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_upgradeButton != null)
        {
            _upgradeButton.onClick.RemoveListener(HandleUpgradeButton);
        }
    }

    /// <summary>
    /// 레벨 / 증가율 / 비용을 표시한다. 최대 레벨이면 버튼을 잠근다.
    /// </summary>
    public void Refresh(int level, int maxLevel, int cost, bool canAfford)
    {
        bool isMax = level >= maxLevel;
        int percent = Mathf.RoundToInt(CSlotUpgrade.GetBonus(level) * 100f);

        if (_infoText != null)
        {
            _infoText.text = $"{_displayName} Lv {level}\n+{percent}%";
        }

        if (_costText != null)
        {
            _costText.text = isMax ? "최대" : $"강화 {cost}G";
        }

        if (_upgradeButton != null)
        {
            _upgradeButton.interactable = !isMax && canAfford;
        }
    }

    /// <summary>
    /// 강화 버튼 클릭을 밖으로 알린다.
    /// </summary>
    private void HandleUpgradeButton()
    {
        OnUpgradeClicked?.Invoke(_type);
    }
}
