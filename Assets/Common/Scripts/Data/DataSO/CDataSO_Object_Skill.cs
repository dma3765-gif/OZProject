using UnityEngine;

#region Enum

/// <summary>
/// 스킬 효과 종류
/// </summary>
public enum ESkillEffect
{
    DirectHit = 0,
    AreaDamage = 1,
    Stun = 2,
    Heal = 3,
    Shield = 4
}

#endregion

[CreateAssetMenu(fileName = "SOSkill", menuName = "OZ Project/Combat/Passive Skill")]
public sealed class CDataSO_Object_Skill : ScriptableObject
{
    #region 인스펙터

    [Header("기본 정보")]
    [SerializeField] private string _displayName;
    [SerializeField] private Sprite _icon;
    [SerializeField] private ESkillEffect _effect;
    [SerializeField, Min(0.05f)] private float _intervalSeconds = 4f;
    [SerializeField] private GameObject _vfxPrefab;

    [Header("일반 스킬")]
    [SerializeField, Min(1)] private int _forwardRange = 3;
    [SerializeField, Min(0)] private int _areaRadius = 0;
    [SerializeField, Min(0)] private float _durationSeconds = 1f;
    [SerializeField, Min(0)]
    private float[] _bonusPowerByStar = { 10f, 15f, 20f, 25f, 30f, 35f };

    [Header("성장 스킬")]
    [SerializeField, Min(1)]
    private int _castsToEvolve = 3;
    [SerializeField] private string _evolvedDisplayName;
    [SerializeField, Min(0)]
    private float[] _evolvedMultiplierByStar = { 2.5f, 3f, 3.5f, 4f, 4.5f, 5f };
    [SerializeField, Min(1)]
    private int _evolvedForwardRange = 5;
    [SerializeField, Min(0)]
    private int _evolvedAreaRadius = 1;

    #endregion

    #region 속성

    public string DisplayName => _displayName;
    // 스킬 아이콘 (없으면 null) → UI 표시용
    public Sprite Icon => _icon;
    public ESkillEffect Effect => _effect;
    public float IntervalSeconds => _intervalSeconds;
    public GameObject VfxPrefab => _vfxPrefab;
    public int ForwardRange => _forwardRange;
    public int AreaRadius => _areaRadius;
    public float DurationSeconds => _durationSeconds;
    public float[] BonusPowerByStar => _bonusPowerByStar;
    public int CastsToEvolve => _castsToEvolve;
    public string EvolvedDisplayName => _evolvedDisplayName;
    public float[] EvolvedMultiplierByStar => _evolvedMultiplierByStar;
    public int EvolvedForwardRange => _evolvedForwardRange;
    public int EvolvedAreaRadius => _evolvedAreaRadius;

    #endregion
}
