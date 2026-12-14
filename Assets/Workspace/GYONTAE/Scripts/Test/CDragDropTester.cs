using UnityEngine;

/// <summary>
/// 전투 테스트 씬용 키 입력 / 상태 표시 도구 (영웅 · 아이템 소환, 전투 시작, 은화 지급)
/// </summary>
public class CDragDropTester : MonoBehaviour
{
    // 영웅 크기 (레벨과 상관없이 고정)
    private const float HeroScale = 0.6f;

    // 라벨 글자 크기
    private const float LabelCharacterSize = 0.08f;

    // 라벨 글꼴 크기 (characterSize 로 실제 크기를 줄인다)
    private const int LabelFontSize = 48;

    // 라벨 정렬 순서 (드래그 중인 영웅보다도 위)
    private const int LabelSortingOrder = 2000;

    // 라벨 위치 (스프라이트를 가리지 않게 발밑)
    private const float LabelOffsetY = -0.45f;

    // 상태 창 크기 (화면 왼쪽 아래 = 인벤토리 영역 왼쪽 빈 곳)
    private const float StatusWidth = 320f;
    private const float StatusHeight = 210f;

    // 도움말 창 크기 (펼쳤을 때만, 화면 왼쪽 위)
    private const float HelpWidth = 620f;
    private const float HelpHeight = 140f;

    [Header("참조")]
    [SerializeField] private CHeroBoard _board;
    [SerializeField] private CItemBoard _itemBoard;
    [SerializeField] private CBattleManager _battle;
    [SerializeField] private CHeroSummoner _summoner;     // 랜덤 소환은 소환기가 담당 (키는 소환기에서 설정)
    [SerializeField] private CStageRoundRunner _runner;   // CStageSO 라운드 진행 (없으면 라운드 표시 생략)

    [Header("소환 (1성 데이터 목록)")]
    [SerializeField] private CDataSO_Object_Player[] _spawnPool;

    [Header("아이템 소환 (1레벨 데이터 목록)")]
    [SerializeField] private CDataSO_Object_Item[] _itemPool;

    [Header("키 설정")]
    [SerializeField] private KeyCode _startBattleKey = KeyCode.Return;
    [SerializeField] private KeyCode _expandKey = KeyCode.E;
    [SerializeField] private KeyCode _helpKey = KeyCode.F1;
    [SerializeField] private KeyCode _itemSpawnKey = KeyCode.I;
    // 아이템 지정 소환 키 (아이템 목록 순서: 검 / 활 / 지팡이 / 갑옷)
    [SerializeField] private KeyCode[] _itemKeys = { KeyCode.Z, KeyCode.X, KeyCode.C, KeyCode.V };

    [Header("재화 (테스트)")]
    // 시작 은화 → 이 씬만 단독 실행했을 때만 지급 (소환 비용 테스트용)
    [SerializeField] private int _startSilver = 10;
    [SerializeField] private KeyCode _addSilverKey = KeyCode.S;
    [SerializeField] private int _addSilverAmount = 5;

    [Header("디버그")]
    [SerializeField] private bool _showGui = true;

    private EDropResult _lastResult = EDropResult.None;
    private string _lastMessage = "";
    private Font _labelFont;
    private bool _isHelpOpen;

    // 이 테스터가 재화 매니저를 직접 만들었는지 → 그때만 시작 은화를 지급 (타이틀에서 넘어온 은화는 유지)
    private bool _ownsTestCurrency;

    /// <summary>
    /// 참조가 비어 있으면 씬에서 찾고, 재화 매니저가 없으면 테스트용으로 만든다.
    /// </summary>
    private void Awake()
    {
        if (_board == null)
        {
            _board = FindFirstObjectByType<CHeroBoard>();
        }

        if (_itemBoard == null)
        {
            _itemBoard = FindFirstObjectByType<CItemBoard>();
        }

        if (_battle == null)
        {
            _battle = FindFirstObjectByType<CBattleManager>();
        }

        if (_summoner == null)
        {
            _summoner = FindFirstObjectByType<CHeroSummoner>();
        }

        if (_runner == null)
        {
            _runner = FindFirstObjectByType<CStageRoundRunner>();
        }

        _labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 타이틀을 거치지 않고 이 씬만 실행하면 재화 매니저가 없으므로 테스트용으로 만든다
        if (!CurrencyManager.HasInstance)
        {
            new GameObject("CurrencyManager (Test)").AddComponent<CurrencyManager>();
            _ownsTestCurrency = true;
        }
    }

    /// <summary>
    /// 보드 / 소환기 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        if (_board == null)
        {
            Debug.LogWarning("[CDragDropTester] CHeroBoard 를 찾지 못했습니다.", this);
            return;
        }

        _board.OnHeroPlaced += HandleHeroPlaced;
        _board.OnHeroMerged += HandleHeroMerged;
        _board.OnDragEnded += HandleDragEnded;

        if (_summoner != null)
        {
            _summoner.OnSummonFailed += HandleSummonFailed;
        }
    }

    /// <summary>
    /// 테스트용 재화 매니저를 만들었으면 시작 은화를 지급한다.
    /// </summary>
    private void Start()
    {
        if (_ownsTestCurrency && CurrencyManager.HasInstance)
        {
            CurrencyManager.Instance.InitializeSilver(_startSilver);
        }
    }

    /// <summary>
    /// 테스트 키 입력을 처리한다.
    /// </summary>
    private void Update()
    {
        if (_board == null)
        {
            return;
        }

        if (Input.GetKeyDown(_addSilverKey) && CurrencyManager.HasInstance)
        {
            CurrencyManager.Instance.AddSilver(_addSilverAmount);
            _lastMessage = $"은화 +{_addSilverAmount}";
        }

        if (Input.GetKeyDown(_helpKey))
        {
            _isHelpOpen = !_isHelpOpen;
        }

        // 숫자 키 1 ~ 9 → 소환 목록의 해당 영웅을 소환 (합성 테스트용)
        for (int i = 0; i < _spawnPool.Length && i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                Spawn(_spawnPool[i]);
            }
        }

        if (Input.GetKeyDown(_startBattleKey) && _battle != null)
        {
            _battle.StartBattle();
        }

        // 진영 확장 → 배치 가능 인원 +1
        if (Input.GetKeyDown(_expandKey))
        {
            _lastMessage = _board.TryExpandField(1) ? $"진영 확장: 최대 {_board.MaxFieldCount}명" : "더 이상 확장할 수 없습니다.";
        }

        if (Input.GetKeyDown(_itemSpawnKey))
        {
            SpawnRandomItem();
        }

        // 아이템 지정 소환 (Shift: 2레벨, Ctrl: 3레벨 → 합성 없이 은 / 금 확인용)
        for (int i = 0; i < _itemKeys.Length && i < _itemPool.Length; i++)
        {
            if (Input.GetKeyDown(_itemKeys[i]))
            {
                SpawnItem(_itemPool[i], GetItemSpawnLevel());
            }
        }
    }

    /// <summary>
    /// 보드 / 소환기 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_board == null)
        {
            return;
        }

        _board.OnHeroPlaced -= HandleHeroPlaced;
        _board.OnHeroMerged -= HandleHeroMerged;
        _board.OnDragEnded -= HandleDragEnded;

        if (_summoner != null)
        {
            _summoner.OnSummonFailed -= HandleSummonFailed;
        }
    }

    /// <summary>
    /// 상태 창(왼쪽 아래)과 도움말(왼쪽 위)을 그린다.
    /// </summary>
    private void OnGUI()
    {
        if (!_showGui || _board == null)
        {
            return;
        }

        // 도움말은 배틀 영역을 가리므로 펼쳤을 때만 표시
        if (_isHelpOpen)
        {
            DrawHelpGui();
        }

        // 상태 창은 인벤토리 영역 왼쪽 빈 곳 (화면 왼쪽 아래)
        GUILayout.BeginArea(new Rect(10f, Screen.height - StatusHeight - 10f, StatusWidth, StatusHeight), GUI.skin.box);

        GUILayout.Label($"필드 {_board.FieldCount} / {_board.MaxFieldCount}   전투 중: {(_board.IsBattle ? "예" : "아니오")}   드롭: {_lastResult}");
        GUILayout.Label($"메시지: {_lastMessage}");
        GUILayout.Label($"은화: {GetSilverText()}   소환 비용: {(_summoner != null ? _summoner.SummonCost : 0)}");

        DrawBattleGui();

        GUILayout.Label($"[{_helpKey}] 조작 도움말 {(_isHelpOpen ? "닫기" : "열기")}");

        GUILayout.EndArea();
    }

    /// <summary>
    /// 현재 은화 표시 문자열 (재화 매니저가 없으면 안내 문구)
    /// </summary>
    private string GetSilverText()
    {
        return CurrencyManager.HasInstance ? CurrencyManager.Instance.Silver.ToString() : "매니저 없음";
    }

    /// <summary>
    /// 키 / 드래그 조작 도움말 (화면 왼쪽 위)
    /// </summary>
    private void DrawHelpGui()
    {
        GUILayout.BeginArea(new Rect(10f, 10f, HelpWidth, HelpHeight), GUI.skin.box);

        string summonKey = _summoner != null ? _summoner.SummonKey.ToString() : "소환기 없음";
        GUILayout.Label($"[{summonKey}] 랜덤 소환 (은화 소모)   [1~{Mathf.Min(_spawnPool.Length, 9)}] 지정 소환 (무료)   [{_addSilverKey}] 은화 +{_addSilverAmount}");
        GUILayout.Label($"[{_startBattleKey}] 전투 시작   [{_expandKey}] 진영 확장 (+1)");
        GUILayout.Label("영웅을 드래그 → 빈 칸: 이동 / 다른 영웅: 교체 / 같은 영웅: 합성");
        GUILayout.Label($"[{_itemSpawnKey}] 아이템 랜덤 소환   [{GetItemKeyText()}] 아이템 지정 소환 (+Shift 2레벨, +Ctrl 3레벨)");
        GUILayout.Label("아이템을 드래그 → 영웅: 장착 / 같은 아이템: 합성 / 슬롯 아이콘을 끌어서 해제");

        GUILayout.EndArea();
    }

    /// <summary>
    /// 전투 상태 표시 + 시작 버튼 (키 입력이 안 먹을 때 확인용)
    /// </summary>
    private void DrawBattleGui()
    {
        if (_battle == null)
        {
            GUILayout.Label("CBattleManager 없음");
            return;
        }

        string stageId = _battle.Stage != null ? _battle.Stage.StageId : "(없음)";
        GUILayout.Label($"전투: {_battle.State} / 스테이지 {stageId} / 웨이브 {_battle.WaveIndex + 1} / 몬스터 {_battle.AliveMonsterCount}");

        if (_runner != null && _runner.Stage != null)
        {
            string cleared = _runner.IsStageCleared ? " (클리어)" : "";
            GUILayout.Label($"라운드 {_runner.RoundIndex + 1} / {_runner.RoundCount}{cleared}   목숨 {_runner.Lives} / {_runner.MaxLives}");
        }

        if (GUILayout.Button($"전투 시작 [{_startBattleKey}]"))
        {
            _battle.StartBattle();
        }
    }

    /// <summary>
    /// 아이템 목록에서 랜덤으로 1레벨 아이템을 대기석에 놓는다.
    /// </summary>
    private void SpawnRandomItem()
    {
        if (_itemPool == null || _itemPool.Length == 0)
        {
            _lastMessage = "아이템 소환 목록이 비어 있습니다.";
            return;
        }

        SpawnItem(_itemPool[Random.Range(0, _itemPool.Length)], 1);
    }

    /// <summary>
    /// 지정한 아이템을 해당 레벨로 대기석에 놓는다.
    /// </summary>
    private void SpawnItem(CDataSO_Object_Item data, int level)
    {
        if (data == null)
        {
            return;
        }

        if (_itemBoard == null)
        {
            _lastMessage = "CItemBoard 가 없습니다. (보드 오브젝트에 추가 필요)";
            return;
        }

        _lastMessage = _itemBoard.TryPlaceItemToBench(data, level) ? $"아이템 소환: {data.Id} Lv{level}" : "대기석이 가득 찼습니다.";
    }

    /// <summary>
    /// 누르고 있는 보조 키로 소환 레벨을 정한다. (Ctrl: 3, Shift: 2, 없음: 1)
    /// </summary>
    private int GetItemSpawnLevel()
    {
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
        {
            return 3;
        }

        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
        {
            return 2;
        }

        return 1;
    }

    /// <summary>
    /// 아이템 지정 소환 키 목록 문자열 (예: Z/X/C/V)
    /// </summary>
    private string GetItemKeyText()
    {
        int count = Mathf.Min(_itemKeys.Length, _itemPool != null ? _itemPool.Length : 0);
        string text = "";

        for (int i = 0; i < count; i++)
        {
            text += i == 0 ? _itemKeys[i].ToString() : $"/{_itemKeys[i]}";
        }

        return text;
    }

    /// <summary>
    /// 지정한 영웅을 대기석에 놓는다. (합성 테스트용, 소환 비용 없음)
    /// </summary>
    private void Spawn(CDataSO_Object_Player data)
    {
        if (data == null)
        {
            return;
        }

        if (!_board.TryPlaceToBench(data))
        {
            _lastMessage = "대기석이 가득 찼습니다.";
        }
    }

    /// <summary>
    /// 영웅이 놓이면 크기 / 라벨을 맞추고 메시지를 남긴다.
    /// </summary>
    private void HandleHeroPlaced(CHero hero)
    {
        ApplyVisual(hero);
        _lastMessage = $"소환: {hero.Data.Id} {hero.Level}성";
    }

    /// <summary>
    /// 합성되면 크기 / 라벨을 맞추고 메시지를 남긴다.
    /// </summary>
    private void HandleHeroMerged(CHero hero)
    {
        ApplyVisual(hero);
        _lastMessage = $"합성: {hero.Data.Id} {hero.Level}성";
    }

    /// <summary>
    /// 마지막 드롭 결과를 기록한다.
    /// </summary>
    private void HandleDragEnded(CHero hero, EDropResult result)
    {
        _lastResult = result;
    }

    /// <summary>
    /// 소환 실패 사유를 상태 창에 표시한다.
    /// </summary>
    private void HandleSummonFailed(string reason)
    {
        _lastMessage = reason;
    }

    /// <summary>
    /// 영웅 크기를 고정값으로 맞추고 이름 라벨을 붙인다.
    /// </summary>
    private void ApplyVisual(CHero hero)
    {
        if (hero == null || hero.Data == null)
        {
            return;
        }

        // 합성해도 크기는 그대로 → 레벨은 별로만 표시
        hero.transform.localScale = Vector3.one * HeroScale;

        CreateLabel(hero);
    }

    /// <summary>
    /// 영웅 발밑에 이름 라벨을 만든다. 이미 있으면 글자만 바꾼다.
    /// </summary>
    private void CreateLabel(CHero hero)
    {
        if (_labelFont == null)
        {
            return;
        }

        // 풀에서 재사용된 영웅은 라벨이 이미 있다 → 글자만 바꾼다
        Transform existing = hero.transform.Find("Label");

        if (existing != null && existing.TryGetComponent(out TextMesh existingLabel))
        {
            existingLabel.text = hero.Data.Id;
            return;
        }

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(hero.transform, false);
        // 2D → 회전 없이 영웅 발밑에 표시
        labelObject.transform.localPosition = new Vector3(0f, LabelOffsetY, 0f);

        TextMesh label = labelObject.AddComponent<TextMesh>();
        label.font = _labelFont;
        label.fontSize = LabelFontSize;
        label.characterSize = LabelCharacterSize;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
        // 레벨은 머리 위 별로 표시 → 라벨은 이름만
        label.text = hero.Data.Id;

        MeshRenderer labelRenderer = labelObject.GetComponent<MeshRenderer>();
        labelRenderer.sharedMaterial = _labelFont.material;
        labelRenderer.sortingOrder = LabelSortingOrder;
    }
}