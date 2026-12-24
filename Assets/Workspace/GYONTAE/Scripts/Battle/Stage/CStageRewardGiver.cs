using UnityEngine;

/// <summary>
/// 라운드 진행(CStageRoundRunner)의 승리 / 패배 / 클리어 알림을 받아 재화를 지급한다.
/// ㄴ 라운드 진행과 보상 지급을 나눠서, 보상 규칙(배율, 추가 보상 등)이 바뀌어도 진행 코드는 그대로 둔다.
/// </summary>
public class CStageRewardGiver : MonoBehaviour
{
    [Header("참조 (비워 두면 같은 오브젝트 → 씬 순서로 찾음)")]
    [SerializeField] private CStageRoundRunner _runner;

    [Header("보상")]
    // 스테이지 시작 은화 → 배틀씬에 들어올 때마다 이 값으로 맞춘다 (퇴각 후 다른 스테이지에 남은 은화가 넘어가지 않게)
    [SerializeField] private int _startSilver = 10;
    [SerializeField] private int _loseSilverReward = 5;   // 라운드 패배 위로 은화 (목숨이 남았을 때만)

    [Header("디버그")]
    [SerializeField] private bool _logReward = true;

    /// <summary>
    /// 라운드 러너를 찾고, 재화 매니저가 없으면 새로 만든다.
    /// </summary>
    private void Awake()
    {
        if (_runner == null)
        {
            _runner = GetComponent<CStageRoundRunner>();
        }

        if (_runner == null)
        {
            _runner = FindFirstObjectByType<CStageRoundRunner>();
        }

        // 타이틀을 거치지 않고 이 씬만 실행하면 재화 매니저가 없으므로 새로 만든다
        if (!CurrencyManager.HasInstance)
        {
            new GameObject("CurrencyManager (Standalone)").AddComponent<CurrencyManager>();
        }
    }

    /// <summary>
    /// 승리 / 패배 / 클리어 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (_runner == null)
        {
            return;
        }

        _runner.OnRoundWon += HandleRoundWon;
        _runner.OnRoundLost += HandleRoundLost;
        _runner.OnStageCleared += HandleStageCleared;
    }

    /// <summary>
    /// 스테이지 시작 은화로 맞춘다. (재화 매니저는 씬이 바뀌어도 남으므로 들어올 때마다 초기화)
    /// </summary>
    private void Start()
    {
        if (CurrencyManager.HasInstance)
        {
            CurrencyManager.Instance.InitializeSilver(_startSilver);
        }
    }

    /// <summary>
    /// 승리 / 패배 / 클리어 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_runner == null)
        {
            return;
        }

        _runner.OnRoundWon -= HandleRoundWon;
        _runner.OnRoundLost -= HandleRoundLost;
        _runner.OnStageCleared -= HandleStageCleared;
    }

    /// <summary>
    /// 라운드 보상만큼 은화를 준다.
    /// </summary>
    private void HandleRoundWon(int roundIndex, int reward)
    {
        GiveSilver(reward, $"라운드 {roundIndex + 1} 보상");
    }

    /// <summary>
    /// 라운드를 졌지만 목숨이 남았으면 위로 은화를 준다. (다시 정비할 밑천)
    /// </summary>
    private void HandleRoundLost(int roundIndex, int lives)
    {
        GiveSilver(_loseSilverReward, $"라운드 {roundIndex + 1} 패배 위로");
    }

    /// <summary>
    /// 은화를 지급하고 로그를 남긴다. 0 이하이거나 재화 매니저가 없으면 건너뛴다.
    /// </summary>
    private void GiveSilver(int amount, string reason)
    {
        if (amount <= 0 || !CurrencyManager.HasInstance)
        {
            return;
        }

        CurrencyManager.Instance.AddSilver(amount);

        if (_logReward)
        {
            Debug.Log($"[Reward] {reason} 은화 +{amount}");
        }
    }

    /// <summary>
    /// 스테이지 클리어 골드와 진행도를 저장 데이터에 넣고 바로 저장한다.
    /// ㄴ 메인 화면 골드 UI(CGoldBinder) / 스테이지 해금(CStageSelecter)은 저장 데이터(CSaveLoad)를 보므로 여기에 넣어야 이어진다.
    /// </summary>
    private void HandleStageCleared(int clearGold)
    {
        if (!CSaveLoad.HasInstance)
        {
            Debug.LogWarning($"[Reward] 저장 매니저(CSaveLoad)가 없어 클리어 골드 +{clearGold} / 진행도를 저장하지 못했습니다. (메인 씬에서 시작했는지 확인)", this);
            return;
        }

        CSaveLoad save = CSaveLoad.Instance;

        SaveClearGold(save, clearGold);
        SaveClearStage(save);
        save.Save();
    }

    /// <summary>
    /// 클리어 골드를 저장 데이터 골드에 더한다.
    /// </summary>
    private void SaveClearGold(CSaveLoad save, int clearGold)
    {
        int before = save.SaveInfo.Gold;

        // 오버플로 방지
        int after = clearGold > int.MaxValue - before ? int.MaxValue : before + Mathf.Max(0, clearGold);

        // 골드가 그대로여도 호출 → 저장 매니저가 "바뀜" 표시를 해야 Save() 가 실제로 파일에 쓴다
        save.SetGold(after);

        if (_logReward && after != before)
        {
            Debug.Log($"[Reward] 스테이지 클리어 골드 +{clearGold} ({before} → {after})");
        }
    }

    /// <summary>
    /// 클리어한 스테이지 번호(Stage_01 → 1)를 진행도로 저장한다. 더 낮은 스테이지를 다시 깨도 줄어들지 않는다.
    /// ㄴ 스테이지 선택 화면은 "현재 인덱스 &lt; 진행도" 일 때 다음 스테이지를 연다 → 번호 1 저장 = 두 번째 스테이지 해금
    /// </summary>
    private void SaveClearStage(CSaveLoad save)
    {
        if (_runner == null)
        {
            return;
        }

        int before = save.SaveInfo.ClearStage;
        int cleared = _runner.StageNumber;

        if (cleared <= before)
        {
            return;
        }

        save.SaveInfo.ClearStage = cleared;

        if (_logReward)
        {
            Debug.Log($"[Reward] 스테이지 진행도 {before} → {cleared}");
        }
    }
}
