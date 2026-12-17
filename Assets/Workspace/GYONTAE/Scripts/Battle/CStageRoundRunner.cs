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

    // 목숨을 모두 잃었을 때
    public event Action OnGameOver;

    [Header("참조")]
    [SerializeField] private CBattleManager _battle;
    [SerializeField] private CBattleShopPanel _shopPanel;
    [SerializeField] private CBattleDemonProposalPanel _demonProposalPanel;

    [Header("악마의 제안")]
    [SerializeField, Range(0f, 1f)] private float _demonProposalChance = 0.35f;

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
    private bool _waitingForShop;
    private bool _waitingForDemonProposal;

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
        PrepareRound(0, false);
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
    /// 전투가 끝나면 승리 → 보상 + 다음 라운드, 패배 → 목숨 차감 (같은 라운드는 전투 시작 버튼으로 재도전)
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
    /// 라운드 승리를 알리고 다음 라운드로 넘어간다. 마지막 라운드였으면 클리어 처리
    /// </summary>
    private void HandleRoundWon()
    {
        int reward = GetRoundReward();
        OnRoundWon?.Invoke(_roundIndex, reward);

        if (_logRound)
        {
            Debug.Log($"[Round] {_stage.Name} 라운드 {_roundIndex + 1} 승리 (은화 +{reward})");
        }

        if (_roundIndex + 1 < RoundCount)
        {
            PrepareRound(_roundIndex + 1);
            return;
        }

        _isStageCleared = true;

        if (_logRound)
        {
            Debug.Log($"[Round] {_stage.Name} 클리어 (골드 +{_stage.ClearGold})");
        }

        OnStageCleared?.Invoke(_stage.ClearGold);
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
            OnGameOver?.Invoke();
            return;
        }

        // 바로 재시작하지 않는다 → 배치 / 소환을 다시 정비한 뒤 전투 시작 버튼으로 같은 라운드 재도전
        OnRoundLost?.Invoke(_roundIndex, _lives);
    }

    /// <summary>
    /// 라운드를 전투 매니저가 쓰는 스테이지 데이터로 바꿔 넘긴다. 전투가 없는 라운드(상점 / 아이템)는 건너뛴다.
    /// 악마의 제안을 먼저 처리한 뒤 라운드 종류에 맞는 흐름을 시작
    /// </summary>
    private void PrepareRound(int roundIndex, bool checkDemonProposal = true)
    {
        _roundIndex = roundIndex;
        DestroyRuntimeStage();

        CStageSO.EStageType stageType = _stage.StageInfos[roundIndex]._stageType;
        bool isSpecialRound = stageType == CStageSO.EStageType.Shop || stageType == CStageSO.EStageType.Item;
        if (checkDemonProposal && TryShowDemonProposal(isSpecialRound))
        {
            _waitingForDemonProposal = true;
            OnRoundChanged?.Invoke(_roundIndex);
            return;
        }

        if (stageType == CStageSO.EStageType.Item)
        {
            OnRoundChanged?.Invoke(_roundIndex);
            if (_logRound)
            {
                Debug.Log($"[Round] 라운드 {roundIndex + 1} Item 처리 TODO");
            }

            if (roundIndex + 1 < RoundCount)
            {
                PrepareRound(roundIndex + 1, false);
                return;
            }

            _isStageCleared = true;
            OnStageCleared?.Invoke(_stage.ClearGold);
            return;
        }

        if (stageType == CStageSO.EStageType.Shop)
        {
            OnRoundChanged?.Invoke(_roundIndex);
            _waitingForShop = true;

            if (_shopPanel == null)
            {
                Debug.LogWarning("[Round] CBattleShopPanel 이 없어 상점 라운드를 건너뜁니다.", this);
                HandleShopClosed();
                return;
            }

            AudioManager.Instance.Play(AudioKey.BattleShopOpen);
            _shopPanel.ShowShop();
            return;
        }

        _runtimeStage = _converter.CreateRoundStage(_stage, _roundIndex);

        if (_battle != null)
        {
            _battle.SetStage(_runtimeStage);
        }

        if (_logRound)
        {
            Debug.Log($"[Round] {_stage.Name} 라운드 {_roundIndex + 1} / {RoundCount} 준비 (몬스터 {_runtimeStage.Waves[0].Spawns.Length})");
        }

        OnRoundChanged?.Invoke(_roundIndex);
    }

    private bool TryShowDemonProposal(bool isSpecialRound)
    {
        if (_demonProposalPanel == null || (!isSpecialRound && UnityEngine.Random.value > _demonProposalChance))
        {
            return false;
        }

        AudioManager.Instance.Play(AudioKey.BattleDomonProposal);
        return _demonProposalPanel.ShowRandomProposal(_stageNumber);
    }

    private void HandleDemonProposalClosed()
    {
        if (!_waitingForDemonProposal)
        {
            return;
        }

        _waitingForDemonProposal = false;
        PrepareRound(_roundIndex, false);
    }

    private void HandleShopClosed()
    {
        if (!_waitingForShop)
        {
            return;
        }

        _waitingForShop = false;
        if (_roundIndex + 1 < RoundCount)
        {
            PrepareRound(_roundIndex + 1, false);
            return;
        }

        _isStageCleared = true;
        OnStageCleared?.Invoke(_stage.ClearGold);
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
