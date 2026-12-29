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
    [SerializeField] private Button[] _purchaseButtons;
    [SerializeField] private Button _refreshButton;
    [SerializeField] private Button _finishButton;
    [SerializeField] private TMP_Text _finishButtonText;
    [SerializeField, HideInInspector] private bool _useAuthoredLayout;

    #endregion

    #region 내부 변수

    private CDataSO_Object_Item[] _items;
    private int[] _itemLevels;
    private int[] _itemPrices;
    private bool[] _purchased;
    private UnityAction[] _offerActions;
    private UnityAction[] _purchaseActions;
    private int _selectedIndex = -1;
    private bool _isShopOpen;

    public event Action OnShopClosed;

    #endregion

    #region 이벤트 함수

    private void Awake()
    {
        EnsurePurchaseButtons();
        ConfigureCloseButton();
    }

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

    public void Configure(CDataBaseSO_Items itemData, Image overlayImage, GameObject shopWindow, TMP_Text titleText, TMP_Text silverText, TMP_Text resultText, Button[] offerButtons, Image[] offerIcons, TMP_Text[] offerIconTexts, TMP_Text[] offerTitleTexts, TMP_Text[] offerDescTexts, TMP_Text[] offerPriceTexts, Image[] offerBackgrounds, Button[] purchaseButtons, Button finishButton, TMP_Text finishButtonText)
    {
        _itemData = itemData;
        _overlayImage = overlayImage;
        _shopWindow = shopWindow;
        _titleText = titleText;
        _silverText = silverText;
        _resultText = resultText;
        _offerButtons = offerButtons;
        _offerIcons = offerIcons;
        _offerIconTexts = offerIconTexts;
        _offerTitleTexts = offerTitleTexts;
        _offerDescTexts = offerDescTexts;
        _offerPriceTexts = offerPriceTexts;
        _offerBackgrounds = offerBackgrounds;
        _purchaseButtons = purchaseButtons;
        _finishButton = finishButton;
        _finishButtonText = finishButtonText;

        int offerCount = _offerButtons != null ? _offerButtons.Length : 0;
        _items = new CDataSO_Object_Item[offerCount];
        _itemLevels = new int[offerCount];
        _itemPrices = new int[offerCount];
        _purchased = new bool[offerCount];

        EnsurePurchaseButtons();
        ConfigureCloseButton();
        RemoveButtonListeners();
        AddButtonListeners();
    }

    /// <summary>
    /// 상점 선택 화면 표시
    /// </summary>
    public void ShowShop()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        _isShopOpen = true;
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
            _purchased = new bool[_offerButtons.Length];
        }

        _selectedIndex = -1;
        _minItemLevel = Mathf.Max(1, _minItemLevel);
        _maxItemLevel = Mathf.Max(_minItemLevel, _maxItemLevel);

        for (int i = 0; i < _offerButtons.Length; i++)
        {
            _purchased[i] = false;
            _items[i] = PickRandomItem();
            _itemLevels[i] = _items[i] == null ? 0 : UnityEngine.Random.Range(_minItemLevel, _maxItemLevel + 1);
            _itemPrices[i] = _items[i] == null ? 0 : _itemLevels[i] * 5;
            RenderOffer(i);
        }

        if (_titleText != null)
        {
            _titleText.text = "상인 방문";
        }

        RenderSilver();
        ShowResult("상품 오른쪽의 구입 버튼을 눌러 은화로 구매하세요");
        SetFinishButton();
    }

    /// <summary>
    /// 해당 상품을 은화로 구입합니다.
    /// </summary>
    public void PurchaseSelectedOffer()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _offerButtons.Length)
        {
            ShowResult("구입할 상품을 선택해 주세요");
            return;
        }

        PurchaseOffer(_selectedIndex);
    }

    /// <summary>
    /// 상점 화면만 닫습니다.
    /// </summary>
    public void CloseShop()
    {
        SetShopWindowVisible(false);
        if (!_isShopOpen)
        {
            return;
        }

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.ShopTradeComplete);
        }

        _isShopOpen = false;
        OnShopClosed?.Invoke();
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

    private void EnsurePurchaseButtons()
    {
        if (_offerButtons == null)
        {
            return;
        }

        if (_purchaseButtons == null || _purchaseButtons.Length != _offerButtons.Length)
        {
            _purchaseButtons = new Button[_offerButtons.Length];
        }

        for (int i = 0; i < _offerButtons.Length; i++)
        {
            if (_offerButtons[i] == null)
            {
                continue;
            }

            Transform row = _offerButtons[i].transform;
            if (!_useAuthoredLayout)
            {
                ConfigureOfferRowLayout(i, row);
            }
            if (_purchaseButtons[i] == null)
            {
                Transform existing = row.Find("btnPurchaseOffer");
                if (existing != null)
                {
                    _purchaseButtons[i] = existing.GetComponent<Button>();
                }
            }

            if (_purchaseButtons[i] == null)
            {
                GameObject buttonObject = new GameObject("btnPurchaseOffer", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                buttonObject.transform.SetParent(row, false);
                RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
                buttonRect.anchorMin = new Vector2(1f, 0.5f);
                buttonRect.anchorMax = new Vector2(1f, 0.5f);
                buttonRect.pivot = new Vector2(1f, 0.5f);
                buttonRect.anchoredPosition = new Vector2(-18f, 0f);
                buttonRect.sizeDelta = new Vector2(144f, 72f);

                Image buttonImage = buttonObject.GetComponent<Image>();
                buttonImage.color = new Color(0.55f, 0.34f, 0.12f, 1f);
                Button button = buttonObject.GetComponent<Button>();
                button.targetGraphic = buttonImage;
                button.colors = MakeButtonColors(buttonImage.color, new Color(0.72f, 0.48f, 0.18f), new Color(0.38f, 0.23f, 0.08f));

                GameObject labelObject = new GameObject("txtLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                labelObject.transform.SetParent(buttonObject.transform, false);
                RectTransform labelRect = labelObject.GetComponent<RectTransform>();
                Stretch(labelRect);
                TMP_Text label = labelObject.GetComponent<TMP_Text>();
                label.font = _titleText != null ? _titleText.font : null;
                label.text = "구입";
                label.fontSize = 22f;
                label.fontStyle = FontStyles.Bold;
                label.color = Color.white;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                _purchaseButtons[i] = button;
            }
        }

        for (int i = 0; i < _offerButtons.Length; i++)
        {
            EnsureHoverSound(_offerButtons[i]);
            if (_purchaseButtons != null && i < _purchaseButtons.Length)
            {
                EnsureHoverSound(_purchaseButtons[i]);
            }
        }
    }

    private static void EnsureHoverSound(Button button)
    {
        if (button != null && !button.TryGetComponent(out CUIHoverSound hoverSound))
        {
            button.gameObject.AddComponent<CUIHoverSound>();
        }
    }

    private void ConfigureOfferRowLayout(int index, Transform row)
    {
        if (row.TryGetComponent(out Image rowImage))
        {
            rowImage.color = Color.white;
        }
        if (_offerButtons[index] != null)
        {
            _offerButtons[index].colors = MakeButtonColors(Color.white, new Color(1f, 0.94f, 0.8f), new Color(0.86f, 0.69f, 0.43f));
        }

        if (_offerTitleTexts != null && index < _offerTitleTexts.Length && _offerTitleTexts[index] != null)
        {
            RectTransform rect = _offerTitleTexts[index].rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(170f, 10f);
            rect.offsetMax = new Vector2(-370f, 58f);
            _offerTitleTexts[index].alignment = TextAlignmentOptions.MidlineLeft;
            _offerTitleTexts[index].raycastTarget = false;
        }
        if (_offerDescTexts != null && index < _offerDescTexts.Length && _offerDescTexts[index] != null)
        {
            RectTransform rect = _offerDescTexts[index].rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(170f, -48f);
            rect.offsetMax = new Vector2(-370f, -6f);
            _offerDescTexts[index].alignment = TextAlignmentOptions.MidlineLeft;
            _offerDescTexts[index].raycastTarget = false;
        }
        if (_offerPriceTexts != null && index < _offerPriceTexts.Length && _offerPriceTexts[index] != null)
        {
            RectTransform rect = _offerPriceTexts[index].rectTransform;
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-176f, 0f);
            rect.sizeDelta = new Vector2(190f, 58f);
            _offerPriceTexts[index].raycastTarget = false;
        }
    }

    private void ConfigureCloseButton()
    {
        if (_refreshButton != null)
        {
            _refreshButton.gameObject.SetActive(false);
        }
        if (_finishButton != null)
        {
            _finishButton.interactable = true;
            RectTransform rect = _finishButton.GetComponent<RectTransform>();
            if (!_useAuthoredLayout && rect != null)
            {
                rect.anchorMin = new Vector2(0.5f, 0.082f);
                rect.anchorMax = new Vector2(0.5f, 0.082f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(460f, 72f);
            }
        }
        if (_finishButtonText != null)
        {
            _finishButtonText.text = "거래 완료";
        }
    }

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

        if (_purchaseButtons != null)
        {
            _purchaseActions = new UnityAction[_purchaseButtons.Length];
            for (int i = 0; i < _purchaseButtons.Length; i++)
            {
                if (_purchaseButtons[i] != null)
                {
                    int index = i;
                    _purchaseActions[i] = () => PurchaseOffer(index);
                    _purchaseButtons[i].onClick.AddListener(_purchaseActions[i]);
                }
            }
        }

        if (_refreshButton != null)
        {
            _refreshButton.gameObject.SetActive(false);
        }
        if (_finishButton != null)
        {
            _finishButton.onClick.AddListener(CloseShop);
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

        if (_purchaseButtons != null)
        {
            for (int i = 0; i < _purchaseButtons.Length; i++)
            {
                if (_purchaseButtons[i] != null && _purchaseActions != null && i < _purchaseActions.Length)
                {
                    _purchaseButtons[i].onClick.RemoveListener(_purchaseActions[i]);
                }
            }
        }
        _purchaseActions = null;

        if (_refreshButton != null)
        {
            _refreshButton.gameObject.SetActive(false);
        }
        if (_finishButton != null)
        {
            _finishButton.onClick.RemoveListener(CloseShop);
        }
    }

    private void SelectOffer(int index)
    {
        if (_items == null || index < 0 || index >= _items.Length || _items[index] == null || _purchased[index])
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
                _offerBackgrounds[i].color = i == index ? new Color(1f, 0.8f, 0.48f, 1f) : Color.white;
            }
        }

        SetFinishButton();
        ShowResult("오른쪽의 구입 버튼을 눌러 은화로 구매하세요");
    }

    private void PurchaseOffer(int index)
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.UIBuyButton);
        }

        if (_items == null || index < 0 || index >= _items.Length || _items[index] == null || _purchased[index])
        {
            ShowResult("구입할 수 있는 상품이 없습니다");
            return;
        }

        CDataSO_Object_Item item = _items[index];
        int price = _itemPrices[index];
        CItemBoard itemBoard = FindFirstObjectByType<CItemBoard>();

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
        if (!itemBoard.TryPlaceItemToBench(item, _itemLevels[index]))
        {
            CurrencyManager.Instance.AddSilver(price);
            ShowResult("장비 지급에 실패해 은화를 돌려드렸습니다");
            return;
        }

        _purchased[index] = true;
        _selectedIndex = -1;
        RenderOffer(index);
        RenderSilver();
        SetFinishButton();
        ShowResult($"{GetItemName(item)}을(를) {price} 은화에 구입했습니다");
    }

    private void RenderOffer(int index)
    {
        if (_offerButtons == null || index < 0 || index >= _offerButtons.Length)
        {
            return;
        }

        CDataSO_Object_Item item = _items[index];
        bool hasItem = item != null;
        bool purchased = _purchased != null && index < _purchased.Length && _purchased[index];
        Sprite icon = hasItem ? CItem.GetLevelSprite(item, _itemLevels[index]) : null;

        if (_offerIcons != null && index < _offerIcons.Length && _offerIcons[index] != null)
        {
            _offerIcons[index].sprite = icon;
            _offerIcons[index].enabled = icon != null;
        }
        if (_offerIconTexts != null && index < _offerIconTexts.Length && _offerIconTexts[index] != null)
        {
            _offerIconTexts[index].text = string.Empty;
            _offerIconTexts[index].gameObject.SetActive(!hasItem || icon == null);
        }
        if (_offerTitleTexts != null && index < _offerTitleTexts.Length && _offerTitleTexts[index] != null)
        {
            _offerTitleTexts[index].text = purchased ? "구입 완료" : hasItem ? $"{GetItemName(item)} Lv.{_itemLevels[index]}" : "상품 없음";
        }
        if (_offerDescTexts != null && index < _offerDescTexts.Length && _offerDescTexts[index] != null)
        {
            _offerDescTexts[index].text = purchased ? "대기석에 지급했습니다" : hasItem ? GetItemEffect(item, _itemLevels[index]) : "아이템 데이터를 찾을 수 없습니다";
        }
        if (_offerPriceTexts != null && index < _offerPriceTexts.Length && _offerPriceTexts[index] != null)
        {
            _offerPriceTexts[index].text = hasItem && !purchased ? $"{_itemPrices[index]} 은화" : string.Empty;
        }
        if (_offerButtons[index] != null)
        {
            _offerButtons[index].interactable = hasItem && !purchased;
        }
        if (_offerBackgrounds != null && index < _offerBackgrounds.Length && _offerBackgrounds[index] != null)
        {
            _offerBackgrounds[index].color = purchased ? new Color(0.52f, 0.52f, 0.49f, 1f) : Color.white;
        }
        if (_offerButtons[index] != null && _offerButtons[index].TryGetComponent(out Outline outline))
        {
            outline.enabled = false;
        }

        if (_purchaseButtons != null && index < _purchaseButtons.Length && _purchaseButtons[index] != null)
        {
            _purchaseButtons[index].interactable = hasItem && !purchased;
            _purchaseButtons[index].gameObject.SetActive(true);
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

    private void SetFinishButton()
    {
        if (_finishButton != null)
        {
            _finishButton.interactable = true;
        }
        if (_finishButtonText != null)
        {
            _finishButtonText.text = "거래 완료";
        }
    }

    private static ColorBlock MakeButtonColors(Color normal, Color highlighted, Color pressed)
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        colors.selectedColor = highlighted;
        colors.fadeDuration = 0.12f;
        return colors;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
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
