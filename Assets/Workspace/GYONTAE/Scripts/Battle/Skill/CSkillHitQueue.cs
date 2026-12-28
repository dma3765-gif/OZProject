using System.Collections.Generic;

/// <summary>
/// 적에게 줄 스킬 효과(기절 + 피해)를 맡아 두었다가, 닿을 시간이 되면 준다.
/// ㄴ 그 사이 쓰러졌거나 전투가 끝난 대상은 건너뛴다.
/// </summary>
public class CSkillHitQueue
{
    /// <summary>
    /// 아직 닿지 않은 효과 하나
    /// </summary>
    private struct SPendingHit
    {
        public SBattleUnitRef Target;
        public int Power;
        public float StunSeconds;
        public float Remain;
    }

    private readonly List<SPendingHit> _hits = new List<SPendingHit>();

    /// <summary>
    /// 효과를 맡긴다. delay 가 0 이하면 바로 준다. (stunSeconds 가 0 이면 피해만)
    /// </summary>
    public void Add(CBattleUnitBase target, int power, float stunSeconds, float delay)
    {
        SPendingHit hit = new SPendingHit
        {
            Target = new SBattleUnitRef(target),
            Power = power,
            StunSeconds = stunSeconds,
            Remain = delay
        };

        if (delay <= 0f)
        {
            Apply(hit);
            return;
        }

        _hits.Add(hit);
    }

    /// <summary>
    /// 시간을 진행하고, 닿을 시간이 된 효과를 준다.
    /// </summary>
    public void Tick(float deltaTime)
    {
        for (int i = _hits.Count - 1; i >= 0; i--)
        {
            SPendingHit hit = _hits[i];
            hit.Remain -= deltaTime;

            if (hit.Remain > 0f)
            {
                _hits[i] = hit;
                continue;
            }

            _hits.RemoveAt(i);
            Apply(hit);
        }
    }

    /// <summary>
    /// 남은 효과를 모두 버린다. (전투 시작)
    /// </summary>
    public void Clear()
    {
        _hits.Clear();
    }

    /// <summary>
    /// 대상이 아직 맞을 수 있으면 기절과 피해를 준다.
    /// </summary>
    private void Apply(SPendingHit hit)
    {
        if (!hit.Target.IsValid)
        {
            return;
        }

        hit.Target.Unit.ApplyStun(hit.StunSeconds);
        hit.Target.Unit.TakeDamage(hit.Power);
    }
}
