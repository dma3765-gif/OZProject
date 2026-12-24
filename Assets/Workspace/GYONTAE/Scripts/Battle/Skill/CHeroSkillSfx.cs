using UnityEngine;

/// <summary>
/// 영웅이 스킬을 쓰면 영웅별 효과음을 한 번 낸다. (맞은 적이 여럿이어도 한 번)
/// ㄴ 영웅 프리팹은 하나를 같이 쓰므로 영웅 아이디로 고른다. 목록에 없는 영웅은 공격 스킬일 때만 기본 소리를 낸다.
/// </summary>
[RequireComponent(typeof(CHeroCombat))]
public class CHeroSkillSfx : MonoBehaviour
{
    [Header("영웅별 스킬 효과음 (AudioManager SFX id)")]
    [SerializeField] private SHeroSkillSfx[] _sfxList;
    [SerializeField, Range(0f, 1f)] private float _volume = 0.8f;

    [Header("목록에 없는 영웅의 공격 스킬 (비우면 재생 안 함)")]
    [SerializeField] private string _defaultSfxId = "Battle_Hit_01";
    [SerializeField, Range(0f, 1f)] private float _defaultVolume = 0.5f;

    private CHeroCombat _combat;

    /// <summary>
    /// 영웅 전투 컴포넌트를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _combat = GetComponent<CHeroCombat>();
    }

    /// <summary>
    /// 스킬 사용 알림을 구독한다. (칸 알림은 스킬 한 번에 한 번만 온다)
    /// </summary>
    private void OnEnable()
    {
        _combat.OnSkillCellsUsed += HandleSkillUsed;
    }

    /// <summary>
    /// 스킬 사용 알림 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _combat.OnSkillCellsUsed -= HandleSkillUsed;
    }

    /// <summary>
    /// 이 영웅의 스킬 효과음을 낸다.
    /// </summary>
    private void HandleSkillUsed(CDataSO_Object_Skill skill, Vector2Int min, Vector2Int max)
    {
        if (TryFindSfx(_combat.UnitId, out string sfxId))
        {
            CSfxPlayer.PlayThrottled(sfxId, _volume);
            return;
        }

        if (!CHeroSkillRule.IsSupport(skill.Effect))
        {
            CSfxPlayer.PlayThrottled(_defaultSfxId, _defaultVolume);
        }
    }

    /// <summary>
    /// 영웅 전용 효과음을 찾는다. 목록에 없으면 false
    /// </summary>
    private bool TryFindSfx(string unitId, out string sfxId)
    {
        sfxId = null;

        if (_sfxList == null)
        {
            return false;
        }

        for (int i = 0; i < _sfxList.Length; i++)
        {
            if (_sfxList[i].UnitId == unitId)
            {
                sfxId = _sfxList[i].SfxId;
                return true;
            }
        }

        return false;
    }
}
