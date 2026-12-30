using System;
using UnityEngine;

/// <summary>
/// 투사체 모양 하나 (그림 / 색 / 크기 / 속도 / 포물선). 발사기(CUnitProjectile)가 고르고 투사체(CProjectile)가 입는다.
/// </summary>
[Serializable]
public struct SProjectileStyle
{
    public string UnitId;          // 이 모양을 쓰는 유닛 아이디 (기본 모양에서는 무시)
    public Sprite Sprite;          // 비우면 사각형
    public Color Color;
    public Vector2 Size;           // 월드 단위 (가로 = 날아가는 방향)
    public float Speed;            // 초당 월드 단위
    public float ArcHeight;        // 포물선 높이 (0 이면 직선)
    public bool RotateToDirection; // 날아가는 방향으로 돌릴지 (화살 / 총알)
    public bool SpriteFacesLeft;   // 그림 앞쪽이 왼쪽인지 (끄면 오른쪽) → 돌릴 때 앞뒤를 맞춘다
}
