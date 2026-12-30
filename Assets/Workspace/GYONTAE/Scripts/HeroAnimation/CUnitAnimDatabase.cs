using UnityEngine;

/// <summary>
/// 유닛 데이터 → 애니메이션 데이터 목록. 영웅끼리 / 적끼리 프리팹 하나를 같이 써서 데이터로 찾는다.
/// </summary>
[CreateAssetMenu(menuName = "GYONTAE/Unit Anim Database", fileName = "UnitAnimDatabase")]
public class CUnitAnimDatabase : ScriptableObject
{
    [SerializeField] private CUnitAnimClipsBase[] _animations;

    /// <summary>
    /// 유닛 데이터에 맞는 애니메이션을 찾는다. 없으면 null
    /// </summary>
    public CUnitAnimClipsBase Find(ScriptableObject unit)
    {
        if (unit == null || _animations == null)
        {
            return null;
        }

        for (int i = 0; i < _animations.Length; i++)
        {
            CUnitAnimClipsBase anim = _animations[i];

            if (anim == null)
            {
                continue;
            }

            if (anim.Unit == unit)
            {
                return anim;
            }
        }

        return null;
    }
}
