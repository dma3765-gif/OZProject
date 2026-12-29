using UnityEngine;

/// <summary>
/// 클릭한 자리의 아이템 고르기.
/// ㄴ 아이템 정보창은 띄울 대상을 찾을 때, 영웅 정보창은 아이템 위 클릭인지 볼 때 같은 규칙을 쓴다.
/// </summary>
public static class CItemPicker
{
    /// <summary>
    /// 클릭 판정에 걸린 것 중 맨 앞에 보이는 아이템을 고른다. 없으면 null
    /// </summary>
    public static CItem FindFront(RaycastHit2D[] hits)
    {
        CItem front = null;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == null || !hits[i].collider.TryGetComponent(out CItem item) || item.Data == null)
            {
                continue;
            }

            if (front == null || item.SortingOrder > front.SortingOrder)
            {
                front = item;
            }
        }

        return front;
    }
}
