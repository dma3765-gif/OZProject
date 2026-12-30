using UnityEngine;

/// <summary>
/// 영웅이 소환되면 발밑에서 빛기둥이 솟았다가 서서히 사라진다.
/// ㄴ 영웅의 자식으로 만들어서 재생 중에 드래그해도 영웅을 따라다닌다.
/// </summary>
public class CHeroSummonEffect : MonoBehaviour, IHeroSummonEffect
{
    [Header("참조")]
    [SerializeField] private SpriteRenderer _bodyRenderer;    // 발 위치와 정렬 레이어를 맞출 영웅 그림

    [Header("그림 (재생 순서대로)")]
    [SerializeField] private Sprite[] _frames;

    [Header("모양 / 시간")]
    [SerializeField] private float _height = 4f;              // 그림 한 장의 높이 (영웅 로컬 단위)
    [SerializeField] private float _groundRatio = 0.35f;      // 그림 가운데에서 빛 바닥까지 거리 (그림 높이 대비) → 바닥을 발에 맞춘다
    [SerializeField] private float _duration = 0.7f;          // 전체 시간 (초)
    [SerializeField] private float _fadeRatio = 0.3f;         // 마지막에 서서히 사라지는 시간의 비율

    private SpriteRenderer _effect;
    private float _elapsed;

    /// <summary>
    /// 값을 보정하고 빛 렌더러를 미리 만들어 둔다.
    /// </summary>
    private void Awake()
    {
        _height = Mathf.Max(0.01f, _height);
        _duration = Mathf.Max(0.01f, _duration);
        _fadeRatio = Mathf.Clamp(_fadeRatio, 0.01f, 1f);

        GameObject effect = new GameObject("SummonEffect");
        effect.transform.SetParent(transform, false);
        _effect = effect.AddComponent<SpriteRenderer>();
        _effect.sortingOrder = CBoardSorting.EffectOrder;
        _effect.enabled = false;
    }

    /// <summary>
    /// 재생 중이면 시간에 맞는 그림으로 바꾸고, 끝나면 숨긴다.
    /// </summary>
    private void Update()
    {
        if (!_effect.enabled)
        {
            return;
        }

        _elapsed += Time.deltaTime;

        if (_elapsed >= _duration)
        {
            _effect.enabled = false;
            return;
        }

        ShowProgress(_elapsed / _duration);
    }

    /// <summary>
    /// 재생 중에 꺼지면 숨긴다. (풀에서 재사용될 때 빛이 남아 있지 않게)
    /// </summary>
    private void OnDisable()
    {
        _effect.enabled = false;
    }

    /// <summary>
    /// 빛기둥을 처음부터 재생한다.
    /// </summary>
    public void PlaySummon()
    {
        Sprite first = CSpriteFrames.Get(_frames, 0f);

        if (first == null)
        {
            return;
        }

        _elapsed = 0f;
        Layout(first);
        ShowProgress(0f);
        _effect.enabled = true;
    }

    /// <summary>
    /// 크기를 _height 에 맞추고 빛 바닥을 영웅 발에 놓는다.
    /// </summary>
    private void Layout(Sprite sprite)
    {
        float footY = 0f;

        if (_bodyRenderer != null)
        {
            footY = _bodyRenderer.transform.localPosition.y;
            _effect.sortingLayerID = _bodyRenderer.sortingLayerID;
        }

        _effect.transform.localScale = Vector3.one * (_height / sprite.bounds.size.y);
        _effect.transform.localPosition = new Vector3(0f, footY + _height * _groundRatio, 0f);
    }

    /// <summary>
    /// 진행률(0~1)에 맞는 그림과 투명도를 넣는다. 그림은 사라지기 전까지 모두 보여 준다.
    /// </summary>
    private void ShowProgress(float progress)
    {
        float fadeStart = 1f - _fadeRatio;
        float frameProgress = fadeStart > 0f ? progress / fadeStart : 1f;
        float alpha = Mathf.Clamp01((1f - progress) / _fadeRatio);

        _effect.sprite = CSpriteFrames.Get(_frames, frameProgress);
        _effect.color = new Color(1f, 1f, 1f, alpha);
    }
}
