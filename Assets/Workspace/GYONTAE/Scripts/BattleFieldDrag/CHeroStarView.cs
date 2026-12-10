using UnityEngine;

/// <summary>
/// 영웅 머리 위 별 표시. 2성 단위로 별 색이 바뀐다. (1~2: 동, 3~4: 은, 5~6: 금)
/// </summary>
public class CHeroStarView : MonoBehaviour
{
    // 별 색 하나에 들어가는 별 개수 → 이 개수를 넘으면 다음 색으로 바뀐다
    private const int StarsPerTier = 2;

    // 별 정렬 순서 = 영웅 정렬 순서 + 이 값 → 항상 영웅 위에 보인다
    private const int SortingOffset = 1;

    [Header("참조")]
    [SerializeField] private SpriteRenderer _heroRenderer;

    [Header("별 스프라이트 (색 순서: 동 → 은 → 금)")]
    [SerializeField] private Sprite[] _tierSprites;

    [Header("배치")]
    [SerializeField] private float _starSize = 0.45f;     // 별 한 개 높이 (영웅 로컬 단위)
    [SerializeField] private float _starSpacing = 0.05f;  // 별 사이 간격
    [SerializeField] private float _topMargin = 0.1f;     // 영웅 스프라이트 위쪽 여백

    private SpriteRenderer[] _stars;
    private CHero _hero;

    /// <summary>
    /// 영웅 렌더러를 찾고 별 렌더러를 미리 만들어 둡니다.
    /// </summary>
    private void Awake()
    {
        if (_heroRenderer == null)
        {
            _heroRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        _hero = GetComponent<CHero>();
        _starSize = Mathf.Max(0.01f, _starSize);
        CreateStars();
    }

    /// <summary>
    /// 드래그 / 줄 이동으로 영웅 정렬 순서가 바뀌어도 별이 항상 위에 보이게 맞춥니다.
    /// </summary>
    private void LateUpdate()
    {
        if (_heroRenderer == null || _stars == null)
        {
            return;
        }

        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i].sortingLayerID = _heroRenderer.sortingLayerID;
            _stars[i].sortingOrder = _heroRenderer.sortingOrder + SortingOffset;
        }
    }

    /// <summary>
    /// 레벨에 맞게 별 개수와 색을 바꾼다.
    /// </summary>
    public void SetLevel(int level)
    {
        level = Mathf.Max(1, level);

        if (_stars == null)
        {
            return;
        }

        // 1~2 → 동, 3~4 → 은, 5~6 → 금
        int tier = (level - 1) / StarsPerTier;
        // 색 안에서 별 개수 1~2
        int count = (level - 1) % StarsPerTier + 1;
        Sprite sprite = GetTierSprite(tier);

        for (int i = 0; i < _stars.Length; i++)
        {
            bool isVisible = i < count && sprite != null;
            _stars[i].gameObject.SetActive(isVisible);

            if (!isVisible)
            {
                continue;
            }

            _stars[i].sprite = sprite;
        }

        Layout(count, sprite);
    }

    /// <summary>
    /// 별 렌더러(색 하나당 최대 개수만큼)를 자식으로 만든다. (풀 재사용 시 다시 만들지 않음)
    /// </summary>
    private void CreateStars()
    {
        if (_stars != null)
        {
            return;
        }

        _stars = new SpriteRenderer[StarsPerTier];

        for (int i = 0; i < _stars.Length; i++)
        {
            GameObject star = new GameObject($"Star_{i}");
            star.transform.SetParent(transform, false);
            _stars[i] = star.AddComponent<SpriteRenderer>();
            star.SetActive(false);
        }
    }

    /// <summary>
    /// 색 단계에 맞는 스프라이트. 단계가 목록보다 크면 마지막 색을 쓴다.
    /// </summary>
    private Sprite GetTierSprite(int tier)
    {
        if (_tierSprites == null || _tierSprites.Length == 0)
        {
            return null;
        }

        return _tierSprites[Mathf.Clamp(tier, 0, _tierSprites.Length - 1)];
    }

    /// <summary>
    /// 보이는 별들을 영웅 머리 위 가운데에 나란히 놓는다.
    /// </summary>
    private void Layout(int count, Sprite sprite)
    {
        if (sprite == null)
        {
            return;
        }

        // 스프라이트 원본 크기와 상관없이 _starSize 높이로 맞춘다
        float scale = _starSize / sprite.bounds.size.y;
        float width = sprite.bounds.size.x * scale;

        // 영웅 기본 그림 윗변 → 영웅 종류 / 애니메이션과 상관없이 같은 높이 (CHero 가 없으면 그림 기준)
        float top = _hero != null ? _hero.VisualTop : CSpriteUtil.GetTopLocalY(transform, _heroRenderer, 0.5f);
        float y = top + _topMargin + _starSize * 0.5f;

        float totalWidth = width * count + _starSpacing * (count - 1);
        float startX = -totalWidth * 0.5f + width * 0.5f;

        for (int i = 0; i < count; i++)
        {
            Transform star = _stars[i].transform;
            star.localScale = Vector3.one * scale;
            star.localPosition = new Vector3(startX + (width + _starSpacing) * i, y, 0f);
        }
    }
}
