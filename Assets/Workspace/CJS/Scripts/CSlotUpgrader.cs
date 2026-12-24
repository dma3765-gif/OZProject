using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public struct SSlotPoint
{
    public int HpPoint;
    public int AttPoint;
    public int MagicPoint;
    public int AttSpeedPoint;
}

public class CSlotUpgrader : MonoBehaviour
{
    #region 상수
    private const int Cost = 100;
    private const float HpAmount = 10f;
    private const float AttAmount = 1f;
    private const float MagicAmount = 2f;
    private const float AttSpeedAmount = 0.2f;
    private const string BuySoundId = "UIBuyButton";
    #endregion


    #region 인스펙터
    [SerializeField] private TextMeshProUGUI _textIndex;
    [SerializeField] private TextMeshProUGUI _textHp;
    [SerializeField] private TextMeshProUGUI _textAtt;
    [SerializeField] private TextMeshProUGUI _textMagic;
    [SerializeField] private TextMeshProUGUI _textAttSpeed;
    [SerializeField] private TextMeshProUGUI _textHpUp;
    [SerializeField] private TextMeshProUGUI _textAttUp;
    [SerializeField] private TextMeshProUGUI _textMagicUp;
    [SerializeField] private TextMeshProUGUI _textAttSpeedUp;
    #endregion

    #region 내부 변수
    private SSlotPoint[] _slots = new SSlotPoint[4];
    private int _index = 0;
    private CSaveLoad _save;
    #endregion

    public bool IsReady = false;

    #region 유니티 이벤트
    private void Awake()
    {
        if (CSaveLoad.Instance != null)
        {
            _save = CSaveLoad.Instance;
            if (_save.SaveInfo.SlotPoint == null)
            {
                _slots = new SSlotPoint[4];
                _save.SetSlotPoint(_slots);
                _save.Save();
            }
            else
            {
                _slots = _save.SaveInfo.SlotPoint;
            }
            RefreshUI(_slots[_index]);
            IsReady = true;
        }
    }
    #endregion

    #region public 메소드

    public SStatData[] GetSlotUpgrade()
    {
        SStatData[] stats = new SStatData[_slots.Length];

        for (int i = 0; i < _slots.Length; i++)
        {
            stats[i] = PointToStat(_slots[i]);
        }
        return stats;
    }

    public void SetIndex(int index)
    {
        _index = index;
        // UI 업데이트 추가
        RefreshUI(_slots[_index]);
    }

    public void HpUpgradeButton()
    {
        int point = _slots[_index].HpPoint;
        if (TryUseGold(UpgradeCost(point)))
        {
            _slots[_index].HpPoint++;
            RefreshUI(_slots[_index]);
            _save.SetSlotPoint(_slots);
            SoundPlay(BuySoundId);
        }
    }

    public void AttUpgradeButton()
    {
        int point = _slots[_index].AttPoint;
        if (TryUseGold(UpgradeCost(point)))
        {
            _slots[_index].AttPoint++;
            RefreshUI(_slots[_index]);
            _save.SetSlotPoint(_slots);
            SoundPlay(BuySoundId);
        }
    }

    public void MagicUpgradeButton()
    {
        int point = _slots[_index].MagicPoint;
        if (TryUseGold(UpgradeCost(point)))
        {
            _slots[_index].MagicPoint++;
            RefreshUI(_slots[_index]);
            _save.SetSlotPoint(_slots);
            SoundPlay(BuySoundId);
        }
    }

    public void AttSpeedUpgradeButton()
    {
        int point = _slots[_index].AttSpeedPoint;
        if (TryUseGold(UpgradeCost(point)))
        {
            _slots[_index].AttSpeedPoint++;
            RefreshUI(_slots[_index]);
            _save.SetSlotPoint(_slots);
            SoundPlay(BuySoundId);
        }
    }
    #endregion

    #region private 메소드
    private void RefreshUI(SSlotPoint slot)
    {
        _textIndex.SetText($"{_index + 1}번째 슬롯 강화");
        // 현재 수치 표시
        _textHp.SetText($"{slot.HpPoint * HpAmount} + {HpAmount}");
        _textAtt.SetText($"{slot.AttPoint * AttAmount} + {AttAmount}");
        _textMagic.SetText($"{slot.MagicPoint * MagicAmount} + {MagicAmount}");
        _textAttSpeed.SetText($"{slot.AttSpeedPoint * AttSpeedAmount * 100}% + {AttSpeedAmount * 100}%");

        // 업그레이드 비용 표시
        _textHpUp.SetText($"{UpgradeCost(slot.HpPoint)} Gold");
        _textAttUp.SetText($"{UpgradeCost(slot.AttPoint)} Gold");
        _textMagicUp.SetText($"{UpgradeCost(slot.MagicPoint)} Gold");
        _textAttSpeedUp.SetText($"{UpgradeCost(slot.AttSpeedPoint)} Gold");
    }

    private int UpgradeCost(int point)
    {
        int cost = Cost;
        for (int i = 0; i < point; i++)
        {
            cost *= 2;
        }
        return cost;
    }

    private bool TryUseGold(int cost)
    {
        if (CSaveLoad.Instance == null)
        {
            return false;
        }

        int gold = CSaveLoad.Instance.SaveInfo.Gold;

        if (gold < cost)
        {
            return false;
        }

        gold -= cost;

        CSaveLoad.Instance.SetGold(gold);

        return true;
    }

    private SStatData PointToStat(SSlotPoint point)
    {
        SStatData stat = new SStatData();

        stat.Attack = point.AttPoint * AttAmount;
        stat.Hp = point.HpPoint * HpAmount;
        stat.Magic = point.MagicPoint * MagicAmount;
        stat.AttackSpeed = point.AttSpeedPoint * AttSpeedAmount;

        return stat;
    }

    private void SoundPlay(string id)
    {
        if (AudioManager.Instance == null || string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        AudioManager.Instance.Play(id);
    }
    #endregion
}
