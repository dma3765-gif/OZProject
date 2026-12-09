using UnityEngine;

/// <summary>
/// 영웅 한 종류의 걷기 / 공격 프레임 묶음. 프레임 그림은 모두 오른쪽을 보고 있다고 가정한다. (왼쪽은 좌우 반전)
/// </summary>
[CreateAssetMenu(menuName = "GYONTAE/Hero Anim Data", fileName = "HeroAnim_")]
public class CHeroAnimData : ScriptableObject
{
    // 이 애니메이션을 쓰는 영웅 데이터
    public CDataSO_Object_Player Hero => _hero;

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

    [Header("대상 영웅")]
    [SerializeField] private CDataSO_Object_Player _hero;

    [Header("걷기")]
    [SerializeField] private Sprite[] _walkFrames;
    [SerializeField, Min(1f)] private float _walkFps = 8f;

    [Header("공격")]
    [SerializeField] private Sprite[] _attackFrames;
    [SerializeField, Min(1f)] private float _attackFps = 12f;
}
