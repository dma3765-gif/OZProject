using System;
using UnityEngine;

/// <summary>
/// 팀 공용 스테이지 데이터(CStageSO)의 라운드 하나를 전투 매니저가 쓰는 CStageData(웨이브 1개)로 바꾼다.
/// 적 ID → 적 데이터 검색과 좌표 변환만 맡고, 라운드 진행은 CStageRoundRunner 가 맡는다.
/// </summary>
[Serializable]
public class CStageSOConverter
{
    // CStageSO 좌표의 몬스터 영역 시작 x (CStageSO 는 아군 5칸 + 몬스터 10칸 = x 0 ~ 14 기준)
    [SerializeField] private int _monsterStartX = 5;
    // 라운드 안 몬스터 소환 간격 (초)
    [SerializeField] private float _spawnInterval = 0.3f;

    [Header("적 데이터 검색")]
    // CAllDataBase 가 씬에 없을 때 쓸 공용 적 데이터베이스
    [SerializeField] private CDataBaseSO_Enemys _enemyDatabase;
    // 데이터베이스에 없는 적 (개인 작업용 적 데이터)
    [SerializeField] private CDataSO_Object_Enemy[] _extraEnemies;

    /// <summary>
    /// 라운드의 적 목록을 웨이브 1개짜리 스테이지 데이터로 만든다. (다 쓰면 Destroy 해야 함)
    /// </summary>
    public CStageData CreateRoundStage(CStageSO stage, int roundIndex)
    {
        CStageSO.SStageEnemyInfo[] enemies = stage.StageInfos[roundIndex]._enemys ?? Array.Empty<CStageSO.SStageEnemyInfo>();
        SSpawnInfo[] spawns = new SSpawnInfo[enemies.Length];
        int count = 0;

        for (int i = 0; i < enemies.Length; i++)
        {
            CDataSO_Object_Enemy data = FindEnemy(enemies[i]._id);

            if (data == null)
            {
                Debug.LogWarning($"[StageConverter] 적 데이터 '{enemies[i]._id}' 를 찾지 못해 소환에서 뺍니다. (_extraEnemies 또는 데이터베이스 확인)");
                continue;
            }

            spawns[count] = new SSpawnInfo
            {
                Monster = data,
                Level = Mathf.Max(1, enemies[i]._level),
                // CStageSO 는 전체 전투 좌표 → 몬스터 영역 좌표로 옮긴다
                Cell = new Vector2Int
                    (
                    Mathf.RoundToInt(enemies[i]._spwanPoint.x) - _monsterStartX,
                    Mathf.RoundToInt(enemies[i]._spwanPoint.y)
                    )
            };
            count++;
        }

        Array.Resize(ref spawns, count);

        SWaveInfo wave = new SWaveInfo
        {
            Spawns = spawns,
            SpawnInterval = _spawnInterval
        };

        return CStageData.CreateRuntime($"{stage.Name} R{roundIndex + 1}", new[] { wave });
    }

    /// <summary>
    /// 적 ID 로 데이터를 찾는다. CAllDataBase → 공용 적 데이터베이스 → 개인 적 목록 순서
    /// </summary>
    private CDataSO_Object_Enemy FindEnemy(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        if (CAllDataBase.HasInstance && CAllDataBase.Instance.Enemys != null && CAllDataBase.Instance.Enemys.TryGetData(id, out CDataSO_Object_Enemy found))
        {
            return found;
        }

        if (_enemyDatabase != null && _enemyDatabase.TryGetData(id, out found))
        {
            return found;
        }

        for (int i = 0; _extraEnemies != null && i < _extraEnemies.Length; i++)
        {
            if (_extraEnemies[i] != null && _extraEnemies[i].Id.EqualsIC(id))
            {
                return _extraEnemies[i];
            }
        }

        return null;
    }
}
