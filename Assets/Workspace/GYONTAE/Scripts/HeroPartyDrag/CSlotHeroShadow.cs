using UnityEngine;

/// <summary>
/// 메인씬 슬롯에 서 있는 영웅의 발밑 그림자를 켜고 끈다. (그리기는 CGroundShadow)
/// ㄴ 드래그로 슬롯에서 들려 있는 동안은 바닥에 서 있지 않으므로 숨긴다.
/// ㄴ 빈 슬롯은 영웅 오브젝트가 꺼지므로 자식인 그림자도 같이 안 보인다.
/// </summary>
[RequireComponent(typeof(CGroundShadow))]
public class CSlotHeroShadow : MonoBehaviour
{
    // 제자리에서 이만큼 벗어나면 들려 있는 것으로 본다 (로컬 거리의 제곱)
    private const float LiftedSqrDistance = 0.0001f;

    private CGroundShadow _shadow;
    private Vector3 _standPosition;    // 슬롯에 서 있을 때의 로컬 위치
    private bool _isShown;

    /// <summary>
    /// 그림자를 캐싱하고 서 있는 위치를 기억한다.
    /// </summary>
    private void Awake()
    {
        _shadow = GetComponent<CGroundShadow>();
        _standPosition = transform.localPosition;
    }

    /// <summary>
    /// 드래그 위치가 정해진 뒤, 제자리에 서 있는지에 맞춰 그림자를 켜고 끈다.
    /// </summary>
    private void LateUpdate()
    {
        bool isStanding = (transform.localPosition - _standPosition).sqrMagnitude <= LiftedSqrDistance;

        if (isStanding == _isShown)
        {
            return;
        }

        _isShown = isStanding;

        if (!isStanding)
        {
            _shadow.Hide();
            return;
        }

        // 스프라이트 피벗이 발 위치다
        _shadow.Show(0f, 1f);
    }
}
