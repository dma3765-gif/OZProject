using UnityEngine;

/// <summary>
/// 원거리 유닛(사거리 2칸 이상)의 기본 공격을 투사체로 쏜다. 피해는 투사체가 대상에 닿을 때 들어간다.
/// ㄴ 영웅 / 몬스터 프리팹은 하나를 같이 쓰므로, 모양은 유닛 아이디(데이터 _id)별로 고른다. 목록에 없으면 기본 모양
/// ㄴ 그림을 비워 두면 코드로 만든 사각형을 색 / 크기만 바꿔 쓴다. (화살 / 총알 / 마법 구슬 그림이 생기면 넣기만 하면 됨)
/// </summary>
public class CUnitProjectile : MonoBehaviour
{
    [Header("기본 모양 (목록에 없는 원거리 유닛)")]
    [SerializeField]
    private SProjectileStyle _defaultStyle = new SProjectileStyle
    {
        Color = new Color(1f, 0.35f, 0.3f, 1f),
        Size = new Vector2(0.16f, 0.16f),
        Speed = 8f
    };

    [Header("유닛별 모양")]
    [SerializeField]
    private SProjectileStyle[] _styles =
    {
        // 궁수: 갈색 화살, 살짝 포물선
        new SProjectileStyle { UnitId = "Archer", Color = new Color(0.55f, 0.35f, 0.18f, 1f), Size = new Vector2(0.5f, 0.06f), Speed = 10f, ArcHeight = 0.35f, RotateToDirection = true },
        // 거너: 노란 총알, 빠른 직선
        new SProjectileStyle { UnitId = "Gunner", Color = new Color(1f, 0.85f, 0.3f, 1f), Size = new Vector2(0.2f, 0.07f), Speed = 18f, RotateToDirection = true },
        // 마법사: 보라 구슬
        new SProjectileStyle { UnitId = "Mage", Color = new Color(0.7f, 0.4f, 1f, 1f), Size = new Vector2(0.2f, 0.2f), Speed = 7f },
        // 힐러: 연두 구슬
        new SProjectileStyle { UnitId = "Healer", Color = new Color(0.6f, 1f, 0.55f, 1f), Size = new Vector2(0.17f, 0.17f), Speed = 7f }
    };

    [Header("그리기")]
    [SerializeField] private int _sortingOrder = 800;   // 유닛보다 위, 체력바(900)보다 아래

    private CBattleUnitBase _owner;   // 쏘는 유닛 (같은 오브젝트)

    /// <summary>
    /// 쏘는 유닛을 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _owner = GetComponent<CBattleUnitBase>();
    }

    /// <summary>
    /// 대상에게 투사체를 쏜다. 닿으면 damage 만큼 피해를 준다.
    /// </summary>
    public void Launch(CBattleUnitBase target, int damage)
    {
        if (_owner == null || target == null)
        {
            return;
        }

        SProjectileStyle style = FindStyle(_owner.UnitId);
        CProjectile.Get().Fire(_owner.BodyCenter, target, damage, style, _sortingOrder);
    }

    /// <summary>
    /// 유닛 아이디에 맞는 모양. 없으면 기본 모양
    /// </summary>
    private SProjectileStyle FindStyle(string unitId)
    {
        if (!string.IsNullOrEmpty(unitId) && _styles != null)
        {
            for (int i = 0; i < _styles.Length; i++)
            {
                if (_styles[i].UnitId == unitId)
                {
                    return _styles[i];
                }
            }
        }

        return _defaultStyle;
    }
}
