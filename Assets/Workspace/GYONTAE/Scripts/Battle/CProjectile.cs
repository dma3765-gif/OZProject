using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 날아가는 투사체 하나. 대상의 지금 위치를 따라가다 닿으면 피해를 주고 풀로 돌아간다.
/// ㄴ 대상이 날아가는 도중 쓰러지거나 전투가 끝나면 피해 없이 사라진다.
/// ㄴ 자주 생기고 사라지므로 직접 만든 작은 풀(Stack)에 모아 다시 쓴다.
/// </summary>
public class CProjectile : MonoBehaviour
{
    // 이만큼 가까워지면 닿은 것으로 본다 (월드 단위)
    private const float HitDistance = 0.05f;

    // 대상이 계속 도망가도 끝나도록 최대 비행 시간 (초)
    private const float MaxLifeTime = 3f;

    private static readonly Stack<CProjectile> _pool = new Stack<CProjectile>();
    private static Transform _poolRoot;

    private SpriteRenderer _renderer;
    private CBattleUnitBase _target;
    private int _damage;
    private float _speed;
    private float _arcHeight;
    private bool _rotateToDirection;

    // 포물선용: 출발점, 지금까지 직선으로 간 위치, 전체 거리
    private Vector3 _start;
    private Vector3 _groundPosition;
    private float _totalDistance;
    private float _lifeTime;

    /// <summary>
    /// 풀에서 하나 꺼낸다. 없으면 새로 만든다.
    /// </summary>
    public static CProjectile Get()
    {
        while (_pool.Count > 0)
        {
            CProjectile pooled = _pool.Pop();

            // 씬이 바뀌며 파괴된 것은 건너뛴다
            if (pooled != null)
            {
                return pooled;
            }
        }

        if (_poolRoot == null)
        {
            _poolRoot = new GameObject("Projectiles").transform;
        }

        GameObject go = new GameObject("Projectile");
        go.transform.SetParent(_poolRoot, false);

        CProjectile projectile = go.AddComponent<CProjectile>();
        projectile._renderer = go.AddComponent<SpriteRenderer>();
        return projectile;
    }

    /// <summary>
    /// 모양을 입히고 start 에서 대상에게 날린다.
    /// </summary>
    public void Fire(Vector3 start, CBattleUnitBase target, int damage, SProjectileStyle style, int sortingOrder)
    {
        _target = target;
        _damage = damage;
        _speed = Mathf.Max(0.1f, style.Speed);
        _arcHeight = Mathf.Max(0f, style.ArcHeight);
        _rotateToDirection = style.RotateToDirection;
        _lifeTime = 0f;

        _start = start;
        _groundPosition = start;
        _totalDistance = Mathf.Max(0.01f, Vector3.Distance(start, target.BodyCenter));

        ApplyLook(style, sortingOrder);

        transform.position = start;
        transform.rotation = Quaternion.identity;
        gameObject.SetActive(true);
    }

    /// <summary>
    /// 대상을 향해 움직이고, 닿으면 피해를 준다.
    /// </summary>
    private void Update()
    {
        if (!IsTargetValid())
        {
            Release();
            return;
        }

        _lifeTime += Time.deltaTime;

        Vector3 targetPosition = _target.BodyCenter;
        _groundPosition = Vector3.MoveTowards(_groundPosition, targetPosition, _speed * Time.deltaTime);

        Vector3 previous = transform.position;
        transform.position = _groundPosition + Vector3.up * GetArcOffset(targetPosition);

        if (_rotateToDirection)
        {
            FaceDirection(transform.position - previous);
        }

        if (Vector3.Distance(_groundPosition, targetPosition) <= HitDistance)
        {
            _target.TakeDamage(_damage);
            Release();
            return;
        }

        if (_lifeTime >= MaxLifeTime)
        {
            Release();
        }
    }

    /// <summary>
    /// 대상이 아직 맞을 수 있는지 (살아 있고 전투 중)
    /// </summary>
    private bool IsTargetValid()
    {
        return _target != null && !_target.IsDead && _target.IsInBattle && _target.gameObject.activeInHierarchy;
    }

    /// <summary>
    /// 포물선 높이. 남은 거리 비율로 sin 곡선 (출발 / 도착 0, 가운데 최고)
    /// </summary>
    private float GetArcOffset(Vector3 targetPosition)
    {
        if (_arcHeight <= 0f)
        {
            return 0f;
        }

        float travelled = Vector3.Distance(_start, _groundPosition);
        float remaining = Vector3.Distance(_groundPosition, targetPosition);
        float t = travelled / Mathf.Max(0.01f, travelled + remaining);

        // 거리가 짧으면 낮게 → 붙어서 쏠 때 크게 튀지 않게
        float height = _arcHeight * Mathf.Clamp01(_totalDistance / 3f);
        return Mathf.Sin(t * Mathf.PI) * height;
    }

    /// <summary>
    /// 그림 가로축(오른쪽)을 움직이는 방향으로 돌린다.
    /// </summary>
    private void FaceDirection(Vector3 delta)
    {
        if (delta.sqrMagnitude < 0.000001f)
        {
            return;
        }

        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>
    /// 그림 / 색 / 크기 / 정렬을 모양에 맞춘다. 그림이 없으면 공용 사각형
    /// </summary>
    private void ApplyLook(SProjectileStyle style, int sortingOrder)
    {
        Sprite sprite = style.Sprite != null ? style.Sprite : CSquareSprite.Sprite;
        Vector2 size = new Vector2(Mathf.Max(0.01f, style.Size.x), Mathf.Max(0.01f, style.Size.y));
        Vector3 spriteSize = sprite.bounds.size;

        _renderer.sprite = sprite;
        _renderer.color = style.Color;
        _renderer.sortingOrder = sortingOrder;
        transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
    }

    /// <summary>
    /// 숨기고 풀로 돌려보낸다.
    /// </summary>
    private void Release()
    {
        _target = null;
        gameObject.SetActive(false);
        _pool.Push(this);
    }
}
