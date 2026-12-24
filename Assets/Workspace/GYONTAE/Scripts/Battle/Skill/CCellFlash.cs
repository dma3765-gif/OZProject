using UnityEngine;

/// <summary>
/// 바닥 칸 하나를 색으로 칠했다가 서서히 지운다. 끝나면 풀로 돌아가 다시 쓰인다.
/// </summary>
public class CCellFlash : MonoBehaviour
{
    // 배경(0)보다 위, 그림자(4) / 영웅(10~)보다 아래
    private const int SortingOrder = 3;

    // 이 비율까지는 또렷하게 보이고, 그 뒤부터 사라지기 시작한다
    private const float FadeStartRatio = 0.4f;

    // 칸보다 살짝 작게 칠한다 → 붙어 있는 칸도 하나씩 구분되게
    private const float FillRatio = 0.94f;

    private static readonly CCodePool<CCellFlash> _pool = new CCodePool<CCellFlash>("CellFlashes", Create);

    private SpriteRenderer _renderer;
    private Color _color;
    private float _duration;
    private float _elapsed;

    /// <summary>
    /// 쉬고 있는 것을 꺼내고, 없으면 새로 만든다.
    /// </summary>
    public static CCellFlash Get()
    {
        return _pool.Get();
    }

    /// <summary>
    /// 사각형 오브젝트를 새로 만든다. (풀이 비었을 때만)
    /// </summary>
    private static CCellFlash Create(Transform root)
    {
        SpriteRenderer sr = CSquareSprite.CreateRenderer(root, "CellFlash", Color.white, SortingOrder);

        CCellFlash flash = sr.gameObject.AddComponent<CCellFlash>();
        flash._renderer = sr;
        return flash;
    }

    /// <summary>
    /// 칸 중앙 위치에 그리드 기울기대로 깔아 duration 초 동안 보여 준다.
    /// </summary>
    public void Show(Vector3 center, Quaternion rotation, Vector2 cellSize, Color color, float duration)
    {
        _color = color;
        _duration = Mathf.Max(0.01f, duration);
        _elapsed = 0f;

        transform.SetPositionAndRotation(center, rotation);
        transform.localScale = new Vector3(cellSize.x * FillRatio, cellSize.y * FillRatio, 1f);
        _renderer.color = color;
        gameObject.SetActive(true);
    }

    /// <summary>
    /// 서서히 흐려지고, 시간이 다 되면 풀로 돌려보낸다.
    /// </summary>
    private void Update()
    {
        _elapsed += Time.deltaTime;

        float ratio = Mathf.Clamp01(_elapsed / _duration);

        Color color = _color;
        color.a *= 1f - Mathf.InverseLerp(FadeStartRatio, 1f, ratio);
        _renderer.color = color;

        if (ratio >= 1f)
        {
            _pool.Release(this);
        }
    }
}