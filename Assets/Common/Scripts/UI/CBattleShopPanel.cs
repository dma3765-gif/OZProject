using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 무작위 상점 보상 표시와 선택 처리
/// </summary>
public sealed class CBattleShopPanel : MonoBehaviour
{
    #region 인스펙터

    [Header("보상 데이터")]
    [SerializeField] private CDataBaseSO_Items _itemData;
    [SerializeField, Min(1)] private int _silverReward = 3;
    [SerializeField] private int _minItemLevel = 1;
    [SerializeField] private int _maxItemLevel = 3;

    [Header("패널 UI")]
    [SerializeField] private Image _overlayImage;
    [SerializeField] private GameObject _shopWindow;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _silverText;
    [SerializeField] private TMP_Text _resultText;
    [SerializeField] private Button[] _offerButtons;
    [SerializeField] private Image[] _offerIcons;
    [SerializeField] private TMP_Text[] _offerIconTexts;
    [SerializeField] private TMP_Text[] _offerTitleTexts;
    [SerializeField] private TMP_Text[] _offerDescTexts;
    [SerializeField] private TMP_Text[] _offerPriceTexts;
    [SerializeField] private Image[] _offerBackgrounds;
    [SerializeField] private Button _refreshButton;
    [SerializeField] private Button _finishButton;
    [SerializeField] private TMP_Text _finishButtonText;

    #endregion

    #region 내부 변수

    private CDataSO_Object_Item[] _items;
    private int[] _itemLevels;
    private int[] _itemPrices;
    private bool[] _isSilver;
    private UnityAction[] _offerActions;
    private int _selectedIndex = -1;

    #endregion

    #region 이벤트 함수

    private void OnEnable()
    {
        AddButtonListeners();
        RenderSilver();
    }

    private void OnDisable()
    {
        RemoveButtonListeners();
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 상점 선택 화면 표시
    /// </summary>
    public void ShowShop()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        SetShopWindowVisible(true);
        RefreshOffers();
    }

    /// <summary>
    /// 무작위 상점 보상 새로고침
    /// </summary>
    public void RefreshOffers()
    {
        if (_itemData == null || _offerButtons == null || _offerButtons.Length == 0)
        {
            ShowResult("상점 보상 데이터가 설정되지 않았습니다");
            return;
        }

        if (_items == null || _items.Length != _offerButtons.Length)
        {
            _items = new CDataSO_Object_Item[_offerButtons.Length];
            _itemLevels = new int[_offerButtons.Length];
            _itemPrices = new int[_offerButtons.Length];
            _isSilver = new bool[_offerButtons.Length];
        }

        _selectedIndex = -1;
        _minItemLevel = Mathf.Max(1, _minItemLevel);
        _maxItemLevel = Mathf.Max(_minItemLevel, _maxItemLevel);
        _silverReward = Mathf.Max(1, _silverReward);
        int silverIndex = _offerButtons.Length - 1;

        for (int i = 0; i < _offerButtons.Length; i++)
        {
            _isSilver[i] = i == silverIndex || _itemData.Count == 0;
            _items[i] = _isSilver[i] ? null : PickRandomItem();
            if (!_isSilver[i] && _items[i] == null)
            {
                _isSilver[i] = true;
            }
            _itemLevels[i] = _isSilver[i] ? 0 : UnityEngine.Random.Range(_minItemLevel, _maxItemLevel + 1);
            _itemPrices[i] = _isSilver[i] ? 0 : _itemLevels[i] * 5;
            RenderOffer(i);
        }

        if (_titleText != null)
        {
            _titleText.text = "상인 방문";
        }

        RenderSilver();
        ShowResult(string.Empty);
        SetFinishButton(false);
    }

    /// <summary>
    /// 선택한 보상을 지급하고 상점을 닫기
    /// </summary>
    public void CompleteShop()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _offerButtons.Length)
        {
            ShowResult("보상을 먼저 선택해 주세요");
            return;
        }

        if (_isSilver[_selectedIndex])
        {
            if (!CurrencyManager.HasInstance || !CurrencyManager.Instance.AddSilver(_silverReward))
            {
                ShowResult("은화 보상을 지급할 수 없습니다");
                return;
            }
        }
        else
        {
            CItemBoard itemBoard = FindFirstObjectByType<CItemBoard>();
            CDataSO_Object_Item item = _items[_selectedIndex];
            int price = _itemPrices[_selectedIndex];
            if (!CurrencyManager.HasInstance || CurrencyManager.Instance.Silver < price)
            {
                ShowResult($"은화가 부족합니다 (필요 은화 {price})");
                return;
            }
            if (itemBoard == null || !itemBoard.CanPlaceItemToBench(item))
            {
                ShowResult("장비를 받을 대기석 공간이 없습니다");
                return;
            }

            if (!CurrencyManager.Instance.TrySpendSilver(price))
            {
                ShowResult("은화 결제에 실패했습니다");
                return;
            }

            if (!itemBoard.TryPlaceItemToBench(item, _itemLevels[_selectedIndex]))
            {
                CurrencyManager.Instance.AddSilver(price);
                ShowResult("장비 보상 지급에 실패했습니다");
                return;
            }
        }

        SetShopWindowVisible(false);
    }

    /// <summary>
    /// 테스트 버튼에서 랜덤 보상을 생성 상점 패널 표시
    /// </summary>
    public void GenerateAndShowShop()
    {
        ShowShop();
    }

    #endregion

    #region 커스텀 메소드 (Private)

    private void SetShopWindowVisible(bool isVisible)
    {
        if (_overlayImage != null)
        {
            _overlayImage.enabled = isVisible;
        }
        if (_shopWindow != null)
        {
            _shopWindow.SetActive(isVisible);
        }
    }

    private void AddButtonListeners()
    {
        if (_offerButtons != null)
        {
            _offerActions = new UnityAction[_offerButtons.Length];
            for (int i = 0; i < _offerButtons.Length; i++)
            {
                if (_offerButtons[i] != null)
                {
                    int index = i;
                    _offerActions[i] = () => SelectOffer(index);
                    _offerButtons[i].onClick.AddListener(_offerActions[i]);
                }
            }
        }

        if (_refreshButton != null)
        {
            _refreshButton.onClick.AddListener(RefreshOffers);
        }
        if (_finishButton != null)
        {
            _finishButton.onClick.AddListener(CompleteShop);
        }
    }

    private void RemoveButtonListeners()
    {
        if (_offerButtons != null)
        {
            for (int i = 0; i < _offerButtons.Length; i++)
            {
                if (_offerButtons[i] != null)
                {
                    if (_offerActions != null && i < _offerActions.Length)
                    {
                        _offerButtons[i].onClick.RemoveListener(_offerActions[i]);
                    }
                }
            }
        }
        _offerActions = null;

        if (_refreshButton != null)
        {
            _refreshButton.onClick.RemoveListener(RefreshOffers);
        }
        if (_finishButton != null)
        {
            _finishButton.onClick.RemoveListener(CompleteShop);
        }
    }

    private void SelectOffer(int index)
    {
        if (_items == null || index < 0 || index >= _items.Length || (!_isSilver[index] && _items[index] == null))
        {
            return;
        }

        _selectedIndex = index;
        for (int i = 0; i < _offerButtons.Length; i++)
        {
            if (_offerButtons[i] != null && _offerButtons[i].TryGetComponent(out Outline outline))
            {
                outline.enabled = i == index;
            }
            if (_offerBackgrounds != null && i < _offerBackgrounds.Length && _offerBackgrounds[i] != null)
            {
                _offerBackgrounds[i].color = i == index ? new Color(0.3f, 0.22f, 0.13f, 1f) : new Color(0.18f, 0.155f, 0.13f, 1f);
            }
        }

        SetFinishButton(true);
        ShowResult("선택한 보상을 거래 완료로 받으세요");
    }

    private void RenderOffer(int index)
    {
        if (index >= _offerButtons.Length)
        {
            return;
        }

        bool isSilver = _isSilver[index];
        CDataSO_Object_Item item = _items[index];
        Sprite icon = isSilver ? null : CItem.GetLevelSprite(item, _itemLevels[index]);

        if (_offerIcons != null && index < _offerIcons.Length && _offerIcons[index] != null)
        {
            _offerIcons[index].sprite = icon;
            _offerIcons[index].enabled = icon != null;
        }
        if (_offerIconTexts != null && index < _offerIconTexts.Length && _offerIconTexts[index] != null)
        {
            _offerIconTexts[index].text = isSilver ? "은" : string.Empty;
            _offerIconTexts[index].gameObject.SetActive(isSilver || icon == null);
        }
        if (_offerTitleTexts != null && index < _offerTitleTexts.Length && _offerTitleTexts[index] != null)
        {
            _offerTitleTexts[index].text = isSilver ? $"은화 +{_silverReward}" : $"{GetItemName(item)} Lv.{_itemLevels[index]}";
        }
        if (_offerDescTexts != null && index < _offerDescTexts.Length && _offerDescTexts[index] != null)
        {
            _offerDescTexts[index].text = isSilver ? $"선택하면 은화 {_silverReward}개를 받습니다" : GetItemEffect(item, _itemLevels[index]);
        }
        if (_offerPriceTexts != null && index < _offerPriceTexts.Length && _offerPriceTexts[index] != null)
        {
            _offerPriceTexts[index].text = isSilver ? $"은화 +{_silverReward}" : $"{_itemPrices[index]} 은화";
        }
        if (_offerButtons[index] != null)
        {
            _offerButtons[index].interactable = isSilver || item != null;
        }
        if (_offerBackgrounds != null && index < _offerBackgrounds.Length && _offerBackgrounds[index] != null)
        {
            _offerBackgrounds[index].color = new Color(0.18f, 0.155f, 0.13f, 1f);
        }
        if (_offerButtons[index] != null && _offerButtons[index].TryGetComponent(out Outline outline))
        {
            outline.enabled = false;
        }
    }

    private CDataSO_Object_Item PickRandomItem()
    {
        int count = _itemData != null ? _itemData.Count : 0;
        if (count == 0)
        {
            return null;
        }

        int start = UnityEngine.Random.Range(0, count);
        for (int i = 0; i < count; i++)
        {
            CDataSO_Object_Item item = _itemData[(start + i) % count];
            if (item != null)
            {
                return item;
            }
        }

        return null;
    }

    private static string GetItemName(CDataSO_Object_Item item)
    {
        string id = item != null ? item.Id : string.Empty;
        if (id.IndexOf("sword", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "검";
        }
        if (id.IndexOf("armor", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "갑옷";
        }
        if (id.IndexOf("wand", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "지팡이";
        }
        if (id.IndexOf("bow", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "활";
        }

        return id;
    }

    private static string GetItemEffect(CDataSO_Object_Item item, int level)
    {
        SStatData stat = item.StatData;
        float rate = Mathf.Pow(Mathf.Max(1f, item.Multiply), Mathf.Max(0, level - 1));
        if (stat.Attack > 0f)
        {
            return $"영웅 공격력 +{stat.Attack * rate * 100f:0}%";
        }
        if (stat.Magic > 0f)
        {
            return $"영웅 주문력 +{stat.Magic * rate * 100f:0}%";
        }
        if (stat.Hp > 0f)
        {
            return $"영웅 체력 +{stat.Hp * rate * 100f:0}%";
        }
        if (stat.AttackSpeed > 0f)
        {
            return $"영웅 공격 속도 +{stat.AttackSpeed * rate * 100f:0}%";
        }

        return "장비를 대기석에 추가합니다";
    }

    private void RenderSilver()
    {
        if (_silverText != null)
        {
            int silver = CurrencyManager.HasInstance ? CurrencyManager.Instance.Silver : 0;
            _silverText.text = silver.ToString("N0");
        }
    }

    private void SetFinishButton(bool isInteractable)
    {
        if (_finishButton != null)
        {
            _finishButton.interactable = isInteractable;
        }
        if (_finishButtonText != null)
        {
            _finishButtonText.text = isInteractable ? "거래 완료" : "보상을 선택하세요";
        }
    }

    private void ShowResult(string message)
    {
        if (_resultText != null)
        {
            _resultText.text = message;
        }
    }

    #endregion
}
