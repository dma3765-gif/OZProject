using UnityEngine;

/// <summary>
/// 유닛 한 종류의 걷기 / 공격 프레임 묶음. 어느 유닛의 것인지는 자식이 정한다.
/// </summary>
public abstract class CUnitAnimClipsBase : ScriptableObject
{
    // 이 애니메이션을 쓰는 유닛 데이터
    public abstract ScriptableObject Unit { get; }

    // 걷기 프레임 (반복 재생)
    public Sprite[] WalkFrames => _walkFrames;

    // 걷기 초당 프레임 수
    public float WalkFps => _walkFps;

    // 공격 프레임 (한 번 재생)
    public Sprite[] AttackFrames => _attackFrames;

    // 공격 초당 프레임 수 (공격 간격보다 길면 간격에 맞춰 빨라진다)
    public float AttackFps => _attackFps;

    // 걷기 프레임이 있는지
    public bool HasWalk => _walkFrames != null && _walkFrames.Length > 0;

    // 공격 프레임이 있는지
    public bool HasAttack => _attackFrames != null && _attackFrames.Length > 0;

    [Header("걷기")]
    [SerializeField] private Sprite[] _walkFrames;
    [SerializeField, Min(1f)] private float _walkFps = 8f;

    [Header("공격")]
    [SerializeField] private Sprite[] _attackFrames;
    [SerializeField, Min(1f)] private float _attackFps = 12f;
}
