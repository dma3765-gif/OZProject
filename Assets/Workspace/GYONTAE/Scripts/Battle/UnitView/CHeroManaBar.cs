using UnityEngine;

/// <summary>
/// 영웅 체력바 바로 아래 마나바. 마나가 차는 만큼 늘어나고, 가득 차면 밝게 바뀐다.
/// ㄴ 체력바 루트 아래에 붙어서 위치 / 크기 / 표시 여부를 체력바와 함께 따라간다.
/// ㄴ 최대 마나가 없는 영웅(주기로 스킬을 쓰는 영웅)은 숨긴다.
/// </summary>
[RequireComponent(typeof(CHeroCombat))]
[RequireComponent(typeof(CUnitHpBar))]
public class CHeroManaBar : MonoBehaviour
{
    [Header("모양 (월드 단위)")]
    [SerializeField] private float _height = 0.07f;
    [SerializeField] private float _gap = 0.01f;               // 체력바와 마나바 사이 간격

    [Header("색")]
    [SerializeField] private Color _fillColor = new Color(0.25f, 0.55f, 1f, 1f);
    [SerializeField] private Color _fullColor = new Color(0.55f, 0.85f, 1f, 1f);   // 가득 찼을 때 (스킬 대기)
    [SerializeField] private Color _backColor = new Color(0.08f, 0.08f, 0.1f, 0.85f);

    private CHeroCombat _combat;
    private CUnitHpBar _hpBar;
    private Transform _root;
    private SpriteRenderer _back;
    private SpriteRenderer _fill;
    private float _shownRatio = -1f;    // 마지막으로 그린 비율 → 바뀌었을 때만 막대를 다시 맞춘다

    /// <summary>
    /// 전투 / 체력바 컴포넌트를 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _combat = GetComponent<CHeroCombat>();
        _hpBar = GetComponent<CUnitHpBar>();
        _height = Mathf.Max(0.01f, _height);
    }

    /// <summary>
    /// 체력바가 Awake 에서 만들어진 뒤 그 아래에 마나바를 만든다.
    /// </summary>
    private void Start()
    {
        CreateBar();
    }

    /// <summary>
    /// 마나 비율에 맞춰 막대 길이 / 색을 갱신한다.
    /// </summary>
    private void LateUpdate()
    {
        if (_root == null)
        {
            return;
        }

        bool usesMana = _combat.MaxMana > 0f;

        if (_root.gameObject.activeSelf != usesMana)
        {
            _root.gameObject.SetActive(usesMana);
        }

        if (!usesMana || !_hpBar.Root.gameObject.activeInHierarchy)
        {
            return;
        }

        SyncSortingLayer();

        float ratio = Mathf.Clamp01(_combat.Mana / _combat.MaxMana);

        if (ratio == _shownRatio)
        {
            return;
        }

        _shownRatio = ratio;

        float border = _hpBar.Border;
        float innerWidth = _hpBar.Width - border * 2f;
        float innerHeight = Mathf.Max(0.001f, _height - border * 2f);

        _fill.transform.localPosition = new Vector3(-innerWidth * 0.5f + innerWidth * ratio * 0.5f, 0f, 0f);
        _fill.transform.localScale = new Vector3(innerWidth * ratio, innerHeight, 1f);
        _fill.color = ratio >= 1f ? _fullColor : _fillColor;
    }

    /// <summary>
    /// 정렬 레이어를 체력바(= 유닛 그림)와 같게 맞춘다.
    /// </summary>
    private void SyncSortingLayer()
    {
        int layerId = _hpBar.SortingLayerId;

        if (_back.sortingLayerID == layerId)
        {
            return;
        }

        _back.sortingLayerID = layerId;
        _fill.sortingLayerID = layerId;
    }

    /// <summary>
    /// 체력바 루트 아래, 체력바 바로 밑에 배경 / 채움 렌더러를 만든다.
    /// </summary>
    private void CreateBar()
    {
        if (_hpBar.Root == null)
        {
            return;
        }

        GameObject root = new GameObject("ManaBar");
        _root = root.transform;
        _root.SetParent(_hpBar.Root, false);
        _root.localPosition = new Vector3(0f, -(_hpBar.Height * 0.5f + _gap + _height * 0.5f), 0f);

        _back = CSquareSprite.CreateRenderer(_root, "Back", _backColor, _hpBar.SortingOrder);
        _fill = CSquareSprite.CreateRenderer(_root, "Fill", _fillColor, _hpBar.SortingOrder + 2);

        // 배경은 크기가 바뀌지 않는다
        _back.transform.localScale = new Vector3(_hpBar.Width, _height, 1f);
    }
}
