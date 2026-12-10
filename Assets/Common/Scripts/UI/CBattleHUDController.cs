using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 HUD 표시와 버튼 입력 연결
/// </summary>
public enum EBattleNextActionType
{
    None,
    SlotReward,
    Shop,
    DemonProposal
}

/// <summary>
/// 전투 HUD 표시와 매니저 연결
/// </summary>
public sealed class CBattleHUDController : MonoBehaviour
{
    #region 인스펙터

    [Header("상단 HUD")]
    [SerializeField] private TMP_Text _silverText;
    [SerializeField] private TMP_Text _stageText;
    [SerializeField] private TMP_Text _roundText;
    [SerializeField] private TMP_Text _lifeCountText;
    [SerializeField] private TMP_Text _populationText;
    [SerializeField] private TMP_Text _nextActionText;

    [Header("목숨 표시 아이콘")]
    [SerializeField] private Image _lifeIcon;

    [Header("인구 표시 아이콘")]
    [SerializeField] private Image _populationIcon;

    [Header("퇴각 팝업")]
    [SerializeField] private Button _retreatButton;
    [SerializeField] private GameObject _retreatPopup;
    [SerializeField] private Button _retreatConfirmButton;
    [SerializeField] private Button _retreatCancelButton;

    [Header("게임 종료 팝업")]
    [SerializeField] private GameObject _gameOverPopup;
    [SerializeField] private Button _gameOverConfirmButton;

    [Header("스테이지 클리어 팝업")]
    [SerializeField] private GameObject _stageClearPopup;
    [SerializeField] private TMP_Text _clearRecordText;
    [SerializeField] private TMP_Text _clearDifficultyText;
    [SerializeField] private TMP_Text _clearGoldText;
    [SerializeField] private Button _stageClearConfirmButton;

    [Header("표시 문구")]
    [SerializeField] private string _stageLabel = "스테이지";
    [SerializeField] private string _noneActionLabel = "다음 라운드 정보 없음";
    [SerializeField] private string _slotRewardLabel = "다음 라운드: 슬롯 보상";
    [SerializeField] private string _shopLabel = "다음 라운드: 상점";
    [SerializeField] private string _demonProposalLabel = "다음 라운드: 악마의 제안";

    #endregion

    #region 내부 변수

    private CurrencyManager _currencyManager;
    private readonly List<Image> _lifeIconList = new List<Image>();
    private int _silver;
    private int _stageNumber = 1;
    private int _roundNumber = 1;
    private int _roundCount = 15;
    private int _currentLives = 3;
    private int _maxLives = 3;
    private int _currentPopulation = 3;
    private int _maxPopulation = 3;
    private EBattleNextActionType _nextActionType;

    #endregion

    #region 이벤트 함수

    private void OnEnable()
    {
        SubscribeButtons();
        SubscribeCurrencyManager();
    }

    private void Start()
    {
        SubscribeCurrencyManager();
        if (_currencyManager != null)
        {
            _silver = _currencyManager.Silver;
        }

        RenderAll();
        SetPopupActive(_retreatPopup, false);
        SetPopupActive(_gameOverPopup, _currentLives <= 0);
    }

    private void OnDisable()
    {
        UnsubscribeButtons();
        UnsubscribeCurrencyManager();
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 현재 스테이지와 라운드 정보를 표시
    /// </summary>
    public void SetStageRound(int stageNumber, int roundNumber, int roundCount)
    {
        _stageNumber = Mathf.Max(1, stageNumber);
        _roundCount = Mathf.Max(1, roundCount);
        _roundNumber = Mathf.Clamp(roundNumber, 1, _roundCount);
        RenderStage();
    }

    /// <summary>
    /// 스테이지 클리어 결과 팝업 표시
    /// </summary>
    public void ShowStageClearPopup(int recordRound, string difficulty, int clearGold)
    {
        if (_clearRecordText != null)
        {
            _clearRecordText.text = $"라운드 {Mathf.Max(1, recordRound)}";
        }
        if (_clearDifficultyText != null)
        {
            _clearDifficultyText.text = difficulty;
        }
        if (_clearGoldText != null)
        {
            _clearGoldText.text = $"보상 골드 {Mathf.Max(0, clearGold):N0}";
        }

        SetPopupActive(_stageClearPopup, true);
    }

    /// <summary>
    /// 현재 목숨 수 표시
    /// </summary>
    public void SetLives(int currentLives, int maxLives)
    {
        _maxLives = Mathf.Max(1, maxLives);
        _currentLives = Mathf.Clamp(currentLives, 0, _maxLives);
        RenderLives();
        SetPopupActive(_gameOverPopup, _currentLives <= 0);
    }

    /// <summary>
    /// 현재 인구 수 표시
    /// </summary>
    public void SetPopulation(int currentPopulation, int maxPopulation)
    {
        _maxPopulation = Mathf.Max(0, maxPopulation);
        _currentPopulation = Mathf.Clamp(currentPopulation, 0, _maxPopulation);
        RenderPopulation();
    }

    /// <summary>
    /// 다음 라운드 행동 예고 표시
    /// </summary>
    public void SetNextActionPreview(EBattleNextActionType actionType)
    {
        _nextActionType = actionType;
        RenderNextAction();
    }

    /// <summary>
    /// 퇴각 확인 팝업 표시
    /// </summary>
    public void OnRetreatButtonClicked()
    {
        SetPopupActive(_retreatPopup, true);
    }

    /// <summary>
    /// 퇴각을 취소하고 팝업 닫기
    /// </summary>
    public void OnRetreatCanceled()
    {
        SetPopupActive(_retreatPopup, false);
    }

    /// <summary>
    /// 퇴각을 확정하고 메인 화면으로 이동
    /// </summary>
    public void OnRetreatConfirmed()
    {
        SetPopupActive(_retreatPopup, false);
        LoadMainScene();
    }

    /// <summary>
    /// 게임 종료를 확인하고 메인 화면으로 이동
    /// </summary>
    public void OnGameOverConfirmed()
    {
        SetPopupActive(_gameOverPopup, false);
        LoadMainScene();
    }

    /// <summary>
    /// 클리어 팝업을 닫고 메인 화면으로 이동
    /// </summary>
    public void OnStageClearConfirmed()
    {
        SetPopupActive(_stageClearPopup, false);
        LoadMainScene();
    }

    #endregion

    #region 커스텀 메소드 (Private)

    private void SubscribeButtons()
    {
        if (_retreatButton != null)
        {
            _retreatButton.onClick.AddListener(OnRetreatButtonClicked);
        }
        if (_retreatConfirmButton != null)
        {
            _retreatConfirmButton.onClick.AddListener(OnRetreatConfirmed);
        }
        if (_retreatCancelButton != null)
        {
            _retreatCancelButton.onClick.AddListener(OnRetreatCanceled);
        }
        if (_gameOverConfirmButton != null)
        {
            _gameOverConfirmButton.onClick.AddListener(OnGameOverConfirmed);
        }
        if (_stageClearConfirmButton != null)
        {
            _stageClearConfirmButton.onClick.AddListener(OnStageClearConfirmed);
        }
    }

    private void UnsubscribeButtons()
    {
        if (_retreatButton != null)
        {
            _retreatButton.onClick.RemoveListener(OnRetreatButtonClicked);
        }
        if (_retreatConfirmButton != null)
        {
            _retreatConfirmButton.onClick.RemoveListener(OnRetreatConfirmed);
        }
        if (_retreatCancelButton != null)
        {
            _retreatCancelButton.onClick.RemoveListener(OnRetreatCanceled);
        }
        if (_gameOverConfirmButton != null)
        {
            _gameOverConfirmButton.onClick.RemoveListener(OnGameOverConfirmed);
        }
        if (_stageClearConfirmButton != null)
        {
            _stageClearConfirmButton.onClick.RemoveListener(OnStageClearConfirmed);
        }
    }

    private void SubscribeCurrencyManager()
    {
        if (!CurrencyManager.HasInstance || _currencyManager == CurrencyManager.Instance)
        {
            return;
        }

        UnsubscribeCurrencyManager();
        _currencyManager = CurrencyManager.Instance;
        _currencyManager.OnSilverChanged += OnSilverChanged;
        _silver = _currencyManager.Silver;
    }

    private void UnsubscribeCurrencyManager()
    {
        if (_currencyManager == null)
        {
            return;
        }

        _currencyManager.OnSilverChanged -= OnSilverChanged;
        _currencyManager = null;
    }

    private void OnSilverChanged(int amount)
    {
        _silver = Mathf.Max(0, amount);
        RenderSilver();
    }

    private void RenderAll()
    {
        RenderSilver();
        RenderStage();
        RenderLives();
        RenderPopulation();
        RenderNextAction();
    }

    private void RenderSilver()
    {
        if (_silverText != null)
        {
            _silverText.text = _silver.ToString("N0");
        }
    }

    private void RenderStage()
    {
        if (_stageText != null)
        {
            _stageText.text = $"{_stageLabel} {_stageNumber}";
        }
        if (_roundText != null)
        {
            _roundText.text = $"라운드 {_roundNumber}/{_roundCount}";
        }
    }

    private void RenderLives()
    {
        if (_lifeIcon != null)
        {
            if (_lifeIconList.Count == 0)
            {
                _lifeIconList.Add(_lifeIcon);
            }

            RectTransform baseRect = _lifeIcon.rectTransform;
            while (_lifeIconList.Count < _maxLives)
            {
                GameObject iconObject = Instantiate(_lifeIcon.gameObject, _lifeIcon.transform.parent);
                iconObject.name = $"imgLife{_lifeIconList.Count + 1}";
                RectTransform iconRect = iconObject.GetComponent<RectTransform>();
                iconRect.anchoredPosition = baseRect.anchoredPosition + new Vector2((_lifeIconList.Count) * 19f, 0f);
                _lifeIconList.Add(iconObject.GetComponent<Image>());
            }

            for (int i = 0; i < _lifeIconList.Count; i++)
            {
                if (_lifeIconList[i] != null)
                {
                    _lifeIconList[i].gameObject.SetActive(i < _currentLives);
                }
            }
        }

        if (_lifeCountText != null)
        {
            _lifeCountText.text = $"{_currentLives}/{_maxLives}";
        }
    }

    private void RenderPopulation()
    {
        if (_populationText != null)
        {
            _populationText.text = $"{_currentPopulation}/{_maxPopulation}";
        }
        if (_populationIcon != null)
        {
            _populationIcon.enabled = true;
        }
    }

    private void RenderNextAction()
    {
        if (_nextActionText == null)
        {
            return;
        }

        switch (_nextActionType)
        {
            case EBattleNextActionType.SlotReward:
                _nextActionText.text = _slotRewardLabel;
                break;
            case EBattleNextActionType.Shop:
                _nextActionText.text = _shopLabel;
                break;
            case EBattleNextActionType.DemonProposal:
                _nextActionText.text = _demonProposalLabel;
                break;
            default:
                _nextActionText.text = _noneActionLabel;
                break;
        }
    }

    private void SetPopupActive(GameObject popup, bool isActive)
    {
        if (popup != null)
        {
            popup.SetActive(isActive);
        }
    }

    private void LoadMainScene()
    {
        if (SceneTransitionManager.HasInstance)
        {
            SceneTransitionManager.Instance.LoadMainScene();
            return;
        }

        Debug.LogWarning("[CBattleHUDController] SceneTransitionManager 인스턴스 없음", this);
    }

    #endregion
}
