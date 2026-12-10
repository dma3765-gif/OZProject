using UnityEngine;

/// <summary>
/// 스프라이트 위치 계산 / 영웅 아이콘 찾기처럼 여러 컴포넌트가 같이 쓰는 스프라이트 헬퍼.
/// </summary>
public static class CSpriteUtil
{
    /// <summary>
    /// 그림 윗변의 높이를 root 기준 로컬 y 로 돌려준다. 그림이 자식(Visual)이어도 동작. 없으면 fallback
    /// </summary>
    public static float GetTopLocalY(Transform root, SpriteRenderer renderer, float fallback)
    {
        if (renderer == null || renderer.sprite == null)
        {
            return fallback;
        }

        return root.InverseTransformPoint(renderer.bounds.max).y;
    }

    /// <summary>
    /// 영웅 아이콘. 데이터의 스프라이트를 쓰고, 없으면 프리팹의 SpriteRenderer 스프라이트
    /// </summary>
    public static Sprite GetHeroIcon(CDataSO_Object_Player data)
    {
        if (data == null)
        {
            return null;
        }

        if (data.Sprite != null)
        {
            return data.Sprite;
        }

        if (data.Prefab == null)
        {
            return null;
        }

        SpriteRenderer spriteRenderer = data.Prefab.GetComponentInChildren<SpriteRenderer>();
        return spriteRenderer != null ? spriteRenderer.sprite : null;
    }
}
