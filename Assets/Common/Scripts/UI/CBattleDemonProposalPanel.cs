using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 무작위 악마 제안을 표시하고 선택 처리
/// </summary>
public sealed class CBattleDemonProposalPanel : MonoBehaviour
{
    #region 인스펙터

    [Header("데이터")]
    [SerializeField] private CDataSO_Risk _riskData;
    [SerializeField] private int _stageNumber = 1;
    [SerializeField, Min(1)] private int _effectDurationTurns = 3;
    [SerializeField] private CBattleDemonEffectStatus _effectStatus;

    [Header("패널 UI")]
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _conditionText;
    [SerializeField] private TMP_Text _rewardText;
    [SerializeField] private TMP_Text _resultText;
    [SerializeField] private Image _rewardIcon;
    [SerializeField] private Button _acceptButton;
    [SerializeField] private Button _rejectButton;

    #endregion

    #region 내부 변수

    private SRiskProposal _currentProposal;
    private SRolledRisk _currentRisk;
    private SRolledReward _currentReward;
    private bool _isProposalOpen;
    private bool _isChoiceLocked;
    private float? _rewardTextAuthoredLeftAnchor;

    private const float ChoiceCloseDelay = 0.2f;

    public event System.Action OnProposalClosed;

    #endregion

    #region 이벤트 함수

    private void OnEnable()
    {
        if (_acceptButton != null)
        {
            _acceptButton.onClick.AddListener(OnAcceptClicked);
        }
        if (_rejectButton != null)
        {
            _rejectButton.onClick.AddListener(OnRejectClicked);
        }
    }

    private void OnDisable()
    {
        if (_acceptButton != null)
        {
            _acceptButton.onClick.RemoveListener(OnAcceptClicked);
        }
        if (_rejectButton != null)
        {
            _rejectButton.onClick.RemoveListener(OnRejectClicked);
        }
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 데이터에서 제안을 무작위로 뽑아 패널 표시
    /// </summary>
    public void ShowRandomProposal()
    {
        ShowRandomProposal(_stageNumber);
    }

    /// <summary>
    /// 스테이지 번호에 맞는 제안을 무작위로 뽑아 패널 표시
    /// </summary>
    public bool ShowRandomProposal(int stageNumber)
    {
        _stageNumber = Mathf.Max(1, stageNumber);
        if (_riskData == null || !_riskData.TryRollRandomProposal(_stageNumber, out _currentProposal, out _currentRisk, out _currentReward))
        {
            Debug.LogWarning("[CBattleDemonProposalPanel] 현재 스테이지에 표시할 제안이 없습니다.", this);
            return false;
        }

        if (_titleText != null)
        {
            _titleText.text = "악마의 제안";
        }
        if (_conditionText != null)
        {
            _conditionText.text = BuildRiskMessage();
        }
        if (_rewardText != null)
        {
            _rewardText.text = BuildRewardMessage();
        }
        if (_rewardIcon != null)
        {
            Sprite[] sprites = _currentReward.HasEquipment && _currentReward.Equipment != null ? _currentReward.Equipment.Sprites : null;
            _rewardIcon.sprite = sprites != null && sprites.Length > 0 ? sprites[0] : null;
            _rewardIcon.enabled = _rewardIcon.sprite != null;
        }
        if (_resultText != null)
        {
            _resultText.text = string.Empty;
        }

        ApplyRewardTextLayout();

        SetChoiceButtons(true);
        transform.SetAsLastSibling();
        _isProposalOpen = true;
        _isChoiceLocked = false;
        gameObject.SetActive(true);
        return true;
    }

    /// <summary>
    /// 유혹을 수락하고 효과 적용 후 패널 닫기
    /// </summary>
    public void OnAcceptClicked()
    {
        if (!_isProposalOpen || _isChoiceLocked)
        {
            return;
        }

        PlayButtonSound();
        if (!TryApplyReward())
        {
            return;
        }

        if (_effectStatus == null)
        {
            _effectStatus = FindFirstObjectByType<CBattleDemonEffectStatus>();
        }
        if (_effectStatus != null)
        {
            _effectStatus.ApplyEffect(_currentRisk, _effectDurationTurns);
        }

        BeginChoiceClose();
    }

    /// <summary>
    /// 유혹을 거절하고 패널 닫기
    /// </summary>
    public void OnRejectClicked()
    {
        if (!_isProposalOpen || _isChoiceLocked)
        {
            return;
        }

        PlayButtonSound();
        BeginChoiceClose();
    }


    public void ApplyRewardTextLayout()
    {
        if (_rewardText == null)
        {
            return;
        }

        RectTransform rect = _rewardText.rectTransform;
        Vector2 anchorMin = rect.anchorMin;
        _rewardTextAuthoredLeftAnchor ??= anchorMin.x;

        bool hasVisibleIcon = _rewardIcon != null && _rewardIcon.enabled && _rewardIcon.sprite != null;
        anchorMin.x = hasVisibleIcon ? _rewardTextAuthoredLeftAnchor.Value : 1f - rect.anchorMax.x;
        rect.anchorMin = anchorMin;

        _rewardText.horizontalAlignment = HorizontalAlignmentOptions.Center;
        _rewardText.margin = Vector4.zero;
    }

    #endregion

    #region 커스텀 메소드 (Private)

    private string BuildRiskMessage()
    {
        string riskText;
        switch (_currentRisk.Type)
        {
            case EMonsterRiskType.MonsterCount:
                riskText = $"몬스터 수 +{_currentRisk.Value}";
                break;
            case EMonsterRiskType.MonsterHp:
                riskText = $"몬스터 체력 +{_currentRisk.Value}%";
                break;
            default:
                riskText = $"몬스터 공격력 +{_currentRisk.Value}%";
                break;
        }

        return $"{riskText}\n(스테이지 {_currentProposal.MinStage}~{_currentProposal.MaxStage})";
    }

    private string BuildRewardMessage()
    {
        string rewardText = string.Empty;
        if (_currentReward.HasSilver)
        {
            rewardText = $"은화 {_currentReward.SilverAmount}개";
        }
        if (_currentReward.HasEquipment && _currentReward.Equipment != null)
        {
            string itemName = string.IsNullOrWhiteSpace(_currentReward.Equipment.name) ? "장비" : _currentReward.Equipment.name;
            if (!string.IsNullOrEmpty(rewardText))
            {
                rewardText += "\n";
            }
            rewardText += $"{_currentReward.Grade} 장비: {itemName}";
        }

        return rewardText;
    }

    /// <summary>
    /// 수락 보상을 실제 재화와 대기석 장비로 지급한다.
    /// </summary>
    private bool TryApplyReward()
    {
        if (!_currentReward.HasEquipment && !_currentReward.HasSilver)
        {
            ShowRewardError("지급할 보상이 없습니다");
            return false;
        }

        CurrencyManager currencyManager = CurrencyManager.Instance;
        if (_currentReward.HasSilver && _currentReward.SilverAmount > 0)
        {
            if (currencyManager == null || _currentReward.SilverAmount > int.MaxValue - currencyManager.Silver)
            {
                ShowRewardError("은화 보상을 지급할 수 없습니다");
                return false;
            }
        }

        CItemBoard itemBoard = null;
        if (_currentReward.HasEquipment)
        {
            itemBoard = FindFirstObjectByType<CItemBoard>();
            if (itemBoard == null || !itemBoard.CanPlaceItemToBench(_currentReward.Equipment))
            {
                ShowRewardError("장비를 받을 대기석 공간이 없습니다");
                return false;
            }
        }

        if (_currentReward.HasEquipment)
        {
            int itemLevel = (int)_currentReward.Grade + 1;
            if (!itemBoard.TryPlaceItemToBench(_currentReward.Equipment, itemLevel))
            {
                ShowRewardError("장비 보상 지급에 실패했습니다");
                return false;
            }
        }

        if (_currentReward.HasSilver && _currentReward.SilverAmount > 0 && !currencyManager.AddSilver(_currentReward.SilverAmount))
        {
            Debug.LogError("[CBattleDemonProposalPanel] 장비는 지급했지만 은화 보상 지급에 실패했습니다", this);
        }

        return true;
    }

    private void ShowRewardError(string message)
    {
        if (_resultText != null)
        {
            _resultText.text = message;
        }
        Debug.LogWarning($"[CBattleDemonProposalPanel] {message}", this);
    }

    private void SetChoiceButtons(bool isActive)
    {
        if (_acceptButton != null)
        {
            _acceptButton.gameObject.SetActive(isActive);
            _acceptButton.interactable = isActive;
        }
        if (_rejectButton != null)
        {
            _rejectButton.gameObject.SetActive(isActive);
            _rejectButton.interactable = isActive;
        }
    }

    private void CloseProposal()
    {
        gameObject.SetActive(false);
        if (!_isProposalOpen)
        {
            return;
        }

        _isProposalOpen = false;
        OnProposalClosed?.Invoke();
    }

    private void BeginChoiceClose()
    {
        _isChoiceLocked = true;
        if (_acceptButton != null)
        {
            _acceptButton.interactable = false;
        }
        if (_rejectButton != null)
        {
            _rejectButton.interactable = false;
        }

        StartCoroutine(CloseProposalAfterDelay());
    }

    private IEnumerator CloseProposalAfterDelay()
    {
        yield return new WaitForSecondsRealtime(ChoiceCloseDelay);
        CloseProposal();
    }

    private static void PlayButtonSound()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.UIButton01);
        }
    }

    #endregion
}
