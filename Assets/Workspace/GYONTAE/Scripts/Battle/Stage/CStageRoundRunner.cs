using System;
using UnityEngine;

/// <summary>
/// 팀 공용 스테이지 데이터(CStageSO)를 라운드 단위로 진행한다.
/// 라운드 하나 = 전투 하나 (웨이브 1개) → 승리 / 패배 / 클리어를 이벤트로 알린다. (보상 지급은 CStageRewardGiver)
/// </summary>
public class CStageRoundRunner : MonoBehaviour
{
    // 진행 중인 스테이지 (없으면 null → 전투 매니저의 테스트 스테이지를 그대로 쓴다)
    public CStageSO Stage => _stage;

    // 현재 라운드 번호 (0부터)
    public int RoundIndex => _roundIndex;

    public int NextRoundNumber => _canAdvanceRound ? _roundIndex + 2 : _roundIndex + 1;

    // 전체 라운드 수
    public int RoundCount => _stage != null && _stage.StageInfos != null ? _stage.StageInfos.Length : 0;

    // 스테이지 번호 (에셋 이름 끝의 숫자, 없으면 1) → HUD 표시용
    public int StageNumber => _stageNumber;

    // 남은 목숨
    public int Lives => _lives;

    // 최대 목숨
    public int MaxLives => _maxLives;

    // 모든 라운드를 이겼는지
    public bool IsStageCleared => _isStageCleared;

    // 라운드가 바뀌었을 때 (라운드 번호)
    public event Action<int> OnRoundChanged;

    // 목숨이 바뀌었을 때 (남은 목숨, 최대 목숨)
    public event Action<int, int> OnLivesChanged;

    // 라운드를 이겼을 때 (라운드 번호, 라운드 보상 은화) → 지급은 CStageRewardGiver 가 맡는다
    public event Action<int, int> OnRoundWon;

    // 라운드를 졌지만 목숨이 남았을 때 (라운드 번호, 남은 목숨) → 위로 보상은 CStageRewardGiver 가 맡는다
    public event Action<int, int> OnRoundLost;

    // 마지막 라운드까지 이겼을 때 (클리어 골드)
    public event Action<int> OnStageCleared;

    [Header("참조")]
    [SerializeField] private CBattleManager _battle;
    [SerializeField] private CBattleShopPanel _shopPanel;
    [SerializeField] private CBattleSlotMachine _slotMachinePanel;
    [SerializeField] private CBattleDemonProposalPanel _demonProposalPanel;
    [SerializeField] private CBattleNoticeUI _noticeUI;

    [Header("스테이지")]
    // 스테이지 선택 화면(CSaveLoad)을 거치지 않고 실행할 때 쓸 스테이지 (비워 두면 전투 매니저의 테스트 스테이지 사용)
    [SerializeField] private CStageSO _testStage;

    [Header("라운드 변환 (CStageSO → 전투 데이터)")]
    [SerializeField] private CStageSOConverter _converter = new CStageSOConverter();

    [Header("목숨")]
    [SerializeField] private int _maxLives = 3;

    [Header("디버그")]
    [SerializeField] private bool _logRound = true;

    private CStageSO _stage;
    private CStageData _runtimeStage;
    private int _roundIndex;
    private int _stageNumber = 1;
    private int _lives;
    private bool _isStageCleared;
    private bool _waitingForNotice;       // 승리 / 패배 배너가 떠 있는지
    private bool _waitingForShop;
    private bool _waitingForSlotMachine;
    private bool _waitingForDemonProposal;
    private bool _canAdvanceRound;      // 이번 라운드를 이겨서 다음으로 넘어갈 수 있는지
    private bool _roundEventConsumed;

    /// <summary>
    /// 전투 매니저 참조가 비어 있으면 같은 오브젝트에서 찾고 목숨을 채운다.
    /// </summary>
    private void Awake()
    {
        if (_battle == null)
        {
            _battle = GetComponent<CBattleManager>();
        }
        if (_shopPanel == null)
        {
            _shopPanel = FindFirstObjectByType<CBattleShopPanel>(FindObjectsInactive.Include);
        }
        if (_slotMachinePanel == null)
        {
            _slotMachinePanel = FindFirstObjectByType<CBattleSlotMachine>(FindObjectsInactive.Include);
        }
        if (_demonProposalPanel == null)
        {
            _demonProposalPanel = FindFirstObjectByType<CBattleDemonProposalPanel>(FindObjectsInactive.Include);
        }

        _maxLives = Mathf.Max(1, _maxLives);
        _lives = _maxLives;
    }

    /// <summary>
    /// 전투 결과 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (_battle != null)
        {
            _battle.OnStateChanged += HandleBattleStateChanged;
        }
        if (_shopPanel != null)
        {
            _shopPanel.OnShopClosed += HandleShopClosed;
        }
        if (_slotMachinePanel != null)
        {
            _slotMachinePanel.OnSlotMachineClosed += HandleSlotMachineClosed;
        }
        if (_demonProposalPanel != null)
        {
            _demonProposalPanel.OnProposalClosed += HandleDemonProposalClosed;
        }
    }

    /// <summary>
    /// 선택된 스테이지를 읽어 첫 라운드를 준비한다.
    /// </summary>
    private void Start()
    {
        CStageSO selected = CSaveLoad.HasInstance ? CSaveLoad.Instance.SelectedStageSO : null;
        _stage = selected != null ? selected : _testStage;

        if (_stage == null || RoundCount == 0)
        {
            if (_logRound)
            {
                Debug.Log("[Round] 선택된 CStageSO 가 없어 전투 매니저의 테스트 스테이지로 진행합니다.");
            }

            _stage = null;
            return;
        }

        _stageNumber = ParseStageNumber(_stage.name);
        PrepareCombatRound(0);
    }

    /// <summary>
    /// 전투 결과 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_battle != null)
        {
            _battle.OnStateChanged -= HandleBattleStateChanged;
        }
        if (_shopPanel != null)
        {
            _shopPanel.OnShopClosed -= HandleShopClosed;
        }
        if (_slotMachinePanel != null)
        {
            _slotMachinePanel.OnSlotMachineClosed -= HandleSlotMachineClosed;
        }
        if (_demonProposalPanel != null)
        {
            _demonProposalPanel.OnProposalClosed -= HandleDemonProposalClosed;
        }
    }

    /// <summary>
    /// 런타임에 만든 스테이지 데이터를 정리한다.
    /// </summary>
    private void OnDestroy()
    {
        DestroyRuntimeStage();
    }

    /// <summary>
    /// 다음 라운드 종류 (마지막 라운드면 null) → HUD 다음 행동 예고용
    /// </summary>
    public CStageSO.EStageType? GetNextRoundType()
    {
        int next = _roundIndex + 1;

        if (_stage == null || next >= RoundCount)
        {
            return null;
        }

        return _stage.StageInfos[next]._stageType;
    }

    /// <summary>
    /// 현재 라운드의 클리어 보상 (은화)
    /// </summary>
    public int GetRoundReward()
    {
        if (_stage == null || _roundIndex >= RoundCount)
        {
            return 0;
        }

        return _stage.StageInfos[_roundIndex]._roundReward;
    }

    /// <summary>
    /// 전투 시작 입력 처리. 미리 배치된 몬스터와 전투를 시작한다.
    /// ㄴ 게임오버 / 스테이지 클리어 / 이벤트 창이 열려 있을 때는 시작하지 않는다.
    /// </summary>
    public void StartBattle()
    {
        if (_battle == null || IsBattleBlocked())
        {
            return;
        }

        _battle.StartBattle();
    }

    /// <summary>
    /// 지금 전투를 시작하면 안 되는 상태인지. (스테이지 없이 테스트할 때는 막지 않음)
    /// </summary>
    public bool IsBattleBlocked()
    {
        if (_stage == null)
        {
            return false;
        }

        return _lives <= 0 || _isStageCleared || _waitingForNotice || _waitingForDemonProposal || _waitingForShop || _waitingForSlotMachine;
    }

    /// <summary>
    /// 승리 시 보상과 종료 이벤트 처리
    /// 패배 시 목숨 차감
    /// </summary>
    private void HandleBattleStateChanged(EBattleState prev, EBattleState next)
    {
        if (_stage == null || _isStageCleared)
        {
            return;
        }

        switch (next)
        {
            case EBattleState.Win:
                HandleRoundWon();
                break;

            case EBattleState.Lose:
                HandleRoundLost();
                break;
        }
    }

    /// <summary>
    /// 라운드 승리 보상과 종료 이벤트 처리
    /// </summary>
    private void HandleRoundWon()
    {
        int reward = GetRoundReward();
        OnRoundWon?.Invoke(_roundIndex, reward);

        if (_logRound)
        {
            Debug.Log($"[Round] {_stage.Name} 라운드 {_roundIndex + 1} 승리 (은화 +{reward})");
        }

        _canAdvanceRound = true;
        ShowResultNotice(true);
    }

    /// <summary>
    /// 목숨을 하나 잃는다. 0 이 되면 게임오버, 남았으면 패배를 알린다.
    /// </summary>
    private void HandleRoundLost()
    {
        _lives = Mathf.Max(0, _lives - 1);
        OnLivesChanged?.Invoke(_lives, _maxLives);

        if (_logRound)
        {
            Debug.Log($"[Round] 라운드 {_roundIndex + 1} 패배 → 남은 목숨 {_lives}");
        }

        if (_lives == 0)
        {
            if (_noticeUI != null)
            {
                _noticeUI.ShowResult(false);
            }
            return;
        }

        // 바로 재시작하지 않는다 → 배치 / 소환을 다시 정비한 뒤 전투 시작 버튼으로 같은 라운드 재도전
        OnRoundLost?.Invoke(_roundIndex, _lives);
        ShowResultNotice(false);
    }

    /// <summary>
    /// 승리 / 패배 배너를 보여 주고, 끝나면 라운드를 이어서 진행한다. 배너가 없으면 바로 진행한다.
    /// </summary>
    private void ShowResultNotice(bool victory)
    {
        if (_noticeUI == null)
        {
            ContinueAfterResult();
            return;
        }

        // 배너 도중에 전투가 시작되면 다음 진행이 사라진다 → 끝날 때까지 막는다
        _waitingForNotice = true;
        _noticeUI.ShowResult(victory, ContinueAfterResult);
    }

    /// <summary>
    /// 라운드 이벤트를 보여 준다. 졌을 때 이미 봤으면 이벤트 없이 바로 마무리한다.
    /// </summary>
    private void ContinueAfterResult()
    {
        _waitingForNotice = false;

        if (!_roundEventConsumed)
        {
            _roundEventConsumed = true;
            ShowPostRoundEvent();
            return;
        }

        FinishRound();
    }

    /// <summary>
    /// 전투 라운드 데이터를 준비하고 몬스터를 미리 배치한다.
    /// </summary>
    private void PrepareCombatRound(int roundIndex)
    {
        _roundIndex = roundIndex;
        _roundEventConsumed = false;
        DestroyRuntimeStage();

        _runtimeStage = _converter.CreateRoundStage(_stage, _roundIndex);

        if (_battle != null)
        {
            _battle.SetStage(_runtimeStage);
            _battle.PlaceMonsters();
        }

        if (_logRound)
        {
            Debug.Log($"[Round] {_stage.Name} 라운드 {_roundIndex + 1} / {RoundCount} 준비 (몬스터 {_runtimeStage.Waves[0].Spawns.Length})");
        }

        OnRoundChanged?.Invoke(_roundIndex);
    }

    /// <summary>
    /// 전투 종료 후 악마 제안과 라운드 이벤트 표시
    /// </summary>
    private void ShowPostRoundEvent()
    {
        CStageSO.EStageType stageType = _stage.StageInfos[_roundIndex]._stageType;
        if (_logRound)
        {
            Debug.Log($"[Round] 라운드 {_roundIndex + 1} 종료 후 이벤트 확인 타입={stageType} 악마제안={_stage.StageInfos[_roundIndex]._enableDemonProposal}", this);
        }

        if (_stage.StageInfos[_roundIndex]._enableDemonProposal && TryShowDemonProposal())
        {
            _waitingForDemonProposal = true;
            return;
        }

        ShowRoundTypeEvent();
    }

    /// <summary>
    /// 설정된 라운드 이벤트 표시
    /// </summary>
    private void ShowRoundTypeEvent()
    {
        CStageSO.EStageType stageType = _stage.StageInfos[_roundIndex]._stageType;
        if (stageType == CStageSO.EStageType.Item)
        {
            if (_slotMachinePanel == null)
            {
                _slotMachinePanel = FindFirstObjectByType<CBattleSlotMachine>(FindObjectsInactive.Include);
            }

            if (_slotMachinePanel == null || !_slotMachinePanel.ShowSlotMachine())
            {
                Debug.LogWarning("[Round] 슬롯머신을 표시할 수 없어 아이템 이벤트를 건너뜀", this);
                FinishRound();
                return;
            }

            _waitingForSlotMachine = true;
            return;
        }

        if (stageType == CStageSO.EStageType.Shop)
        {
            if (_shopPanel == null)
            {
                _shopPanel = FindFirstObjectByType<CBattleShopPanel>(FindObjectsInactive.Include);
            }

            if (_shopPanel == null)
            {
                Debug.LogWarning("[Round] CBattleShopPanel 이 없어 상점 이벤트를 건너뜀", this);
                FinishRound();
                return;
            }

            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.Play(AudioKey.BattleShopOpen);
            }

            if (_logRound)
            {
                Debug.Log($"[Round] 라운드 {_roundIndex + 1} 상점 이벤트 표시", this);
            }
            _shopPanel.ShowShop();
            _waitingForShop = true;
            return;
        }

        if (_logRound)
        {
            Debug.Log($"[Round] 라운드 {_roundIndex + 1} Normal 이벤트 없음", this);
        }

        FinishRound();
    }

    /// <summary>
    /// 라운드 이벤트까지 끝난 뒤 다음 전투를 준비한다.
    /// ㄴ 졌으면 같은 라운드 몬스터를 다시 배치, 이겼으면 다음 라운드 준비, 마지막 라운드를 이겼으면 스테이지 클리어
    /// </summary>
    private void FinishRound()
    {
        if (!_canAdvanceRound)
        {
            if (_battle != null)
            {
                _battle.PlaceMonsters();
            }

            return;
        }

        _canAdvanceRound = false;

        if (_roundIndex + 1 < RoundCount)
        {
            PrepareCombatRound(_roundIndex + 1);
            return;
        }

        CompleteStage();
    }

    /// <summary>
    /// 스테이지 클리어 처리
    /// </summary>
    private void CompleteStage()
    {
        _isStageCleared = true;

        if (_logRound)
        {
            Debug.Log($"[Round] {_stage.Name} 클리어 (골드 +{_stage.ClearGold})");
        }

        OnStageCleared?.Invoke(_stage.ClearGold);
    }

    /// <summary>
    /// 악마의 제안 창을 띄운다. 창이 없거나 제안 후보가 없으면 false
    /// </summary>
    private bool TryShowDemonProposal()
    {
        if (_demonProposalPanel == null)
        {
            _demonProposalPanel = FindFirstObjectByType<CBattleDemonProposalPanel>(FindObjectsInactive.Include);
        }

        if (_demonProposalPanel == null)
        {
            Debug.LogWarning("[Round] 악마의 제안 패널을 찾을 수 없음", this);
            return false;
        }

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.BattleDomonProposal);
        }

        bool shown = _demonProposalPanel.ShowRandomProposal(_stageNumber);
        if (_logRound)
        {
            Debug.Log($"[Round] 라운드 {_roundIndex + 1} 악마 제안 {(shown ? "표시" : "후보 없음")}", this);
        }

        return shown;
    }

    /// <summary>
    /// 악마의 제안이 닫히면 라운드 이벤트(상점 / 슬롯머신)로 넘어간다.
    /// </summary>
    private void HandleDemonProposalClosed()
    {
        if (!_waitingForDemonProposal)
        {
            return;
        }

        _waitingForDemonProposal = false;
        ShowRoundTypeEvent();
    }

    /// <summary>
    /// 상점이 닫히면 라운드를 마무리한다.
    /// </summary>
    private void HandleShopClosed()
    {
        if (!_waitingForShop)
        {
            return;
        }

        _waitingForShop = false;
        FinishRound();
    }

    /// <summary>
    /// 슬롯머신이 닫히면 라운드를 마무리한다.
    /// </summary>
    private void HandleSlotMachineClosed()
    {
        if (!_waitingForSlotMachine)
        {
            return;
        }

        _waitingForSlotMachine = false;
        FinishRound();
    }

    /// <summary>
    /// 에셋 이름 끝의 숫자를 스테이지 번호로 쓴다. (Stage_01 → 1, 숫자가 없으면 1)
    /// </summary>
    private static int ParseStageNumber(string assetName)
    {
        int end = assetName.Length;
        int start = end;

        while (start > 0 && char.IsDigit(assetName[start - 1]))
        {
            start--;
        }

        if (start == end || !int.TryParse(assetName.Substring(start, end - start), out int number))
        {
            return 1;
        }

        return Mathf.Max(1, number);
    }

    /// <summary>
    /// 이전 라운드용으로 만든 스테이지 데이터를 지운다.
    /// </summary>
    private void DestroyRuntimeStage()
    {
        if (_runtimeStage == null)
        {
            return;
        }

        Destroy(_runtimeStage);
        _runtimeStage = null;
    }
}
