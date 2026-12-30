using UnityEngine;

/// <summary>
/// 몬스터 애니메이션. 걷기 첫 프레임으로 서 있고, 마지막에 보던 쪽을 유지한다.
/// </summary>
[RequireComponent(typeof(CMonster))]
public class CMonsterAnimator : CUnitAnimatorBase
{
    protected override ScriptableObject UnitData => _monster.Data;

    // 몬스터는 오른쪽 영역에서 나와 왼쪽의 영웅을 보고 선다
    protected override bool StartsFacingLeft => true;

    private CMonster _monster;

    /// <summary>
    /// 몬스터 본체를 캐싱한다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        _monster = GetComponent<CMonster>();
    }

    /// <summary>
    /// 걷기 첫 프레임으로 서 있는다. 걷기 그림이 없으면 데이터 그림을 쓴다.
    /// </summary>
    protected override void ShowIdle()
    {
        if (Anim.HasWalk)
        {
            ShowFrame(Anim.WalkFrames[0]);
            return;
        }

        _monster.ResetDisplaySprite();
    }

    /// <summary>
    /// 몬스터 그림은 왼쪽을 보고 있다 → 오른쪽을 볼 때 반전한다.
    /// </summary>
    protected override void Display(Sprite frame, bool faceLeft)
    {
        _monster.SetDisplaySprite(frame, !faceLeft);
    }
}
