/// <summary>
/// 스킬을 쓴 뒤 효과가 대상에게 닿기까지 걸리는 시간을 알려 준다. (날아가는 검격 등)
/// </summary>
public interface ISkillHitTiming
{
    /// <summary>
    /// 대상에게 닿기까지 걸리는 시간 (초). 바로 닿으면 0
    /// </summary>
    float GetHitDelay(CDataSO_Object_Skill skill, CBattleUnitBase target);
}
