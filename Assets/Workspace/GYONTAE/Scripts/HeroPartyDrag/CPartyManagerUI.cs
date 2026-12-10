using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 영웅 관리 화면. 영웅 목록 카드 생성, 드래그 상태 관리, 파티 편성 요청을 처리한다. (편성 규칙은 CPartyData)
/// </summary>
public class CPartyManagerUI : MonoBehaviour
{
    [Header("데이터")]
    [SerializeField] private CDataBaseSO_Players _database;
    [SerializeField] private CPartyData _party;

    [Header("UI 참조")]
    [SerializeField] private Canvas _canvas;
    [SerializeField] private CPartySlotUI[] _slots;
    [SerializeField] private Transform _heroAreaRoot;
    [SerializeField] private CHeroCardUI _cardPrefab;
    [SerializeField] private Image _dragGhost;

    [Header("공용 기능 (Common)")]
    // AudioManager 효과음 ID (비워 두면 재생하지 않음)
    [SerializeField] private string _dropSfxId = "";
    [SerializeField] private string _removeSfxId = "";

    [Header("디버그")]
    [SerializeField] private bool _logDrop = true;

    private readonly List<CHeroCardUI> _cards = new List<CHeroCardUI>();

    // 드래그 중인 영웅 (없으면 null)
    private CDataSO_Object_Player _dragData;

    // 드래그를 시작한 슬롯 번호 (영웅 목록에서 들었으면 -1)
    private int _dragFromSlot = -1;

    // 이번 드래그가 슬롯에 놓였는지 (OnDrop → OnEndDrag 순서로 호출됨)
    private bool _dropHandled;

    /// <summary>
    /// 슬롯 번호를 지정하고 영웅 목록 카드를 생성한다.
    /// </summary>
    private void Awake()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] == null)
            {
                continue;
            }

            _slots[i].Init(this, i);
        }

        CreateCards();
        HideGhost();
    }

    /// <summary>
    /// 파티 변경 이벤트를 구독하고 화면을 갱신한다.
    /// </summary>
    private void OnEnable()
    {
        if (_party == null)
        {
            Debug.LogWarning("[CPartyManagerUI] PartyData 가 연결되지 않았습니다.", this);
            return;
        }

        CPartySave.TryLoad(_party, _database);

        _party.OnPartyChanged += Refresh;
        _party.OnPartyChanged += SaveParty;
        Refresh();
    }

    /// <summary>
    /// 구독을 해제하고 진행 중인 드래그를 정리한다.
    /// </summary>
    private void OnDisable()
    {
        if (_party != null)
        {
            _party.OnPartyChanged -= Refresh;
            _party.OnPartyChanged -= SaveParty;
        }

        ResetDrag();
    }

    /// <summary>
    /// 드래그를 시작한다. fromSlot 은 영웅 목록에서 들었으면 -1
    /// </summary>
    public void BeginDrag(CDataSO_Object_Player data, int fromSlot, PointerEventData eventData)
    {
        if (data == null || _dragData != null)
        {
            return;
        }

        _dragData = data;
        _dragFromSlot = fromSlot;
        _dropHandled = false;

        ShowGhost(data, eventData.position);
    }

    /// <summary>
    /// 드래그 고스트가 포인터를 따라가게 한다.
    /// </summary>
    public void UpdateDrag(PointerEventData eventData)
    {
        if (_dragData == null)
        {
            return;
        }

        MoveGhost(eventData.position);
    }

    /// <summary>
    /// 슬롯에 놓았을 때 등록 / 교체 / 이동 / 스왑을 판정해 실행한다.
    /// </summary>
    public void DropOnSlot(int slotIndex)
    {
        if (_dragData == null || _party == null)
        {
            return;
        }

        _dropHandled = true;

        // 슬롯에서 들었으면 그 슬롯, 목록에서 들었어도 이미 파티에 있으면 그 슬롯에서 출발
        int fromIndex = _dragFromSlot >= 0 ? _dragFromSlot : _party.IndexOf(_dragData);

        bool isSuccess = fromIndex >= 0
            ? _party.TryMoveOrSwap(fromIndex, slotIndex)
            : _party.TrySetSlot(slotIndex, _dragData);

        if (isSuccess)
        {
            CSfxPlayer.Play(_dropSfxId);
        }

        if (_logDrop)
        {
            Debug.Log($"[CPartyManagerUI] {_dragData.Id} → 슬롯 {slotIndex} ({(isSuccess ? "성공" : "변화 없음")})");
        }
    }

    /// <summary>
    /// 드래그를 끝낸다. 슬롯에서 든 영웅을 슬롯 밖에 놓으면 파티에서 해제한다.
    /// </summary>
    public void EndDrag()
    {
        if (_dragData == null)
        {
            return;
        }

        if (!_dropHandled && _dragFromSlot >= 0 && _party != null)
        {
            _party.ClearSlot(_dragFromSlot);
            CSfxPlayer.Play(_removeSfxId);

            if (_logDrop)
            {
                Debug.Log($"[CPartyManagerUI] {_dragData.Id} 파티 해제");
            }
        }

        ResetDrag();
    }

    /// <summary>
    /// 영웅을 파티에서 해제한다. (우클릭) 드래그 중이면 무시한다.
    /// </summary>
    public void RemoveFromParty(CDataSO_Object_Player data)
    {
        if (data == null || _party == null || _dragData != null)
        {
            return;
        }

        int index = _party.IndexOf(data);

        if (index < 0)
        {
            return;
        }

        _party.ClearSlot(index);
        CSfxPlayer.Play(_removeSfxId);

        if (_logDrop)
        {
            Debug.Log($"[CPartyManagerUI] {data.Id} 파티 해제 (우클릭)");
        }
    }

    /// <summary>
    /// 스테이지 버튼. 파티가 비어 있지 않으면 공용 SceneTransitionManager 로 전투 씬에 들어간다.
    /// </summary>
    public void StartStage()
    {
        if (_party == null || _party.HeroCount == 0)
        {
            Debug.LogWarning("[CPartyManagerUI] 파티가 비어 있어 스테이지를 시작할 수 없습니다.", this);
            return;
        }

        if (!SceneTransitionManager.HasInstance)
        {
            Debug.LogWarning("[CPartyManagerUI] SceneTransitionManager 가 없습니다. (TitleScene 부터 실행해야 생성됨)", this);
            return;
        }

        // 전투에 들어가기 전에 편성을 파일로 저장
        CPartySave.Store(_party, true);

        SceneTransitionManager.Instance.LoadBattleScene();
    }

    /// <summary>
    /// 편성이 바뀔 때마다 세이브 데이터에 반영한다. (파일 저장은 스테이지 시작 때)
    /// </summary>
    private void SaveParty()
    {
        CPartySave.Store(_party);
    }

    /// <summary>
    /// 데이터베이스의 모든 영웅으로 카드를 만든다.
    /// </summary>
    private void CreateCards()
    {
        if (_database == null || _cardPrefab == null || _heroAreaRoot == null)
        {
            Debug.LogWarning("[CPartyManagerUI] 영웅 목록 생성에 필요한 참조가 비어 있습니다.", this);
            return;
        }

        IReadOnlyList<CDataSO_Object_Player> heroes = _database.Datas;

        for (int i = 0; i < heroes.Count; i++)
        {
            if (heroes[i] == null)
            {
                continue;
            }

            CHeroCardUI card = Instantiate(_cardPrefab, _heroAreaRoot);
            card.Init(this, heroes[i]);
            _cards.Add(card);
        }
    }

    /// <summary>
    /// 슬롯과 카드 표시를 파티 데이터에 맞춘다.
    /// </summary>
    private void Refresh()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] == null)
            {
                continue;
            }

            _slots[i].SetData(_party.GetSlot(i));
        }

        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].SetInParty(_party.IndexOf(_cards[i].Data) >= 0);
        }
    }

    /// <summary>
    /// 드래그 상태를 초기화한다.
    /// </summary>
    private void ResetDrag()
    {
        _dragData = null;
        _dragFromSlot = -1;
        _dropHandled = false;
        HideGhost();
    }

    /// <summary>
    /// 드래그 고스트를 표시한다.
    /// </summary>
    private void ShowGhost(CDataSO_Object_Player data, Vector2 screenPosition)
    {
        if (_dragGhost == null)
        {
            return;
        }

        // 고스트가 레이를 가리면 슬롯이 OnDrop 을 못 받는다
        _dragGhost.raycastTarget = false;
        _dragGhost.sprite = CSpriteUtil.GetHeroIcon(data);
        _dragGhost.transform.SetAsLastSibling();
        _dragGhost.gameObject.SetActive(true);

        MoveGhost(screenPosition);
    }

    /// <summary>
    /// 화면 좌표를 캔버스 로컬 좌표로 바꿔 고스트를 옮긴다. (Overlay / Camera 모드 모두 동작)
    /// </summary>
    private void MoveGhost(Vector2 screenPosition)
    {
        if (_dragGhost == null || _canvas == null)
        {
            return;
        }

        RectTransform canvasRect = (RectTransform)_canvas.transform;
        Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, uiCamera, out Vector2 localPoint))
        {
            _dragGhost.rectTransform.localPosition = localPoint;
        }
    }

    /// <summary>
    /// 드래그 고스트를 숨긴다.
    /// </summary>
    private void HideGhost()
    {
        if (_dragGhost == null)
        {
            return;
        }

        _dragGhost.gameObject.SetActive(false);
    }
}
