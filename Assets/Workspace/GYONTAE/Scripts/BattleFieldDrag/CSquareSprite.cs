using UnityEngine;

/// <summary>
/// 코드로 만든 1x1 흰색 스프라이트 (크기 1 = 1 월드 단위). 색만 바꿔 막대 / 사각형을 그릴 때 쓴다.
/// ㄴ 사거리 표시, 체력바가 같이 쓰므로 한 번만 만들어 공유한다.
/// </summary>
public static class CSquareSprite
{
    private static Sprite _sprite;

    // 공용 흰색 스프라이트
    public static Sprite Sprite
    {
        get
        {
            if (_sprite == null)
            {
                Texture2D texture = new Texture2D(1, 1);
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                _sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            }

            return _sprite;
        }
    }
}
