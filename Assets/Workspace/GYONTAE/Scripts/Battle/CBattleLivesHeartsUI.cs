using UnityEngine;

/// <summary>
/// 남은 목숨만큼 하트 이미지를 켠다. (라운드 진행기의 목숨 변경 이벤트를 받는다)
/// </summary>
public class CBattleLivesHeartsUI : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private CStageRoundRunner _runner;
    [SerializeField] private GameObject[] _hearts;     // 왼쪽부터 순서대로

    /// <summary>
    /// 목숨 변경 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (_runner != null)
        {
            _runner.OnLivesChanged += HandleLivesChanged;
        }
    }

    /// <summary>
    /// 목숨 변경 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_runner != null)
        {
            _runner.OnLivesChanged -= HandleLivesChanged;
        }
    }

    /// <summary>
    /// 남은 목숨 수만큼 앞에서부터 하트를 켜고 나머지는 끈다.
    /// </summary>
    private void HandleLivesChanged(int currentLives, int maxLives)
    {
        if (_hearts == null)
        {
            return;
        }

        for (int i = 0; i < _hearts.Length; i++)
        {
            if (_hearts[i] == null)
            {
                continue;
            }

            _hearts[i].SetActive(i < currentLives);
        }
    }
}
