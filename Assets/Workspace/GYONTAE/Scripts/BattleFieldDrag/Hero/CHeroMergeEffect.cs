using UnityEngine;

/// <summary>
/// 합성으로 등급이 오르면 영웅 그림을 살짝 키웠다가 원래 크기로 되돌린다.
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroMergeEffect : MonoBehaviour, IHeroMergeEffect
{
    // 전체 시간 중 커지는 데 쓰는 비율 → 빠르게 커지고 천천히 돌아온다
    private const float GrowRatio = 0.35f;

    [Header("연출")]
    [SerializeField] private float _peakScale = 1.25f;    // 가장 커졌을 때 크기 (1 = 원래 크기)
    [SerializeField] private float _duration = 0.4f;      // 커졌다 돌아오는 전체 시간 (초)

    private CHero _hero;
    private float _elapsed;
    private bool _isPlaying;

    /// <summary>
    /// 영웅을 캐싱하고 시간 값을 보정한다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _duration = Mathf.Max(0.01f, _duration);
    }

    /// <summary>
    /// 연출을 진행하고, 끝나면 원래 크기로 맞춘다.
    /// </summary>
    private void Update()
    {
        if (!_isPlaying)
        {
            return;
        }

        _elapsed += Time.deltaTime;

        if (_elapsed >= _duration)
        {
            Stop();
            return;
        }

        _hero.SetEffectScale(Mathf.Lerp(1f, _peakScale, GetStrength(_elapsed / _duration)));
    }

    /// <summary>
    /// 연출 중에 꺼지면 원래 크기로 되돌린다. (풀에서 재사용될 때 커진 채로 나오지 않게)
    /// </summary>
    private void OnDisable()
    {
        if (_isPlaying)
        {
            Stop();
        }
    }

    /// <summary>
    /// 연출을 처음부터 재생한다.
    /// </summary>
    public void PlayMerge()
    {
        _elapsed = 0f;
        _isPlaying = true;
    }

    /// <summary>
    /// 연출을 끝내고 원래 크기로 맞춘다.
    /// </summary>
    private void Stop()
    {
        _isPlaying = false;
        _hero.SetEffectScale(1f);
    }

    /// <summary>
    /// 진행률(0~1)에 따른 커진 정도. 0 → 1 → 0 으로 부드럽게 바뀐다.
    /// </summary>
    private static float GetStrength(float progress)
    {
        return progress < GrowRatio
            ? Mathf.SmoothStep(0f, 1f, progress / GrowRatio)
            : Mathf.SmoothStep(1f, 0f, (progress - GrowRatio) / (1f - GrowRatio));
    }
}
