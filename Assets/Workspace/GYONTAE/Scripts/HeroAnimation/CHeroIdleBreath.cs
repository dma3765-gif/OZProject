using UnityEngine;

/// <summary>
/// 영웅이 가만히 서 있을 때 그림을 위로 아주 조금 늘였다 되돌려 숨쉬는 것처럼 보이게 한다.
/// ㄴ 걷기 / 공격 / 드래그 중에는 멈추고 원래 높이로 돌아간다.
/// </summary>
[RequireComponent(typeof(CHero), typeof(CHeroAnimator))]
public class CHeroIdleBreath : MonoBehaviour
{
    // 영웅마다 숨쉬는 속도를 조금씩 다르게 하는 폭 → 모두 똑같이 움직여 보이지 않게
    private const float PeriodVariation = 0.15f;

    [Header("숨쉬기")]
    [SerializeField] private float _stretch = 0.03f;    // 가장 늘어났을 때 더해지는 높이 비율 (0.03 = 3%)
    [SerializeField] private float _period = 2f;        // 한 번 숨쉬는 시간 (초)

    private CHero _hero;
    private CHeroAnimator _animator;
    private float _currentPeriod;
    private float _elapsed;

    /// <summary>
    /// 영웅 / 애니메이터를 캐싱하고 이 영웅의 숨쉬는 시간을 정한다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _animator = GetComponent<CHeroAnimator>();
        _currentPeriod = Mathf.Max(0.1f, _period * Random.Range(1f - PeriodVariation, 1f + PeriodVariation));
    }

    /// <summary>
    /// 기본 상태면 숨쉬기를 진행하고, 아니면 원래 높이로 되돌린다.
    /// </summary>
    private void Update()
    {
        if (_animator.State != EHeroAnimState.Idle || _hero.IsDragging)
        {
            ResetBreath();
            return;
        }

        _elapsed = Mathf.Repeat(_elapsed + Time.deltaTime, _currentPeriod);

        // 0 → 1 → 0 으로 부드럽게 바뀐다 (원래 높이에서 시작해 원래 높이로 끝난다)
        float strength = (1f - Mathf.Cos(_elapsed / _currentPeriod * Mathf.PI * 2f)) * 0.5f;
        _hero.SetStretchY(1f + _stretch * strength);
    }

    /// <summary>
    /// 꺼질 때 원래 높이로 되돌린다. (풀에서 재사용될 때 늘어난 채로 나오지 않게)
    /// </summary>
    private void OnDisable()
    {
        ResetBreath();
    }

    /// <summary>
    /// 숨쉬기를 처음으로 돌리고 원래 높이로 맞춘다.
    /// </summary>
    private void ResetBreath()
    {
        if (_elapsed <= 0f)
        {
            return;
        }

        _elapsed = 0f;
        _hero.SetStretchY(1f);
    }
}