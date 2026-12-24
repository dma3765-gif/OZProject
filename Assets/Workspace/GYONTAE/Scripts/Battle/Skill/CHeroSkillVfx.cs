using UnityEngine;

/// <summary>
/// 영웅이 스킬을 쓰면 효과를 받는 대상마다 몸 가운데에 스킬 이펙트를 띄운다.
/// ㄴ 이펙트는 스킬 SO 의 이펙트 프리팹(VfxPrefab)을 쓴다. 없으면 아무것도 안 띄운다.
/// ㄴ 전투 로직(CHeroCombat)은 이벤트만 알리고 표시는 여기서 한다.
/// </summary>
[RequireComponent(typeof(CHeroCombat))]
public class CHeroSkillVfx : MonoBehaviour
{
    [Header("이펙트 크기 / 시간 (목록에 없으면 원본 그대로)")]
    [SerializeField] private SSkillParticleStyle[] _particleStyles;

    private CHeroCombat _combat;

    /// <summary>
    /// 영웅 전투 컴포넌트를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _combat = GetComponent<CHeroCombat>();
    }

    /// <summary>
    /// 스킬 대상 알림을 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _combat.OnSkillAffected += HandleSkillAffected;
    }

    /// <summary>
    /// 스킬 대상 알림 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _combat.OnSkillAffected -= HandleSkillAffected;
    }

    /// <summary>
    /// 대상 몸 가운데에 이펙트를 띄운다.
    /// </summary>
    private void HandleSkillAffected(CDataSO_Object_Skill skill, CBattleUnitBase target)
    {
        if (skill == null || skill.VfxPrefab == null)
        {
            return;
        }

        GetParticleScale(skill.VfxPrefab, out float scale, out float durationScale);
        CParticleVfx.Play(skill.VfxPrefab, target.BodyCenter, scale, durationScale);
    }

    /// <summary>
    /// 이펙트 프리팹의 크기 / 시간 배율을 찾는다. 목록에 없거나 값이 0 이하면 1
    /// </summary>
    private void GetParticleScale(GameObject prefab, out float scale, out float durationScale)
    {
        scale = 1f;
        durationScale = 1f;

        if (_particleStyles == null)
        {
            return;
        }

        for (int i = 0; i < _particleStyles.Length; i++)
        {
            if (_particleStyles[i].Prefab != prefab)
            {
                continue;
            }

            scale = _particleStyles[i].Scale > 0f ? _particleStyles[i].Scale : 1f;
            durationScale = _particleStyles[i].DurationScale > 0f ? _particleStyles[i].DurationScale : 1f;
            return;
        }
    }
}
