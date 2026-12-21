using System;
using UnityEngine;

/// <summary>
/// 파티 영웅 중 하나를 랜덤으로 뽑아 대기석에 소환한다.
/// </summary>
public class CHeroSummoner : MonoBehaviour
{
    // 소환 키 (테스트 도움말 표시용)
    public KeyCode SummonKey => _summonKey;

    // 1회 소환 비용 (은화) → UI 표시용
    public int SummonCost => _summonCost;

    // 소환 실패 (사유 메시지) → UI 안내용
    public event Action<string> OnSummonFailed;

    [Header("참조")]
    [SerializeField] private CPartyData _party;
    [SerializeField] private CHeroBoard _board;

    [Header("비용")]
    // 소환 1회에 쓰는 은화 (0 이하면 무료)
    [SerializeField] private int _summonCost = 1;

    [Header("효과음 (AudioManager SFX id, 비우면 재생 안 함)")]
    [SerializeField] private string _summonSfxId = "BattleSummonHero";

    [Header("테스트")]
    // 전투 씬만 단독 실행해서 파티가 비어 있을 때 대신 쓸 목록
    [SerializeField] private CDataSO_Object_Player[] _fallbackPool;
    [SerializeField] private KeyCode _summonKey = KeyCode.Space;

    [Header("디버그")]
    [SerializeField] private bool _logSummon = true;

    /// <summary>
    /// 보드 참조가 없으면 씬에서 찾고, 파티가 비어 있으면 세이브의 선택 영웅으로 채운다.
    /// </summary>
    private void Start()
    {
        if (_board == null)
        {
            _board = FindFirstObjectByType<CHeroBoard>();
        }

        LoadPartyFromSave();
    }

    /// <summary>
    /// 테스트 키 입력으로 소환한다.
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(_summonKey))
        {
            Summon();
        }
    }

    /// <summary>
    /// 버튼 OnClick 연결용 (UnityEvent 는 void 메서드만 연결 가능)
    /// </summary>
    public void Summon()
    {
        TrySummon();
    }

    /// <summary>
    /// 소환 비용 설정
    /// </summary>
    public void SetSummonCost(int cost)
    {
        _summonCost = Mathf.Max(0, cost);
    }

    /// <summary>
    /// 은화가 충분하면 파티에서 랜덤으로 1명 뽑아 대기석에 놓고 비용을 차감한다.
    /// </summary>
    public bool TrySummon()
    {
        if (_board == null)
        {
            Debug.LogWarning("[CHeroSummoner] CHeroBoard 를 찾지 못했습니다.", this);
            return false;
        }

        CDataSO_Object_Player data = PickHero();

        if (data == null)
        {
            OnSummonFailed?.Invoke("파티가 비어 있습니다.");
            return false;
        }

        if (!HasEnoughSilver())
        {
            return false;
        }

        // 배치에 성공했을 때만 차감 → 대기석이 가득 차서 실패하면 은화가 줄지 않는다
        if (!_board.TryPlaceToBench(data))
        {
            OnSummonFailed?.Invoke("대기석이 가득 찼습니다.");
            return false;
        }

        if (_summonCost > 0)
        {
            CurrencyManager.Instance.TrySpendSilver(_summonCost);
        }

        CSfxPlayer.Play(_summonSfxId);

        if (_logSummon)
        {
            Debug.Log($"[CHeroSummoner] 소환: {data.Id} (은화 -{Mathf.Max(0, _summonCost)})");
        }

        return true;
    }

    /// <summary>
    /// 소환 비용만큼 은화가 있는지 확인하고, 부족하면 실패 사유를 알린다.
    /// </summary>
    private bool HasEnoughSilver()
    {
        if (_summonCost <= 0)
        {
            return true;
        }

        if (!CurrencyManager.HasInstance)
        {
            Debug.LogWarning("[CHeroSummoner] CurrencyManager 가 씬에 없습니다.", this);
            OnSummonFailed?.Invoke("재화 매니저가 없습니다.");
            return false;
        }

        if (CurrencyManager.Instance.Silver < _summonCost)
        {
            OnSummonFailed?.Invoke($"은화가 부족합니다. (필요 {_summonCost} / 보유 {CurrencyManager.Instance.Silver})");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 관리 화면을 거치지 않고 전투에 들어온 경우 → 세이브 파일의 선택 영웅을 공용 데이터베이스에서 찾아 파티에 넣는다.
    /// </summary>
    private void LoadPartyFromSave()
    {
        if (!CAllDataBase.HasInstance)
        {
            return;
        }

        if (CPartySave.TryLoad(_party, CAllDataBase.Instance.Players) && _logSummon)
        {
            Debug.Log($"[CHeroSummoner] 세이브 파일에서 파티 {_party.HeroCount}명을 불러왔습니다.");
        }
    }

    /// <summary>
    /// 파티에서 뽑고, 파티가 비었으면 테스트 목록에서 뽑는다.
    /// </summary>
    private CDataSO_Object_Player PickHero()
    {
        CDataSO_Object_Player data = _party != null ? _party.GetRandomHero() : null;

        if (data != null)
        {
            return data;
        }

        if (_fallbackPool == null || _fallbackPool.Length == 0)
        {
            return null;
        }

        return _fallbackPool[UnityEngine.Random.Range(0, _fallbackPool.Length)];
    }
}