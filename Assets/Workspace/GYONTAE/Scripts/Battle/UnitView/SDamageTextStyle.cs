using System;
using UnityEngine;

/// <summary>
/// 데미지 숫자의 모양과 움직임
/// </summary>
[Serializable]
public struct SDamageTextStyle
{
    public Material Material;     // 글자 재질 (외곽선용, 비우면 기본 글꼴 재질)
    public Color Color;
    public float FontSize;        // 10 이 월드 1 단위 정도
    public float RiseHeight;      // 떠오르는 높이 (월드 단위)
    public float Duration;        // 떠 있는 시간 (초)
    public int SortingOrder;
}
