using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CHeroSlot : MonoBehaviour
{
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


    [SerializeField] private SpriteRenderer _sprite;
    [SerializeField] private ESlotType _slotType;

    private string _id;
    private ESlotState _slotState = ESlotState.None;

    public string Id => _id;
    public ESlotState SlotState => _slotState;
    public ESlotType SlotType => _slotType;
    public SpriteRenderer Sprite => _sprite;

    public void SetId(string id)
    {
        _id = id;
        RefreshSprite();
    }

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



}
