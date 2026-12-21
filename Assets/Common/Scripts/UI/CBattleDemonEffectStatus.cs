using System;
using UnityEngine;

/// <summary>
/// 현재 악마 효과와 남은 턴을 관리
/// </summary>
public sealed class CBattleDemonEffectStatus : MonoBehaviour
{
    #region 인스펙터

    [SerializeField] private CUIHoverTooltip _hoverTooltip;
    [SerializeField] private CUIStackCountBadge _turnBadge;
    [SerializeField] private CStageRoundRunner _roundRunner;

    #endregion

    #region 속성

    public bool HasActiveEffect => _remainingTurns > 0;
    public int RemainingTurns => _remainingTurns;
    public string EffectDescription => _effectDescription;
    // 지금 적용 중인 위험 (효과가 없으면 default) → 몬스터 소환(CWaveSpawner)이 읽어서 적용
    public SRolledRisk ActiveRisk => _activeRisk;

    #endregion

    #region 이벤트

    public event Action<string, int> OnEffectChanged;

    #endregion

    #region 내부 변수

    private string _effectDescription = string.Empty;
    private SRolledRisk _activeRisk;
    private int _remainingTurns;

    #endregion

    #region 이벤트 함수

    private void Awake()
    {
        if (_roundRunner == null)
        {
            _roundRunner = FindFirstObjectByType<CStageRoundRunner>();
        }

        RenderEffect();
    }

    private void OnEnable()
    {
        if (_roundRunner != null)
        {
            _roundRunner.OnRoundWon += HandleRoundWon;
        }
    }

    private void OnDisable()
    {
        if (_roundRunner != null)
        {
            _roundRunner.OnRoundWon -= HandleRoundWon;
        }
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 악마 효과를 적용하고 지속 턴 설정
    /// </summary>
    public void ApplyEffect(SRolledRisk risk, int durationTurns)
    {
        _effectDescription = BuildEffectDescription(risk);
        _activeRisk = risk;
        _remainingTurns = Mathf.Max(0, durationTurns);
        RenderEffect();
    }

    /// <summary>
    /// 현재 악마 효과 제거
    /// </summary>
    public void ClearEffect()
    {
        _effectDescription = string.Empty;
        _activeRisk = default;
        _remainingTurns = 0;
        RenderEffect();
    }

    #endregion

    #region 커스텀 메소드 (Private)

    private void HandleRoundWon(int roundIndex, int reward)
    {
        if (_remainingTurns <= 0)
        {
            return;
        }

        _remainingTurns--;
        if (_remainingTurns == 0)
        {
            _effectDescription = string.Empty;
            _activeRisk = default;
        }

        RenderEffect();
    }

    private void RenderEffect()
    {
        if (_turnBadge != null)
        {
            _turnBadge.SetCount(_remainingTurns);
        }

        if (_hoverTooltip != null)
        {
            _hoverTooltip.SetContent(HasActiveEffect ? $"악마의 제안\n{_effectDescription}\n남은 턴: {_remainingTurns}" : "현재 적용 중인 악마 효과가 없습니다.");
        }

        OnEffectChanged?.Invoke(_effectDescription, _remainingTurns);
    }

    private static string BuildEffectDescription(SRolledRisk risk)
    {
        switch (risk.Type)
        {
            case EMonsterRiskType.MonsterCount:
                return $"몬스터 수 +{risk.Value}";
            case EMonsterRiskType.MonsterHp:
                return $"몬스터 체력 증가 {risk.Value}%";
            case EMonsterRiskType.MonsterAttack:
                return $"몬스터 공격력 증가 {risk.Value}%";
            default:
                return "알 수 없는 악마 효과";
        }
    }

    #endregion
}
