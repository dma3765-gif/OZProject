using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 웨이브 진행 담당. 스테이지의 웨이브를 순서대로 소환하고, 소환한 몬스터의 생성 / 사망 / 반환까지 관리한다.
/// 전투 진행과 승패 판정은 CBattleManager 가 맡는다.
/// ㄴ 악마의 제안 효과가 있으면 첫 웨이브를 배치할 때 한 번 읽어서 몬스터 수 / 체력 / 공격력을 올린다.
/// </summary>
public class CWaveSpawner : MonoBehaviour
{
    // 몬스터 영역 그리드 (전투 그리드 생성에도 쓰임)
    public CHeroGrid MonsterArea => _monsterArea;

    // 현재 웨이브 번호 (0부터, 시작 전 -1)
    public int WaveIndex => _waveIndex;

    // 살아 있는 몬스터 목록 (읽기 전용)
    public IReadOnlyList<CMonster> Monsters => _monsters;

    // 살아 있는 몬스터 수
    public int AliveMonsterCount => _monsters.Count;

    // 이번 전투의 첫 웨이브를 이미 배치했는지
    public bool IsPlaced => _waves != null;

    // 마지막 웨이브까지 소환을 끝내고 몬스터를 모두 처치했는지
    public bool IsCleared => _waves != null && _waveIndex == _waves.Length - 1 && IsWaveSpawnDone() && _monsters.Count == 0;

    [Header("참조")]
    [SerializeField] private CHeroGrid _monsterArea;
    [SerializeField] private GameObject _defaultMonsterPrefab;

    [Header("악마의 제안")]
    [SerializeField] private CBattleDemonEffectStatus _demonEffect;   // 비어 있으면 씬에서 찾음 (없으면 효과 없음)

    [Header("공용 기능 (Common)")]
    [SerializeField] private bool _usePool = true;

    [Header("효과음 (AudioManager SFX id, 비우면 재생 안 함)")]
    [SerializeField] private string _spawnSfxId = "Spawn";
    [SerializeField, Range(0f, 1f)] private float _spawnVolume = 0.6f;

    [Header("디버그")]
    [SerializeField] private bool _logWave = true;

    private readonly List<CMonster> _monsters = new List<CMonster>();

    // 현재 웨이브의 소환 목록 (스테이지 소환 + 악마의 제안 추가 몬스터)
    private readonly List<SSpawnInfo> _spawns = new List<SSpawnInfo>();

    private CStageData _stage;
    private CBattleField _field;
    private SWaveInfo[] _waves;
    private int _waveIndex = -1;
    private int _spawnIndex;
    private float _spawnTimer;

    // 이번 전투의 악마의 제안 효과 → 웨이브별 추가 몬스터 수, 몬스터 스탯 비율
    private int[] _extraCounts;
    private SStatData _riskRatio;

    /// <summary>
    /// 남은 몬스터를 정리하고 스테이지의 첫 웨이브를 한 번에 배치한다. (전투 시작 전에 미리 보여 주는 용도)
    /// ㄴ 배치된 몬스터는 Tick 과 전투 갱신이 시작될 때까지 제자리에 서 있다.
    /// </summary>
    public void PlaceFirstWave(CStageData stage, CBattleField field)
    {
        Clear();

        _stage = stage;
        _field = field;
        _waves = stage.Waves;

        ApplyDemonRisk();
        StartWave(0);

        while (!IsWaveSpawnDone())
        {
            SpawnNext();
        }
    }

    /// <summary>
    /// 소환 타이머를 진행하고, 현재 웨이브를 다 잡았으면 다음 웨이브로 넘어간다.
    /// </summary>
    public void Tick(float deltaTime)
    {
        if (_waves == null || _waveIndex < 0)
        {
            return;
        }

        if (!IsWaveSpawnDone())
        {
            TickSpawn(deltaTime);
            return;
        }

        if (_monsters.Count > 0 || _waveIndex + 1 >= _waves.Length)
        {
            return;
        }

        StartWave(_waveIndex + 1);
    }

    /// <summary>
    /// 남은 몬스터를 모두 반환하고 웨이브 진행을 초기화한다.
    /// </summary>
    public void Clear()
    {
        for (int i = 0; i < _monsters.Count; i++)
        {
            if (_monsters[i] == null)
            {
                continue;
            }

            _monsters[i].OnDied -= HandleMonsterDied;
            CPoolSpawner.Despawn(_monsters[i].gameObject);
        }

        _monsters.Clear();
        _spawns.Clear();
        _waves = null;
        _waveIndex = -1;
    }

    /// <summary>
    /// 웨이브를 시작한다. 이후 웨이브는 스테이지의 WaveDelay 뒤에 소환 시작 (첫 웨이브는 PlaceFirstWave 가 바로 배치)
    /// </summary>
    private void StartWave(int waveIndex)
    {
        _waveIndex = waveIndex;
        _spawnIndex = 0;
        BuildSpawnList(_waves[waveIndex], _extraCounts != null && waveIndex < _extraCounts.Length ? _extraCounts[waveIndex] : 0);
        _spawnTimer = _stage.WaveDelay;

        if (_logWave)
        {
            Debug.Log($"[Wave] 웨이브 {_waveIndex + 1} / {_waves.Length} 시작");
        }
    }

    /// <summary>
    /// 현재 웨이브 몬스터를 간격마다 하나씩 소환한다.
    /// </summary>
    private void TickSpawn(float deltaTime)
    {
        _spawnTimer -= deltaTime;

        if (_spawnTimer > 0f)
        {
            return;
        }

        SpawnNext();
        _spawnTimer = Mathf.Max(0.1f, _waves[_waveIndex].SpawnInterval);
    }

    /// <summary>
    /// 소환 목록의 다음 몬스터를 하나 소환한다.
    /// </summary>
    private void SpawnNext()
    {
        SpawnMonster(_spawns[_spawnIndex]);
        _spawnIndex++;
    }

    /// <summary>
    /// 현재 웨이브의 소환이 끝났는지 확인
    /// </summary>
    private bool IsWaveSpawnDone()
    {
        return _spawnIndex >= _spawns.Count;
    }

    /// <summary>
    /// 악마의 제안 효과를 읽어 이번 전투의 추가 몬스터 수 / 스탯 비율을 정한다. 효과가 없으면 모두 0
    /// </summary>
    private void ApplyDemonRisk()
    {
        _riskRatio = default;
        _extraCounts = new int[_waves != null ? _waves.Length : 0];

        if (_demonEffect == null)
        {
            _demonEffect = FindFirstObjectByType<CBattleDemonEffectStatus>(FindObjectsInactive.Include);
        }

        if (_demonEffect == null || !_demonEffect.HasActiveEffect || _extraCounts.Length == 0)
        {
            return;
        }

        SRolledRisk risk = _demonEffect.ActiveRisk;
        SMonsterModifier modifier = SMonsterModifier.FromRisk(risk);
        _riskRatio = modifier.StatRatio;

        // 추가 몬스터는 웨이브마다 돌아가며 하나씩 나눠 넣는다
        for (int i = 0; i < modifier.ExtraCount; i++)
        {
            _extraCounts[i % _extraCounts.Length]++;
        }

        if (_logWave)
        {
            Debug.Log($"[Wave] 악마의 제안 적용: {risk.Type} +{risk.Value} (남은 {_demonEffect.RemainingTurns}턴)");
        }
    }

    /// <summary>
    /// 웨이브 소환 목록을 만든다. 추가 몬스터는 그 웨이브 몬스터 중 하나를 골라 복제 (칸이 막히면 가까운 빈 칸으로)
    /// </summary>
    private void BuildSpawnList(SWaveInfo wave, int extraCount)
    {
        _spawns.Clear();

        if (wave.Spawns == null || wave.Spawns.Length == 0)
        {
            return;
        }

        _spawns.AddRange(wave.Spawns);

        for (int i = 0; i < extraCount; i++)
        {
            _spawns.Add(wave.Spawns[Random.Range(0, wave.Spawns.Length)]);
        }
    }

    /// <summary>
    /// 스테이지에 지정된 칸에 몬스터를 소환한다. 칸이 막혀 있으면 몬스터 영역 안의 가장 가까운 빈 칸으로
    /// </summary>
    private void SpawnMonster(SSpawnInfo info)
    {
        CDataSO_Object_Enemy data = info.Monster;

        if (data == null)
        {
            return;
        }

        GameObject prefab = data.Prefab != null ? data.Prefab : _defaultMonsterPrefab;

        if (prefab == null)
        {
            Debug.LogWarning($"[Wave] {data.Id} 프리팹이 없습니다. (_defaultMonsterPrefab 확인)");
            return;
        }

        Vector2Int cell = info.Cell;

        if (!_monsterArea.IsInside(cell))
        {
            Debug.LogWarning($"[Wave] {_stage.StageId} 소환 칸 {cell} 이 몬스터 영역 밖입니다. 가장자리로 보정합니다.");
            cell = new Vector2Int
                (
                Mathf.Clamp(cell.x, 0, _monsterArea.Width - 1),
                Mathf.Clamp(cell.y, 0, _monsterArea.Height - 1)
                );
        }

        Vector2Int battleCell = _field.MonsterCellToBattle(cell);

        if (!_field.IsEmpty(battleCell) && !_field.TryFindNearestEmpty(battleCell, _field.MonsterStartX, out battleCell))
        {
            Debug.LogWarning($"[Wave] 몬스터 영역에 빈 칸이 없어 {data.Id} 소환을 건너뜁니다.");
            return;
        }

        GameObject go = CPoolSpawner.Spawn(prefab, _field.CellToWorld(battleCell), transform, _usePool);

        // 몬스터 프리팹에 CMonster 가 있어야 싸운다 (영웅 프리팹의 CHeroCombat 과 같은 규칙)
        if (!go.TryGetComponent(out CMonster monster))
        {
            Debug.LogWarning($"[Wave] {prefab.name} 에 CMonster 가 없어 소환을 건너뜁니다. (몬스터 프리팹 확인)", prefab);
            CPoolSpawner.Despawn(go);
            return;
        }

        monster.Init(data, info.Level, _field, battleCell, _riskRatio);

        // 한 번에 여러 마리가 나와도 소리는 겹치지 않게
        CSfxPlayer.PlayThrottled(_spawnSfxId, _spawnVolume, 0.15f);
        monster.OnDied += HandleMonsterDied;
        _monsters.Add(monster);
    }

    /// <summary>
    /// 몬스터 사망 → 목록에서 빼고 처치 통지 후 반환
    /// </summary>
    private void HandleMonsterDied(CBattleUnitBase unit)
    {
        CMonster monster = (CMonster)unit;

        monster.OnDied -= HandleMonsterDied;
        _monsters.Remove(monster);

        CPoolSpawner.Despawn(monster.gameObject);
    }

}
