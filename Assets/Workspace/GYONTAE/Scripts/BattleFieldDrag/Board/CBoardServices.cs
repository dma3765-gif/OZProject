using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 보드 공용 기능 구현 (포인터 → 월드 좌표, 칸 찾기, 하이라이트, 드래그 잠금).
/// 영웅 보드가 인스펙터 참조로 만들어 들고 있고, 영웅 / 아이템 드래그가 함께 쓴다.
/// </summary>
public class CBoardServices
{
    private readonly Camera _camera;
    private readonly CHeroGrid _fieldGrid;
    private readonly CHeroGrid _benchGrid;
    private readonly CDropHighlight _highlight;

    // 지금 드래그 중인 대상 (영웅 / 아이템) → 한 번에 하나만 드래그
    private object _dragLockOwner;

    /// <summary>
    /// 보드 참조를 받아 공용 기능을 만든다.
    /// </summary>
    public CBoardServices(Camera camera, CHeroGrid fieldGrid, CHeroGrid benchGrid, CDropHighlight highlight)
    {
        _camera = camera;
        _fieldGrid = fieldGrid;
        _benchGrid = benchGrid;
        _highlight = highlight;
    }

    /// <summary>
    /// 포인터 좌표 변환에 쓸 카메라가 있는지 여부
    /// </summary>
    public bool HasCamera => _camera != null;

    /// <summary>
    /// 다른 씬에 배치해도 동작하도록 필요한 준비물을 확인한다.
    /// </summary>
    public void CheckSceneSetup(Object context)
    {
        if (_camera == null)
        {
            Debug.LogWarning("[CBoardServices] 카메라가 없습니다.", context);
        }
        else if (_camera.GetComponent<Physics2DRaycaster>() == null)
        {
            Debug.LogWarning("[CBoardServices] 카메라에 Physics2DRaycaster 가 없어 드래그가 동작하지 않습니다.", context);
        }

        if (EventSystem.current == null)
        {
            Debug.LogWarning("[CBoardServices] 씬에 EventSystem 이 없습니다.", context);
        }

        if (_fieldGrid == null || _benchGrid == null)
        {
            Debug.LogWarning("[CBoardServices] 필드 / 대기석 그리드 참조가 비어 있습니다.", context);
        }
    }

    /// <summary>
    /// 화면 좌표를 그리드 평면(z = 0) 위의 월드 좌표로 바꾼다.
    /// </summary>
    public Vector3 GetPointerWorld(Vector2 screenPosition)
    {
        // 카메라에서 z = 0 평면까지의 거리 → Orthographic / Perspective 모두 동작
        float distance = -_camera.transform.position.z;
        Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, distance));
        world.z = 0f;
        return world;
    }

    /// <summary>
    /// 월드 좌표가 화면에서 겹쳐 보이는 그리드(필드 → 대기석 순)의 칸을 찾는다. 없으면 IsValid == false
    /// ㄴ 카메라에서 그 점을 지나는 광선으로 찾는다 → 그리드가 기울어져 있어도 화면에 보이는 칸과 맞는다.
    /// </summary>
    public SCellRef FindCell(Vector3 world)
    {
        Ray ray = GetViewRay(world);

        if (TryFindCellInGrid(_fieldGrid, ray, out SCellRef cell))
        {
            return cell;
        }

        if (TryFindCellInGrid(_benchGrid, ray, out cell))
        {
            return cell;
        }

        return default;
    }

    /// <summary>
    /// 대상 칸에 결과 색으로 하이라이트를 표시한다.
    /// </summary>
    public void ShowHighlight(SCellRef target, EDropResult result)
    {
        if (_highlight == null)
        {
            return;
        }

        if (!target.IsValid)
        {
            _highlight.Hide();
            return;
        }

        _highlight.Show(target.Grid.CellToWorld(target.Cell), target.Grid.transform.rotation, target.Grid.CellWorldSize, result);
    }

    /// <summary>
    /// 하이라이트를 숨긴다.
    /// </summary>
    public void HideHighlight()
    {
        if (_highlight == null)
        {
            return;
        }

        _highlight.Hide();
    }

    /// <summary>
    /// 영웅 / 아이템 드래그가 진행 중이라 잠금이 잡혀 있는지
    /// </summary>
    public bool IsDragLocked => _dragLockOwner != null;

    /// <summary>
    /// 드래그 잠금을 잡는다. 다른 드래그가 진행 중이면 false (영웅 / 아이템 동시 드래그 방지)
    /// </summary>
    public bool TryAcquireDragLock(object owner)
    {
        if (owner == null || _dragLockOwner != null)
        {
            return false;
        }

        _dragLockOwner = owner;
        return true;
    }

    /// <summary>
    /// 잡고 있던 드래그 잠금을 푼다. 다른 대상이 잡은 잠금은 건드리지 않는다.
    /// </summary>
    public void ReleaseDragLock(object owner)
    {
        if (_dragLockOwner == owner)
        {
            _dragLockOwner = null;
        }
    }

    /// <summary>
    /// 영웅이 필드 칸에 배치되어 있는지 여부
    /// </summary>
    public static bool IsOnField(CHero hero)
    {
        return hero != null && hero.CurrentCell.IsValid && hero.CurrentCell.Grid.GridType == EGridType.Field;
    }

    /// <summary>
    /// 카메라에서 월드 좌표를 지나는 광선 (Orthographic 은 카메라 정면 방향)
    /// </summary>
    private Ray GetViewRay(Vector3 world)
    {
        if (_camera == null)
        {
            return new Ray(world - Vector3.forward, Vector3.forward);
        }

        Transform cameraTransform = _camera.transform;

        if (_camera.orthographic)
        {
            return new Ray(world - cameraTransform.forward, cameraTransform.forward);
        }

        return new Ray(cameraTransform.position, world - cameraTransform.position);
    }

    /// <summary>
    /// 그리드 하나에서 광선이 닿는 칸을 찾는다.
    /// </summary>
    private static bool TryFindCellInGrid(CHeroGrid grid, Ray ray, out SCellRef cellRef)
    {
        cellRef = default;

        if (grid == null || !grid.TryRayToCell(ray, out Vector2Int cell))
        {
            return false;
        }

        cellRef = new SCellRef(grid, cell);
        return true;
    }
}
