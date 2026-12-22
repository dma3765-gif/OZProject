using UnityEngine;

/// <summary>
/// 영웅 머리 위 표시(아이템 칸 / 별)를 쌓기 시작할 높이를 정한다.
/// ㄴ 전투 밖: 영웅 기본 그림 윗변
/// ㄴ 전투 중: 체력 / 마나 바가 그림 바로 위에 붙으므로 그 위 → 위에서부터 별 / 아이템 칸 / 바 순서
/// ㄴ 아이템 칸 / 별은 이 높이만 읽는다 → 바 위치가 바뀌어도 둘을 고칠 필요가 없다
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroHeadLayout : MonoBehaviour
{
    // 머리 위 표시를 쌓기 시작할 높이 (영웅 로컬 단위)
    public float HeadBase => _hero.VisualTop + GetBarLift();

    private CHero _hero;
    private CUnitHpBar _hpBar;   // 전투 중 체력바 (없으면 올리지 않음)

    /// <summary>
    /// 영웅 / 체력바를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _hero = GetComponent<CHero>();
        _hpBar = GetComponent<CUnitHpBar>();
    }

    /// <summary>
    /// 체력바가 보이면(전투 중) 체력바 윗변이 그림 윗변보다 얼마나 높은지 (영웅 로컬 단위). 아니면 0
    /// </summary>
    private float GetBarLift()
    {
        if (_hpBar == null || !_hpBar.IsVisible)
        {
            return 0f;
        }

        float scaleY = Mathf.Abs(transform.lossyScale.y);

        if (scaleY < 0.0001f)
        {
            return 0f;
        }

        return Mathf.Max(0f, _hpBar.TopHeight / scaleY - _hero.VisualTop);
    }
}
