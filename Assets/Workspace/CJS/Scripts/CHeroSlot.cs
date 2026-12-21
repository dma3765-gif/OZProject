using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CHeroSlot : MonoBehaviour
{
    #region 열거형
    public enum ESlotState
    {
        None,
        Has
    }

    public enum ESlotType
    {
        Wait,
        Select
    }
    #endregion

    #region 인스펙터
    [SerializeField] private SpriteRenderer _sprite;
    [SerializeField] private ESlotType _slotType;
    #endregion

    #region 내부 변수
    private string _id;
    private ESlotState _slotState = ESlotState.None;
    #endregion

    #region 프로퍼티
    public string Id => _id;
    public ESlotState SlotState => _slotState;
    public ESlotType SlotType => _slotType;
    public SpriteRenderer Sprite => _sprite;
    #endregion

    #region public 메소드
    public void SetId(string id)
    {
        _id = id;
        RefreshSprite();
    }
    #endregion

    #region private 메소드
    private void RefreshSprite()
    {
        if (string.IsNullOrWhiteSpace(Id))
        {
            _sprite.gameObject.SetActive(false);
            _slotState = ESlotState.None;
            return;
        }

        if (CAllDataBase.Instance.Players.TryGetData(_id, out var data))
        {
            _sprite.gameObject.SetActive(true);
            _sprite.sprite = data.Sprite;
            _slotState = ESlotState.Has;
        }
        else
        {
            _sprite.gameObject.SetActive(false);
            _slotState = ESlotState.None;
        }
    }
    #endregion
}
