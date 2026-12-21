using UnityEngine;

[CreateAssetMenu(menuName = "DataBaseSO/Players", fileName = "DataBaseSO_Players")]
public class CDataBaseSO_Players : CDataBaseSO<CDataSO_Object_Player>
{
    public void ClearSlotUp()
    {
        int count = Count;
        for (int i = 0; i < count; i++)
        {
            Datas[i].SetSlotStat(default);
        }
    }
}
