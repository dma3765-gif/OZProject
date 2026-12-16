using UnityEngine;

/// <summary>
/// 드래그 중 놓을 칸을 결과별 색으로 표시한다. (칸 크기만큼 늘린 스프라이트)
/// </summary>
public class CDropHighlight : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private SpriteRenderer _renderer;

    [Header("결과별 색상")]
    [SerializeField] private Color _moveColor = new Color(0.3f, 1.0f, 0.3f, 0.5f);
    [SerializeField] private Color _swapColor = new Color(0.3f, 0.6f, 1.0f, 0.5f);
    [SerializeField] private Color _mergeColor = new Color(1.0f, 0.85f, 0.2f, 0.5f);
    [SerializeField] private Color _equipColor = new Color(0.8f, 0.4f, 1.0f, 0.5f);
    [SerializeField] private Color _returnColor = new Color(1.0f, 0.3f, 0.3f, 0.5f);

    /// <summary>
    /// 렌더러가 비어 있으면 자기 것을 사용한다.
    /// </summary>
    private void Awake()
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<SpriteRenderer>();
        }
    }

    /// <summary>
    /// 칸 위치에 결과 색으로 표시한다.
    /// </summary>
    public void Show(Vector3 position, Quaternion rotation, Vector2 cellSize, EDropResult result)
    {
        gameObject.SetActive(true);

        // 그리드가 기울어져 있으면 바닥에 깔리도록 같은 각도로 눕힌다
        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

        if (_renderer != null)
        {
            _renderer.color = GetColor(result);
        }
    }

    /// <summary>
    /// 하이라이트를 숨긴다.
    /// </summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 결과에 맞는 색을 반환한다.
    /// </summary>
    private Color GetColor(EDropResult result)
    {
        switch (result)
        {
            case EDropResult.Move:
                return _moveColor;

            case EDropResult.Swap:
                return _swapColor;

            case EDropResult.Merge:
                return _mergeColor;

            case EDropResult.Equip:
                return _equipColor;

            default:
                return _returnColor;
        }
    }
}