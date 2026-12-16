using UnityEngine;

/// <summary>
/// 칸 범위를 바닥에 채우기 + 테두리 사각형으로 그린다. (그리기만 담당, 언제 / 무엇을 그릴지는 쓰는 쪽이 정한다)
/// 부모 배율(영웅 크기 / 드래그 확대)과 상관없이 월드 단위로 그린다.
/// </summary>
public class CRangeRectRenderer
{
    // 생성한 흰색 사각형 스프라이트 (모든 사용처가 함께 쓴다)

    private readonly Transform _owner;
    private readonly Transform _root;
    private readonly SpriteRenderer _fill;
    private readonly SpriteRenderer[] _borders = new SpriteRenderer[4];
    private readonly float _borderWidth;

    /// <summary>
    /// owner 아래에 채우기 / 테두리 렌더러를 만든다. 처음엔 숨김
    /// </summary>
    public CRangeRectRenderer(Transform owner, string name, int sortingOrder, float borderWidth)
    {
        _owner = owner;
        _borderWidth = borderWidth;

        _root = new GameObject(name).transform;
        _root.SetParent(owner, false);

        _fill = CreateRenderer("Fill", sortingOrder);

        for (int i = 0; i < _borders.Length; i++)
        {
            _borders[i] = CreateRenderer($"Border_{i}", sortingOrder);
        }

        SetVisible(false);
    }

    /// <summary>
    /// 표시를 켜고 끈다.
    /// </summary>
    public void SetVisible(bool isVisible)
    {
        if (_root.gameObject.activeSelf != isVisible)
        {
            _root.gameObject.SetActive(isVisible);
        }
    }

    /// <summary>
    /// 기준 칸 중앙에서 칸 범위(min ~ max, 양 끝 포함)만큼의 사각형을 색 / 정렬 레이어와 함께 그린다.
    /// </summary>
    public void Draw(Vector3 center, Quaternion rotation, Vector2 cellSize, Vector2Int min, Vector2Int max, Color fill, Color border, int sortingLayerId)
    {
        // 부모 배율을 상쇄 → 자식은 월드 단위로 배치
        Vector3 parentScale = _owner.lossyScale;
        _root.localScale = new Vector3(1f / Mathf.Max(0.0001f, parentScale.x), 1f / Mathf.Max(0.0001f, parentScale.y), 1f);

        Vector2 offset = Vector2.Scale((Vector2)(min + max) * 0.5f, cellSize);
        // 그리드 기울기대로 바닥에 깐다 (center 는 칸 중앙 월드 좌표)
        _root.SetPositionAndRotation(center + rotation * (Vector3)offset, rotation);

        float width = (max.x - min.x + 1) * cellSize.x;
        float height = (max.y - min.y + 1) * cellSize.y;
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float line = Mathf.Min(_borderWidth, Mathf.Min(halfW, halfH));

        SetRect(_fill, Vector2.zero, new Vector2(width, height), fill, sortingLayerId);
        SetRect(_borders[0], new Vector2(0f, halfH - line * 0.5f), new Vector2(width, line), border, sortingLayerId);     // 위
        SetRect(_borders[1], new Vector2(0f, -halfH + line * 0.5f), new Vector2(width, line), border, sortingLayerId);    // 아래
        SetRect(_borders[2], new Vector2(-halfW + line * 0.5f, 0f), new Vector2(line, height), border, sortingLayerId);   // 왼쪽
        SetRect(_borders[3], new Vector2(halfW - line * 0.5f, 0f), new Vector2(line, height), border, sortingLayerId);    // 오른쪽

        SetVisible(true);
    }

    /// <summary>
    /// 흰색 사각형 스프라이트 렌더러를 하나 만든다.
    /// </summary>
    private SpriteRenderer CreateRenderer(string objectName, int sortingOrder)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(_root, false);

        SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = CSquareSprite.Sprite;
        spriteRenderer.sortingOrder = sortingOrder;
        return spriteRenderer;
    }

    /// <summary>
    /// 렌더러를 중심 기준 위치 / 크기 / 색 / 정렬 레이어로 맞춘다. (스프라이트는 1 × 1 크기)
    /// </summary>
    private static void SetRect(SpriteRenderer spriteRenderer, Vector2 localPosition, Vector2 size, Color color, int sortingLayerId)
    {
        spriteRenderer.transform.localPosition = localPosition;
        spriteRenderer.transform.localScale = new Vector3(size.x, size.y, 1f);
        spriteRenderer.color = color;
        spriteRenderer.sortingLayerID = sortingLayerId;
    }
}
