using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 칸이 아닌 드롭 구역(판매 휴지통 등) 목록. 포인터 아래 구역 찾기와 올라감 표시만 맡는다.
/// ㄴ 영웅 보드는 "구역에 놓였다"만 알고, 구역이 무엇을 하는지(판매 등)는 각 구역이 정한다.
/// </summary>
public class CHeroDropZones
{
    private readonly List<IHeroDropZone> _zones = new List<IHeroDropZone>();

    /// <summary>
    /// 구역을 추가한다. (같은 구역은 한 번만)
    /// </summary>
    public void Add(IHeroDropZone zone)
    {
        if (zone == null || _zones.Contains(zone))
        {
            return;
        }

        _zones.Add(zone);
    }

    /// <summary>
    /// 구역을 뺀다.
    /// </summary>
    public void Remove(IHeroDropZone zone)
    {
        _zones.Remove(zone);
    }

    /// <summary>
    /// 화면 좌표 아래의 구역을 찾는다. 없으면 null
    /// </summary>
    public IHeroDropZone Find(Vector2 screenPosition)
    {
        for (int i = 0; i < _zones.Count; i++)
        {
            if (_zones[i] != null && _zones[i].ContainsScreenPoint(screenPosition))
            {
                return _zones[i];
            }
        }

        return null;
    }

    /// <summary>
    /// 포인터가 올라간 구역만 표시를 켜고 나머지는 끈다. 올라간 구역을 돌려준다. (없으면 null)
    /// </summary>
    public IHeroDropZone UpdateHover(CHero hero, Vector2 screenPosition)
    {
        IHeroDropZone over = Find(screenPosition);

        for (int i = 0; i < _zones.Count; i++)
        {
            if (_zones[i] != null)
            {
                _zones[i].SetHover(hero, _zones[i] == over);
            }
        }

        return over;
    }

    /// <summary>
    /// 모든 구역의 올라감 표시를 끈다. (드래그 종료)
    /// </summary>
    public void ClearHover()
    {
        for (int i = 0; i < _zones.Count; i++)
        {
            if (_zones[i] != null)
            {
                _zones[i].SetHover(null, false);
            }
        }
    }
}
