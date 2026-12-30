using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 영웅 / 몬스터 정보창. 데이터를 받아 이름 / 스탯 / 체력 / 스킬을 표시한다.
/// ㄴ 전투 씬에서는 보드 위 영웅을 받아 레벨 / 장착 아이템 / 판매 버튼까지 표시한다.
/// ㄴ 몬스터는 같은 창을 쓰되 아이템 / 판매를 숨긴다.
/// ㄴ 데이터에 없는 항목(표시 이름)은 Id 로 대신한다.
/// </summary>
public class CHeroInfoPanelUI : MonoBehaviour, IInfoPanel
{
    // 아직 바 숫자를 보여 준 적이 없는 상태
    private static readonly Vector2Int NothingShown = new Vector2Int(-1, -1);

    // 판매 버튼 클릭 → 실제 판매는 창을 연 쪽(CBattleHeroInfoOpener)이 처리
    public event Action OnSellClicked;

    // 아이템 빼기 버튼 클릭 (슬롯 번호) → 실제 해제는 창을 연 쪽이 처리
    public event Action<int> OnUnequipClicked;

    [Header("머리")]
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private Image _portrait;

    [Header("스탯")]
    [SerializeField] private TMP_Text _attackText;
    [SerializeField] private TMP_Text _magicText;
    [SerializeField] private TMP_Text _attackSpeedText;
    [SerializeField] private TMP_Text _hpText;             // 현재 체력 / 최대 체력
    [SerializeField] private Image _hpFill;                // 체력 비율만큼 가로로 채운다 (전투 밖에서는 가득)
    [SerializeField] private TMP_Text _manaText;           // 현재 마나 / 최대 마나 (마나를 안 쓰는 영웅은 "-")
    [SerializeField] private Image _manaFill;              // 마나 비율만큼 가로로 채운다 (전투 밖에서는 시작 마나 기준)

    [Header("스킬")]
    [SerializeField] private Image _skillIcon;
    [SerializeField] private TMP_Text _skillNameText;
    [SerializeField] private TMP_Text _tierText;
    [SerializeField] private TMP_Text _descriptionText;

    // 설명이 상자보다 길면 스크롤로 내려 본다
    [SerializeField] private ScrollRect _descriptionScroll;

    [Header("장착 아이템")]
    [SerializeField] private GameObject _itemRoot;              // 아이템 목록 전체 (장착 아이템이 없으면 숨김)
    [SerializeField] private CHeroInfoItemRowUI[] _itemRows;    // 슬롯 순서대로 한 줄씩

    [Header("판매")]
    [SerializeField] private Button _sellButton;
    [SerializeField] private TMP_Text _sellPriceText;
    [SerializeField] private string _sellLabelFormat = "판매 (은화 +{0})";

    [Header("닫기")]
    [SerializeField] private Button _closeButton;

    [Header("위치 (전투 씬)")]
    [SerializeField] private float _sideGap = 10f;      // 클릭한 캐릭터와 창 사이 간격 (캔버스 단위)

    [Header("표시 값")]
    [SerializeField] private int _level = 1;            // 메인 화면처럼 레벨 정보가 없을 때 표시할 레벨
    [SerializeField] private string _noSkillLabel = "스킬 없음";

    // 지금 보이는 체력 / 마나 숫자 (현재, 최대)
    private Vector2Int _shownHp = NothingShown;
    private Vector2Int _shownMana = NothingShown;

    /// <summary>
    /// 닫기 / 판매 / 아이템 빼기 버튼을 연결한다.
    /// </summary>
    private void OnEnable()
    {
        for (int i = 0; _itemRows != null && i < _itemRows.Length; i++)
        {
            if (_itemRows[i] != null)
            {
                _itemRows[i].OnUnequipClicked += HandleRowUnequip;
            }
        }

        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(Hide);
        }

        if (_sellButton != null)
        {
            _sellButton.onClick.AddListener(HandleSellButton);
        }
    }

    /// <summary>
    /// 닫기 / 판매 / 아이템 빼기 버튼 연결을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        for (int i = 0; _itemRows != null && i < _itemRows.Length; i++)
        {
            if (_itemRows[i] != null)
            {
                _itemRows[i].OnUnequipClicked -= HandleRowUnequip;
            }
        }

        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveListener(Hide);
        }

        if (_sellButton != null)
        {
            _sellButton.onClick.RemoveListener(HandleSellButton);
        }
    }

    /// <summary>
    /// 영웅 데이터만으로 창을 연다. (메인 화면 — 기본 스탯, 아이템 / 판매 없음)
    /// </summary>
    public void Show(CDataSO_Object_Player data)
    {
        if (data == null)
        {
            return;
        }

        Open();
        ShowBase(data.Id, data.Sprite, data.Skill, _level, data.StatData);
        ShowItems(null, false);
        SetSell(false, false, 0);
    }

    /// <summary>
    /// 보드 위 영웅으로 창을 연다. (전투 씬 — 레벨 / 아이템 적용 스탯, 장착 아이템 + 빼기, 판매 버튼)
    /// </summary>
    public void ShowHero(CHero hero, SStatData stat, bool canSell, int sellPrice, bool canUnequip)
    {
        if (hero == null || hero.Data == null)
        {
            return;
        }

        Open();
        ShowBase(hero.Data.Id, hero.Data.Sprite, hero.Data.Skill, hero.Level, stat);
        ShowItems(hero.GetComponent<CHeroItemSlots>(), canUnequip);
        SetSell(true, canSell, sellPrice);
    }

    /// <summary>
    /// 몬스터로 창을 연다. (전투 씬 — 레벨 / 악마의 제안이 적용된 스탯, 아이템 / 판매 없음)
    /// </summary>
    public void ShowMonster(CMonster monster)
    {
        if (monster == null || monster.Data == null)
        {
            return;
        }

        Open();
        CDataSO_Object_Enemy data = monster.Data;
        ShowBase(data.DisplayText, data.Sprite, data.Skill, monster.Level, monster.Stat);
        SetHp(monster.Hp, monster.MaxHp);

        // 몬스터는 마나를 쓰지 않는다
        SetMana(0f, 0f);
        ShowItems(null, false);
        SetSell(false, false, 0);
    }

    /// <summary>
    /// 창을 화면 영역(클릭한 캐릭터)의 왼쪽에 붙인다. 아이템 목록이 켜져 있으면 그 너비까지 비켜 준다.
    /// </summary>
    public void PlaceBeside(Rect screenRect)
    {
        RectTransform panel = (RectTransform)transform;
        float width = panel.rect.width;

        if (_itemRoot != null && _itemRoot.activeSelf)
        {
            // 아이템 목록은 창 오른쪽 바깥에 붙어 있다
            RectTransform items = (RectTransform)_itemRoot.transform;
            width = Mathf.Max(width, items.localPosition.x + items.rect.xMax - panel.rect.xMin);
        }

        CPanelPlacement.PlaceBeside(panel, width, screenRect, _sideGap);
    }

    /// <summary>
    /// 창을 닫는다.
    /// </summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 창을 켜고 맨 앞으로 올린다.
    /// </summary>
    private void Open()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    /// <summary>
    /// 체력 바를 current / max 비율만큼 채우고 글자를 넣는다.
    /// ㄴ 전투 중에는 정보창을 연 쪽이 매 프레임 현재 체력으로 부른다.
    /// </summary>
    public void SetHp(float current, float max)
    {
        SetFill(_hpFill, max > 0f ? current / max : 0f);
        SetBarText(_hpText, current, max, ref _shownHp);
    }

    /// <summary>
    /// 마나 바를 current / max 비율만큼 채우고 글자를 넣는다. 최대 마나가 없으면(시간마다 스킬) 비우고 "-"
    /// ㄴ 전투 중에는 정보창을 연 쪽이 매 프레임 현재 마나로 부른다.
    /// </summary>
    public void SetMana(float current, float max)
    {
        bool usesMana = max > 0f;

        SetFill(_manaFill, usesMana ? current / max : 0f);

        if (!usesMana)
        {
            _shownMana = NothingShown;
            SetText(_manaText, "-");
            return;
        }

        SetBarText(_manaText, current, max, ref _shownMana);
    }

    /// <summary>
    /// 이름 / 레벨 / 스탯 / 초상화 / 스킬을 채운다.
    /// </summary>
    private void ShowBase(string displayName, Sprite sprite, CDataSO_Object_Skill skill, int level, SStatData stat)
    {
        SetText(_levelText, level.ToString());
        SetText(_nameText, displayName);
        SetText(_attackText, Mathf.RoundToInt(stat.Attack).ToString());
        SetText(_magicText, Mathf.RoundToInt(stat.Magic).ToString());
        SetText(_attackSpeedText, stat.AttackSpeed.ToString("0.00"));
        SetHp(stat.Hp, stat.Hp);
        SetMana(stat.MpStart, stat.MpMax);

        if (_portrait != null)
        {
            _portrait.sprite = sprite;
            _portrait.enabled = sprite != null;
        }

        ShowSkill(skill, sprite, level, stat);
    }

    /// <summary>
    /// 스킬 아이콘 / 이름 / 티어 / 설명을 채운다. 스킬이 없으면 없음 표시
    /// </summary>
    private void ShowSkill(CDataSO_Object_Skill skill, Sprite sprite, int level, SStatData stat)
    {
        if (_skillIcon != null)
        {
            // 아이콘이 없는 스킬은 캐릭터 그림으로 대신한다
            Sprite icon = skill != null && skill.Icon != null ? skill.Icon : sprite;

            _skillIcon.sprite = icon;
            _skillIcon.enabled = skill != null && icon != null;
        }

        if (skill == null)
        {
            SetText(_skillNameText, _noSkillLabel);
            SetText(_tierText, "");
            ShowDescription("");
            return;
        }

        SetText(_skillNameText, skill.DisplayName);
        SetText(_tierText, $"{level}티어");
        ShowDescription(CSkillDescription.Build(skill, stat, level));
    }

    /// <summary>
    /// 스킬 설명을 채운다. 내용이 바뀌었을 때만 스크롤을 맨 위로 되돌린다. (같은 영웅 갱신 중에는 보던 위치 유지)
    /// </summary>
    private void ShowDescription(string text)
    {
        if (_descriptionText != null && _descriptionText.text == text)
        {
            return;
        }

        SetText(_descriptionText, text);

        if (_descriptionScroll == null || _descriptionScroll.content == null)
        {
            return;
        }

        _descriptionScroll.StopMovement();
        _descriptionScroll.content.anchoredPosition = Vector2.zero;
    }

    /// <summary>
    /// 장착 아이템을 슬롯 순서대로 한 줄씩 채운다. 하나도 없으면 목록을 숨긴다.
    /// </summary>
    private void ShowItems(CHeroItemSlots slots, bool canUnequip)
    {
        int shown = 0;

        if (_itemRows != null)
        {
            for (int i = 0; i < _itemRows.Length; i++)
            {
                if (_itemRows[i] == null)
                {
                    continue;
                }

                CItem item = slots != null ? slots.GetItem(i) : null;

                if (item == null || item.Data == null)
                {
                    _itemRows[i].Clear();
                    continue;
                }

                _itemRows[i].Show(item, canUnequip);
                shown++;
            }
        }

        if (_itemRoot != null)
        {
            _itemRoot.SetActive(shown > 0);
        }
    }

    /// <summary>
    /// 판매 버튼 표시 / 누를 수 있는지 / 가격 문구를 정한다.
    /// </summary>
    private void SetSell(bool visible, bool interactable, int price)
    {
        if (_sellButton == null)
        {
            return;
        }

        _sellButton.gameObject.SetActive(visible);
        _sellButton.interactable = interactable;
        SetText(_sellPriceText, string.Format(_sellLabelFormat, price));
    }

    /// <summary>
    /// 판매 버튼 클릭을 밖으로 알린다.
    /// </summary>
    private void HandleSellButton()
    {
        OnSellClicked?.Invoke();
    }

    /// <summary>
    /// 아이템 줄의 빼기 클릭을 슬롯 번호로 바꿔 밖으로 알린다. (줄 순서 = 슬롯 순서)
    /// </summary>
    private void HandleRowUnequip(CHeroInfoItemRowUI row)
    {
        int index = Array.IndexOf(_itemRows, row);

        if (index >= 0)
        {
            OnUnequipClicked?.Invoke(index);
        }
    }

    /// <summary>
    /// 채움 이미지의 오른쪽 앵커를 비율 위치로 옮긴다 → 왼쪽부터 비율만큼 채워진다. 0 이면 숨김
    /// </summary>
    private static void SetFill(Image fill, float ratio)
    {
        if (fill == null)
        {
            return;
        }

        ratio = Mathf.Clamp01(ratio);

        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMax = new Vector2(ratio, fillRect.anchorMax.y);
        fill.enabled = ratio > 0f;
    }

    /// <summary>
    /// 바 글자를 "현재 / 최대" 로 넣는다. 보이는 숫자가 그대로면 글자를 새로 만들지 않는다.
    /// </summary>
    private static void SetBarText(TMP_Text text, float current, float max, ref Vector2Int shown)
    {
        Vector2Int value = new Vector2Int(Mathf.RoundToInt(current), Mathf.RoundToInt(max));

        if (value == shown)
        {
            return;
        }

        shown = value;
        SetText(text, $"{value.x} / {value.y}");
    }

    /// <summary>
    /// 텍스트가 연결되어 있을 때만 값을 넣는다.
    /// </summary>
    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }
}
