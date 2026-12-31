using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

public class CHeroSelecter : MonoBehaviour
{
    #region 내부 열거형
    public enum EDragState
    {
        None,
        Get
    }
    #endregion

    #region 상수
    private const string DragStartSound = "BattleDragStartHero";
    private const string DragEndSound = "BattleDropHero";
    #endregion

    #region 인스펙터
    [SerializeField] private CHeroSlot[] _selectSlots;
    [SerializeField] private CHeroSlot[] _waitSlots;
    [SerializeField] private LayerMask _targetLayer;
    [SerializeField] private GameObject _stageUI;
    [SerializeField] private CanvasGroup _warningUI;
    [SerializeField] private CSlotUpgrader _slotUp;
    #endregion

    #region 내부 변수
    private CDataBaseSO_Players _players;
    private CHeroSlot _currentSlot;
    private Vector3 _prevPos;
    private EDragState _state = EDragState.None;
    private CUniTaskOnes _uni = new();
    private bool _isSelecting = true;
    #endregion

    public event Action OnSlotStatsApplied;

    #region 유니티 이벤트
    private void Awake()
    {
        _players = CAllDataBase.Instance.Players;
        LoadHero();

        _uni.Run(async ct =>
        {
            if (!_slotUp.IsReady)
            {
                await UniTask.Yield();
            }
            AplySlotUp();
        });

    }

    private void Update()
    {
        if (!_isSelecting)
        {
            return;
        }

        switch (_state)
        {
            case EDragState.None:
                RaySearchHero();
                break;

            case EDragState.Get:
                DragHero();
                DropHero();
                break;
        }
    }

    private void OnDestroy()
    {
        // 씬 전환시 파괴되며 저장 시도
        CSaveLoad.Instance?.Save();
        _uni.Cancel();
    }
    #endregion

    #region public 메소드
    // 드래그 모드 잠금 플래그 조정
    public void SetIsSelect(bool isSelect)
    {
        _isSelecting = isSelect;
    }


    // id로 효과음 재생
    public void SoundPlayButton(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || AudioManager.Instance == null)
        {
            return;
        }

        AudioManager.Instance.Play(id);
    }

    // 영웅 4명 선택했는지 검사하고 경고 or 스테이지 표시
    public void StagePopUp()
    {
        for (int i = 0; i < _selectSlots.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(_selectSlots[i].Id))
            {
                SoundPlayButton(AudioKey.UIButton01);
                // 빈 선택영웅이 있으면 경고표시
                _uni.Run(async ct =>
                {
                    Vector3 prevPos = _warningUI.transform.position;
                    try
                    {
                        Vector3 pos = _warningUI.transform.position;
                        Vector3 targetPos = prevPos + Vector3.up * 5f;

                        _warningUI.gameObject.SetActive(true);
                        await UniTask.Delay(TimeSpan.FromSeconds(2f), cancellationToken: ct);
                        for (float time = 0f; time < 1f; time += Time.deltaTime)
                        {
                            await UniTask.Yield(PlayerLoopTiming.Update, ct);

                            float t = Mathf.Lerp(prevPos.y, targetPos.y, time);

                            pos.y = t;
                            _warningUI.transform.transform.position = pos;
                            float alpha = 1f - time;
                            _warningUI.alpha = alpha;
                        }
                    }
                    finally
                    {
                        // 원래 상태로 되돌리고 재활용
                        _warningUI.transform.position = prevPos;
                        _warningUI.alpha = 1f;
                        _warningUI.gameObject.SetActive(false);
                    }
                });
                return;
            }
        }

        SetIsSelect(false);
        bool wasVisible = _stageUI.gameObject.activeInHierarchy;
        _stageUI.gameObject.SetActive(true);
        if (!wasVisible && _stageUI.gameObject.activeInHierarchy)
        {
            SoundPlayButton(AudioKey.EnterAltar);
        }
        _uni.Cancel();
    }

    public void StageExit()
    {
        SetIsSelect(true);
        _stageUI.gameObject.SetActive(false);
    }

    // 선택 슬롯에 있는 영웅의 슬롯강화 적용
    public void AplySlotUp()
    {
        if (_slotUp == null || _players == null)
        {
            return;
        }

        SStatData[] slotStats = _slotUp.GetSlotUpgrade();

        // 슬롯강화 초기화
        _players.ClearSlotUp();

        // 칸에 있는 영웅의 슬롯강화 적용
        for (int i = 0; i < _selectSlots.Length; i++)
        {
            if (_players.TryGetData(_selectSlots[i].Id, out CDataSO_Object_Player data))
            {
                data.SetSlotStat(slotStats[i]);
            }
        }

        OnSlotStatsApplied?.Invoke();
    }

    #endregion

    #region private 메소드
    // 현재 선택된 영웅들 세이브 매니저에 전달
    private void SaveSelectHeros()
    {
        string[] heros = new string[_selectSlots.Length];
        for (int i = 0; i < heros.Length; i++)
        {
            heros[i] = _selectSlots[i].Id;
        }
        CSaveLoad.Instance.SetHeros(heros);
        
    }

    // 클릭시 레이로 슬롯 찾기
    private void RaySearchHero()
    {
        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, 100f, _targetLayer);

        if (hit.collider == null)
        {
            return;
        }

        var slot = hit.collider.GetComponent<CHeroSlot>();

        if (slot == null || slot.SlotState != CHeroSlot.ESlotState.Has)
        {
            return;
        }
        _state = EDragState.Get;
        _prevPos = slot.Sprite.transform.position;
        _currentSlot = slot;
        SoundPlayButton(DragStartSound);
    }

    // 마우스 팔로우
    private void DragHero()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = 8f;
        Vector3 pos = Camera.main.ScreenToWorldPoint(mouse);
        pos.y -= 0.5f;

        _currentSlot.Sprite.transform.position = pos;
    }

    // 마우스 뗄 시 레이로 슬롯 찾아서 넣기
    private void DropHero()
    {
        if (!Input.GetMouseButtonUp(0))
        {
            return;
        }

        // 들고있던 스프라이트 원래자리로 되돌림
        _currentSlot.Sprite.transform.position = _prevPos;
        _state = EDragState.None;
        SoundPlayButton(DragEndSound);

        // 레이 검색
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, 100f, _targetLayer);

        if (hit.collider == null)
        {
            if (_currentSlot.SlotType == CHeroSlot.ESlotType.Select)
            {
                _currentSlot.SetId("");
                RefreshHero();
            }
            return;
        }

        var slot = hit.collider.GetComponent<CHeroSlot>();


        // 슬롯이 선택 슬롯이 아니라면 리턴
        if (slot == null || slot.SlotType != CHeroSlot.ESlotType.Select)
        {
            if (_currentSlot.SlotType == CHeroSlot.ESlotType.Select)
            {
                _currentSlot.SetId("");
                RefreshHero();
            }
            return;
        }

        // 같은 선택 슬롯에 떨어지면 리턴
        if (_currentSlot.Id == slot.Id)
        {
            return;
        }

        // 집은 슬롯이 선택 슬롯이면 두 슬롯의 Id를 바꿈
        if (_currentSlot.SlotType == CHeroSlot.ESlotType.Select)
        {
            string temp = _currentSlot.Id;
            _currentSlot.SetId(slot.Id);
            slot.SetId(temp);
        }
        else
        {
            slot.SetId(_currentSlot.Id);
            _currentSlot.SetId("");
        }
        RefreshHero();
    }


    private void LoadHero()
    {
        string[] heros = CSaveLoad.Instance.SaveInfo.SelectHeros;
        // 선택된 영웅 불러오기
        for (int i = 0; i < heros.Length; i++)
        {
            _selectSlots[i].SetId(heros[i]);
        }
        RefreshHero();
    }

    private void RefreshHero()
    {
        // 선택된 영웅 제외한 나머지 영웅 불러오기
        for (int i = 0; i < _waitSlots.Length; i++)
        {
            bool isDouble = false;
            for (int j = 0; j < _selectSlots.Length; j++)
            {
                
                if (_selectSlots[j].Id == _players[i].Id)
                {
                    isDouble = true;
                    break;
                }
            }
            

            if (isDouble)
            {
                _waitSlots[i].SetId("");
            }
            else
            {
                _waitSlots[i].SetId(_players[i].Id);
            }
        }
        SaveSelectHeros();
        AplySlotUp();
    }

    
    #endregion

}
