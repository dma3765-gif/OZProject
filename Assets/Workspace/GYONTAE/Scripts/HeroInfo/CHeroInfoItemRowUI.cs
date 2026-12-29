using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 아이템 정보 한 칸. (영웅 정보창의 장착 아이템 줄 / 아이템 정보창) 아이콘 / 이름 / 티어 / 스탯 보너스(%)와 빼기 버튼을 표시한다.
/// ㄴ 보너스 값은 전투 계산(CHeroCombat)과 같게 아이템 스탯에 레벨 배율을 적용한 비율이다.
/// </summary>
public class CHeroInfoItemRowUI : MonoBehaviour
{
    // 빼기 버튼 클릭 → 실제 해제는 정보창을 연 쪽이 처리
    public event Action<CHeroInfoItemRowUI> OnUnequipClicked;

    [Header("표시")]
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _tierText;
    [SerializeField] private TMP_Text _statText;

    [Header("빼기")]
    [SerializeField] private Button _unequipButton;

    // 보너스 문구 조립용 → 매번 새로 만들지 않게
    private readonly StringBuilder _builder = new StringBuilder();

    /// <summary>
    /// 빼기 버튼을 연결한다.
    /// </summary>
    private void OnEnable()
    {
        if (_unequipButton != null)
        {
            _unequipButton.onClick.AddListener(HandleUnequipButton);
        }
    }

    /// <summary>
    /// 빼기 버튼 연결을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_unequipButton != null)
        {
            _unequipButton.onClick.RemoveListener(HandleUnequipButton);
        }
    }

    /// <summary>
    /// 아이템 정보를 채우고 줄을 켠다. 빼기 버튼은 장착 중일 때만 보이고, canUnequip 이 false 면 누를 수 없다.
    /// </summary>
    public void Show(CItem item, bool canUnequip)
    {
        gameObject.SetActive(true);

        if (_unequipButton != null)
        {
            _unequipButton.gameObject.SetActive(item.IsEquipped);
            _unequipButton.interactable = canUnequip;
        }

        CDataSO_Object_Item data = item.Data;

        if (_icon != null)
        {
            Sprite sprite = CItem.GetLevelSprite(data, item.Level);
            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
        }

        SetText(_nameText, data.Id);
        SetText(_tierText, $"{item.Level}티어");
        SetText(_statText, BuildStatText(CLevelStat.ApplyItem(data.StatData, data.Multiply, item.Level)));
    }

    /// <summary>
    /// 빈 슬롯이면 줄을 숨긴다.
    /// </summary>
    public void Clear()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 빼기 버튼 클릭을 밖으로 알린다.
    /// </summary>
    private void HandleUnequipButton()
    {
        OnUnequipClicked?.Invoke(this);
    }

    /// <summary>
    /// 0 이 아닌 보너스만 "공격력 +30%" 형식으로 줄바꿈해 잇는다.
    /// </summary>
    private string BuildStatText(SStatData ratio)
    {
        _builder.Clear();
        AppendRatio("체력", ratio.Hp);
        AppendRatio("공격력", ratio.Attack);
        AppendRatio("마법력", ratio.Magic);
        AppendRatio("방어력", ratio.Defense);
        AppendRatio("마법 방어", ratio.MagicDefense);
        AppendRatio("공격 속도", ratio.AttackSpeed);
        return _builder.ToString();
    }

    /// <summary>
    /// 보너스 한 줄을 붙인다. 0 이면 건너뛴다.
    /// </summary>
    private void AppendRatio(string label, float ratio)
    {
        if (Mathf.Approximately(ratio, 0f))
        {
            return;
        }

        if (_builder.Length > 0)
        {
            _builder.Append('\n');
        }

        _builder.Append(label).Append(ratio > 0f ? " +" : " ").Append(Mathf.RoundToInt(ratio * 100f)).Append('%');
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
