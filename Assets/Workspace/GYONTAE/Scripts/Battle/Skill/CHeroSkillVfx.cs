using UnityEngine;

/// <summary>
/// 영웅이 스킬을 쓰면 효과를 받는 대상마다 몸 가운데(또는 발밑)에 스킬 이펙트를 띄운다.
/// ㄴ 이펙트는 스킬 SO 의 이펙트 프리팹(VfxPrefab)을 쓴다. 없으면 아무것도 안 띄운다.
/// ㄴ 전투 로직(CHeroCombat)은 이벤트만 알리고 표시는 여기서 한다.
/// </summary>
[RequireComponent(typeof(CHeroCombat))]
public class CHeroSkillVfx : MonoBehaviour
{
    [Header("이펙트 크기 / 시간 / 위치 (목록에 없으면 원본 그대로)")]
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
    /// 대상 몸 가운데나 발밑에 이펙트를 띄운다. 이펙트가 없는 스킬이면 아무것도 안 한다.
    /// </summary>
    private void HandleSkillAffected(CDataSO_Object_Skill skill, CBattleUnitBase target)
    {
        if (skill == null || skill.VfxPrefab == null)
        {
            return;
        }

        SSkillParticleStyle style = GetStyle(skill.VfxPrefab);
        CParticleVfx.Play(style, style.AtFeet ? target.FootPosition : target.BodyCenter);
    }

    /// <summary>
    /// 이펙트 프리팹의 재생 설정을 찾는다. 목록에 없으면 원본 그대로, 크기 / 시간 배율이 0 이하면 1
    /// </summary>
    private SSkillParticleStyle GetStyle(GameObject prefab)
    {
        SSkillParticleStyle style = new SSkillParticleStyle { Prefab = prefab, Scale = 1f, DurationScale = 1f };

        if (_particleStyles == null)
        {
            return style;
        }

        for (int i = 0; i < _particleStyles.Length; i++)
        {
            if (_particleStyles[i].Prefab != prefab)
            {
                continue;
            }

            style = _particleStyles[i];
            style.Scale = style.Scale > 0f ? style.Scale : 1f;
            style.DurationScale = style.DurationScale > 0f ? style.DurationScale : 1f;
            return style;
        }

        return style;
    }
}
