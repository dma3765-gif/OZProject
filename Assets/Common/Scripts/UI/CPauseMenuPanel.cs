using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 일시정지 메뉴의 버튼을 관리
/// </summary>
public sealed class CPauseMenuPanel : MonoBehaviour
{
    #region 인스펙터

    [Header("메뉴 버튼")]
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _titleButton;

    #endregion

    #region 이벤트 함수

    private void Awake()
    {
        if (_continueButton != null)
        {
            _continueButton.onClick.AddListener(OnContinueClicked);
        }
        if (_settingsButton != null)
        {
            _settingsButton.onClick.AddListener(OnSettingsClicked);
        }
        if (_titleButton != null)
        {
            _titleButton.onClick.AddListener(OnTitleClicked);
        }
    }

    private void OnDestroy()
    {
        if (_continueButton != null)
        {
            _continueButton.onClick.RemoveListener(OnContinueClicked);
        }
        if (_settingsButton != null)
        {
            _settingsButton.onClick.RemoveListener(OnSettingsClicked);
        }
        if (_titleButton != null)
        {
            _titleButton.onClick.RemoveListener(OnTitleClicked);
        }
    }

    #endregion

    #region 커스텀 메소드 (Private)

    private void OnContinueClicked()
    {
        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.ResumeGame();
        }
    }

    private void OnSettingsClicked()
    {
        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.OpenSettings();
        }
    }

    private void OnTitleClicked()
    {
        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.ReturnToTitle();
        }
    }

    #endregion
}
