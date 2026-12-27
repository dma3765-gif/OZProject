using UnityEngine;

/// <summary>
/// UI 창을 화면 속 대상 옆에 붙이는 위치 계산.
/// ㄴ 왼쪽이 기본이고, 왼쪽 자리가 모자라면 오른쪽에 둔다 → 대상을 가리지 않게
/// </summary>
public static class CPanelPlacement
{
    // 월드 범위의 꼭짓점 버퍼 → 매번 새로 만들지 않게
    private static readonly Vector3[] Corners = new Vector3[4];

    /// <summary>
    /// 월드 범위(앞면)가 화면에서 차지하는 영역(px)을 구한다.
    /// </summary>
    public static Rect GetScreenRect(Camera camera, Bounds bounds)
    {
        Corners[0] = new Vector3(bounds.min.x, bounds.min.y, bounds.center.z);
        Corners[1] = new Vector3(bounds.min.x, bounds.max.y, bounds.center.z);
        Corners[2] = new Vector3(bounds.max.x, bounds.min.y, bounds.center.z);
        Corners[3] = new Vector3(bounds.max.x, bounds.max.y, bounds.center.z);

        Vector2 min = camera.WorldToScreenPoint(Corners[0]);
        Vector2 max = min;

        for (int i = 1; i < Corners.Length; i++)
        {
            Vector2 point = camera.WorldToScreenPoint(Corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    /// <summary>
    /// 창을 대상 화면 영역의 왼쪽(모자라면 오른쪽)에 놓고, 위아래는 화면을 벗어나지 않게 맞춘다.
    /// ㄴ width : 창이 실제로 차지하는 너비 (창 왼쪽 끝 기준, 오른쪽 바깥에 붙은 목록 포함)
    /// </summary>
    public static void PlaceBeside(RectTransform panel, float width, Rect screenRect, float gap)
    {
        RectTransform parent = panel.parent as RectTransform;
        Canvas canvas = panel.GetComponentInParent<Canvas>();

        if (parent == null || canvas == null)
        {
            return;
        }

        // Overlay 캔버스는 카메라 없이 변환한다
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenRect.min, uiCamera, out Vector2 targetMin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenRect.max, uiCamera, out Vector2 targetMax);

        Rect area = parent.rect;
        float left = targetMin.x - gap - width;

        if (left < area.xMin)
        {
            left = targetMax.x + gap;
        }

        left = Mathf.Clamp(left, area.xMin, Mathf.Max(area.xMin, area.xMax - width));

        float height = panel.rect.height;
        float bottom = (targetMin.y + targetMax.y - height) * 0.5f;
        bottom = Mathf.Clamp(bottom, area.yMin, Mathf.Max(area.yMin, area.yMax - height));

        // localPosition 은 피벗 위치 → 왼쪽 아래 기준 좌표에 피벗만큼 더한다
        panel.localPosition = new Vector3
            (
            left + panel.pivot.x * panel.rect.width,
            bottom + panel.pivot.y * height,
            0f
            );
    }
}
