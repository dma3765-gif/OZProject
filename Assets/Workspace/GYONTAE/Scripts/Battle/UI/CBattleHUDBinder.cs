using UnityEngine;

/// <summary>
/// 전투 쪽 값(필드 인원, 라운드, 목숨)을 공용 배틀 HUD(CBattleHUDController)에 전달한다.
/// 은화는 HUD 가 CurrencyManager 를 직접 구독하므로 여기서 다루지 않는다.
/// </summary>
public class CBattleHUDBinder : MonoBehaviour
{
    [Header("참조 (비워 두면 씬에서 찾음)")]
    [SerializeField] private CBattleHUDController _hud;
    [SerializeField] private CHeroBoard _board;
    [SerializeField] private CStageRoundRunner _runner;

    private int _lastFieldCount = -1;
    private int _lastMaxFieldCount = -1;

    /// <summary>
    /// 비어 있는 참조를 씬에서 찾는다.
    /// </summary>
    private void Awake()
    {
        if (_hud == null)
        {
            _hud = FindFirstObjectByType<CBattleHUDController>(FindObjectsInactive.Include);
        }

        if (_board == null)
        {
            _board = FindFirstObjectByType<CHeroBoard>();
        }

        if (_runner == null)
        {
            _runner = FindFirstObjectByType<CStageRoundRunner>();
        }
    }

    /// <summary>
    /// 라운드 / 목숨 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (_runner == null)
        {
            return;
        }

        _runner.OnRoundChanged += HandleRoundChanged;
        _runner.OnLivesChanged += HandleLivesChanged;
        _runner.OnStageCleared += HandleStageCleared;
    }

    /// <summary>
    /// 러너가 첫 라운드를 준비한 뒤의 값으로 HUD 를 처음 채운다.
    /// </summary>
    private void Start()
    {
        if (_hud == null)
        {
            Debug.Log("[HUDBinder] CBattleHUDController 가 씬에 없어 HUD 연결을 건너뜁니다.");
            enabled = false;
            return;
        }

        RenderRound();

        if (_runner != null)
        {
            _hud.SetLives(_runner.Lives, _runner.MaxLives);
        }
    }

    /// <summary>
    /// 필드 인원은 배치 / 합성 / 사망 / 확장 등 바뀌는 곳이 많아서 값이 바뀔 때만 HUD 에 반영한다.
    /// </summary>
    private void Update()
    {
        if (_board == null)
        {
            return;
        }

        if (_board.FieldCount == _lastFieldCount && _board.MaxFieldCount == _lastMaxFieldCount)
        {
            return;
        }

        _lastFieldCount = _board.FieldCount;
        _lastMaxFieldCount = _board.MaxFieldCount;
        _hud.SetPopulation(_lastFieldCount, _lastMaxFieldCount);
    }

    /// <summary>
    /// 라운드 / 목숨 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_runner == null)
        {
            return;
        }

        _runner.OnRoundChanged -= HandleRoundChanged;
        _runner.OnLivesChanged -= HandleLivesChanged;
        _runner.OnStageCleared -= HandleStageCleared;
    }

    /// <summary>
    /// 라운드가 바뀌면 스테이지 / 라운드 / 다음 행동 표시를 갱신한다.
    /// </summary>
    private void HandleRoundChanged(int roundIndex)
    {
        RenderRound();
    }

    /// <summary>
    /// 목숨 표시를 갱신한다. (0 이 되면 HUD 가 게임오버 팝업을 띄운다)
    /// </summary>
    private void HandleLivesChanged(int lives, int maxLives)
    {
        if (_hud == null)
        {
            return;
        }

        _hud.SetLives(lives, maxLives);
    }

    /// <summary>
    /// 스테이지 번호, 라운드, 클리어 보상, 다음 라운드 예고를 HUD 에 넘긴다.
    /// </summary>
    private void RenderRound()
    {
        if (_hud == null || _runner == null || _runner.Stage == null)
        {
            return;
        }

        _hud.SetStageRound(_runner.StageNumber, _runner.RoundIndex + 1, _runner.RoundCount);
        _hud.SetNextActionPreview(ToNextAction(_runner.GetNextRoundType()));
    }

    /// <summary>
    /// 스테이지를 클리어하면 난이도 / 클리어 골드와 함께 클리어 창을 띄운다.
    /// </summary>
    private void HandleStageCleared(int clearGold)
    {
        if (_hud == null || _runner == null || _runner.Stage == null)
        {
            return;
        }

        _hud.ShowStageClearPopup(_runner.RoundCount, ToDifficultyLabel(_runner.Stage.Difficult), clearGold);
    }

    /// <summary>
    /// 스테이지 난이도를 화면에 보일 글자로 바꾼다.
    /// </summary>
    private static string ToDifficultyLabel(CStageSO.EDifficult difficult)
    {
        switch (difficult)
        {
            case CStageSO.EDifficult.Easy:
                return "난이도 쉬움";
            case CStageSO.EDifficult.Hard:
                return "난이도 어려움";
            default:
                return "난이도 보통";
        }
    }

    /// <summary>
    /// 스테이지 라운드 종류를 HUD 예고 종류로 바꾼다. (일반 전투 / 마지막 라운드 → 표시 없음)
    /// </summary>
    private static EBattleNextActionType ToNextAction(CStageSO.EStageType? type)
    {
        switch (type)
        {
            case CStageSO.EStageType.Shop:
                return EBattleNextActionType.Shop;

            case CStageSO.EStageType.Item:
                return EBattleNextActionType.SlotReward;

            default:
                return EBattleNextActionType.None;
        }
    }
}
