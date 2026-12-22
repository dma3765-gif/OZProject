using System;
using UnityEngine;

/// <summary>
/// 스테이지 정보 SO
/// 은화 보상, 금화 보상, 라운드 수, 적 스폰 정보, 난이도
/// </summary>
[CreateAssetMenu(menuName = "StageSO", fileName = "Stage_")]
public class CStageSO : ScriptableObject
{
    #region 열거형 및 구조체
    public enum EStageType
    {
        Normal = 0,
        Shop,
        Item
    }

    public enum EDifficult
    {
        Easy = 0,
        Normal,
        Hard
    }

    [Serializable]
    public struct SStageEnemyInfo
    {
        [Header("x범위 5 ~ 13, y범위 0 ~ 6")]
        public Vector2 _spwanPoint;
        public string _id;
        public int _level;
        public string[] _items;
    }

    [Serializable]
    public struct SStageInfo
    {
        public EStageType _stageType;
        [Header("악마의 제안 활성여부")]
        public bool _enableDemonProposal;
        public SStageEnemyInfo[] _enemys;
        public int _roundReward;
    }
    #endregion


    #region 인스펙터
    [SerializeField] private string _name;
    [SerializeField] private EDifficult _difficult;
    [SerializeField] private int _clearGold;
    [SerializeField] private SStageInfo[] _stageInfos;
    #endregion


    #region 프로퍼티
    public string Name => _name;
    public EDifficult Difficult => _difficult;
    public int ClearGold => DifficultAplyGold(_difficult);
    public SStageInfo[] StageInfos => _stageInfos;
    #endregion

    #region public 메소드
    public void SetDifficult(EDifficult difficult)
    {
        _difficult = difficult;
    }
    #endregion

    #region private 메소드
    private int DifficultAplyGold(EDifficult difficult)
    {
        int gold = _clearGold;
        switch (difficult)
        {
            case EDifficult.Easy:
                return Mathf.RoundToInt(gold * 0.7f);
            case EDifficult.Hard:
                return Mathf.RoundToInt(gold * 1.3f);
        }
        return gold;
    }
    #endregion
}
