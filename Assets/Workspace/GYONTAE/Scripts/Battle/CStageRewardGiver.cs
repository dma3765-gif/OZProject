using UnityEngine;

/// <summary>
/// 라운드 진행(CStageRoundRunner)의 승리 / 클리어 알림을 받아 재화를 지급한다.
/// ㄴ 라운드 진행과 보상 지급을 나눠서, 보상 규칙(배율, 추가 보상 등)이 바뀌어도 진행 코드는 그대로 둔다.
/// </summary>
public class CStageRewardGiver : MonoBehaviour
{
    [Header("참조 (비워 두면 같은 오브젝트 → 씬 순서로 찾음)")]
    [SerializeField] private CStageRoundRunner _runner;

    [Header("디버그")]
    [SerializeField] private bool _logReward = true;

    /// <summary>
    /// 라운드 러너를 찾는다.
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
    }

    /// <summary>
    /// 승리 / 클리어 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (_runner == null)
        {
            return;
        }

        _runner.OnRoundWon += HandleRoundWon;
        _runner.OnStageCleared += HandleStageCleared;
    }

    /// <summary>
    /// 승리 / 클리어 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_runner == null)
        {
            return;
        }

        _runner.OnRoundWon -= HandleRoundWon;
        _runner.OnStageCleared -= HandleStageCleared;
    }

    /// <summary>
    /// 라운드 보상만큼 은화를 준다.
    /// </summary>
    private void HandleRoundWon(int roundIndex, int reward)
    {
        if (reward <= 0 || !CurrencyManager.HasInstance)
        {
            return;
        }

        CurrencyManager.Instance.AddSilver(reward);

        if (_logReward)
        {
            Debug.Log($"[Reward] 라운드 {roundIndex + 1} 보상 은화 +{reward}");
        }
    }

    /// <summary>
    /// 스테이지 클리어 골드를 준다.
    /// </summary>
    private void HandleStageCleared(int clearGold)
    {
        if (clearGold <= 0 || !CurrencyManager.HasInstance)
        {
            return;
        }

        CurrencyManager.Instance.AddGold(clearGold);

        if (_logReward)
        {
            Debug.Log($"[Reward] 스테이지 클리어 골드 +{clearGold}");
        }
    }
}
