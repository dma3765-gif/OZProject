using UnityEngine;

/// <summary>
/// 보드에 영웅이 놓이거나 합성되면 크기를 고정값으로 맞추고 발밑에 이름 라벨을 붙인다.
/// </summary>
[RequireComponent(typeof(CHeroBoard))]
public class CHeroDisplaySetup : MonoBehaviour
{
    // 라벨 글꼴 크기 (characterSize 로 실제 크기를 줄인다)
    private const int LabelFontSize = 48;

    // 라벨 정렬 순서 (드래그 중인 영웅보다도 위)
    private const int LabelSortingOrder = 2000;

    // 라벨 오브젝트 이름 → 풀에서 재사용된 영웅의 라벨을 찾을 때 쓴다
    private const string LabelName = "Label";

    [Header("영웅 크기")]
    // 레벨과 상관없이 고정 → 레벨은 머리 위 별로만 표시
    [SerializeField] private float _heroScale = 0.6f;

    [Header("이름 라벨")]
    [SerializeField] private bool _showNameLabel = true;
    [SerializeField] private float _labelCharacterSize = 0.08f;
    // 스프라이트를 가리지 않게 발밑
    [SerializeField] private float _labelOffsetY = -0.45f;

    private CHeroBoard _board;
    private Font _labelFont;

    /// <summary>
    /// 보드와 라벨 글꼴을 캐싱한다.
    /// </summary>
    private void Awake()
    {
        _board = GetComponent<CHeroBoard>();
        _labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    /// <summary>
    /// 보드의 배치 / 합성 이벤트를 구독한다.
    /// </summary>
    private void OnEnable()
    {
        _board.OnHeroPlaced += Apply;
        _board.OnHeroMerged += Apply;
    }

    /// <summary>
    /// 보드의 배치 / 합성 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _board.OnHeroPlaced -= Apply;
        _board.OnHeroMerged -= Apply;
    }

    /// <summary>
    /// 영웅 크기를 맞추고 이름 라벨을 붙인다.
    /// </summary>
    private void Apply(CHero hero)
    {
        if (hero == null || hero.Data == null)
        {
            return;
        }

        hero.transform.localScale = Vector3.one * _heroScale;

        if (_showNameLabel)
        {
            SetLabel(hero);
        }
    }

    /// <summary>
    /// 영웅 발밑에 이름 라벨을 만든다. 이미 있으면 글자만 바꾼다.
    /// </summary>
    private void SetLabel(CHero hero)
    {
        if (_labelFont == null)
        {
            return;
        }

        // 풀에서 재사용된 영웅은 라벨이 이미 있다 → 글자만 바꾼다
        Transform existing = hero.transform.Find(LabelName);

        if (existing != null && existing.TryGetComponent(out TextMesh existingLabel))
        {
            existingLabel.text = hero.Data.Id;
            return;
        }

        GameObject labelObject = new GameObject(LabelName);
        labelObject.transform.SetParent(hero.transform, false);
        // 2D → 회전 없이 영웅 발밑에 표시
        labelObject.transform.localPosition = new Vector3(0f, _labelOffsetY, 0f);

        TextMesh label = labelObject.AddComponent<TextMesh>();
        label.font = _labelFont;
        label.fontSize = LabelFontSize;
        label.characterSize = _labelCharacterSize;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
        label.text = hero.Data.Id;

        MeshRenderer labelRenderer = labelObject.GetComponent<MeshRenderer>();
        labelRenderer.sharedMaterial = _labelFont.material;
        labelRenderer.sortingOrder = LabelSortingOrder;
    }
}
