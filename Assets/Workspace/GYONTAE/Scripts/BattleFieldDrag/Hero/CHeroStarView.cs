using UnityEngine;

/// <summary>
/// 영웅 머리 위 별 배지 표시. 레벨마다 배지 그림 하나를 보여 준다.
/// ㄴ 배지 그림에 별 개수와 색이 들어 있다. (1: 동 1개, 2: 동 2개, 3: 은 1개, 4: 은 2개, 5: 금 1개, 6: 금 2개)
/// </summary>
[RequireComponent(typeof(CHero))]
public class CHeroStarView : MonoBehaviour
{
    // 별 정렬 순서 = 영웅 정렬 순서 + 이 값 → 항상 영웅 위에 보인다
    private const int SortingOffset = 1;

    [Header("참조")]
    [SerializeField] private SpriteRenderer _heroRenderer;

    [Header("레벨별 배지 (0번 = 1레벨)")]
    [SerializeField] private Sprite[] _levelSprites;

    [Header("배치")]
    [SerializeField] private float _starSize = 0.45f;     // 배지 높이 (영웅 로컬 단위)
    [SerializeField] private float _topMargin = 0.62f;    // 영웅 그림 윗변에서 배지 중앙 아래까지 여백

    private SpriteRenderer _badge;
    private CHero _hero;
    private CHeroHeadLayout _headLayout;   // 머리 위 표시 시작 높이 (없으면 그림 윗변)

    /// <summary>
    /// 영웅 렌더러를 찾고 배지 렌더러를 미리 만들어 둔다.
    /// </summary>
    private void Awake()
    {
        if (_heroRenderer == null)
        {
            _heroRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        _hero = GetComponent<CHero>();
        _headLayout = GetComponent<CHeroHeadLayout>();
        _starSize = Mathf.Max(0.01f, _starSize);
        CreateBadge();
    }

    /// <summary>
    /// 드래그 / 줄 이동으로 영웅 정렬 순서가 바뀌어도 배지가 항상 위에 보이게 맞춘다.
    /// </summary>
    private void LateUpdate()
    {
        if (_heroRenderer == null || _badge == null)
        {
            return;
        }

        _badge.sortingLayerID = _heroRenderer.sortingLayerID;
        _badge.sortingOrder = _heroRenderer.sortingOrder + SortingOffset;
        _badge.transform.localPosition = new Vector3(0f, GetBadgeY(), 0f);
    }

    /// <summary>
    /// 레벨에 맞는 배지로 바꾼다. 레벨이 목록보다 크면 마지막 배지를 쓴다.
    /// </summary>
    public void SetLevel(int level)
    {
        if (_badge == null)
        {
            return;
        }

        Sprite sprite = GetLevelSprite(Mathf.Max(1, level));
        _badge.gameObject.SetActive(sprite != null);

        if (sprite == null)
        {
            return;
        }

        _badge.sprite = sprite;
        Layout(sprite, 1f);
    }

    /// <summary>
    /// 배지 자리에 연출용 그림을 잠시 보여 준다. SetLevel 을 부르면 원래 배지로 돌아온다.
    /// ㄴ sizeRatio : 배지 높이 대비 그림 높이 (그림에 투명 여백이 있으면 1 보다 크게)
    /// </summary>
    public void ShowFrame(Sprite frame, float sizeRatio)
    {
        if (_badge == null || frame == null)
        {
            return;
        }

        _badge.sprite = frame;
        Layout(frame, sizeRatio);
    }

    /// <summary>
    /// 배지 렌더러를 자식으로 만든다. (풀 재사용 시 다시 만들지 않음)
    /// </summary>
    private void CreateBadge()
    {
        if (_badge != null)
        {
            return;
        }

        GameObject badge = new GameObject("StarBadge");
        badge.transform.SetParent(transform, false);
        _badge = badge.AddComponent<SpriteRenderer>();
        badge.SetActive(false);
    }

    /// <summary>
    /// 레벨에 맞는 배지 그림. 없으면 null
    /// </summary>
    private Sprite GetLevelSprite(int level)
    {
        if (_levelSprites == null || _levelSprites.Length == 0)
        {
            return null;
        }

        return _levelSprites[Mathf.Clamp(level - 1, 0, _levelSprites.Length - 1)];
    }

    /// <summary>
    /// 배지를 영웅 머리 위 가운데에 놓는다. 그림 원본 크기와 상관없이 _starSize * sizeRatio 높이로 맞춘다.
    /// </summary>
    private void Layout(Sprite sprite, float sizeRatio)
    {
        float scale = _starSize * sizeRatio / sprite.bounds.size.y;

        _badge.transform.localScale = Vector3.one * scale;
        _badge.transform.localPosition = new Vector3(0f, GetBadgeY(), 0f);
    }

    /// <summary>
    /// 배지 중앙 높이 (영웅 로컬). 머리 위 표시 시작 높이 기준 (_topMargin 이 아이템 칸 줄을 건너뛴다)
    /// </summary>
    private float GetBadgeY()
    {
        float baseY = _headLayout != null ? _headLayout.HeadBase : _hero.VisualTop;
        return baseY + _topMargin + _starSize * 0.5f;
    }
}
