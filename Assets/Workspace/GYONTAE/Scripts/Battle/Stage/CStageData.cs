using System;
using UnityEngine;

/// <summary>
/// 몬스터 한 마리의 소환 정보 (몬스터 + 레벨 + 고정 위치)
/// </summary>
[Serializable]
public struct SSpawnInfo
{
    public CDataSO_Object_Enemy Monster;
    public int Level;

    // 몬스터 영역 기준 칸 (x: 0~9, y: 0~6)
    public Vector2Int Cell;
}

/// <summary>
/// 웨이브 하나의 구성 (순서대로 소환)
/// </summary>
[Serializable]
public struct SWaveInfo
{
    public SSpawnInfo[] Spawns;
    public float SpawnInterval;
}

/// <summary>
/// 스테이지 하나의 웨이브 구성. 몬스터 소환 위치가 스테이지마다 고정된다.
/// </summary>
[CreateAssetMenu(fileName = "StageData", menuName = "Stage Data/Test")]
public class CStageData : ScriptableObject
{
    // 스테이지 식별 ID
    public string StageId => _stageId;

    // 웨이브 목록
    public SWaveInfo[] Waves => _waves;

    // 웨이브 사이 대기 시간 (초)
    public float WaveDelay => _waveDelay;

    [Header("기본 정보")]
    [SerializeField] private string _stageId = "";

    [Header("웨이브")]
    [SerializeField] private SWaveInfo[] _waves;
    [SerializeField] private float _waveDelay = 2f;

    /// <summary>
    /// 에셋 없이 실행 중에 스테이지 데이터를 만든다. (CStageSO 라운드 변환용, 다 쓰면 Destroy 해야 함)
    /// </summary>
    public static CStageData CreateRuntime(string stageId, SWaveInfo[] waves, float waveDelay = 0f)
    {
        CStageData stage = CreateInstance<CStageData>();
        stage.name = stageId;
        stage._stageId = stageId;
        stage._waves = waves;
        stage._waveDelay = waveDelay;
        return stage;
    }
}