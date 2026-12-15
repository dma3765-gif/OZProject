using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 전투 화면 하단 버튼을 기능에 연결한다. (랜덤 영웅 뽑기 → 소환기, 진영 확장 → 영웅 보드)
/// ㄴ 버튼은 이 컴포넌트가 코드로 구독하므로 Button 의 OnClick 은 비워 둔다. (HUD 컨트롤러와 같은 방식)
/// </summary>
public class CBattleControlsUI : MonoBehaviour
{
    [Header("버튼")]
    [SerializeField] private Button _summonButton;
    [SerializeField] private Button _expandButton;
    [SerializeField] private TMP_Text _summonCostText;
    [SerializeField] private TMP_Text _expandCostText;

    [Header("기능 (비워 두면 씬에서 찾음)")]
    [SerializeField] private CHeroSummoner _summoner;
    [SerializeField] private CHeroBoard _board;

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
    }

    /// <summary>
    /// 소환 비용과 표시 문구 설정
    /// </summary>
    public void SetSummonCost(int cost)
    {
        if (_summoner != null)
        {
            _summoner.SetSummonCost(cost);
        }

        RefreshCostLabels();
    }

    /// <summary>
    /// 진영 확장 수치와 비용 설정
    /// </summary>
    public void SetExpansionSettings(int amount, int cost)
    {
        _expandAmount = Mathf.Max(1, amount);
        _expandSilverCost = Mathf.Max(0, cost);
        RefreshCostLabels();
    }

    /// <summary>
    /// 버튼 비용 숫자를 표시
    /// </summary>
    public void RefreshCostLabels()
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
