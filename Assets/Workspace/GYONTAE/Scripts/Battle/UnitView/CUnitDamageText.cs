using UnityEngine;

/// <summary>
/// 유닛(영웅 / 몬스터)이 피해를 받으면 머리 위에 데미지 숫자를 띄운다.
/// ㄴ 전투 로직(CBattleUnitBase)은 이벤트만 알리고 표시는 여기서 한다 → 보호막이 모두 막은 피해는 알림이 없어 뜨지 않는다.
/// ㄴ 설정창의 "피해량 표시" 를 끄면 띄우지 않는다.
/// </summary>
[RequireComponent(typeof(CBattleUnitBase))]
public class CUnitDamageText : MonoBehaviour
{
    // 체력바가 없을 때 쓰는 머리 높이 (월드 단위)
    private const float DefaultHeadHeight = 1f;

    [Header("모양")]
    [SerializeField]
    private SDamageTextStyle _style = new SDamageTextStyle
    {
        Color = Color.white,
        FontSize = 4f,
        RiseHeight = 0.5f,
        Duration = 0.8f,
        SortingOrder = 950    // 체력바(900)보다 위, 드래그 중인 영웅(1000)보다 아래
    };

    [Header("위치 (월드 단위)")]
    [SerializeField] private float _gap = 0.15f;           // 체력바 위쪽과 숫자 사이 간격
    [SerializeField] private float _randomX = 0.2f;        // 좌우로 흩어지는 폭 (연속으로 맞을 때 숫자가 겹치지 않게)

    private CBattleUnitBase _unit;
    private CUnitHpBar _hpBar;   // 머리 높이 기준 (없으면 기본 높이)

    /// <summary>
    /// 전투 유닛과 체력바를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _unit = GetComponent<CBattleUnitBase>();
        _hpBar = GetComponent<CUnitHpBar>();
    }

    /// <summary>
    /// 피해 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _unit.OnDamaged += HandleDamaged;
    }

    /// <summary>
    /// 피해 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _unit.OnDamaged -= HandleDamaged;
    }

    /// <summary>
    /// 체력이 깎인 만큼 머리 위에 숫자를 띄운다.
    /// </summary>
    private void HandleDamaged(int damage)
    {
        // 설정 매니저는 타이틀 씬에서 만들어진다 → 없으면 기본값(표시)
        if (CSettingManager.HasInstance && !CSettingManager.Instance.ShowDamage)
        {
            return;
        }

        float height = (_hpBar != null ? _hpBar.TopHeight : DefaultHeadHeight) + _gap;
        Vector3 offset = new Vector3(Random.Range(-_randomX, _randomX), height, 0f);

        CDamageText.Get().Show(transform.position + offset, damage, _style);
    }
}
