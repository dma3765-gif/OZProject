using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영웅 전투 담당. 능력치는 Player SO + 레벨 + 장착 아이템으로 계산하고, 이동 / 공격은 CBattleUnitBase 가 처리한다.
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroCombat : CBattleUnitBase
{
    // 연결된 영웅 본체
    public CHero Hero => _hero;

    // 레벨 + 아이템이 적용된 현재 스탯
    public override SStatData Stat => _stat;

    // 영웅은 오른쪽(+x, 몬스터 쪽)이 앞 → 뒤쪽 적은 앞쪽 적이 없을 때만 노린다
    protected override int ForwardX => 1;

    // 현재 마나 / 최대 마나 (마나 바 등)
    public float Mana => _skillCaster.Mana;
    public float MaxMana => _skillCaster.MaxMana;

    // 영웅 아이디 (투사체 모양 고르기)
    public override string UnitId => _hero != null && _hero.Data != null ? _hero.Data.Id : null;

    // 영웅 그림 가운데 (투사체 출발 / 도착점)
    public override Vector3 BodyCenter
    {
        get
        {
            SpriteRenderer body = _itemSlots != null ? _itemSlots.HeroRenderer : null;
            return body != null && body.sprite != null ? body.bounds.center : base.BodyCenter;
        }
    }

    // 쓰러져서 라운드 종료까지 숨겨진 상태인지
    public bool IsFallen => _isFallen;

    private CHero _hero;
    private CHeroItemSlots _itemSlots;
    private SStatData _stat;
    private CHeroSkillCaster _skillCaster;

    // 쓰러질 때 꺼 둔 그림 / 클릭 판정 → 부활 때 그대로 다시 켠다
    private readonly List<Renderer> _hiddenRenderers = new List<Renderer>();
    private readonly List<Collider2D> _hiddenColliders = new List<Collider2D>();
    private bool _isFallen;

    /// <summary>
    /// 영웅 본체를 캐싱합니다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _itemSlots = GetComponent<CHeroItemSlots>();
        _skillCaster = new CHeroSkillCaster(this);
    }

    /// <summary>
    /// 전투 시작 시 레벨 + 아이템 스탯을 계산하고, 배치된 칸에서 전투 그리드에 올린다.
    /// </summary>
    public void ResetCombat(CBattleField field, Vector2Int cell)
    {
        _stat = CalculateStat();
        BeginBattle(field, cell);
        _skillCaster.Reset(GetSkill(), _stat);
    }

    /// <summary>
    /// 스킬 쿨타임을 진행하고, 준비되었으면 범위 안 대상에게 스킬을 쓴다. (기본 공격과 따로 돈다)
    /// </summary>
    public void TickSkill(float deltaTime, IReadOnlyList<CBattleUnitBase> enemies, IReadOnlyList<CBattleUnitBase> allies)
    {
        if (!_skillCaster.Tick(GetSkill(), _hero.Level, deltaTime, enemies, allies))
        {
            return;
        }

        if (_skillCaster.LastTarget != null)
        {
            NotifyAttacked(_skillCaster.LastTarget);
        }
    }

    /// <summary>
    /// 지금 레벨 / 장착 아이템 기준 스탯. 전투 전 정보창 / 사거리 표시용
    /// </summary>
    public SStatData GetPreviewStat()
    {
        return CalculateStat();
    }

    /// <summary>
    /// 지금 레벨 / 장착 아이템 기준 공격 사거리 (칸 수, 최소 1). 전투 전 사거리 표시용
    /// </summary>
    public float GetPreviewAttackRange()
    {
        return Mathf.Max(1, GetPreviewStat().AttackRange);
    }

    /// <summary>
    /// 전투가 끝나면 전투 그리드에서 내리고 원래 배치 칸으로 돌아간다.
    /// </summary>
    public void ReturnToPlacement()
    {
        EndBattle();

        SCellRef placement = _hero.CurrentCell;

        if (!placement.IsValid)
        {
            return;
        }

        transform.position = placement.Grid.CellToWorld(placement.Cell);
    }

    /// <summary>
    /// 쓰러짐 표시를 켜고 끈다. 오브젝트는 켜 둔 채 그림 / 클릭 판정만 숨긴다.
    /// ㄴ 오브젝트를 끄면 공용 오브젝트 풀이 빈 오브젝트로 보고 새 영웅 소환에 재사용해 버린다.
    /// </summary>
    public void SetFallen(bool fallen)
    {
        if (_isFallen == fallen)
        {
            return;
        }

        _isFallen = fallen;

        if (fallen)
        {
            HideAll();
            return;
        }

        ShowHidden();
    }

    /// <summary>
    /// 켜져 있는 그림 / 클릭 판정을 모두 끄고 기억해 둔다.
    /// </summary>
    private void HideAll()
    {
        _hiddenRenderers.Clear();
        _hiddenColliders.Clear();

        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        for (int i = 0; i < renderers.Length; i++)
        {
            if (!renderers[i].enabled)
            {
                continue;
            }

            renderers[i].enabled = false;
            _hiddenRenderers.Add(renderers[i]);
        }

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();

        for (int i = 0; i < colliders.Length; i++)
        {
            if (!colliders[i].enabled)
            {
                continue;
            }

            colliders[i].enabled = false;
            _hiddenColliders.Add(colliders[i]);
        }
    }

    /// <summary>
    /// 숨겼던 그림 / 클릭 판정만 다시 켠다.
    /// </summary>
    private void ShowHidden()
    {
        for (int i = 0; i < _hiddenRenderers.Count; i++)
        {
            if (_hiddenRenderers[i] != null)
            {
                _hiddenRenderers[i].enabled = true;
            }
        }

        for (int i = 0; i < _hiddenColliders.Count; i++)
        {
            if (_hiddenColliders[i] != null)
            {
                _hiddenColliders[i].enabled = true;
            }
        }

        _hiddenRenderers.Clear();
        _hiddenColliders.Clear();
    }

    /// <summary>
    /// 기본 공격마다 마나를 얻는다.
    /// </summary>
    protected override void OnBasicAttack()
    {
        _skillCaster.AddMana(CHeroSkillRule.ManaPerAttack);
    }

    /// <summary>
    /// 이 영웅의 스킬 데이터 (없으면 null)
    /// </summary>
    private CDataSO_Object_Skill GetSkill()
    {
        return _hero.Data != null ? _hero.Data.Skill : null;
    }

    /// <summary>
    /// 영웅 기본 스탯에 레벨 배율을 적용한 뒤, 장착 아이템 + 슬롯강화의 비율 보너스를 곱한다.
    /// </summary>
    private SStatData CalculateStat()
    {
        CDataSO_Object_Player data = _hero.Data;

        if (data == null)
        {
            return default;
        }

        SStatData stat = CLevelStat.Apply(data.StatData, data.Multiply, _hero.Level);

        return CLevelStat.ApplyRatio(stat, CalculateItemRatio());
    }

    /// <summary>
    /// 장착 아이템 스탯(레벨 배율 적용)을 모두 더한 비율 보너스. (아이템 SO 의 "곱할 스탯" → 0.3 = 30%)
    /// </summary>
    private SStatData CalculateItemRatio()
    {
        SStatData ratio = default;

        if (_itemSlots == null)
        {
            return ratio;
        }

        for (int i = 0; i < CHeroItemSlots.MaxSlotCount; i++)
        {
            CItem item = _itemSlots.GetItem(i);

            if (item == null || item.Data == null)
            {
                continue;
            }

            ratio = CLevelStat.Add(ratio, CLevelStat.Apply(item.Data.StatData, item.Data.Multiply, item.Level));
        }

        return ratio;
    }
}