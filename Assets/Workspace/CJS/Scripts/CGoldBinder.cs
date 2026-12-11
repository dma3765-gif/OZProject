using TMPro;
using UnityEngine;

public class CGoldBinder : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _gold;

    #region 유니티 이벤트
    private void Awake()
    {
        if (CSaveLoad.Instance != null)
        {
            CSaveLoad.Instance.OnChangedGold += ShowGold;
            ShowGold(CSaveLoad.Instance.SaveInfo.Gold);
        }
    }

    private void OnDestroy()
    {
        if (CSaveLoad.Instance != null)
        {
            CSaveLoad.Instance.OnChangedGold -= ShowGold;
        }
    }
    #endregion

    #region private 메소드
    private void ShowGold(int value)
    {
        _gold.text = value.ToString("N0");
    }
    #endregion
}
