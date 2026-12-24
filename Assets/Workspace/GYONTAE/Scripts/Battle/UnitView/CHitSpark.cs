using UnityEngine;

/// <summary>
/// 타격 불꽃 하나. 맞은 자리에서 커지면서 사라지고, 끝나면 풀로 돌아가 다시 쓰인다.
/// ㄴ 유닛의 자식이 아니라서 유닛이 죽어서 사라져도 마지막 불꽃은 끝까지 보인다.
/// </summary>
public class CHitSpark : MonoBehaviour
{
    // 체력바(900)보다 위, 데미지 숫자(950)보다 아래
    private const int SortingOrder = 940;

    // 처음 크기 비율 → 여기서 시작해 원래 크기까지 커진다
    private const float StartScale = 0.5f;

    private static readonly CCodePool<CHitSpark> _pool = new CCodePool<CHitSpark>("HitSparks", Create);

    // 모든 불꽃이 같이 쓰는 그림 (한 번만 만든다)
    private static Sprite _sprite;

    private SpriteRenderer _renderer;
    private Color _color;
    private float _size;
    private float _duration;
    private float _elapsed;

    /// <summary>
    /// 쉬고 있는 불꽃을 꺼내고, 없으면 새로 만든다.
    /// </summary>
    public static CHitSpark Get()
    {
        return _pool.Get();
    }

    /// <summary>
    /// 불꽃 오브젝트를 새로 만든다. (풀이 비었을 때만)
    /// </summary>
    private static CHitSpark Create(Transform root)
    {
        if (_sprite == null)
        {
            _sprite = CShapeSprite.Create(GetStarAlpha);
        }

        SpriteRenderer sr = CSquareSprite.CreateRenderer(root, "HitSpark", Color.white, SortingOrder);
        sr.sprite = _sprite;

        CHitSpark spark = sr.gameObject.AddComponent<CHitSpark>();
        spark._renderer = sr;
        return spark;
    }

    /// <summary>
    /// 맞은 자리에 불꽃을 터뜨린다. 매번 다른 각도로 돌려서 같은 모양이 반복돼 보이지 않게 한다.
    /// </summary>
    public void Show(Vector3 position, Color color, float size, float duration)
    {
        _color = color;
        _size = size;
        _duration = Mathf.Max(0.01f, duration);
        _elapsed = 0f;

        transform.position = position;
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        Apply(0f);
        gameObject.SetActive(true);
    }

    /// <summary>
    /// 커지면서 흐려지기를 진행하고, 시간이 다 되면 풀로 돌려보낸다.
    /// </summary>
    private void Update()
    {
        _elapsed += Time.deltaTime;

        float ratio = Mathf.Clamp01(_elapsed / _duration);
        Apply(ratio);

        if (ratio >= 1f)
        {
            _pool.Release(this);
        }
    }

    /// <summary>
    /// 진행률(0~1)에 맞는 크기 / 투명도를 넣는다.
    /// </summary>
    private void Apply(float ratio)
    {
        transform.localScale = Vector3.one * (_size * Mathf.Lerp(StartScale, 1f, ratio));

        Color color = _color;
        color.a *= 1f - ratio * ratio;
        _renderer.color = color;
    }

    /// <summary>
    /// 여덟 갈래로 뻗는 별 모양의 투명도. 끝으로 갈수록 흐려진다.
    /// </summary>
    private static float GetStarAlpha(float x, float y)
    {
        float distance = Mathf.Sqrt(x * x + y * y);
        float angle = Mathf.Atan2(y, x);

        // 갈래 방향은 멀리, 갈래 사이는 짧게 뻗는다. 대각선 갈래는 조금 짧다
        float length = Mathf.Abs(Mathf.Cos(2f * angle)) > 0.7f ? 1f : 0.7f;
        float edge = 0.3f + 0.7f * Mathf.Pow(Mathf.Abs(Mathf.Cos(4f * angle)), 4f) * length;
        return Mathf.Clamp01((1f - distance / edge) / 0.35f);
    }
}