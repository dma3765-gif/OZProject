using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CStageSelecter : MonoBehaviour
{
    #region 인스펙터
    [Header("스테이지SO")]
    [SerializeField] private CStageSO[] _stages;

    [Header("버튼")]
    [SerializeField] private Button _prevButton;
    [SerializeField] private Button _nextButton;
    [SerializeField] private Button _easyButton;
    [SerializeField] private Button _normalButton;
    [SerializeField] private Button _hardButton;
    [SerializeField] private Button _startButton;

    [SerializeField] private TextMeshProUGUI _showStageName;
    [SerializeField] private TextMeshProUGUI _showDifficult;
    #endregion

    #region 내부 변수
    private int _index = 0;
    #endregion


    #region 유니티 이벤트
    private void Awake()
    {
        // TODO : 스테이지 저장시 인덱스 지정
        ShowStageRefresh();
    }
    #endregion

    #region public 메소드
    public void NextStage()
    {
        _index++;
        ShowStageRefresh();
    }

    public void PrevStage()
    {
        _index--;
        ShowStageRefresh();
    }

    public void EasyMode()
    {
        _stages[_index].SetDifficult(CStageSO.EDifficult.Easy);
        ShowStageRefresh();
    }

    public void NormalMode()
    {
        _stages[_index].SetDifficult(CStageSO.EDifficult.Normal);
        ShowStageRefresh();
    }

    public void HardMode()
    {
        _stages[_index].SetDifficult(CStageSO.EDifficult.Hard);
        ShowStageRefresh();
    }

    public void BattleStart()
    {
        // 선택한 스테이지 SO 기억, 저장
        if (CSaveLoad.Instance != null)
        {
            CSaveLoad.Instance.SetStageSO(_stages[_index]);
            CSaveLoad.Instance.Save();
        }

        // 씬 전환
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadBattleScene();
        }
        else
        {
            Debug.LogWarning("씬 전환 매니저 없음. 씬 전환 실패");
        }
    }
    #endregion

    #region private 메소드
    // 현재 인덱스의 스테이지 정보 표시 및 스테이지 이동 버튼 비/활성화
    private void ShowStageRefresh()
    {
        _showStageName.SetText(_stages[_index].Name);
        _showDifficult.SetText($"{_stages[_index].Difficult} Mode");

        int clear = -1;
        if (CSaveLoad.Instance != null)
        {
            clear = CSaveLoad.Instance.SaveInfo.ClearStage;
        }

        bool prev = _index > 0;
        bool next = _index < Mathf.Min(_stages.Length - 1, clear);

        _prevButton.gameObject.SetActive(prev);
        _nextButton.gameObject.SetActive(next);
    }
    #endregion
}
