using UnityEngine;
using UnityEngine.UI;


/// <summary>
/// 타이틀 버튼 이벤트와 씬 이동 처리
/// </summary>
public sealed class TitleSceneController : MonoBehaviour
{
    #region 인스펙터

    [Header("타이틀 버튼")]
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _quitButton;

    #endregion

    #region 이벤트 함수

    private void Start()
    {
        AudioManager.Instance.Play(AudioKey.Title);
    }

    /// <summary>
    /// 활성화 시 타이틀 버튼 이벤트 등록
    /// </summary>
    private void OnEnable()
    {
        if (_startButton != null)
            _startButton.onClick.AddListener(OnStartButtonClicked);
        else
            TraceEx.Log("[TitleSceneController] 시작 버튼 연결 없음", 2);

        if (_settingsButton != null)
            _settingsButton.onClick.AddListener(OnSettingsButtonClicked);
        else
            TraceEx.Log("[TitleSceneController] 설정 버튼 연결 없음", 2);

        if (_quitButton != null)
            _quitButton.onClick.AddListener(OnQuitButtonClicked);
        else
            TraceEx.Log("[TitleSceneController] 종료 버튼 연결 없음", 2);
    }

    /// <summary>
    /// 비활성화 시 타이틀 버튼 이벤트 해제
    /// </summary>
    private void OnDisable()
    {
        if (_startButton != null)
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
        if (_settingsButton != null)
            _settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
        if (_quitButton != null)
            _quitButton.onClick.RemoveListener(OnQuitButtonClicked);
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 시작 버튼 클릭 시 메인 씬으로 이동
    /// </summary>
    public void OnStartButtonClicked()
    {
        PlayButtonClickSound();
        TraceEx.Log("[TitleSceneController] 시작 버튼 클릭", 2);

        if (SceneTransitionManager.HasInstance)
        {
            SceneTransitionManager.Instance.LoadMainScene();
            return;
        }

        TraceEx.Log("[TitleSceneController] SceneTransitionManager 인스턴스 없음", 2);
    }

    /// <summary>
    /// 설정 버튼 클릭 시 공용 설정창 호출 위치
    /// </summary>
    public void OnSettingsButtonClicked()
    {
        PlayButtonClickSound();
        TraceEx.Log("[TitleSceneController] 설정 버튼 클릭", 2);

        if (CSettingManager.HasInstance)
        {
            CSettingManager.Instance.OpenSettings();
        }
    }

    /// <summary>
    /// 종료 버튼 클릭 시 에디터 또는 빌드 종료
    /// </summary>
    public void OnQuitButtonClicked()
    {
        PlayButtonClickSound();
        TraceEx.Log("[TitleSceneController] 종료 버튼 클릭", 2);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }

    public void PlayButtonClickSound()
    {
        AudioManager.Instance.Play(AudioKey.UIButton01);
    }

    #endregion
}

