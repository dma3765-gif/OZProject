using UnityEngine;

/// <summary>
/// 기절한 유닛의 머리 위에 별이 빙글빙글 도는 그림을 띄운다. 기절이 풀리면 사라진다.
/// ㄴ 체력바 아래(자식)에 붙이므로 유닛이 쓰러지거나 전투가 끝나면 체력바와 같이 숨는다.
/// </summary>
[RequireComponent(typeof(CBattleUnitBase))]
[RequireComponent(typeof(CUnitHpBar))]
public class CUnitStunView : MonoBehaviour
{
    [Header("그림 (재생 순서대로)")]
    [SerializeField] private Sprite[] _frames;

    [Header("모양 / 시간 (월드 단위)")]
    [SerializeField] private float _size = 1f;              // 그림 한 장의 높이
    [SerializeField] private float _gap = 0.18f;            // 체력바 윗변에서 별 가운데까지 거리
    [SerializeField] private float _loopSeconds = 0.6f;     // 한 바퀴 도는 시간 (초)

    private CBattleUnitBase _unit;
    private CUnitHpBar _hpBar;
    private SpriteRenderer _stars;
    private float _elapsed;

    /// <summary>
    /// 유닛과 체력바를 캐싱하고 값을 보정한다.
    /// </summary>
    private void Awake()
    {
        _unit = GetComponent<CBattleUnitBase>();
        _hpBar = GetComponent<CUnitHpBar>();
        _size = Mathf.Max(0.01f, _size);
        _loopSeconds = Mathf.Max(0.01f, _loopSeconds);
    }

    /// <summary>
    /// 체력바가 Awake 에서 만들어진 뒤 그 위에 별을 만든다.
    /// </summary>
    private void Start()
    {
        CreateStars();
    }

    /// <summary>
    /// 기절 중이면 별을 돌리고, 아니면 숨긴다.
    /// </summary>
    private void LateUpdate()
    {
        if (_stars == null)
        {
            return;
        }

        bool isStunned = _unit.IsStunned;

        if (_stars.enabled != isStunned)
        {
            _stars.enabled = isStunned;
            _stars.sortingLayerID = _hpBar.SortingLayerId;
            _elapsed = 0f;
        }

        if (!isStunned)
        {
            return;
        }

        _elapsed += Time.deltaTime;
        _stars.sprite = CSpriteFrames.Get(_frames, Mathf.Repeat(_elapsed / _loopSeconds, 1f));
    }

    /// <summary>
    /// 체력바 루트 아래, 체력바 바로 위에 별 렌더러를 만든다. 그림이 없으면 만들지 않는다.
    /// </summary>
    private void CreateStars()
    {
        Sprite first = CSpriteFrames.Get(_frames, 0f);

        if (first == null || _hpBar.Root == null)
        {
            return;
        }

        GameObject stars = new GameObject("StunStars");
        stars.transform.SetParent(_hpBar.Root, false);
        stars.transform.localPosition = new Vector3(0f, _hpBar.Height * 0.5f + _gap, 0f);
        stars.transform.localScale = Vector3.one * (_size / first.bounds.size.y);

        _stars = stars.AddComponent<SpriteRenderer>();
        _stars.sprite = first;
        _stars.sortingOrder = _hpBar.SortingOrder;
        _stars.enabled = false;
    }
}
