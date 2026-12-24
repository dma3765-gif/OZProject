using System;
using UnityEngine;

/// <summary>
/// 투명도 함수로 흰색 도형 그림을 만든다. (크기 1 = 1 월드 단위, 색은 렌더러가 입힌다)
/// ㄴ 도형마다 다른 모양은 쓰는 쪽(그림자 / 타격 불꽃)이 함수로 넘긴다.
/// </summary>
public static class CShapeSprite
{
    private const int TextureSize = 64;

    /// <summary>
    /// 그림을 새로 만든다. getAlpha 는 가운데가 (0, 0), 가장자리가 ±1 인 좌표를 받아 투명도(0~1)를 돌려준다.
    /// ㄴ 부를 때마다 새로 만들므로 쓰는 쪽에서 한 번만 만들어 보관한다.
    /// </summary>
    public static Sprite Create(Func<float, float, float> getAlpha)
    {
        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = (x + 0.5f) / TextureSize * 2f - 1f;
                float dy = (y + 0.5f) / TextureSize * 2f - 1f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, getAlpha(dx, dy)));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
    }
}