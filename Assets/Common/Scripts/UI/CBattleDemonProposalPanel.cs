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

    [Header("패널 UI")]
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _conditionText;
    [SerializeField] private TMP_Text _rewardText;
    [SerializeField] private TMP_Text _resultText;
    [SerializeField] private Image _rewardIcon;
    [SerializeField] private Button _acceptButton;
    [SerializeField] private Button _rejectButton;
    [SerializeField] private Button _closeButton;

    #endregion

    #region 내부 변수

    private SRiskProposal _currentProposal;
    private SRolledRisk _currentRisk;
    private SRolledReward _currentReward;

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
        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(OnCloseClicked);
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
        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveListener(OnCloseClicked);
        }
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 데이터에서 제안을 무작위로 뽑아 패널 표시
    /// </summary>
    public void ShowRandomProposal()
    {
        if (_riskData == null || !_riskData.TryRollRandomProposal(_stageNumber, out _currentProposal, out _currentRisk, out _currentReward))
        {
            Debug.LogWarning("[CBattleDemonProposalPanel] 현재 스테이지에 표시할 제안이 없습니다.", this);
            return;
        }

        if (_titleText != null)
        {
            _titleText.text = "악마의 유혹";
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

        SetChoiceButtons(true);
        if (_closeButton != null)
        {
            _closeButton.gameObject.SetActive(false);
        }
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }

    /// <summary>
    /// 유혹을 수락하고 결과 표시
    /// </summary>
    public void OnAcceptClicked()
    {
        if (_resultText != null)
        {
            _resultText.text = "제안을 수락했습니다";
        }
        SetChoiceButtons(false);
        SetCloseButtonActive(true);
    }

    /// <summary>
    /// 유혹을 거절하고 결과 표시
    /// </summary>
    public void OnRejectClicked()
    {
        if (_resultText != null)
        {
            _resultText.text = "제안을 거절했습니다";
        }
        SetChoiceButtons(false);
        SetCloseButtonActive(true);
    }

    /// <summary>
    /// 결과를 확인하고 패널 닫기
    /// </summary>
    public void OnCloseClicked()
    {
        gameObject.SetActive(false);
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

    private void SetChoiceButtons(bool isActive)
    {
        if (_acceptButton != null)
        {
            _acceptButton.gameObject.SetActive(isActive);
        }
        if (_rejectButton != null)
        {
            _rejectButton.gameObject.SetActive(isActive);
        }
    }

    private void SetCloseButtonActive(bool isActive)
    {
        if (_closeButton != null)
        {
            _closeButton.gameObject.SetActive(isActive);
        }
    }

    #endregion
}
