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
        // 텍스트 설정
        _showStageName.SetText(_stages[_index].Name);
        _showDifficult.SetText($"{_stages[_index].Difficult} Mode");
        float multi = 1f;
        switch (_stages[_index].Difficult)
        {
            case CStageSO.EDifficult.Easy:
                _showDifficult.color = Color.green;
                multi = 0.7f;
                break;
            case CStageSO.EDifficult.Normal:
                _showDifficult.color = Color.blue;
                multi = 1f;
                break;
            case CStageSO.EDifficult.Hard:
                _showDifficult.color = Color.red;
                multi = 1.3f;
                break;
        }
        int gold = Mathf.RoundToInt(_stages[_index].ClearGold * multi);
        _showReward.SetText($"보상 : {gold.ToString("N0")} 금화");

        // 전 / 다음 스테이지 버튼 표시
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
