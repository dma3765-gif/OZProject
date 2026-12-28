using System;
using UnityEngine;

/// <summary>
/// 파티클 이펙트 프리팹 하나의 재생 크기 / 시간 배율 / 표시 위치. 원본 프리팹은 그대로 두고 재생할 때만 바꾼다.
/// </summary>
[Serializable]
public struct SSkillParticleStyle
{
    public GameObject Prefab;        // 배율을 적용할 이펙트 프리팹 (스킬 SO 의 VfxPrefab)
    public float Scale;              // 크기 배율 (1 = 원본)
    public float DurationScale;      // 재생 시간 배율 (1 = 원본, 2 = 두 배 길게)
    public bool AtFeet;              // 맞은 대상의 발밑에 표시할지 (끄면 몸 가운데)
}
