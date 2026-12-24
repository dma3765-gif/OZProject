using System;

/// <summary>
/// 영웅 한 명의 스킬 효과음
/// </summary>
[Serializable]
public struct SHeroSkillSfx
{
    public string UnitId;    // 영웅 아이디 (데이터 _id)
    public string SfxId;     // AudioManager SFX id
}
