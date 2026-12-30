using UnityEngine;

/// <summary>
/// 적 한 종류의 걷기 / 공격 프레임 묶음. 프레임 그림은 모두 왼쪽을 보고 있다고 가정한다. (오른쪽은 좌우 반전)
/// </summary>
[CreateAssetMenu(menuName = "GYONTAE/Enemy Anim Data", fileName = "EnemyAnim_")]
public class CEnemyAnimData : CUnitAnimClipsBase
{
    // 이 애니메이션을 쓰는 적 데이터
    public override ScriptableObject Unit => _enemy;

    [Header("대상 적")]
    [SerializeField] private CDataSO_Object_Enemy _enemy;
}
