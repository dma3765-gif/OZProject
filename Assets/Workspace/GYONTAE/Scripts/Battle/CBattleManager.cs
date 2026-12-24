using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 진행 상태
/// </summary>
public enum EBattleState
{
    /// <summary>
    /// 전투 시작 전 (배치 단계)
    /// </summary>
    Ready = 0,

    /// <summary>
    /// 전투 중
    /// </summary>
    Playing,

    /// <summary>
    /// 모든 웨이브 처치
    /// </summary>
    Win,

    /// <summary>
    /// 필드 영웅 전멸
    /// </summary>
    Lose
}

/// <summary>
/// 전투 진행 담당. 영웅 수집, 유닛 갱신 순서, 승패 판정만 맡고 웨이브 / 몬스터는 CWaveSpawner 에 맡긴다.
/// </summary>
public class CBattleManager : MonoBehaviour
{
    // 현재 전투 상태
    public EBattleState State => _state;

    // 현재 스테이지
    public CStageData Stage => _stage;

    // 현재 웨이브 번호 (0부터, 시작 전 -1)
    public int WaveIndex => _spawner != null ? _spawner.WaveIndex : -1;

    // 살아 있는 몬스터 수
    public int AliveMonsterCount => _spawner != null ? _spawner.AliveMonsterCount : 0;

    // 상태가 바뀌었을 때 (이전, 현재)
    public event Action<EBattleState, EBattleState> OnStateChanged;

    [Header("참조")]
    [SerializeField] private CHeroBoard _board;
    [SerializeField] private CHeroGrid _fieldGrid;
    [SerializeField] private CWaveSpawner _spawner;

    [Header("스테이지")]
    [SerializeField] private CStageData _stage;

    [Header("디버그")]
    [SerializeField] private bool _logState = true;
    [SerializeField] private bool _showSpawnGizmo = true;

    // 살아서 싸우는 영웅
    private readonly List<CHeroCombat> _heroes = new List<CHeroCombat>();

    // 이번 라운드에 쓰러진 영웅 → 라운드가 끝나면 배치했던 칸에서 부활
    private readonly List<CHeroCombat> _fallenHeroes = new List<CHeroCombat>();

    private CBattleField _field;
    private EBattleState _state = EBattleState.Ready;

    /// <summary>
    /// 같은 오브젝트의 웨이브 스포너를 찾아 둡니다.
    /// </summary>
    private void Awake()
    {
        if (_spawner == null)
        {
            _spawner = GetComponent<CWaveSpawner>();
        }
    }

    /// <summary>
    /// 스테이지를 인스펙터에서 직접 넣고 실행했으면 몬스터를 미리 배치한다. (라운드 진행이 있으면 그쪽에서 배치)
    /// </summary>
    private void Start()
    {
        if (_stage != null && _spawner != null && !_spawner.IsPlaced)
        {
            PlaceMonsters();
        }
    }

    /// <summary>
    /// 전투 중이면 소환 → 유닛 갱신 → 승패 판정 순서로 진행합니다. (시작 입력은 UI / 테스터가 StartBattle 호출)
    /// </summary>
    private void Update()
    {
        if (_state != EBattleState.Playing)
        {
            return;
        }

        float deltaTime = Time.deltaTime;

        _spawner.Tick(deltaTime);
        TickUnits(deltaTime);
        CheckResult();
    }

    /// <summary>
    /// 영웅 사망 구독을 해제합니다.
    /// </summary>
    private void OnDestroy()
    {
        UnbindHeroes();
    }

    /// <summary>
    /// 선택했을 때 현재 스테이지의 소환 위치를 씬 뷰에 표시합니다. (웨이브마다 색이 다름)
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        CHeroGrid monsterArea = _spawner != null ? _spawner.MonsterArea : null;

        if (!_showSpawnGizmo || _stage == null || _stage.Waves == null || monsterArea == null)
        {
            return;
        }

        Vector2 cellWorld = monsterArea.CellWorldSize;
        float size = Mathf.Min(cellWorld.x, cellWorld.y) * 0.8f;

        for (int w = 0; w < _stage.Waves.Length; w++)
        {
            SSpawnInfo[] spawns = _stage.Waves[w].Spawns;

            if (spawns == null)
            {
                continue;
            }

            Gizmos.color = Color.HSVToRGB((w * 0.17f) % 1f, 0.8f, 1f);

            for (int i = 0; i < spawns.Length; i++)
            {
                Gizmos.DrawWireCube(monsterArea.CellToWorld(spawns[i].Cell), new Vector3(size, size, 0f));
            }
        }
    }

    /// <summary>
    /// 진행할 스테이지를 바꾼다. 전투 중에는 바꿀 수 없다. (스테이지 선택 연결용)
    /// </summary>
    public void SetStage(CStageData stage)
    {
        if (_state == EBattleState.Playing)
        {
            Debug.LogWarning("[Battle] 전투 중에는 스테이지를 바꿀 수 없습니다.");
            return;
        }

        _stage = stage;
    }

    /// <summary>
    /// 전투 시작 전에 첫 웨이브 몬스터를 미리 배치한다. 전투를 시작할 때까지 움직이지 않는다.
    /// </summary>
    public void PlaceMonsters()
    {
        if (_state == EBattleState.Playing || !IsReadyToBattle())
        {
            return;
        }

        // 아군 필드 + 몬스터 영역을 하나로 이은 전투 그리드를 새로 만든다 → 전투를 시작하면 영웅도 여기에 올라온다
        _field = new CBattleField(_fieldGrid, _spawner.MonsterArea);
        _spawner.PlaceFirstWave(_stage, _field);
    }

    /// <summary>
    /// 필드 영웅을 모아 미리 배치된 몬스터와 전투를 시작한다. (버튼 OnClick 연결용)
    /// </summary>
    public void StartBattle()
    {
        if (_state == EBattleState.Playing || !IsReadyToBattle())
        {
            return;
        }

        if (!_spawner.IsPlaced)
        {
            PlaceMonsters();
        }

        CollectHeroes();

        if (_heroes.Count == 0)
        {
            Debug.LogWarning("[Battle] 필드에 영웅이 없습니다.");
            return;
        }

        if (_board != null)
        {
            _board.SetBattle(true);
        }

        SetState(EBattleState.Playing);
    }

    /// <summary>
    /// 전투에 필요한 그리드 / 스포너 / 스테이지 설정이 모두 있는지
    /// </summary>
    private bool IsReadyToBattle()
    {
        if (_fieldGrid == null || _spawner == null || _spawner.MonsterArea == null)
        {
            Debug.LogWarning("[Battle] 필드 그리드 / 웨이브 스포너 / 몬스터 영역 설정이 비어 있습니다.");
            return false;
        }

        if (_stage == null || _stage.Waves == null || _stage.Waves.Length == 0)
        {
            Debug.LogWarning("[Battle] 스테이지 설정이 비어 있습니다.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 필드 그리드의 영웅만 전투 그리드에 올린다. (대기석 영웅은 싸우지 않음)
    /// </summary>
    private void CollectHeroes()
    {
        UnbindHeroes();

        for (int y = 0; y < _fieldGrid.Height; y++)
        {
            for (int x = 0; x < _fieldGrid.Width; x++)
            {
                CHero hero = _fieldGrid.GetHero(new Vector2Int(x, y));

                if (hero == null)
                {
                    continue;
                }

                // 영웅 프리팹에 CHeroCombat 이 붙어 있어야 싸운다
                if (!hero.TryGetComponent(out CHeroCombat combat))
                {
                    Debug.LogWarning($"[Battle] {hero.name} 에 CHeroCombat 이 없어 전투에서 제외합니다. (영웅 프리팹 확인)", hero);
                    continue;
                }

                combat.ResetCombat(_field, new Vector2Int(x, y));
                combat.OnDied += HandleHeroDied;
                _heroes.Add(combat);
            }
        }
    }

    /// <summary>
    /// 영웅 → 몬스터 순서로 전투를 갱신한다.
    /// </summary>
    private void TickUnits(float deltaTime)
    {
        IReadOnlyList<CMonster> monsters = _spawner.Monsters;

        // 사망 처리로 리스트가 줄어들 수 있으니 뒤에서부터 돈다
        for (int i = _heroes.Count - 1; i >= 0; i--)
        {
            if (i >= _heroes.Count)
            {
                continue;
            }

            _heroes[i].TickSkill(deltaTime, monsters, _heroes);

            // 스킬로 몬스터 / 영웅 목록이 바뀌었을 수 있다
            if (i >= _heroes.Count)
            {
                continue;
            }

            _heroes[i].TickCombat(deltaTime, monsters);
        }

        for (int i = monsters.Count - 1; i >= 0; i--)
        {
            if (i >= monsters.Count)
            {
                continue;
            }

            monsters[i].TickCombat(deltaTime, _heroes);
        }
    }

    /// <summary>
    /// 영웅 전멸이면 패배, 모든 웨이브를 처치하면 승리
    /// </summary>
    private void CheckResult()
    {
        if (_heroes.Count == 0)
        {
            EndBattle(EBattleState.Lose);
            return;
        }

        if (_spawner.IsCleared)
        {
            EndBattle(EBattleState.Win);
        }
    }

    /// <summary>
    /// 전투를 끝내고 쓰러진 영웅을 부활시킨 뒤, 모든 영웅을 원래 칸으로 돌려보내고 보드 잠금을 푼다. 남은 몬스터도 치운다.
    /// </summary>
    private void EndBattle(EBattleState result)
    {
        if (_board != null)
        {
            _board.SetBattle(false);
        }

        ReviveFallenHeroes();

        for (int i = 0; i < _heroes.Count; i++)
        {
            if (_heroes[i] == null)
            {
                continue;
            }

            _heroes[i].ReturnToPlacement();
        }

        UnbindHeroes();

        // 살아남은 몬스터를 치우고 웨이브 진행을 비운다 → 다음 전투 몬스터를 새로 배치할 수 있게
        _spawner.Clear();

        SetState(result);
    }

    /// <summary>
    /// 영웅 사망 → 싸우는 목록에서 빼고 라운드가 끝날 때까지 숨긴다. (보드의 배치 칸은 그대로 유지)
    /// </summary>
    private void HandleHeroDied(CBattleUnitBase unit)
    {
        CHeroCombat combat = (CHeroCombat)unit;

        combat.OnDied -= HandleHeroDied;
        _heroes.Remove(combat);
        _fallenHeroes.Add(combat);
        combat.SetFallen(true);

        if (_logState)
        {
            Debug.Log($"[Battle] 영웅 사망 : {combat.Hero.Data.Id} (라운드 종료 후 부활)");
        }
    }

    /// <summary>
    /// 쓰러진 영웅을 다시 보이게 하고 돌려보낼 목록에 넣는다. (체력은 다음 전투 시작 때 가득 채워짐)
    /// </summary>
    private void ReviveFallenHeroes()
    {
        for (int i = 0; i < _fallenHeroes.Count; i++)
        {
            CHeroCombat combat = _fallenHeroes[i];

            if (combat == null)
            {
                continue;
            }

            combat.SetFallen(false);
            _heroes.Add(combat);
        }

        _fallenHeroes.Clear();
    }

    /// <summary>
    /// 영웅 사망 구독을 모두 풀고 목록(싸우는 / 쓰러진 영웅)을 비운다.
    /// </summary>
    private void UnbindHeroes()
    {
        for (int i = 0; i < _heroes.Count; i++)
        {
            if (_heroes[i] == null)
            {
                continue;
            }

            _heroes[i].OnDied -= HandleHeroDied;
        }

        _heroes.Clear();
        _fallenHeroes.Clear();
    }

    /// <summary>
    /// 상태 전환 단일 진입점
    /// </summary>
    private void SetState(EBattleState next)
    {
        if (_state == next)
        {
            return;
        }

        EBattleState prev = _state;
        _state = next;

        if (_logState)
        {
            Debug.Log($"[Battle] {prev} → {_state}");
        }

        OnStateChanged?.Invoke(prev, _state);
    }
}