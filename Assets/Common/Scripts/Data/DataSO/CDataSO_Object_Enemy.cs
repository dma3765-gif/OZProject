using UnityEngine;

[CreateAssetMenu(menuName = "DataSO/Object/Enemy", fileName = "DataObject_Enemy_")]
public class CDataSO_Object_Enemy : CDataSO_Object
{
    #region 인스펙터
    [Header("표시 이름")]
    [SerializeField] private string _displayText;

    [Header("해당 오브젝트 프리팹")]
    [SerializeField] private GameObject _prefab;

    [Header("레벨 당 배율")]
    [SerializeField, Min(0f)] private float _multiply;

    [Header("스킬")]
    [SerializeField] private CDataSO_Object_Skill _skill;

    [Header("기본 스탯")]
    [SerializeField] private SStatData _statData;

    [Header("리소스")]
    [SerializeField] private Sprite _sprite;
    #endregion

    #region 프로퍼티
    public GameObject Prefab => _prefab;
    public float Multiply => _multiply;
    public SStatData StatData => CSaveLoad.Instance != null ? DifficultAplyStat() : _statData;
    public Sprite Sprite => _sprite;
    public CDataSO_Object_Skill Skill => _skill;
    public string DisplayText => string.IsNullOrWhiteSpace(_displayText) ? "몬스터" : _displayText;
    #endregion

    private SStatData DifficultAplyStat()
    {
        float multi = 1f;
        switch (CSaveLoad.Instance.SelectedStageSO.Difficult)
        {
            case CStageSO.EDifficult.Easy:
                multi = 0.7f;
                break;
            case CStageSO.EDifficult.Hard:
                multi = 1.3f;
                break;
        }

        return CStatCalculator.StatMultiply(_statData, multi);
    }
}
