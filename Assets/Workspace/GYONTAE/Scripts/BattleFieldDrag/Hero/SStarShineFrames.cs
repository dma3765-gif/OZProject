using System;
using UnityEngine;

/// <summary>
/// 별 배지 반짝임 한 레벨분의 그림과 크기.
/// </summary>
[Serializable]
public struct SStarShineFrames
{
    // 재생 순서대로 넣은 그림
    public Sprite[] Frames;

    // 배지 대비 그림 한 장의 높이 → 투명 여백을 뺀 별 크기가 배지와 같아지는 값
    public float SizeRatio;
}
