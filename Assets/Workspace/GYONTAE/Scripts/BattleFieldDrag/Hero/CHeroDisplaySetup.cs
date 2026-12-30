using UnityEngine;

/// <summary>
/// 보드에 영웅이 놓이거나 합성되면 크기를 고정값으로 맞추고, 소환 / 합성 연출을 튼다.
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
        _board.OnHeroPlaced += HandleHeroPlaced;
        _board.OnHeroMerged += HandleHeroMerged;
    }

    /// <summary>
    /// 보드의 배치 / 합성 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _board.OnHeroPlaced -= HandleHeroPlaced;
        _board.OnHeroMerged -= HandleHeroMerged;
    }

    /// <summary>
    /// 소환된 영웅의 크기를 맞추고, 영웅에 붙은 소환 연출을 모두 튼다.
    /// </summary>
    private void HandleHeroPlaced(CHero hero)
    {
        if (hero == null)
        {
            return;
        }

        Apply(hero);

        IHeroSummonEffect[] effects = hero.GetComponents<IHeroSummonEffect>();

        for (int i = 0; i < effects.Length; i++)
        {
            effects[i].PlaySummon();
        }
    }

    /// <summary>
    /// 합성으로 생긴 영웅의 크기를 맞추고, 영웅에 붙은 합성 연출을 모두 튼다.
    /// </summary>
    private void HandleHeroMerged(CHero hero)
    {
        if (hero == null)
        {
            return;
        }

        Apply(hero);

        IHeroMergeEffect[] effects = hero.GetComponents<IHeroMergeEffect>();

        for (int i = 0; i < effects.Length; i++)
        {
            effects[i].PlayMerge();
        }
    }

    /// <summary>
    /// 영웅 크기를 고정값으로 맞춘다.
    /// </summary>
    private void Apply(CHero hero)
    {
        hero.transform.localScale = Vector3.one * _heroScale;
    }
}
