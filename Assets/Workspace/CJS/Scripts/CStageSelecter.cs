using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CStageSelecter : MonoBehaviour
{
    #region 인스펙터
    [Header("스테이지SO")]
    [SerializeField] private CStageSO[] _stages;

    [Header("UI버튼")]
    [SerializeField] private Button _prevButton;
    [SerializeField] private Button _nextButton;
    [SerializeField] private Button _easyButton;
    [SerializeField] private Button _normalButton;
    [SerializeField] private Button _hardButton;
    [SerializeField] private Button _startButton;

    [Header("UI텍스트")]
    [SerializeField] private TextMeshProUGUI _showStageName;
    [SerializeField] private TextMeshProUGUI _showDifficult;
    [SerializeField] private TextMeshProUGUI _showReward;
    #endregion

    #region 내부 변수
    private int _index = 0;
    private CSaveLoad _save;
    #endregion


    #region 유니티 이벤트
    private void Awake()
    {
        if (CSaveLoad.Instance != null)
        {
            _save = CSaveLoad.Instance;
        }
        else
        {
            enabled = false;
            return;
        }
        int clear = Mathf.Max(_save.SaveInfo.ClearStage, 0);
        _index = Mathf.Min(clear, _stages.Length - 1);
        ShowStageRefresh();
    }
    #endregion

    #region public 메소드
    public void NextStage()
    {
        MoveStage(1);
    }

    public void PrevStage()
    {
        MoveStage(-1);
    }

    public void EasyMode()
    {
        SelectDifficulty(CStageSO.EDifficult.Easy);
    }

    public void NormalMode()
    {
        SelectDifficulty(CStageSO.EDifficult.Normal);
    }

    public void HardMode()
    {
        SelectDifficulty(CStageSO.EDifficult.Hard);
    }

    public void BattleStart()
    {
        // 선택한 스테이지 SO 기억, 저장
        _save.SetStageSO(_stages[_index]);
        _save.Save();

        // 씬 전환
        if (SceneTransitionManager.Instance != null)
        {
            if (SceneTransitionManager.Instance.LoadBattleScene() && AudioManager.HasInstance)
            {
                AudioManager.Instance.Play(AudioKey.BattleExpandFaction);
            }
        }
        else
        {
            Debug.LogWarning("씬 전환 매니저 없음. 씬 전환 실패");
        }
    }
    #endregion

    #region private 메소드
    private void MoveStage(int offset)
    {
        int nextIndex = _index + offset;
        if (_save == null || nextIndex < 0 || nextIndex >= _stages.Length || nextIndex > _save.SaveInfo.ClearStage)
        {
            return;
        }

        _index = nextIndex;
        ShowStageRefresh();

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.UIChangeMode);
        }
    }

    private void SelectDifficulty(CStageSO.EDifficult difficulty)
    {
        _stages[_index].SetDifficult(difficulty);
        ShowStageRefresh();

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.UIChangeMode);
        }
    }

    // 현재 인덱스의 스테이지 정보 표시 및 스테이지 이동 버튼 비/활성화
    private void ShowStageRefresh()
    {
        // 텍스트 설정
        _showStageName.SetText(_stages[_index].Name);
        string diffi = null;
        switch (_stages[_index].Difficult)
        {
            case CStageSO.EDifficult.Easy:
                diffi = "<color=green>쉬움</color>";
                break;
            case CStageSO.EDifficult.Normal:
                diffi = "<color=blue>보통</color>";
                break;
            case CStageSO.EDifficult.Hard:
                diffi = "<color=red>어려움</color>";
                break;
        }
        _showDifficult.SetText($"난이도 : {diffi} ");
        _showReward.SetText($"보상 : {_stages[_index].ClearGold} 금화");

        // 전 / 다음 스테이지 버튼 표시
        int clear = -1;
        clear = _save.SaveInfo.ClearStage;

        bool prev = _index > 0;
        bool next = _index < Mathf.Min(_stages.Length - 1, clear);

        _prevButton.gameObject.SetActive(prev);
        _nextButton.gameObject.SetActive(next);
    }
    #endregion
}
