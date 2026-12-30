using UnityEngine;

/// <summary>
/// 영웅 한 종류의 걷기 / 공격 프레임 묶음. 프레임 그림은 모두 오른쪽을 보고 있다고 가정한다. (왼쪽은 좌우 반전)
/// </summary>
[CreateAssetMenu(menuName = "GYONTAE/Hero Anim Data", fileName = "HeroAnim_")]
public class CHeroAnimData : CUnitAnimClipsBase
{
    // 이 애니메이션을 쓰는 영웅 데이터
    public override ScriptableObject Unit => _hero;

    [Header("대상 영웅")]
    [SerializeField] private CDataSO_Object_Player _hero;
}
