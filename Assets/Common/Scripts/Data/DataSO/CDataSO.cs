using UnityEngine;

public enum EObjectType
{
    None = 0,
    Player,
    Enemy,
    Item,
    Wall
}

public abstract class CDataSO : ScriptableObject
{
    [SerializeField] private string _id;
    public string Id => _id;
}

public class CDataSO_Object : CDataSO
{
    [SerializeField] private EObjectType _objectType;
    public EObjectType ObjectType => _objectType;
}