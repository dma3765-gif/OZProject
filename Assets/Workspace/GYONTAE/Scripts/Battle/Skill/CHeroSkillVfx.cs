using UnityEngine;

/// <summary>
/// 영웅이 스킬을 쓰면 효과를 받는 대상마다 몸 가운데에 스킬 이펙트를 띄운다.
/// ㄴ 날아가는 속도가 있는 이펙트(기사 검격)는 대상마다 띄우지 않고, 영웅에서 스킬 범위 끝 칸까지 하나만 날린다.
/// ㄴ 이펙트는 스킬 SO 의 이펙트 프리팹(VfxPrefab)을 쓴다. 없으면 아무것도 안 띄운다.
/// ㄴ 전투 로직(CHeroCombat)은 이벤트만 알리고 표시는 여기서 한다. 날아가는 이펙트가 닿는 시간만 전투 로직에 알려 준다. (ISkillHitTiming)
/// </summary>
[RequireComponent(typeof(CHeroCombat))]
public class CHeroSkillVfx : MonoBehaviour, ISkillHitTiming
{
    [Header("이펙트 크기 / 시간 / 날아가는 속도 (목록에 없으면 원본 그대로)")]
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
    /// 스킬 대상 / 스킬 칸 알림을 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _combat.OnSkillAffected += HandleSkillAffected;
        _combat.OnSkillCellsUsed += HandleSkillCellsUsed;
    }

    /// <summary>
    /// 스킬 대상 / 스킬 칸 알림 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _combat.OnSkillAffected -= HandleSkillAffected;
        _combat.OnSkillCellsUsed -= HandleSkillCellsUsed;
    }

    /// <summary>
    /// 날아가는 이펙트가 대상 칸에 닿기까지 걸리는 시간 (초). 날아가지 않는 이펙트면 0
    /// </summary>
    public float GetHitDelay(CDataSO_Object_Skill skill, CBattleUnitBase target)
    {
        if (!TryGetStyle(skill, out SSkillParticleStyle style) || !style.IsFlying)
        {
            return 0f;
        }

        return GetForwardOffset(target.Cell.x).magnitude / style.FlySpeed;
    }

    /// <summary>
    /// 대상 몸 가운데에 이펙트를 띄운다. (날아가는 이펙트는 HandleSkillCellsUsed 에서 띄운다)
    /// </summary>
    private void HandleSkillAffected(CDataSO_Object_Skill skill, CBattleUnitBase target)
    {
        if (!TryGetStyle(skill, out SSkillParticleStyle style) || style.IsFlying)
        {
            return;
        }

        CParticleVfx.Play(style, target.BodyCenter);
    }

    /// <summary>
    /// 날아가는 이펙트면 영웅 몸 가운데에서 스킬 범위의 앞쪽 끝 칸까지 날린다.
    /// </summary>
    private void HandleSkillCellsUsed(CDataSO_Object_Skill skill, Vector2Int min, Vector2Int max)
    {
        if (!TryGetStyle(skill, out SSkillParticleStyle style) || !style.IsFlying)
        {
            return;
        }

        // 범위가 전투 그리드 밖까지 나가면 그리드 안의 마지막 칸까지만 날린다
        Vector2Int cell = _combat.Cell;
        int lastX = max.x;

        while (lastX > cell.x + 1 && !_combat.Field.IsInside(new Vector2Int(lastX, cell.y)))
        {
            lastX--;
        }

        Vector3 from = _combat.BodyCenter;
        CParticleVfx.PlayFlying(style, from, from + GetForwardOffset(lastX));
    }

    /// <summary>
    /// 영웅 칸에서 같은 줄의 x 칸까지의 월드 거리와 방향. (날아가는 이펙트는 영웅과 같은 줄을 앞으로 날아간다)
    /// </summary>
    private Vector3 GetForwardOffset(int x)
    {
        CBattleField field = _combat.Field;

        if (field == null)
        {
            return Vector3.zero;
        }

        Vector2Int cell = _combat.Cell;
        return field.CellToWorld(new Vector2Int(x, cell.y)) - field.CellToWorld(cell);
    }

    /// <summary>
    /// 스킬 이펙트의 재생 설정을 찾는다. 이펙트가 없는 스킬이면 false
    /// </summary>
    private bool TryGetStyle(CDataSO_Object_Skill skill, out SSkillParticleStyle style)
    {
        if (skill == null || skill.VfxPrefab == null)
        {
            style = default;
            return false;
        }

        style = GetStyle(skill.VfxPrefab);
        return true;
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
