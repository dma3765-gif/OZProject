using UnityEngine;

/// <summary>
/// 여러 장으로 나뉜 이펙트 그림에서 진행률에 맞는 한 장을 고른다. (소환 빛 / 기절 별 / 별 배지 반짝임 공용)
/// </summary>
public static class CSpriteFrames
{
    /// <summary>
    /// 진행률(0~1)에 해당하는 그림. 목록이 비어 있으면 null
    /// </summary>
    public static Sprite Get(Sprite[] frames, float progress)
    {
        if (frames == null || frames.Length == 0)
        {
            return null;
        }

        int index = Mathf.FloorToInt(progress * frames.Length);
        return frames[Mathf.Clamp(index, 0, frames.Length - 1)];
    }
}
