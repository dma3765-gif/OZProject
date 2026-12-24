using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 전투 화면 버튼을 기능에 연결한다. (랜덤 영웅 뽑기 → 소환기, 진영 확장 → 영웅 보드, 전투 시작 → 전투 매니저)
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
    [SerializeField] private CHeroBoard _board;
    [SerializeField] private CBattleManager _battle;
    [SerializeField] private CStageRoundRunner _runner;

    [Header("진영 확장")]
    [SerializeField] private int _expandAmount = 1;        // 한 번에 늘어나는 배치 인원
    [SerializeField] private int _expandSilverCost = 0;    // 확장 비용 (은화, 0 이면 무료)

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

        _expandAmount = Mathf.Max(1, _expandAmount);
        _expandSilverCost = Mathf.Max(0, _expandSilverCost);
        RefreshCostLabels();
    }

    /// <summary>
    /// 버튼 클릭을 구독한다.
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

        if (_startBattleButton != null)
        {
            _startBattleButton.onClick.AddListener(HandleStartBattleClicked);
        }
    }

    /// <summary>
    /// 버튼 클릭 구독을 해제한다.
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
            _expandCostText.text = _expandSilverCost.ToString();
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
    /// 진영 확장. 비용이 있으면 은화가 충분할 때만, 확장에 성공했을 때만 은화를 쓴다.
    /// </summary>
    private void HandleExpandClicked()
    {
        if (_board == null)
        {
            Debug.LogWarning("[CBattleControlsUI] 영웅 보드(CHeroBoard)가 없습니다.", this);
            return;
        }

        if (_expandSilverCost > 0 && (!CurrencyManager.HasInstance || CurrencyManager.Instance.Silver < _expandSilverCost))
        {
            Log($"진영 확장: 은화가 부족합니다. (필요 {_expandSilverCost})");
            return;
        }

        if (!_board.TryExpandField(_expandAmount))
        {
            Log("진영 확장: 더 이상 확장할 수 없습니다.");
            return;
        }

        if (_expandSilverCost > 0)
        {
            CurrencyManager.Instance.TrySpendSilver(_expandSilverCost);
        }

        Log($"진영 확장: 최대 {_board.MaxFieldCount}명");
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
