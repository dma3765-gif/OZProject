using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 전투 화면 버튼을 기능에 연결한다. (랜덤 영웅 뽑기 → 소환기, 진영 확장 → 확장기, 전투 시작 → 전투 매니저)
/// ㄴ 버튼은 이 컴포넌트가 코드로 구독하므로 Button 의 OnClick 은 비워 둔다. (HUD 컨트롤러와 같은 방식)
/// </summary>
public class CBattleControlsUI : MonoBehaviour
{
    [Header("버튼")]
    [SerializeField] private Button _summonButton;
    [SerializeField] private Button _expandButton;
    [SerializeField] private Button _startBattleButton;
    [SerializeField] private TMP_Text _summonCostText;
    [SerializeField] private TMP_Text _expandCostText;
    [SerializeField] private CBattleNoticeUI _noticeUI;

    [Header("기능 (비워 두면 씬에서 찾음)")]
    [SerializeField] private CHeroSummoner _summoner;
    [SerializeField] private CFieldExpander _expander;
    [SerializeField] private CHeroBoard _board;
    [SerializeField] private CBattleManager _battle;
    [SerializeField] private CStageRoundRunner _runner;

    [Header("디버그")]
    [SerializeField] private bool _logClick = true;

    /// <summary>
    /// 비어 있는 기능 참조를 씬에서 찾는다.
    /// </summary>
    private void Awake()
    {
        if (_summoner == null)
        {
            _summoner = FindFirstObjectByType<CHeroSummoner>();
        }

        if (_expander == null)
        {
            _expander = FindFirstObjectByType<CFieldExpander>();
        }

        if (_board == null)
        {
            _board = FindFirstObjectByType<CHeroBoard>();
        }

        if (_battle == null)
        {
            _battle = FindFirstObjectByType<CBattleManager>();
        }

        if (_runner == null)
        {
            _runner = FindFirstObjectByType<CStageRoundRunner>();
        }
    }

    /// <summary>
    /// 버튼 클릭과 확장 비용 변경을 구독하고 비용을 표시한다.
    /// </summary>
    private void OnEnable()
    {
        RefreshCostLabels();

        if (_summonButton != null)
        {
            _summonButton.onClick.AddListener(HandleSummonClicked);
        }

        if (_expandButton != null)
        {
            _expandButton.onClick.AddListener(HandleExpandClicked);
        }

        if (_expander != null)
        {
            _expander.OnExpanded += RefreshCostLabels;
        }

        if (_startBattleButton != null)
        {
            _startBattleButton.onClick.AddListener(HandleStartBattleClicked);
        }
    }

    /// <summary>
    /// 버튼 클릭과 확장 비용 변경 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_summonButton != null)
        {
            _summonButton.onClick.RemoveListener(HandleSummonClicked);
        }

        if (_expandButton != null)
        {
            _expandButton.onClick.RemoveListener(HandleExpandClicked);
        }

        if (_expander != null)
        {
            _expander.OnExpanded -= RefreshCostLabels;
        }

        if (_startBattleButton != null)
        {
            _startBattleButton.onClick.RemoveListener(HandleStartBattleClicked);
        }
    }

    /// <summary>
    /// 버튼 비용 숫자를 표시
    /// </summary>
    private void RefreshCostLabels()
    {
        if (_summonCostText != null)
        {
            _summonCostText.text = _summoner != null ? _summoner.SummonCost.ToString() : "0";
        }

        if (_expandCostText != null)
        {
            _expandCostText.text = _expander != null ? _expander.ExpandCost.ToString() : "0";
        }
    }

    /// <summary>
    /// 랜덤 영웅 뽑기 (은화 소모, 실패 사유는 소환기가 로그로 알린다)
    /// </summary>
    private void HandleSummonClicked()
    {
        if (_summoner == null)
        {
            Debug.LogWarning("[CBattleControlsUI] 소환기(CHeroSummoner)가 없습니다.", this);
            return;
        }

        _summoner.Summon();
    }

    /// <summary>
    /// 진영 확장 (은화 소모, 실패 사유는 확장기가 로그로 알린다)
    /// </summary>
    private void HandleExpandClicked()
    {
        if (_expander == null)
        {
            Debug.LogWarning("[CBattleControlsUI] 진영 확장(CFieldExpander)이 없습니다.", this);
            return;
        }

        _expander.TryExpand();
    }

    /// <summary>
    /// 전투 시작. 라운드 진행이 있으면 거기에 맡긴다. 이미 전투 중이면 전투 매니저가 무시한다.
    /// </summary>
    private void HandleStartBattleClicked()
    {
        if (_battle != null && _battle.State == EBattleState.Playing)
        {
            return;
        }

        // 결과 배너 / 라운드 이벤트 중이거나 끝난 스테이지면 시작 배너도 띄우지 않는다
        if (_runner != null && _runner.IsBattleBlocked())
        {
            return;
        }

        bool canAutoDeploy = CSettingManager.HasInstance && CSettingManager.Instance.AutoDeploy &&
            _board != null && _board.BenchHeroCount > 0 && _board.MaxFieldCount > 0;
        if (_board != null && _board.FieldCount == 0 && !canAutoDeploy)
        {
            if (_noticeUI != null)
            {
                _noticeUI.ShowMessage("영웅을 배치하세요");
            }
            else
            {
                Log("영웅을 배치하세요");
            }

            return;
        }

        if (_noticeUI != null)
        {
            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.Play(AudioKey.UIOpenBattlePopup);
            }

            int round = _runner != null ? _runner.NextRoundNumber : 1;
            _noticeUI.ShowRoundStart(round, StartBattle);
            return;
        }

        StartBattle();
    }

    /// <summary>
    /// 자동배치가 켜져 있으면 대기석 영웅을 올리고 전투를 시작한다.
    /// </summary>
    private void StartBattle()
    {
        if (CSettingManager.HasInstance && CSettingManager.Instance.AutoDeploy && _board != null)
        {
            _board.AutoDeployBenchHeroes();
        }

        if (_runner != null)
        {
            _runner.StartBattle();
            return;
        }

        if (_battle == null)
        {
            Debug.LogWarning("[CBattleControlsUI] 전투 매니저(CBattleManager)가 없습니다.", this);
            return;
        }

        _battle.StartBattle();
    }

    /// <summary>
    /// 디버그 로그
    /// </summary>
    private void Log(string message)
    {
        if (_logClick)
        {
            Debug.Log($"[CBattleControlsUI] {message}", this);
        }
    }
}
