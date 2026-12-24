using UnityEngine;

/// <summary>
/// 유닛(영웅 / 몬스터)이 피해를 받으면 그림을 잠깐 물들이고 몸 가운데에 타격 불꽃을 터뜨린다.
/// ㄴ 전투 로직(CBattleUnitBase)은 이벤트만 알리고 표시는 여기서 한다 → 보호막이 모두 막은 피해는 알림이 없어 나오지 않는다.
/// </summary>
[RequireComponent(typeof(CBattleUnitBase))]
public class CUnitHitEffect : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private SpriteRenderer _bodyRenderer;    // 물들일 유닛 그림

    [Header("번쩍임")]
    [SerializeField] private Color _flashColor = new Color(1f, 0.45f, 0.45f, 1f);
    [SerializeField] private float _flashDuration = 0.15f;    // 원래 색으로 돌아오는 시간 (초)

    [Header("타격 불꽃")]
    [SerializeField] private Color _sparkColor = new Color(1f, 0.94f, 0.6f, 1f);
    [SerializeField] private float _sparkSize = 0.9f;         // 가장 커졌을 때 크기 (월드 단위)
    [SerializeField] private float _sparkDuration = 0.2f;     // 떠 있는 시간 (초)

    private CBattleUnitBase _unit;
    private Color _baseColor = Color.white;
    private float _flashRemain;

    /// <summary>
    /// 전투 유닛과 원래 색을 기억한다.
    /// </summary>
    private void Awake()
    {
        _unit = GetComponent<CBattleUnitBase>();
        _flashDuration = Mathf.Max(0.01f, _flashDuration);

        if (_bodyRenderer != null)
        {
            _baseColor = _bodyRenderer.color;
        }
    }

    /// <summary>
    /// 피해 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _unit.OnDamaged += HandleDamaged;
    }

    /// <summary>
    /// 물든 색을 원래 색으로 서서히 되돌린다.
    /// </summary>
    private void Update()
    {
        if (_flashRemain <= 0f)
        {
            return;
        }

        _flashRemain = Mathf.Max(0f, _flashRemain - Time.deltaTime);
        ApplyFlash();
    }

    /// <summary>
    /// 구독을 해제하고 색을 되돌린다. (풀에서 재사용될 때 물든 채로 나오지 않게)
    /// </summary>
    private void OnDisable()
    {
        _unit.OnDamaged -= HandleDamaged;
        _flashRemain = 0f;
        ApplyFlash();
    }

    /// <summary>
    /// 피해를 받으면 번쩍임을 처음부터 시작하고 불꽃을 터뜨린다.
    /// </summary>
    private void HandleDamaged(int damage)
    {
        _flashRemain = _flashDuration;
        ApplyFlash();

        CHitSpark.Get().Show(_unit.BodyCenter, _sparkColor, _sparkSize, _sparkDuration);
    }

    /// <summary>
    /// 남은 시간만큼 물든 색을 그림에 넣는다.
    /// </summary>
    private void ApplyFlash()
    {
        if (_bodyRenderer != null)
        {
            _bodyRenderer.color = Color.Lerp(_baseColor, _flashColor, _flashRemain / _flashDuration);
        }
    }
}
