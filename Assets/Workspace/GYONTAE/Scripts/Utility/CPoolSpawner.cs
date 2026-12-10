using UnityEngine;

/// <summary>
/// 공용 CObjectPoolManager 를 쓰는 생성 / 반환 헬퍼. 풀이 없으면 Instantiate / Destroy 로 대신한다.
/// (영웅 / 아이템 / 몬스터가 같은 규칙을 쓰도록 한곳에 모음)
/// </summary>
public static class CPoolSpawner
{
    /// <summary>
    /// 풀이 있으면 풀에서 꺼내고, 없으면 새로 생성해 parent 아래에 놓는다.
    /// </summary>
    public static GameObject Spawn(GameObject prefab, Vector3 position, Transform parent, bool usePool)
    {
        if (usePool && CObjectPoolManager.HasInstance)
        {
            GameObject pooled = CObjectPoolManager.Instance.GetPoolObject(prefab);

            // 풀은 부모를 null 로 꺼내 준다 → parent 아래로 (로컬 크기 유지)
            pooled.transform.SetParent(parent, false);
            pooled.transform.SetPositionAndRotation(position, Quaternion.identity);
            return pooled;
        }

        return Object.Instantiate(prefab, position, Quaternion.identity, parent);
    }

    /// <summary>
    /// 컴포넌트 프리팹용. 생성한 오브젝트의 T 컴포넌트를 돌려준다.
    /// </summary>
    public static T Spawn<T>(T prefab, Vector3 position, Transform parent, bool usePool) where T : Component
    {
        return Spawn(prefab.gameObject, position, parent, usePool).GetComponent<T>();
    }

    /// <summary>
    /// 풀에서 꺼낸 오브젝트는 비활성화해서 반납하고 (풀이 다음 프레임에 회수), 아니면 파괴한다.
    /// </summary>
    public static void Despawn(GameObject target)
    {
        if (target.TryGetComponent(out CObjectPoolId _) && CObjectPoolManager.HasInstance)
        {
            target.SetActive(false);
            return;
        }

        Object.Destroy(target);
    }
}
