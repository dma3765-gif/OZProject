using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 게임 전체 설정과 일시정지 메뉴를 관리
/// </summary>
public sealed class CSettingManager : PersistentSingleton<CSettingManager>
{
    #region 인스펙터

    [Header("UI 참조")]
    [SerializeField] private Canvas _canvas;
    [SerializeField] private CSettingPanel _settingPanel;
    [SerializeField] private CPauseMenuPanel _pausePanel;

    #endregion

    #region 속성

    public float BgmVolume => _bgmVolume;
    public float SfxVolume => _sfxVolume;
    public bool ShowDamage => _showDamage;
    public bool AutoDeploy => _autoDeploy;

    #endregion

    #region 내부 변수

    private const string BgmKey = "Setting_BgmVolume";
    private const string SfxKey = "Setting_SfxVolume";
    private const string DamageKey = "Setting_ShowDamage";
    private const string AutoDeployKey = "Setting_AutoDeploy";

    private float _bgmVolume = 1f;
    private float _sfxVolume = 1f;
    private bool _showDamage = true;
    private bool _autoDeploy;
    private bool _settingFromPause;

    #endregion

    #region 이벤트 함수

    protected override void OnSingletonAwake()
    {
        _bgmVolume = PlayerPrefs.GetFloat(BgmKey, AudioManager.HasInstance ? AudioManager.Instance.BgmVolume : 1f);
        _sfxVolume = PlayerPrefs.GetFloat(SfxKey, AudioManager.HasInstance ? AudioManager.Instance.SfxVolume : 1f);
        _showDamage = PlayerPrefs.GetInt(DamageKey, 1) == 1;
        _autoDeploy = PlayerPrefs.GetInt(AutoDeployKey, 0) == 1;

        if (_canvas == null)
        {
            Debug.LogError("설정 Canvas가 연결되지 않음", this);
            return;
        }

        if (_settingPanel != null)
        {
            _settingPanel.gameObject.SetActive(false);
        }

        if (_pausePanel != null)
        {
            _pausePanel.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        ApplyAudioSettings();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleMenu();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        HandleGoldShortcuts();
#endif
    }

    private void OnApplicationQuit()
    {
        SaveSettings();
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 일시정지 메뉴를 열거나 닫음
    /// </summary>
    public void ToggleMenu()
    {
        if (_settingPanel != null && _settingPanel.gameObject.activeSelf)
        {
            CloseSettings();
            return;
        }

        if (_pausePanel != null && _pausePanel.gameObject.activeSelf)
        {
            ResumeGame();
            return;
        }

        OpenPauseMenu();
    }

    /// <summary>
    /// 일시정지 메뉴를 표시하고 게임을 멈춤
    /// </summary>
    public void OpenPauseMenu()
    {
        if (_settingPanel != null)
        {
            _settingPanel.gameObject.SetActive(false);
        }
        if (_pausePanel == null)
        {
            return;
        }

        _settingFromPause = false;
        _pausePanel.gameObject.SetActive(true);
        if (SceneManager.GetActiveScene().name != "TitleScene")
        {
            Time.timeScale = 0f;
        }
    }

    /// <summary>
    /// 일시정지 메뉴를 닫고 게임을 계속함
    /// </summary>
    public void ResumeGame()
    {
        if (_settingPanel != null)
        {
            _settingPanel.gameObject.SetActive(false);
        }
        if (_pausePanel != null)
        {
            _pausePanel.gameObject.SetActive(false);
        }
        _settingFromPause = false;
        Time.timeScale = 1f;
        SaveSettings();
    }

    /// <summary>
    /// 설정 화면을 표시
    /// </summary>
    public void OpenSettings()
    {
        if (_settingPanel == null)
        {
            return;
        }

        _settingFromPause = _pausePanel != null && _pausePanel.gameObject.activeSelf;
        if (_pausePanel != null)
        {
            _pausePanel.gameObject.SetActive(false);
        }
        _settingPanel.gameObject.SetActive(true);
    }

    /// <summary>
    /// 설정 화면을 닫음
    /// </summary>
    public void CloseSettings()
    {
        if (_settingPanel != null)
        {
            _settingPanel.gameObject.SetActive(false);
        }
        SaveSettings();

        if (_settingFromPause && _pausePanel != null)
        {
            _pausePanel.gameObject.SetActive(true);
        }

        _settingFromPause = false;
    }

    /// <summary>
    /// 배경음 볼륨을 변경
    /// </summary>
    public void SetBgmVolume(float volume)
    {
        _bgmVolume = Mathf.Clamp01(volume);
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.SetBgmVolume(_bgmVolume);
        }
        PlayerPrefs.SetFloat(BgmKey, _bgmVolume);
    }

    /// <summary>
    /// 효과음 볼륨을 변경
    /// </summary>
    public void SetSfxVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp01(volume);
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.SetSfxVolume(_sfxVolume);
        }
        PlayerPrefs.SetFloat(SfxKey, _sfxVolume);
    }

    /// <summary>
    /// 피해량 표시 설정을 변경
    /// </summary>
    public void SetShowDamage(bool show)
    {
        _showDamage = show;
        PlayerPrefs.SetInt(DamageKey, _showDamage ? 1 : 0);
    }

    /// <summary>
    /// 자동출전 설정을 변경
    /// </summary>
    public void SetAutoDeploy(bool autoDeploy)
    {
        _autoDeploy = autoDeploy;
        PlayerPrefs.SetInt(AutoDeployKey, _autoDeploy ? 1 : 0);
    }

    /// <summary>
    /// 타이틀 씬으로 이동
    /// </summary>
    public void ReturnToTitle()
    {
        Time.timeScale = 1f;
        if (_settingPanel != null)
        {
            _settingPanel.gameObject.SetActive(false);
        }
        if (_pausePanel != null)
        {
            _pausePanel.gameObject.SetActive(false);
        }
        SaveSettings();

        if (SceneTransitionManager.HasInstance)
        {
            SceneTransitionManager.Instance.LoadTitleScene();
        }
        else if (Application.CanStreamedLevelBeLoaded("TitleScene"))
        {
            SceneManager.LoadScene("TitleScene");
        }
    }

    #endregion

    #region 커스텀 메소드 (Private)

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static void HandleGoldShortcuts()
    {
        const int GoldStep = 1000;
        int delta = (Input.GetKeyDown(KeyCode.G) ? GoldStep : 0)
                  - (Input.GetKeyDown(KeyCode.H) ? GoldStep : 0);

        if (delta == 0 || !CSaveLoad.HasInstance)
        {
            return;
        }

        CSaveLoad save = CSaveLoad.Instance;
        int currentGold = save.SaveInfo.Gold;
        int nextGold = (int)System.Math.Max(0L, System.Math.Min(int.MaxValue, (long)currentGold + delta));

        if (nextGold != currentGold)
        {
            save.SetGold(nextGold);
            save.Save();
        }
    }
#endif

    private void ApplyAudioSettings()
    {
        if (!AudioManager.HasInstance)
        {
            return;
        }
        AudioManager.Instance.SetBgmVolume(_bgmVolume);
        AudioManager.Instance.SetSfxVolume(_sfxVolume);
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetFloat(BgmKey, _bgmVolume);
        PlayerPrefs.SetFloat(SfxKey, _sfxVolume);
        PlayerPrefs.SetInt(DamageKey, _showDamage ? 1 : 0);
        PlayerPrefs.SetInt(AutoDeployKey, _autoDeploy ? 1 : 0);
        PlayerPrefs.Save();
    }

    #endregion
}
