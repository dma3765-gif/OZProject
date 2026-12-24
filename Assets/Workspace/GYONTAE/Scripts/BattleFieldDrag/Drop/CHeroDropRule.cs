using System.Collections.Generic;

/// <summary>
/// 영웅을 칸에 놓았을 때의 결과를 판정한다. (이동 / 교체 / 합성 / 되돌림)
/// ㄴ 미리보기(하이라이트)와 실제 실행이 같은 판정을 쓰도록 판정만 따로 모았다.
/// 합성을 막는 추가 규칙(IHeroMergeRule)은 여기에 등록한다.
/// </summary>
public class CHeroDropRule
{
    // 영웅 합성을 막을 수 있는 추가 규칙 (아이템 보드 등이 등록)
    private readonly List<IHeroMergeRule> _mergeRules = new List<IHeroMergeRule>();

    /// <summary>
    /// 합성 규칙을 추가한다. (같은 규칙은 한 번만)
    /// </summary>
    public void AddMergeRule(IHeroMergeRule rule)
    {
        if (rule != null && !_mergeRules.Contains(rule))
        {
            _mergeRules.Add(rule);
        }
    }

    /// <summary>
    /// 합성 규칙을 뺀다.
    /// </summary>
    public void RemoveMergeRule(IHeroMergeRule rule)
    {
        _mergeRules.Remove(rule);
    }

    /// <summary>
    /// 영웅을 대상 칸에 놓았을 때의 결과를 판정한다.
    /// </summary>
    public EDropResult Evaluate(CHero hero, SCellRef target, bool isBattle, int fieldCount, int maxFieldCount, int maxLevel)
    {
        if (hero == null || !target.IsValid)
        {
            return EDropResult.Return;
        }

        SCellRef from = hero.CurrentCell;

        if (target.IsSame(from))
        {
            return EDropResult.Return;
        }

        bool isToField = target.Grid.GridType == EGridType.Field;

        // 전투 중엔 필드에 놓을 수 없다
        if (isBattle && isToField)
        {
            return EDropResult.Return;
        }

        CHero other = target.Grid.GetHero(target.Cell);
        CItem otherItem = target.Grid.GetItem(target.Cell);

        if (other == null && otherItem == null)
        {
            // 대기석 → 필드 이동만 필드 수가 늘어난다 → 제한 확인
            bool isFromField = from.Grid.GridType == EGridType.Field;

            if (isToField && !isFromField && fieldCount >= maxFieldCount)
            {
                return EDropResult.Return;
            }

            return EDropResult.Move;
        }

        // 아이템이 놓인 칸 (항상 대기석) → 대기석끼리만 자리 교체 (아이템은 필드에 놓을 수 없다)
        if (other == null)
        {
            return from.Grid.GridType == EGridType.Bench ? EDropResult.Swap : EDropResult.Return;
        }

        // 같은 영웅 + 같은 레벨 + 최대 레벨 미만 → 합성 (추가 규칙이 막으면 되돌림)
        if (other.Data == hero.Data && other.Level == hero.Level && hero.Level < maxLevel)
        {
            return PassesMergeRules(hero, other) ? EDropResult.Merge : EDropResult.Return;
        }

        // 다른 영웅 / 다른 레벨 / 최대 레벨 → 교체 (필드 수는 그대로)
        return EDropResult.Swap;
    }

    /// <summary>
    /// 등록된 합성 규칙을 모두 통과하는지 확인한다.
    /// </summary>
    private bool PassesMergeRules(CHero hero, CHero other)
    {
        for (int i = 0; i < _mergeRules.Count; i++)
        {
            if (!_mergeRules[i].CanMerge(hero, other))
            {
                return false;
            }
        }

        return true;
    }
}
