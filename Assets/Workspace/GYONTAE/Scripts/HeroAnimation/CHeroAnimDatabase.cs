using UnityEngine;

/// <summary>
/// 영웅 데이터 → 애니메이션 데이터 목록. 영웅 프리팹이 하나라서 데이터로 찾아 쓴다.
/// </summary>
[CreateAssetMenu(menuName = "GYONTAE/Hero Anim Database", fileName = "HeroAnimDatabase")]
public class CHeroAnimDatabase : ScriptableObject
{
    [SerializeField] private CHeroAnimData[] _animations;

    /// <summary>
    /// 영웅 데이터에 맞는 애니메이션을 찾는다. 없으면 null
    /// </summary>
    public CHeroAnimData Find(CDataSO_Object_Player hero)
    {
        if (hero == null || _animations == null)
        {
            return null;
        }

        for (int i = 0; i < _animations.Length; i++)
        {
            CHeroAnimData anim = _animations[i];

            if (anim == null)
            {
                continue;
            }

            if (anim.Hero == hero)
            {
                return anim;
            }
        }

        return null;
    }
}
