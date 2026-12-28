using UnityEngine;

/// <summary>
/// 칸 위에 서 있는 영웅 / 몬스터 / 아이템의 발밑에 납작한 타원 그림자를 깐다.
/// ㄴ 언제, 어느 높이에 보일지는 주인(CHero / CMonster / CItem / CSlotHeroShadow)이 정하고 여기서는 그리기만 한다.
/// </summary>
public class CGroundShadow : MonoBehaviour
{
    // 중심에서 이 비율까지는 진하고, 그 밖은 가장자리로 갈수록 흐려진다
    private const float SolidRatio = 0.35f;

    // 모든 그림자가 같이 쓰는 그림 (한 번만 만든다)
    private static Sprite _sprite;

    [Header("모양 (영웅 / 몬스터는 로컬 단위, 아이템은 칸 크기 대비 비율)")]
    [SerializeField] private Color _color = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Vector2 _size = new Vector2(1.2f, 0.42f);
    [SerializeField] private float _offsetY = 0f;    // 발 위치에서 위로 올리는 높이

    [Header("그리기")]
    [SerializeField] private int _sortingOrder = 4;    // 배경(0)보다 위, 드롭 하이라이트(5)와 영웅 / 아이템(10~)보다 아래 → 다른 칸의 영웅을 가리지 않는다

    private SpriteRenderer _renderer;

    /// <summary>
    /// 발 높이에 그림자를 보여 준다. unit 은 모양 값 1 이 로컬 단위로 얼마인지 (영웅 / 몬스터는 1, 아이템은 칸 크기)
    /// </summary>
    public void Show(float footY, float unit)
    {
        if (_renderer == null)
        {
            CreateRenderer();
        }

        Transform shadow = _renderer.transform;
        shadow.localPosition = new Vector3(0f, footY + _offsetY * unit, 0f);
        shadow.localScale = new Vector3(_size.x * unit, _size.y * unit, 1f);

        _renderer.color = _color;
        _renderer.gameObject.SetActive(true);
    }

    /// <summary>
    /// 그림자를 숨긴다.
    /// </summary>
    public void Hide()
    {
        if (_renderer != null)
        {
            _renderer.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 그림자 렌더러를 자식으로 만든다. (처음 보일 때 한 번)
    /// </summary>
    private void CreateRenderer()
    {
        if (_sprite == null)
        {
            _sprite = CShapeSprite.Create(GetCircleAlpha);
        }

        _renderer = CSquareSprite.CreateRenderer(transform, "Shadow", _color, _sortingOrder);
        _renderer.sprite = _sprite;
    }

    /// <summary>
    /// 가장자리가 흐려지는 동그라미의 투명도. (납작한 타원은 렌더러 크기로 만든다)
    /// </summary>
    private static float GetCircleAlpha(float x, float y)
    {
        float distance = Mathf.Sqrt(x * x + y * y);
        return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(SolidRatio, 1f, distance));
    }
}