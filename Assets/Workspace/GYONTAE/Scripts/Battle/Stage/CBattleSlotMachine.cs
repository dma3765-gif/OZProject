using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 아이템 라운드 슬롯 회전과 보상 지급
/// </summary>
public sealed class CBattleSlotMachine : MonoBehaviour
{
    #region 상수
    private const int ReelCount = 3;
    private const int IconCount = 5;
    private const float StopDelay = 0.6f;
    private const float BonusSpinTime = 3f;
    private const float IconStep = 136f;
    private const float SpinSpeed = 720f; 
    private static readonly Color SelectedFrameColor = new Color(1f, 0.04f, 0.03f, 1f);
    private static readonly Vector2 SelectedOutlineDistance = new Vector2(9f, 9f);
    private static readonly Vector2 DefaultOutlineDistance = new Vector2(4f, 4f);
    #endregion

    #region 인스펙터
    [Header("화면")]
    [SerializeField] private GameObject _overlay;
    [SerializeField] private GameObject _slotWindow;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _resultText;
    [SerializeField] private Image[] _reelFrames;
    [SerializeField] private Image[] _reelIcons;
    [SerializeField] private RectTransform[] _reelContents;
    [SerializeField] private Button _stopButton;
    [SerializeField] private TMP_Text _stopButtonText;
    [SerializeField] private Button _confirmButton;

    [Header("보상")]
    [SerializeField] private CDataSO_Object_Item[] _items;
    [SerializeField] private CItemBoard _itemBoard;
    #endregion

    #region 내부변수
    private readonly bool[] _isSpinning = new bool[ReelCount];
    private readonly int[] _resultItems = new int[ReelCount];
    private bool _isOpen;
    private bool _isStopping;
    private bool _isWaitingConfirm;
    private Coroutine _stopRoutine;
    private float _iconTimer; 
    #endregion

    public event Action OnSlotMachineClosed;

    /// <summary>
    /// 슬롯 화면을 띄우고 회전을 시작
    /// </summary>
    public bool ShowSlotMachine()
    {
        if (!HasSetup())
        {
            return false;
        }

        gameObject.SetActive(true);
        _overlay.SetActive(true);
        _slotWindow.SetActive(true);
        transform.SetAsLastSibling();
        _isOpen = true;
        _isStopping = false;
        _isWaitingConfirm = false;
        _iconTimer = 0f;
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.BattleRouletteSpin, 1f, true);
        }
        _stopButton.interactable = true;
        _stopButton.gameObject.SetActive(true);
        _confirmButton.gameObject.SetActive(false);
        _stopButtonText.text = "멈추기";
        _titleText.text = "아이템 뽑기";
        _resultText.text = "멈추기를 눌러 보상을 확인하세요";
        SetFrames(false);
        StartSpin();
        return true;
    }

    /// <summary>
    /// 슬롯을 순서대로 멈추고 보상을 지급
    /// </summary>
    public void StopSlotMachine()
    {
        if (_isWaitingConfirm)
        {
            ConfirmSlotMachine();
            return;
        }

        if (!_isOpen || _isStopping)
        {
            return;
        }

        _isStopping = true;
        StopSpinSound();
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.BattleRouletteResult);
        }
        _stopButton.interactable = false;
        _stopButtonText.text = "회전 중";
        RollResults();
        _stopRoutine = StartCoroutine(StopRoutine());
    }

    public void Configure(GameObject overlay, GameObject slotWindow, TMP_Text titleText, TMP_Text resultText, Image[] reelFrames, Image[] reelIcons, RectTransform[] reelContents, Button stopButton, TMP_Text stopButtonText, Button confirmButton, CDataSO_Object_Item[] items)
    {
        _overlay = overlay;
        _slotWindow = slotWindow;
        _titleText = titleText;
        _resultText = resultText;
        _reelFrames = reelFrames;
        _reelIcons = reelIcons;
        _reelContents = reelContents;
        _stopButton = stopButton;
        _stopButtonText = stopButtonText;
        _confirmButton = confirmButton;
        _items = items;

        if (_stopButton != null)
        {
            _stopButton.onClick.RemoveListener(StopSlotMachine);
            _stopButton.onClick.AddListener(StopSlotMachine);
        }
        if (_confirmButton != null)
        {
            _confirmButton.onClick.RemoveListener(ConfirmSlotMachine);
            _confirmButton.onClick.AddListener(ConfirmSlotMachine);
        }
    }

    private void OnEnable()
    {
        if (_stopButton != null)
        {
            _stopButton.onClick.RemoveListener(StopSlotMachine);
            _stopButton.onClick.AddListener(StopSlotMachine);
        }
        if (_confirmButton != null)
        {
            _confirmButton.onClick.RemoveListener(ConfirmSlotMachine);
            _confirmButton.onClick.AddListener(ConfirmSlotMachine);
        }

        if (_itemBoard == null)
        {
            _itemBoard = FindFirstObjectByType<CItemBoard>(FindObjectsInactive.Include);
        }
    }

    private void OnDisable()
    {
        if (_stopButton != null)
        {
            _stopButton.onClick.RemoveListener(StopSlotMachine);
        }
        if (_confirmButton != null)
        {
            _confirmButton.onClick.RemoveListener(ConfirmSlotMachine);
        }

        if (_stopRoutine != null)
        {
            StopCoroutine(_stopRoutine);
            _stopRoutine = null;
        }
        StopSpinSound();
    }

    /// <summary>
    /// 보상 확인 후 다음 라운드로 이동
    /// </summary>
    public void ConfirmSlotMachine()
    {
        if (!_isOpen || !_isWaitingConfirm)
        {
            return;
        }

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.UIButton01);
        }

        _isWaitingConfirm = false;
        _isOpen = false;
        _confirmButton.gameObject.SetActive(false);
        _slotWindow.SetActive(false);
        _overlay.SetActive(false);
        OnSlotMachineClosed?.Invoke();
    }

    private void Update()
    {
        if (!_isOpen)
        {
            return;
        }

        _iconTimer += Time.unscaledDeltaTime;
        for (int reel = 0; reel < ReelCount; reel++)
        {
            if (!_isSpinning[reel])
            {
                continue;
            }

            for (int row = 0; row < IconCount; row++)
            {
                Image icon = _reelIcons[reel * IconCount + row];
                RectTransform rect = icon.rectTransform;
                Vector2 pos = rect.anchoredPosition;
                pos.y -= SpinSpeed * Time.unscaledDeltaTime;
                if (pos.y < -IconStep * 2f)
                {
                    pos.y += IconStep * IconCount;
                    icon.sprite = GetBronzeSprite(UnityEngine.Random.Range(0, _items.Length));
                }
                rect.anchoredPosition = pos;
            }
        }

        if (_iconTimer >= 0.08f)
        {
            _iconTimer = 0f;
            for (int reel = 0; reel < ReelCount; reel++)
            {
                if (_isSpinning[reel])
                {
                    Color color = UnityEngine.Random.value > 0.5f ? new Color(1f, 0.76f, 0.18f, 1f) : new Color(0.76f, 0.53f, 0.24f, 1f);
                    SetFrameColor(reel, color);
                }
            }
        }
    }

    private bool HasSetup()
    {
        if (_overlay == null || _slotWindow == null || _titleText == null || _resultText == null || _stopButton == null || _stopButtonText == null || _confirmButton == null || _reelFrames == null || _reelFrames.Length < ReelCount || _reelIcons == null || _reelIcons.Length < ReelCount * IconCount || _reelContents == null || _reelContents.Length < ReelCount || _items == null || _items.Length < 4)
        {
            Debug.LogWarning("[CBattleSlotMachine] 슬롯 화면 또는 4종 아이템 연결 확인", this);
            return false;
        }

        for (int i = 0; i < 4; i++)
        {
            if (_items[i] == null || _items[i].Sprites == null || _items[i].Sprites.Length == 0)
            {
                Debug.LogWarning("[CBattleSlotMachine] 브론즈 아이템 확인", this);
                return false;
            }
        }

        if (_itemBoard == null)
        {
            _itemBoard = FindFirstObjectByType<CItemBoard>(FindObjectsInactive.Include);
        }

        if (_itemBoard == null)
        {
            Debug.LogWarning("[CBattleSlotMachine] 아이템 보드 확인", this);
            return false;
        }

        return true;
    }

    private void StartSpin()
    {
        for (int reel = 0; reel < ReelCount; reel++)
        {
            _isSpinning[reel] = true;
            for (int row = 0; row < IconCount; row++)
            {
                Image icon = _reelIcons[reel * IconCount + row];
                icon.rectTransform.anchoredPosition = new Vector2(0f, (2 - row) * IconStep);
                icon.sprite = GetBronzeSprite(UnityEngine.Random.Range(0, _items.Length));
            }
        }
    }

    private void RollResults()
    {
        for (int i = 0; i < ReelCount; i++)
        {
            _resultItems[i] = UnityEngine.Random.Range(0, 4);
        }
    }

    private IEnumerator StopRoutine()
    {
        for (int reel = 0; reel < ReelCount; reel++)
        {
            _isSpinning[reel] = false;
            StopReel(reel, _resultItems[reel]);
            if (reel < ReelCount - 1)
            {
                yield return new WaitForSecondsRealtime(StopDelay);
            }
        }

        int rewardItem = GetRewardItem(out int rewardLevel);
        if (rewardLevel == 1)
        {
            yield return StartCoroutine(ShowBonusSelection(rewardItem));
        }

        bool placed = GiveReward(rewardItem, rewardLevel);
        _titleText.text = "보상 획득";
        _resultText.text = placed ? $"{GetGradeName(rewardLevel)} 등급 {GetItemName(rewardItem)} 획득" : $"{GetGradeName(rewardLevel)} 등급 {GetItemName(rewardItem)} · 대기석이 가득 차 보상 미지급";
        _stopButton.gameObject.SetActive(false);
        _confirmButton.gameObject.SetActive(true);
        _isWaitingConfirm = true;
        _stopRoutine = null;
    }

    private void StopReel(int reel, int itemIndex)
    {
        for (int row = 0; row < IconCount; row++)
        {
            Image icon = _reelIcons[reel * IconCount + row];
            icon.rectTransform.anchoredPosition = new Vector2(0f, (2 - row) * IconStep);
        }

        _reelIcons[reel * IconCount + 2].sprite = GetBronzeSprite(itemIndex);
        //SetFrameColor(reel, new Color(0.71f, 0.42f, 0.22f, 1f));
        SetFrameColor(reel, new Color(0.76f, 0.53f, 0.24f, 1f));
    }

    private int GetRewardItem(out int level)
    {
        int bestItem = _resultItems[0];
        int bestCount = 1;

        for (int i = 0; i < ReelCount; i++)
        {
            int count = 0;
            for (int j = 0; j < ReelCount; j++)
            {
                if (_resultItems[i] == _resultItems[j])
                {
                    count++;
                }
            }

            if (count > bestCount)
            {
                bestCount = count;
                bestItem = _resultItems[i];
            }
        }

        level = bestCount;
        if (bestCount == 1)
        {
            bestItem = _resultItems[UnityEngine.Random.Range(0, ReelCount)];
        }

        return bestItem;
    }

    private IEnumerator ShowBonusSelection(int itemIndex)
    {
        _titleText.text = "최종 선택";
        _resultText.text = "선택 보상이 결정됩니다";
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.BattleRouletteSpin, 1f, true);
        }
        float elapsed = 0f;
        int selected = 0;

        while (elapsed < BonusSpinTime)
        {
            selected = UnityEngine.Random.Range(0, ReelCount);
            SetFrames(false);
            SetFrameColor(selected, SelectedFrameColor, true);
            elapsed += 0.16f;
            yield return new WaitForSecondsRealtime(0.16f);
        }

        StopSpinSound();
        SetFrames(false);
        SetFrameColor(Array.IndexOf(_resultItems, itemIndex), SelectedFrameColor, true);
        _resultText.text = "브론즈 보상 확정";
    }

    private void StopSpinSound()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Stop(AudioKey.BattleRouletteSpin);
        }
    }

    private bool GiveReward(int itemIndex, int level)
    {
        return _itemBoard.TryPlaceItemToBench(_items[itemIndex], level);
    }

    private string GetItemName(int itemIndex)
    {
        return _items[itemIndex].Id switch
        {
            "item_sword" => "소드",
            "item_bow" => "보우",
            "item_armor" => "아머",
            "item_wand" => "완드",
            _ => _items[itemIndex].name
        };
    }

    private static string GetGradeName(int level)
    {
        return level >= 3 ? "골드" : level == 2 ? "실버" : "브론즈";
    }

    private Sprite GetBronzeSprite(int itemIndex)
    {
        return _items[itemIndex].Sprites[0];
    }

    private void SetFrames(bool highlighted)
    {
        for (int i = 0; i < _reelFrames.Length; i++)
        {
            SetFrameColor(i, highlighted ? SelectedFrameColor : new Color(0.76f, 0.53f, 0.24f, 1f), highlighted);
        }
    }

    private void SetFrameColor(int index, Color color, bool selected = false)
    {
        if (_reelFrames == null || index < 0 || index >= _reelFrames.Length || _reelFrames[index] == null)
        {
            return;
        }

        _reelFrames[index].color = new Color(0.35f, 0.23f, 0.12f, 1f);
        Outline outline = _reelFrames[index].GetComponent<Outline>();
        if (outline == null)
        {
            outline = _reelFrames[index].gameObject.AddComponent<Outline>();
        }

        outline.enabled = true;
        outline.effectColor = color;
        outline.effectDistance = selected ? SelectedOutlineDistance : DefaultOutlineDistance;
        outline.useGraphicAlpha = false;
    }
}
