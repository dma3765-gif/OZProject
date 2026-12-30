using UnityEngine;

/// <summary>
/// 영웅이 소환되거나 합성되면 머리 위 별 배지를 한 번 반짝이게 한다.
/// ㄴ 반짝임 그림에 별 개수와 색이 들어 있어서 레벨마다 다른 그림을 쓴다.
/// </summary>
[RequireComponent(typeof(CHero))]
[RequireComponent(typeof(CHeroStarView))]
public class CHeroStarShine : MonoBehaviour, IHeroSummonEffect, IHeroMergeEffect
{
    [Header("레벨별 그림 (0번 = 1레벨)")]
    [SerializeField] private SStarShineFrames[] _levelFrames;

    [Header("시간")]
    [SerializeField] private float _summonDelay = 0.5f;    // 소환 때 시작 전 대기 시간 (초) → 소환 빛이 걷힐 때쯤 반짝인다
    [SerializeField] private float _mergeDelay = 0f;       // 합성 때 시작 전 대기 시간 (초) → 커지는 연출과 함께 바로 반짝인다
    [SerializeField] private float _duration = 0.6f;       // 반짝이는 시간 (초)

    private CHero _hero;
    private CHeroStarView _starView;
    private SStarShineFrames _current;    // 지금 재생 중인 레벨의 그림
    private float _delay;
    private float _elapsed;
    private bool _isPlaying;

    /// <summary>
    /// 영웅과 별 배지를 캐싱하고 값을 보정한다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _starView = GetComponent<CHeroStarView>();
        _summonDelay = Mathf.Max(0f, _summonDelay);
        _mergeDelay = Mathf.Max(0f, _mergeDelay);
        _duration = Mathf.Max(0.01f, _duration);
    }

    /// <summary>
    /// 대기 시간이 지나면 그림을 차례로 보여 주고, 끝나면 원래 배지로 되돌린다.
    /// </summary>
    private void Update()
    {
        if (!_isPlaying)
        {
            return;
        }

        _elapsed += Time.deltaTime;

        if (_elapsed < _delay)
        {
            return;
        }

        float progress = (_elapsed - _delay) / _duration;

        if (progress >= 1f)
        {
            _isPlaying = false;
            _starView.SetLevel(_hero.Level);
            return;
        }

        _starView.ShowFrame(CSpriteFrames.Get(_current.Frames, progress), _current.SizeRatio);
    }

    /// <summary>
    /// 재생 중에 꺼지면 멈춘다. (배지는 다시 꺼내질 때 레벨에 맞게 새로 그려진다)
    /// </summary>
    private void OnDisable()
    {
        _isPlaying = false;
    }

    /// <summary>
    /// 소환 연출 : 소환 빛이 걷힐 때쯤 반짝인다.
    /// </summary>
    public void PlaySummon()
    {
        StartShine(_summonDelay);
    }

    /// <summary>
    /// 합성 연출 : 오른 등급의 배지가 반짝인다.
    /// </summary>
    public void PlayMerge()
    {
        StartShine(_mergeDelay);
    }

    /// <summary>
    /// 현재 레벨의 반짝임을 처음부터 재생한다. 그림이 없는 레벨이면 아무것도 안 한다.
    /// </summary>
    private void StartShine(float delay)
    {
        int index = _hero.Level - 1;

        if (_levelFrames == null || index < 0 || index >= _levelFrames.Length)
        {
            return;
        }

        SStarShineFrames shine = _levelFrames[index];

        if (shine.Frames == null || shine.Frames.Length == 0)
        {
            return;
        }

        _current = shine;
        _delay = delay;
        _elapsed = 0f;
        _isPlaying = true;
    }
}
