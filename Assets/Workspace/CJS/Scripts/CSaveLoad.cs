using System;
using System.IO;
using UnityEngine;


public class CSaveLoad : PersistentSingleton<CSaveLoad>
{
    #region 내부 클래스
    [Serializable]
    public class CSaveInfo
    {
        public int Gold;
        public int ClearStage;
        public string[] SelectHeros;
        public float VolumeBG;
        public float VolumeFX;
        public SSlotPoint[] SlotPoint;

        /// <summary>
        /// 초기값으로 변수 초기화
        /// </summary>
        public void Clear()
        {
            Gold = 0;
            ClearStage = 0;
            SelectHeros = new string[4];
            VolumeBG = 1;
            VolumeFX = 1;
            SlotPoint = new SSlotPoint[4];
        }
    }
    #endregion

    #region 상수
    private const string FileName = "GameSave.json";
    #endregion

    #region 내부 변수
    [SerializeField] private CSaveInfo _saveInfo = new();
    private CStageSO _selectedStageSO;

    // 저장/불러오기 플래그
    private bool _isDirty = true;
    #endregion

    #region 프로퍼티
    public CSaveInfo SaveInfo => _saveInfo;
    public CStageSO SelectedStageSO => _selectedStageSO;
    #endregion

    #region 이벤트
    public event Action<int> OnChangedGold;
    public event Action<SSlotPoint[]> OnChangedSlotPoint;
    #endregion

    #region 유니티 이벤트
    protected override void Awake()
    {
        base.Awake();
        Load();
    }
    #endregion


    #region public 메소드

    /// <summary>
    /// 저장하기
    /// </summary>
    public void Save()
    {
        if (!_isDirty)
        {
            return;
        }

        try
        {
            string json = JsonUtility.ToJson(_saveInfo);
            string path = Path.Combine(Application.persistentDataPath, FileName);

            File.WriteAllText(path, json);

            Debug.Log($"Save : {FileName} 저장 완료 \n → {path}");
            _isDirty = false;
        }
        catch (Exception e)
        {
            Debug.LogError($"Seve : {FileName} 저장 실패 \n{e}");
        }
    }

    /// <summary>
    /// 불러오기
    /// </summary>
    public void Load()
    {
        if (!_isDirty)
        {
            return;
        }
        try
        {
            string path = Path.Combine(Application.persistentDataPath, FileName);

            // 파일이 없으면 생성하고 return
            if (!File.Exists(path))
            {
                InitSaveFile();
                return;
            }

            string json = File.ReadAllText(path);

            JsonUtility.FromJsonOverwrite(json, _saveInfo);

            Debug.Log($"Load : {FileName} 불러오기 완료 \n → {path}");
            _isDirty = false;
        }
        catch (Exception e)
        {
            Debug.LogError($"Load : {FileName} 불러오기 실패 \n{e}");
        }
    }


    /// <summary>
    /// 저장 파일 초기값으로 초기화
    /// </summary>
    public void InitSaveFile()
    {
        _saveInfo.Clear();
        _isDirty = true;

        Save();
        Debug.Log("저장 파일 초기값으로 덮어쓰기 완료");
    }

    /// <summary>
    /// 저장할 골드 설정 (0 이상)
    /// </summary>
    /// <param name="value"></param>
    public void SetGold(int value)
    {
        _isDirty = true;
        value = Mathf.Max(0, value);
        Debug.Log($"{_saveInfo.Gold} → {value}");
        _saveInfo.Gold = value;
        OnChangedGold?.Invoke(value);
    }

    /// <summary>
    /// 저장할 배경음 볼륨 설정 (0 ~ 1)
    /// </summary>
    /// <param name="value"></param>
    public void SetVolumeBG(float value)
    {
        _isDirty = true;
        value = Mathf.Round(value * 100f) / 100f;
        value = Mathf.Clamp01(value);
        Debug.Log($"{_saveInfo.VolumeBG} → {value}");
        _saveInfo.VolumeBG = value;
    }

    /// <summary>
    /// 저장할 효과음 볼륨 설정 (0 ~ 1)
    /// </summary>
    /// <param name="value"></param>
    public void SetVolumeFX(float value)
    {
        _isDirty = true;
        value = Mathf.Round(value * 100f) / 100f;
        value = Mathf.Clamp01(value);
        Debug.Log($"{_saveInfo.VolumeFX} → {value}");
        _saveInfo.VolumeFX = value;
    }

    /// <summary>
    /// 저장할 선택 영웅ID 설정 (string 배열 4개)
    /// </summary>
    /// <param name="heros"></param>
    public void SetHeros(string[] heros)
    {
        if (heros.Length == 4)
        {
            _isDirty = true;
            _saveInfo.SelectHeros = heros;
        }
    }

    /// <summary>
    /// 스테이지 정보 배틀씬에 전달용 저장
    /// </summary>
    /// <param name="stage"></param>
    public void SetStageSO(CStageSO stage)
    {
        _selectedStageSO = stage;
    }

    /// <summary>
    /// 슬롯 강화 정보를 설정 (구조체 배열 4개)
    /// </summary>
    /// <param name="slots"></param>
    public void SetSlotPoint(SSlotPoint[] slots)
    {
        if (slots.Length == 4)
        {
            _isDirty = true;
            _saveInfo.SlotPoint = slots;
            OnChangedSlotPoint?.Invoke(slots);
        }
    }

    public void SetClearStage(int clearStage)
    {
        if (_saveInfo.ClearStage > clearStage)
        {
            return;
        }

        _isDirty = true;
        _saveInfo.ClearStage = clearStage;
    }
    #endregion
}