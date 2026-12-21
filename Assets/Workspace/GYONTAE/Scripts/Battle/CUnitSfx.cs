using UnityEngine;

/// <summary>
/// 전투 유닛(영웅 / 몬스터) 효과음. 공격하면 타격음, 체력이 깎이면 피격음을 낸다.
/// ㄴ 전투 로직(CBattleUnitBase)은 이벤트만 알리고 소리는 여기서 낸다 → 소리를 바꾸거나 빼도 전투 코드는 그대로
/// ㄴ 여러 유닛이 동시에 내도 겹치지 않게 같은 소리는 짧은 간격 안에 한 번만 낸다.
/// </summary>
[RequireComponent(typeof(CBattleUnitBase))]
public class CUnitSfx : MonoBehaviour
{
    [Header("효과음 (AudioManager SFX id, 비우면 재생 안 함)")]
    [SerializeField] private string _attackSfxId = "Battle_Hit_01";      // 공격 / 스킬 사용 타격음
    [SerializeField] private string _hitSfxId = "Battle_BeHit_01";       // 피해를 받을 때 피격음
    [SerializeField, Range(0f, 1f)] private float _volume = 0.5f;

    private CBattleUnitBase _unit;

    /// <summary>
    /// 전투 유닛을 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _unit = GetComponent<CBattleUnitBase>();
    }

    /// <summary>
    /// 공격 / 피해 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _unit.OnAttacked += HandleAttacked;
        _unit.OnDamaged += HandleDamaged;
    }

    /// <summary>
    /// 공격 / 피해 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _unit.OnAttacked -= HandleAttacked;
        _unit.OnDamaged -= HandleDamaged;
    }

    /// <summary>
    /// 공격했을 때 타격음
    /// </summary>
    private void HandleAttacked(CBattleUnitBase target)
    {
        CSfxPlayer.PlayThrottled(_attackSfxId, _volume);
    }

    /// <summary>
    /// 체력이 깎였을 때 피격음
    /// </summary>
    private void HandleDamaged(int damage)
    {
        CSfxPlayer.PlayThrottled(_hitSfxId, _volume);
    }
}
