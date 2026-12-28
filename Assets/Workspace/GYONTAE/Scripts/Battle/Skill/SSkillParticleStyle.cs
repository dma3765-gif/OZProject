using System;
using UnityEngine;

/// <summary>
/// 파티클 이펙트 프리팹 하나의 재생 크기 / 시간 배율 / 날아가는 속도. 원본 프리팹은 그대로 두고 재생할 때만 바꾼다.
/// </summary>
[Serializable]
public struct SSkillParticleStyle
{
    public GameObject Prefab;        // 배율을 적용할 이펙트 프리팹 (스킬 SO 의 VfxPrefab)
    public float Scale;              // 크기 배율 (1 = 원본)
    public float DurationScale;      // 재생 시간 배율 (1 = 원본, 2 = 두 배 길게)
    public float FlySpeed;           // 시전자에서 스킬 범위 끝까지 날아가는 속도 (초당 월드 거리, 0 = 날아가지 않고 맞은 대상마다 표시)

    // 시전자에서 날아가는 이펙트인지
    public bool IsFlying => FlySpeed > 0f;
}
