using System;
using TMPro;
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

    [Serializable]
    public struct SPointShowInfo
    {
        public GameObject GameObject;
        public TextMeshProUGUI Text;
        public Sprite Icon;
    }
    #endregion

    #region 인스펙터
    [SerializeField] private SpriteRenderer _sprite;
    [SerializeField] private Sprite _mysteryHero;
    [SerializeField] private ESlotType _slotType;
    [SerializeField] private SPointShowInfo[] _showInfos;
    [SerializeField] private int _slotIndex;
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

    #region 유니티 이벤트
    private void Awake()
    {
        if (_slotType == ESlotType.Wait)
        {
            return;
        }

        if (CSaveLoad.Instance != null)
        {
            CSaveLoad.Instance.OnChangedSlotPoint += RefreshIcon;
            RefreshIcon(CSaveLoad.Instance.SaveInfo.SlotPoint);
        }
    }

    private void OnDestroy()
    {
        if (_slotType == ESlotType.Wait)
        {
            return;
        }

        if (CSaveLoad.Instance != null)
        {
            CSaveLoad.Instance.OnChangedSlotPoint -= RefreshIcon;
        }
    }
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
            _slotState = ESlotState.None;
            switch (_slotType)
            {
                case ESlotType.Wait:
                    _sprite.gameObject.SetActive(false);
                    break;

                case ESlotType.Select:
                    if (_mysteryHero != null)
                    {
                        _sprite.sprite = _mysteryHero;
                    }
                    else
                    {
                        _sprite.gameObject.SetActive(false);
                    }
                    break;
            }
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

    private void RefreshIcon(SSlotPoint[] points)
    {
        SSlotPoint slot = CSaveLoad.Instance.SaveInfo.SlotPoint[_slotIndex];
        int[] slotPoints = 
            {
                slot.HpPoint,
                slot.AttPoint,
                slot.MagicPoint,
                slot.AttSpeedPoint 
            };

        int count = 0;
        for (int i = 0; i < slotPoints.Length; i++)
        {
            count += slotPoints[i] > 0 ? 1 : 0;
        }

        float startPos = -0.4f;

        if (count > 0)
        {
            if (count % 2 == 0)
            {
                startPos = -0.6f;
            }

            if (count > 2)
            {
                startPos -= 0.4f * ((count-1) / 2);
            }
        }
        

        for (int i = 0; i < slotPoints.Length; i++)
        {
            if (slotPoints[i] > 0)
            {
                startPos += 0.4f;
                Vector3 pos = _showInfos[i].GameObject.transform.localPosition;
                pos.x = startPos;

                _showInfos[i].GameObject.transform.localPosition = pos;
                _showInfos[i].GameObject.SetActive(true);
                _showInfos[i].Text.SetText($"{slotPoints[i]}");
            }
            else
            {
                _showInfos[i].GameObject.SetActive(false);
            }
        }
    }
    #endregion
}
