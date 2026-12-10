using System;

/// <summary>
/// 골드와 은화를 관리하는 매니저
/// </summary>
public class CurrencyManager : PersistentSingleton<CurrencyManager>
{
    #region 속성

    public int Gold => _gold;
    public int Silver => _silver;

    #endregion

    #region 이벤트

    public event Action<int> OnGoldChanged;
    public event Action<int> OnSilverChanged;

    #endregion

    #region 내부 변수

    private int _gold;
    private int _silver;

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 골드를 증가
    /// </summary>
    public bool AddGold(int amount)
    {
        if (amount <= 0 || amount > int.MaxValue - _gold)
        {
            return false;
        }

        _gold += amount;
        OnGoldChanged?.Invoke(_gold);
        return true;
    }

    /// <summary>
    /// 골드를 차감
    /// </summary>
    public bool TrySpendGold(int amount)
    {
        if (amount <= 0 || _gold < amount)
        {
            return false;
        }

        _gold -= amount;
        OnGoldChanged?.Invoke(_gold);
        return true;
    }

    /// <summary>
    /// 스테이지 시작 은화를 설정
    /// </summary>
    public void InitializeSilver(int amount)
    {
        _silver = Math.Max(0, amount);
        OnSilverChanged?.Invoke(_silver);
    }

    /// <summary>
    /// 은화를 증가
    /// </summary>
    public bool AddSilver(int amount)
    {
        if (amount <= 0 || amount > int.MaxValue - _silver)
        {
            return false;
        }

        _silver += amount;
        OnSilverChanged?.Invoke(_silver);
        return true;
    }

    /// <summary>
    /// 은화를 차감
    /// </summary>
    public bool TrySpendSilver(int amount)
    {
        if (amount <= 0 || _silver < amount)
        {
            return false;
        }

        _silver -= amount;
        OnSilverChanged?.Invoke(_silver);
        return true;
    }

    #endregion
}