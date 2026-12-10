using System;
using UnityEngine;

/// <summary>
/// 키로 조회할 수 있는 오디오 항목을 모아두는 SO 데이터 모델
/// </summary>
public class AudioData : ScriptableObject
{
    #region 인스펙터

    [Header("오디오 목록")]
    [SerializeField] private AudioDataItem[] _items = Array.Empty<AudioDataItem>();

    #endregion

    #region 커스텀 메소드 (Public)

    public bool TryGetEntry(string id, out AudioDataItem audItem)
    {
        foreach (AudioDataItem item in _items)
        {
            if (item != null && item.Id.EqualsIC(id))
            {
                audItem = item;
                return true;
            }
        }

        audItem = null;
        return false;
    }

    #endregion
}

/// <summary>
/// 오디오 SO 데이터 모델의 배열 항목 모델
/// </summary>
[Serializable]
public class AudioDataItem
{
    #region 속성

    public string Id => _id;
    public EAudioType Type => _type;
    public AudioClip Clip => _clip;

    #endregion

    #region 인스펙터

    [SerializeField] private string _id;
    [SerializeField] private EAudioType _type;
    [SerializeField] private AudioClip _clip;

    #endregion
}