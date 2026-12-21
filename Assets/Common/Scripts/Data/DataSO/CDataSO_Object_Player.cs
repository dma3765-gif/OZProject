using UnityEngine;


[CreateAssetMenu(menuName = "DataSO/Object/Player", fileName = "DataObject_Player_")]
public class CDataSO_Object_Player : CDataSO_Object
{
    #region 인스펙터
    [Header("해당 오브젝트 프리팹")]
    [SerializeField] private GameObject _prefab;

    [Header("레벨 당 배율")]
    [SerializeField, Min(0f)] private float _multiply;

    [Header("스킬")]
    [SerializeField] private CDataSO_Object_Skill _skill;

    [Header("기본 스탯")]
    [SerializeField] SStatData _statData;

    [Header("슬롯강화 수치 보기용")]
    [SerializeField] SStatData _slotStat = default;

    [Header("리소스")]
    [SerializeField] private Sprite _sprite;
    #endregion

    #region 프로퍼티
    public GameObject Prefab => _prefab;
    public float Multiply => _multiply;
    public SStatData StatData => CStatCalculator.StatPlus(_statData, _slotStat);
    public Sprite Sprite => _sprite;
    public CDataSO_Object_Skill Skill => _skill;
    #endregion

    public void SetSlotStat(SStatData slotStat)
    {
        _slotStat = slotStat;
    }

    
}

