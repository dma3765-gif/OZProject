using UnityEngine;

[CreateAssetMenu(menuName = "DataSO/Object/Item", fileName = "DataObject_Item_")]
public class CDataSO_Object_Item : CDataSO_Object
{
    #region 인스펙터
    [Header("해당 오브젝트 프리팹")]
    [SerializeField] private GameObject _prefab;

    [Header("레벨 당 배율")]
    [SerializeField, Min(0f)] private float _multiply;

    [Header("곱할 스탯")]
    [SerializeField] private SStatData _statData;

    [Header("리소스")]
    [SerializeField] private Sprite[] _sprites;
    #endregion

    #region 프로퍼티
    public GameObject Prefab => _prefab;
    public SStatData StatData => _statData;
    public Sprite[] Sprites => _sprites;
    public float Multiply => _multiply;
    #endregion
}