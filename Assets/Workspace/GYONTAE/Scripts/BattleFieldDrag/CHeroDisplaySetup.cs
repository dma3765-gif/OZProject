using UnityEngine;

/// <summary>
/// 보드에 영웅이 놓이거나 합성되면 크기를 고정값으로 맞춘다.
/// </summary>
[RequireComponent(typeof(CHeroBoard))]
public class CHeroDisplaySetup : MonoBehaviour
{
    [Header("영웅 크기")]
    // 레벨과 상관없이 고정 → 레벨은 머리 위 별로만 표시
    [SerializeField] private float _heroScale = 0.6f;

    private CHeroBoard _board;

    /// <summary>
    /// 보드를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _board = GetComponent<CHeroBoard>();
    }

    /// <summary>
    /// 보드의 배치 / 합성 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _board.OnHeroPlaced += Apply;
        _board.OnHeroMerged += Apply;
    }

    /// <summary>
    /// 보드의 배치 / 합성 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _board.OnHeroPlaced -= Apply;
        _board.OnHeroMerged -= Apply;
    }

    /// <summary>
    /// 영웅 크기를 고정값으로 맞춘다.
    /// </summary>
    private void Apply(CHero hero)
    {
        if (hero == null)
        {
            return;
        }

        hero.transform.localScale = Vector3.one * _heroScale;
    }
}
