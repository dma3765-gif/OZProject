using TMPro;
using UnityEngine;

/// <summary>
/// 데미지 숫자 하나. 위로 떠오르면서 점점 투명해지고, 끝나면 풀로 돌아가 다시 쓰인다.
/// ㄴ 유닛의 자식이 아니라서 유닛이 죽어서 사라져도 마지막 숫자는 끝까지 보인다.
/// </summary>
public class CDamageText : MonoBehaviour
{
    // 이 비율까지는 또렷하게 보이고, 그 뒤부터 사라지기 시작한다
    private const float FadeStartRatio = 0.5f;

    private static readonly CCodePool<CDamageText> _pool = new CCodePool<CDamageText>("DamageTexts", Create);

    private TextMeshPro _text;
    private Vector3 _start;
    private float _riseHeight;
    private float _duration;
    private float _elapsed;

    /// <summary>
    /// 쉬고 있는 숫자를 꺼내고, 없으면 새로 만든다.
    /// </summary>
    public static CDamageText Get()
    {
        return _pool.Get();
    }

    /// <summary>
    /// 글자 오브젝트를 새로 만든다. (풀이 비었을 때만)
    /// </summary>
    private static CDamageText Create(Transform root)
    {
        GameObject go = new GameObject("DamageText", typeof(TextMeshPro));
        go.transform.SetParent(root, false);

        CDamageText damageText = go.AddComponent<CDamageText>();
        damageText._text = go.GetComponent<TextMeshPro>();
        damageText._text.alignment = TextAlignmentOptions.Center;
        damageText._text.enableWordWrapping = false;
        damageText._text.fontStyle = FontStyles.Bold;
        return damageText;
    }

    /// <summary>
    /// 시작 위치에 숫자를 띄운다.
    /// </summary>
    public void Show(Vector3 position, int damage, SDamageTextStyle style)
    {
        _start = position;
        _riseHeight = style.RiseHeight;
        _duration = Mathf.Max(0.1f, style.Duration);
        _elapsed = 0f;

        if (style.Material != null)
        {
            _text.fontSharedMaterial = style.Material;
        }

        _text.fontSize = Mathf.Max(0.1f, style.FontSize);
        _text.color = style.Color;
        _text.sortingOrder = style.SortingOrder;
        _text.text = damage.ToString();   // 정수 그대로 → 소수점이 붙지 않는다

        transform.position = position;
        gameObject.SetActive(true);
    }

    /// <summary>
    /// 떠오르기 / 흐려지기를 진행하고, 시간이 다 되면 풀로 돌려보낸다.
    /// </summary>
    private void Update()
    {
        _elapsed += Time.deltaTime;

        float ratio = Mathf.Clamp01(_elapsed / _duration);

        // 처음엔 빠르게, 갈수록 천천히 떠오른다
        float rise = 1f - (1f - ratio) * (1f - ratio);
        transform.position = _start + Vector3.up * (_riseHeight * rise);
        _text.alpha = 1f - Mathf.InverseLerp(FadeStartRatio, 1f, ratio);

        if (ratio >= 1f)
        {
            _pool.Release(this);
        }
    }
}
