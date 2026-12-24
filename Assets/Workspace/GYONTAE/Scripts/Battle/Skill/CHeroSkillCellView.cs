using UnityEngine;

/// <summary>
/// 영웅이 스킬을 쓰면 실제로 스킬이 닿은 칸을 바닥에 칠한다.
/// ㄴ 범위 스킬은 범위 전체, 대상 하나만 고르는 스킬은 그 대상의 칸 (칸은 스킬 발동 쪽이 알려 준다)
/// </summary>
[RequireComponent(typeof(CHeroCombat))]
public class CHeroSkillCellView : MonoBehaviour
{
    [Header("칸 표시")]
    [SerializeField] private Color _attackColor = new Color(1f, 0.1f, 0.1f, 0.55f);     // 적에게 쓰는 스킬
    [SerializeField] private Color _supportColor = new Color(0.15f, 0.9f, 0.25f, 0.55f);  // 아군에게 쓰는 스킬 (회복 / 보호막)
    [SerializeField] private float _duration = 0.7f;    // 칠했다가 다 사라질 때까지 시간 (초)

    private CHeroCombat _combat;

    /// <summary>
    /// 영웅 전투 컴포넌트를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _combat = GetComponent<CHeroCombat>();
    }

    /// <summary>
    /// 스킬 칸 알림을 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _combat.OnSkillCellsUsed += HandleSkillCellsUsed;
    }

    /// <summary>
    /// 스킬 칸 알림 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _combat.OnSkillCellsUsed -= HandleSkillCellsUsed;
    }

    /// <summary>
    /// min ~ max 칸을 스킬 종류에 맞는 색으로 하나씩 칠한다. 전투 그리드 밖 칸은 건너뛴다.
    /// </summary>
    private void HandleSkillCellsUsed(CDataSO_Object_Skill skill, Vector2Int min, Vector2Int max)
    {
        CBattleField field = _combat.Field;

        if (field == null)
        {
            return;
        }

        Color color = CHeroSkillRule.IsSupport(skill.Effect) ? _supportColor : _attackColor;

        for (int y = min.y; y <= max.y; y++)
        {
            for (int x = min.x; x <= max.x; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);

                if (!field.IsInside(cell))
                {
                    continue;
                }

                CCellFlash.Get().Show(field.CellToWorld(cell), field.CellRotation, field.CellWorldSize, color, _duration);
            }
        }
    }
}