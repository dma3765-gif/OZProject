using UnityEngine;

/// <summary>
/// 영웅 애니메이션. 대기석에서는 데이터 그림, 배틀 그리드에서는 걷기 첫 프레임으로 서 있는다.
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroAnimator : CUnitAnimatorBase
{
    protected override ScriptableObject UnitData => _hero.Data;

    private CHero _hero;

    // 지금 배틀 그리드용 대기 그림을 보여 주는 중인지
    private bool _isFieldIdle;

    /// <summary>
    /// 영웅 본체를 캐싱한다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        _hero = GetComponent<CHero>();
    }

    /// <summary>
    /// 풀에서 다시 꺼내질 때 대기석 그림부터 시작한다.
    /// </summary>
    protected override void OnEnable()
    {
        base.OnEnable();
        _isFieldIdle = false;
    }

    /// <summary>
    /// 배틀 그리드에 올라가 있으면 걷기 첫 프레임을, 대기석이면 데이터 그림을 보여 준다.
    /// ㄴ 합성 등으로 그림이 데이터 그림으로 되돌아갈 수 있어서 그리드 위에서는 매번 다시 넣는다.
    /// </summary>
    protected override void ShowIdle()
    {
        if (Anim.HasWalk && _hero.Board != null && _hero.Board.IsOnField(_hero))
        {
            _isFieldIdle = true;
            ShowFrame(Anim.WalkFrames[0]);
            return;
        }

        if (!_isFieldIdle)
        {
            return;
        }

        _isFieldIdle = false;
        _hero.ResetDisplaySprite();
    }

    /// <summary>
    /// 영웅 그림은 오른쪽을 보고 있다 → 왼쪽을 볼 때 반전한다.
    /// </summary>
    protected override void Display(Sprite frame, bool faceLeft)
    {
        _hero.SetDisplaySprite(frame, faceLeft);
    }

    /// <summary>
    /// 기본 상태로 돌아오면 데이터 그림(정면)으로 되돌린다.
    /// </summary>
    protected override void OnReturnedToIdle()
    {
        ResetFacing();
        _hero.ResetDisplaySprite();
    }
}
