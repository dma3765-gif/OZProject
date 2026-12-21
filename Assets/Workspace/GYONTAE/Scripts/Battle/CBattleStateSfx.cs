using UnityEngine;

/// <summary>
/// 전투 상태 효과음. 전투 시작 / 승리 / 패배 때 소리를 낸다.
/// ㄴ CBattleManager 의 상태 변경 이벤트만 듣는다 → 전투 흐름 코드에 소리 처리가 섞이지 않게
/// </summary>
[RequireComponent(typeof(CBattleManager))]
public class CBattleStateSfx : MonoBehaviour
{
    [Header("효과음 (AudioManager SFX id, 비우면 재생 안 함)")]
    [SerializeField] private string _startSfxId = "BattleStart";
    [SerializeField] private string _victorySfxId = "BattleVictory";
    [SerializeField] private string _defeatSfxId = "BattleDefeat";

    private CBattleManager _manager;

    /// <summary>
    /// 전투 매니저를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _manager = GetComponent<CBattleManager>();
    }

    /// <summary>
    /// 상태 변경을 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _manager.OnStateChanged += HandleStateChanged;
    }

    /// <summary>
    /// 상태 변경 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _manager.OnStateChanged -= HandleStateChanged;
    }

    /// <summary>
    /// 바뀐 상태에 맞는 소리를 낸다.
    /// </summary>
    private void HandleStateChanged(EBattleState prev, EBattleState next)
    {
        switch (next)
        {
            case EBattleState.Playing:
                CSfxPlayer.Play(_startSfxId);
                break;
            case EBattleState.Win:
                CSfxPlayer.Play(_victorySfxId);
                break;
            case EBattleState.Lose:
                CSfxPlayer.Play(_defeatSfxId);
                break;
        }
    }
}
