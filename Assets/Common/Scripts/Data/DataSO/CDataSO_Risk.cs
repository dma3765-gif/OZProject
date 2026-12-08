using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 위험 효과 구분
/// </summary>
public enum EMonsterRiskType
{
    MonsterCount = 0,
    MonsterHp = 1,
    MonsterAttack = 2
}

/// <summary>
/// 장비 등급
/// </summary>
public enum EItemGrade
{
    Bronze = 0,
    Silver = 1,
    Gold = 2
}

#region 직렬화 데이터

/// <summary>
/// 스테이지 구간별 몬스터 위험과 보상 조합
/// </summary>
[Serializable]
public sealed class SRiskProposal
{
    #region 인스펙터

    [Header("스테이지 구간")]
    [SerializeField, Min(1)] private int _minStage = 1;
    [SerializeField, Min(1)] private int _maxStage = 5;

    [Header("몬스터 개체수")]
    [SerializeField] private bool _enableMonsterCountRisk;
    [SerializeField, Min(0)] private int _minMonsterCountIncrease;
    [SerializeField, Min(0)] private int _maxMonsterCountIncrease;

    [Header("몬스터 체력 증가율")]
    [SerializeField] private bool _enableMonsterHpRisk;
    [SerializeField, Min(0)] private int _minMonsterHpIncrease;
    [SerializeField, Min(0)] private int _maxMonsterHpIncrease;

    [Header("몬스터 공격력 증가율")]
    [SerializeField] private bool _enableMonsterAttackRisk;
    [SerializeField, Min(0)] private int _minMonsterAttackIncrease;
    [SerializeField, Min(0)] private int _maxMonsterAttackIncrease;

    [Header("보상 설정")]
    [SerializeField] private bool _enableEquipmentReward;
    [SerializeField] private CDataSO_Object_Item[] _equipmentItems;
    [SerializeField] private EItemGrade _minEquipmentGrade = EItemGrade.Bronze;
    [SerializeField] private EItemGrade _maxEquipmentGrade = EItemGrade.Gold;
    [SerializeField] private bool _enableSilverReward;
    [SerializeField, Min(0)] private int _minSilver = 1;
    [SerializeField, Min(0)] private int _maxSilver = 3;

    #endregion

    #region 속성

    public int MinStage => _minStage;
    public int MaxStage => _maxStage;
    #endregion

    #region 무작위 보상 선택

    /// <summary>
    /// 체크된 리스크와 보상 무작위 결정
    /// </summary>
    public bool TryRoll(out SRolledRisk risk, out SRolledReward reward)
    {
        risk = default;
        reward = default;

        List<EMonsterRiskType> risks = new List<EMonsterRiskType>(3);
        if (_enableMonsterCountRisk && _minMonsterCountIncrease >= 0 && _maxMonsterCountIncrease >= _minMonsterCountIncrease)
        {
            risks.Add(EMonsterRiskType.MonsterCount);
        }
        if (_enableMonsterHpRisk && _minMonsterHpIncrease >= 0 && _maxMonsterHpIncrease >= _minMonsterHpIncrease)
        {
            risks.Add(EMonsterRiskType.MonsterHp);
        }
        if (_enableMonsterAttackRisk && _minMonsterAttackIncrease >= 0 && _maxMonsterAttackIncrease >= _minMonsterAttackIncrease)
        {
            risks.Add(EMonsterRiskType.MonsterAttack);
        }

        if (risks.Count == 0)
        {
            return false;
        }

        EMonsterRiskType riskType = risks[UnityEngine.Random.Range(0, risks.Count)];
        int riskMinValue;
        int riskMaxValue;
        switch (riskType)
        {
            case EMonsterRiskType.MonsterCount:
                riskMinValue = _minMonsterCountIncrease;
                riskMaxValue = _maxMonsterCountIncrease;
                break;
            case EMonsterRiskType.MonsterHp:
                riskMinValue = _minMonsterHpIncrease;
                riskMaxValue = _maxMonsterHpIncrease;
                break;
            default:
                riskMinValue = _minMonsterAttackIncrease;
                riskMaxValue = _maxMonsterAttackIncrease;
                break;
        }

        risk = new SRolledRisk(riskType, UnityEngine.Random.Range(riskMinValue, riskMaxValue + 1));

        CDataSO_Object_Item equipment = null;
        EItemGrade grade = EItemGrade.Bronze;
        bool hasEquipment = false;
        if (_enableEquipmentReward)
        {
            equipment = PickRandom(_equipmentItems);
            int minGrade = Mathf.Clamp((int)_minEquipmentGrade, 0, 2);
            int maxGrade = Mathf.Clamp((int)_maxEquipmentGrade, 0, 2);
            if (equipment != null && minGrade <= maxGrade)
            {
                grade = (EItemGrade)UnityEngine.Random.Range(minGrade, maxGrade + 1);
                hasEquipment = true;
            }
        }

        bool hasSilver = _enableSilverReward && _minSilver >= 0 && _maxSilver >= _minSilver;
        int silver = hasSilver ? UnityEngine.Random.Range(_minSilver, _maxSilver + 1) : 0;
        if (!hasEquipment && !hasSilver)
        {
            risk = default;
            return false;
        }

        reward = new SRolledReward(hasEquipment, equipment, grade, hasSilver, silver);
        return true;
    }

    private static T PickRandom<T>(T[] itesm) where T : UnityEngine.Object
    {
        if (itesm == null || itesm.Length == 0)
        {
            return null;
        }

        List<T> validItems = new List<T>(itesm.Length);
        for (int i = 0; i < itesm.Length; i++)
        {
            if (itesm[i] != null)
            {
                validItems.Add(itesm[i]);
            }
        }

        if (validItems.Count == 0)
        {
            return null;
        }

        return validItems[UnityEngine.Random.Range(0, validItems.Count)];
    }

    #endregion
}

/// <summary>
/// 위험 타입과 값
/// </summary>
public readonly struct SRolledRisk
{
    public EMonsterRiskType Type { get; }
    public int Value { get; }

    public SRolledRisk(EMonsterRiskType type, int value)
    {
        Type = type;
        Value = value;
    }
}

/// <summary>
/// 무작위 보상 결과와 장비 등급
/// </summary>
public readonly struct SRolledReward
{
    public bool HasEquipment { get; }
    public CDataSO_Object_Item Equipment { get; }
    public EItemGrade Grade { get; }
    public bool HasSilver { get; }
    public int SilverAmount { get; }

    public SRolledReward(bool hasEquipment, CDataSO_Object_Item equipment, EItemGrade grade, bool hasSilver, int silverAmount)
    {
        HasEquipment = hasEquipment;
        Equipment = equipment;
        Grade = grade;
        HasSilver = hasSilver;
        SilverAmount = silverAmount;
    }
}

#endregion

/// <summary>
/// 악마의 제안 데이터
/// </summary>
[CreateAssetMenu(menuName = "DataSO/Risk/Demon Proposal", fileName = "DataSO_Risk_DemonProposal")]
public sealed class CDataSO_Risk : CDataSO
{
    #region 인스펙터

    [Header("무작위 제안 조합")]
    [SerializeField] private SRiskProposal[] _proposals;

    #endregion

    #region 속성

    public IReadOnlyList<SRiskProposal> Proposals => _proposals;

    #endregion

    #region 커스텀 메소드

    /// <summary>
    /// 현재 스테이지 구간에 맞는 제안과 보상 무작위 선택
    /// </summary>
    public bool TryRollRandomProposal(int stage, out SRiskProposal proposal, out SRolledRisk risk, out SRolledReward reward)
    {
        proposal = null;
        risk = default;
        reward = default;

        if (stage < 1 || _proposals == null || _proposals.Length == 0)
        {
            return false;
        }

        List<int> idxItems = new List<int>(_proposals.Length);
        for (int i = 0; i < _proposals.Length; i++)
        {
            if (_proposals[i] != null
                && _proposals[i].MinStage <= _proposals[i].MaxStage
                && stage >= _proposals[i].MinStage
                && stage <= _proposals[i].MaxStage)
            {
                idxItems.Add(i);
            }
        }

        while (idxItems.Count > 0)
        {
            int cPos = UnityEngine.Random.Range(0, idxItems.Count);
            int pIdx = idxItems[cPos];
            idxItems.RemoveAt(cPos);
            SRiskProposal item = _proposals[pIdx];

            if (!item.TryRoll(out risk, out reward))
            {
                continue;
            }

            proposal = item;
            return true;
        }

        return false;
    }

    #endregion
}
