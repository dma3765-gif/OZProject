using TMPro;
using UnityEngine;

/// <summary>
/// 수량 뱃지 숫자 표시
/// </summary>
public sealed class CUIStackCountBadge : MonoBehaviour
{
    #region 인스펙터

    [SerializeField] private TMP_Text _countText;
    [SerializeField] private bool _hideWhenZero = true;

    #endregion

    #region 속성

    public int Count { get; private set; }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 뱃지 수량 표시
    /// </summary>
    public void SetCount(int count)
    {
        Count = Mathf.Max(0, count);
        if (_countText != null)
        {
            _countText.text = Count.ToString();
        }

        gameObject.SetActive(!_hideWhenZero || Count > 0);
    }

    /// <summary>
    /// 숫자 표시 참조 연결
    /// </summary>
    public void SetCountText(TMP_Text countText)
    {
        _countText = countText;
        SetCount(Count);
    }

    #endregion
}
