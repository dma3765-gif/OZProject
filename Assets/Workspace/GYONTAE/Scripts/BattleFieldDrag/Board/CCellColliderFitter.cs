using UnityEngine;

/// <summary>
/// 칸 위에 서 있는 오브젝트(영웅 / 아이템)의 클릭 판정 영역을 화면에 보이는 칸 크기에 맞춘다.
/// ㄴ 그리드는 칸 좌표만 알고, 카메라 / 판정 영역 계산은 여기서 한다. (그리드가 화면 표시까지 떠안지 않게)
/// </summary>
public static class CCellColliderFitter
{
    // 칸 꼭짓점 계산용 (매번 새로 만들지 않게, 메인 스레드에서만 쓴다)
    private static readonly Vector3[] CornerBuffer = new Vector3[4];

    /// <summary>
    /// target 판정 영역을 grid 의 cell 칸에 맞춘다. 카메라가 없으면 Camera.main 을 쓴다.
    /// ㄴ 판정 영역은 오브젝트 로컬 단위라 오브젝트 크기만큼 줄어든다 → 칸 꼭짓점을 오브젝트 로컬로 바꿔서 맞춘다.
    /// ㄴ 그리드가 기울어져 있으면 카메라에서 꼭짓점을 지나는 광선이 오브젝트 평면과 만나는 점을 쓴다 → 화면에 보이는 칸과 일치
    /// </summary>
    public static void FitToCell(BoxCollider2D target, CHeroGrid grid, Vector2Int cell, Camera viewCamera)
    {
        if (target == null || grid == null)
        {
            return;
        }

        grid.GetCellCorners(cell, CornerBuffer);

        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        Transform owner = target.transform;
        Plane ownerPlane = new Plane(Vector3.forward, owner.position);
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);

        for (int i = 0; i < CornerBuffer.Length; i++)
        {
            Vector3 point = ProjectToPlane(CornerBuffer[i], ownerPlane, viewCamera);
            Vector3 local = owner.InverseTransformPoint(point);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        target.size = max - min;
        target.offset = (min + max) * 0.5f;
    }

    /// <summary>
    /// 카메라에서 point 를 지나는 광선이 plane 과 만나는 점. (화면에서 같은 자리에 보이는 점) 카메라가 없거나 만나지 않으면 point 그대로
    /// </summary>
    private static Vector3 ProjectToPlane(Vector3 point, Plane plane, Camera viewCamera)
    {
        if (viewCamera == null)
        {
            return point;
        }

        Ray ray = viewCamera.ScreenPointToRay(viewCamera.WorldToScreenPoint(point));
        return plane.Raycast(ray, out float enter) ? ray.GetPoint(enter) : point;
    }
}
