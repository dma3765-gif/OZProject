using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CStageDefeatSummary : MonoBehaviour
{
    [SerializeField] private CStageRoundRunner _runner;
    [SerializeField] private TMP_Text _round;
    [SerializeField] private TMP_Text _stage;
    [SerializeField] private TMP_Text _difficulty;

    private void OnEnable()
    {
        CStageSO stage = _runner != null ? _runner.Stage : null;
        if (_round != null)
            _round.text = stage != null ? (_runner.RoundIndex + 1).ToString() : "?";
        if (_stage != null)
            _stage.text = stage == null ? "스테이지 정보 없음" :
                string.IsNullOrWhiteSpace(stage.Name) ? $"스테이지 {_runner.StageNumber}" : stage.Name;
        if (_difficulty != null)
            _difficulty.text = stage == null ? string.Empty : stage.Difficult switch
            {
                CStageSO.EDifficult.Easy => "쉬움 난이도",
                CStageSO.EDifficult.Hard => "어려움 난이도",
                _ => "보통 난이도"
            };
    }
}
