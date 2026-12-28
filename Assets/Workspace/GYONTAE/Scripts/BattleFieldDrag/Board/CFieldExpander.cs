using System;
using UnityEngine;

/// <summary>
/// 은화를 내고 진영(배치 가능 인원)을 확장한다. 확장할 때마다 다음 비용이 늘어난다.
/// ㄴ 인원을 실제로 늘리는 것은 CHeroBoard 가 한다.
/// </summary>
public class CFieldExpander : MonoBehaviour
{
    // 다음 확장 비용 (은화) → UI 표시용
    public int ExpandCost => Mathf.Max(0, _baseCost) + Mathf.Max(0, _costStep) * _expandCount;

    // 확장에 성공해 다음 비용이 바뀌었을 때
    public event Action OnExpanded;

    [Header("참조 (비워 두면 씬에서 찾음)")]
    [SerializeField] private CHeroBoard _board;

    [Header("확장")]
    [SerializeField] private int _expandAmount = 1;    // 한 번에 늘어나는 배치 인원
    [SerializeField] private int _baseCost = 5;        // 첫 확장 비용 (은화, 0 이면 무료)
    [SerializeField] private int _costStep = 5;        // 확장할 때마다 늘어나는 비용 (은화)

    [Header("디버그")]
    [SerializeField] private bool _logExpand = true;

    // 이번 스테이지에서 확장한 횟수
    private int _expandCount;

    /// <summary>
    /// 보드 참조가 없으면 씬에서 찾는다.
    /// </summary>
    private void Start()
    {
        if (_board == null)
        {
            _board = FindFirstObjectByType<CHeroBoard>();
        }
    }

    /// <summary>
    /// 은화가 충분하면 진영을 확장한다. 확장에 성공했을 때만 은화를 쓰고 다음 비용을 올린다.
    /// </summary>
    public bool TryExpand()
    {
        if (_board == null)
        {
            Debug.LogWarning("[CFieldExpander] CHeroBoard 를 찾지 못했습니다.", this);
            return false;
        }

        int cost = ExpandCost;

        if (cost > 0 && (!CurrencyManager.HasInstance || CurrencyManager.Instance.Silver < cost))
        {
            Log($"은화가 부족합니다. (필요 {cost})");
            return false;
        }

        if (!_board.TryExpandField(Mathf.Max(1, _expandAmount)))
        {
            Log("더 이상 확장할 수 없습니다.");
            return false;
        }

        if (cost > 0)
        {
            CurrencyManager.Instance.TrySpendSilver(cost);
        }

        _expandCount++;
        OnExpanded?.Invoke();
        Log($"최대 {_board.MaxFieldCount}명 (은화 -{cost})");
        return true;
    }

    /// <summary>
    /// 디버그 로그
    /// </summary>
    private void Log(string message)
    {
        if (_logExpand)
        {
            Debug.Log($"[CFieldExpander] 진영 확장: {message}", this);
        }
    }
}
