using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 화면의 UI를 관리
/// </summary>
public sealed class CSettingPanel : MonoBehaviour
{
    #region 인스펙터

    [Header("볼륨")]
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private TMP_Text _bgmValueText;
    [SerializeField] private TMP_Text _sfxValueText;

    [Header("옵션")]
    [SerializeField] private Toggle _damageToggle;
    [SerializeField] private Toggle _autoDeployToggle;
    [SerializeField] private Button _closeButton;

    #endregion

    #region 이벤트 함수

    private void Awake()
    {
        if (_bgmSlider != null)
        {
            _bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        }
        if (_sfxSlider != null)
        {
            _sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }
        if (_damageToggle != null)
        {
            _damageToggle.onValueChanged.AddListener(OnDamageChanged);
        }
        if (_autoDeployToggle != null)
        {
            _autoDeployToggle.onValueChanged.AddListener(OnAutoDeployChanged);
        }
        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(Close);
        }
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void OnDestroy()
    {
        if (_bgmSlider != null)
        {
            _bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
        }
        if (_sfxSlider != null)
        {
            _sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        }
        if (_damageToggle != null)
        {
            _damageToggle.onValueChanged.RemoveListener(OnDamageChanged);
        }
        if (_autoDeployToggle != null)
        {
            _autoDeployToggle.onValueChanged.RemoveListener(OnAutoDeployChanged);
        }
        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveListener(Close);
        }
    }

    #endregion

    #region 커스텀 메소드 (Private)

    private void Refresh()
    {
        float bgmVolume = 1f;
        float sfxVolume = 1f;
        bool showDamage = true;
        bool autoDeploy = false;

        if (CSettingManager.HasInstance)
        {
            CSettingManager manager = CSettingManager.Instance;
            bgmVolume = manager.BgmVolume;
            sfxVolume = manager.SfxVolume;
            showDamage = manager.ShowDamage;
            autoDeploy = manager.AutoDeploy;
        }

        if (_bgmSlider != null)
        {
            _bgmSlider.SetValueWithoutNotify(bgmVolume);
        }
        if (_sfxSlider != null)
        {
            _sfxSlider.SetValueWithoutNotify(sfxVolume);
        }
        if (_damageToggle != null)
        {
            _damageToggle.SetIsOnWithoutNotify(showDamage);
        }
        if (_autoDeployToggle != null)
        {
            _autoDeployToggle.SetIsOnWithoutNotify(autoDeploy);
        }
        UpdateVolumeText(_bgmValueText, bgmVolume);
        UpdateVolumeText(_sfxValueText, sfxVolume);
    }

    private void OnBgmChanged(float value)
    {
        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.SetBgmVolume(value);
        }
        UpdateVolumeText(_bgmValueText, value);
    }

    private void OnSfxChanged(float value)
    {
        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.SetSfxVolume(value);
        }
        UpdateVolumeText(_sfxValueText, value);
    }

    private void OnDamageChanged(bool value)
    {
        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.SetShowDamage(value);
        }
    }

    private void OnAutoDeployChanged(bool value)
    {
        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.SetAutoDeploy(value);
        }
    }

    private void Close()
    {
        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.CloseSettings();
        }
    }

    private void UpdateVolumeText(TMP_Text text, float value)
    {
        if (text != null)
        {
            text.text = $"{Mathf.RoundToInt(value * 100f)}%";
            text.ForceMeshUpdate();
        }
    }

    #endregion
}
