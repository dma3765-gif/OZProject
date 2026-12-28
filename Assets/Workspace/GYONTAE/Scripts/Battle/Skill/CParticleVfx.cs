using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 이펙트 프리팹(파티클 / 스프라이트 애니메이션)을 한 번 재생하고, 끝나면 프리팹별 풀로 돌려보내 다시 쓴다.
/// ㄴ 스킬 이펙트 프리팹(CSkillVFX)은 생성될 때 내장된 그림을 푸느라 무겁다 → 매번 만들고 파괴하지 않고 재사용한다.
/// ㄴ 그래서 재생 후 스스로 파괴하는 CSkillVFX.PlayAfter 는 부르지 않고 파티클만 직접 재생한다.
/// ㄴ 이펙트는 맞은 대상 수만큼 뜨므로 프리팹에 붙은 소리(CSoundEnablePlay)는 끈다 → 스킬 소리는 CHeroSkillSfx 가 한 번만 낸다.
/// </summary>
public class CParticleVfx : MonoBehaviour
{
    // 스프라이트 이펙트 그리기 순서 → 유닛(100) 위, 투사체(800) 아래
    private const int SpriteSortingOrder = 700;

    // 파티클이 끝까지 사라지도록 더 기다리는 시간 (초)
    private const float ParticleEndMargin = 0.1f;

    // 프리팹마다 따로 모아 둔 풀
    private static readonly Dictionary<GameObject, CCodePool<CParticleVfx>> _pools = new Dictionary<GameObject, CCodePool<CParticleVfx>>();

    private CCodePool<CParticleVfx> _pool;
    private ParticleSystem[] _particles;
    private float[] _baseSpeeds;    // 프리팹에 저장된 재생 속도 → 시간 배율을 적용할 기준
    private ParticleSystemRenderer[] _particleRenderers;
    private ParticleSystemRenderSpace[] _baseAlignments;    // 프리팹에 저장된 입자 방향 기준 → 날아가는 재생 뒤에 되돌릴 값
    private Animator[] _animators;
    private float _lifeTime;
    private float _remain;

    // 날아가는 이펙트의 도착 위치와 속도 (속도 0 = 제자리)
    private Vector3 _flyTo;
    private float _flySpeed;

    /// <summary>
    /// 이펙트를 해당 위치에서 재생한다. (프리팹 / 크기 / 재생 시간 배율은 style)
    /// </summary>
    public static void Play(SSkillParticleStyle style, Vector3 position)
    {
        CParticleVfx vfx = Get(style.Prefab);
        vfx._flySpeed = 0f;
        vfx.SetDirection(Quaternion.identity, false);
        vfx.Restart(position, style.Scale, style.DurationScale);
    }

    /// <summary>
    /// 이펙트를 from 에서 to 까지 style 의 속도로 날아가게 재생한다. 도착하면 그 자리에서 마저 사라진다.
    /// ㄴ 검격 그림은 볼록한 쪽이 아래라서, 아래쪽이 날아가는 방향을 보게 돌린다.
    /// </summary>
    public static void PlayFlying(SSkillParticleStyle style, Vector3 from, Vector3 to)
    {
        CParticleVfx vfx = Get(style.Prefab);
        vfx._flyTo = to;
        vfx._flySpeed = style.FlySpeed;
        vfx.SetDirection(Quaternion.FromToRotation(Vector3.down, to - from), true);
        vfx.Restart(from, style.Scale, style.DurationScale);

        // 날아가는 도중에 사라지지 않게
        vfx._remain = Mathf.Max(vfx._remain, Vector3.Distance(from, to) / style.FlySpeed);
    }

    /// <summary>
    /// 프리팹별 풀에서 쉬고 있는 이펙트를 꺼낸다. (풀이 없으면 만든다)
    /// </summary>
    private static CParticleVfx Get(GameObject prefab)
    {
        if (!_pools.TryGetValue(prefab, out CCodePool<CParticleVfx> pool))
        {
            pool = new CCodePool<CParticleVfx>($"Vfx_{prefab.name}", root => Create(prefab, root));
            _pools.Add(prefab, pool);
        }

        CParticleVfx vfx = pool.Get();
        vfx._pool = pool;
        return vfx;
    }

    /// <summary>
    /// 프리팹을 새로 만들고 파티클 / 애니메이션과 재생 시간을 기억한다. (풀이 비었을 때만)
    /// ㄴ 꺼진 부모 아래에서 만들어 소리를 먼저 끈다 → 켜지는 순간 소리가 나지 않게
    /// </summary>
    private static CParticleVfx Create(GameObject prefab, Transform root)
    {
        GameObject holder = new GameObject("VfxHolder");
        holder.SetActive(false);

        CParticleVfx vfx = Instantiate(prefab, holder.transform).AddComponent<CParticleVfx>();
        vfx.MuteSounds();
        vfx.SetupAnimators();
        vfx.SetupParticles();

        // 켜는 것은 재생할 때(Restart) 한다
        vfx.gameObject.SetActive(false);
        vfx.transform.SetParent(root, false);
        Destroy(holder);

        return vfx;
    }

    /// <summary>
    /// 프리팹에 붙은 자동 재생 소리를 끈다.
    /// </summary>
    private void MuteSounds()
    {
        CSoundEnablePlay[] sounds = GetComponentsInChildren<CSoundEnablePlay>(true);

        for (int i = 0; i < sounds.Length; i++)
        {
            sounds[i].enabled = false;
        }
    }

    /// <summary>
    /// 스프라이트 애니메이션의 길이를 재고, 유닛에 가려지지 않게 앞에 그린다.
    /// </summary>
    private void SetupAnimators()
    {
        _animators = GetComponentsInChildren<Animator>(true);

        for (int i = 0; i < _animators.Length; i++)
        {
            RuntimeAnimatorController controller = _animators[i].runtimeAnimatorController;

            if (controller == null)
            {
                continue;
            }

            AnimationClip[] clips = controller.animationClips;

            for (int c = 0; c < clips.Length; c++)
            {
                _lifeTime = Mathf.Max(_lifeTime, clips[c].length);
            }
        }

        SpriteRenderer[] sprites = GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < sprites.Length; i++)
        {
            sprites[i].sortingOrder = Mathf.Max(sprites[i].sortingOrder, SpriteSortingOrder);
        }
    }

    /// <summary>
    /// 파티클의 기본 속도와 재생 시간을 기억한다.
    /// </summary>
    private void SetupParticles()
    {
        _particles = GetComponentsInChildren<ParticleSystem>(true);
        _baseSpeeds = new float[_particles.Length];
        _particleRenderers = new ParticleSystemRenderer[_particles.Length];
        _baseAlignments = new ParticleSystemRenderSpace[_particles.Length];

        for (int i = 0; i < _particles.Length; i++)
        {
            ParticleSystem.MainModule main = _particles[i].main;
            float life = main.startDelay.constantMax + main.duration + main.startLifetime.constantMax;
            _baseSpeeds[i] = main.simulationSpeed;
            _particleRenderers[i] = _particles[i].GetComponent<ParticleSystemRenderer>();
            _baseAlignments[i] = _particleRenderers[i].alignment;

            // 부모 크기를 따라가게 한다 → 루트 크기만 바꾸면 전체가 커진다
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            _lifeTime = Mathf.Max(_lifeTime, life);
        }
    }

    /// <summary>
    /// 날아가는 이펙트면 도착 위치로 옮기고, 남은 시간이 다 되면 풀로 돌려보낸다.
    /// </summary>
    private void Update()
    {
        if (_flySpeed > 0f)
        {
            transform.position = Vector3.MoveTowards(transform.position, _flyTo, _flySpeed * Time.deltaTime);
        }

        _remain -= Time.deltaTime;

        if (_remain <= 0f)
        {
            _pool.Release(this);
        }
    }

    /// <summary>
    /// 이펙트 방향을 정한다.
    /// ㄴ 입자는 원래 항상 화면을 보므로, 방향을 따라가야 하면(follow) 오브젝트 회전을 기준으로 그리게 바꾼다.
    /// </summary>
    private void SetDirection(Quaternion rotation, bool follow)
    {
        transform.rotation = rotation;

        for (int i = 0; i < _particleRenderers.Length; i++)
        {
            _particleRenderers[i].alignment = follow ? ParticleSystemRenderSpace.Local : _baseAlignments[i];
        }
    }

    /// <summary>
    /// 위치와 크기 / 시간 배율을 맞추고 처음부터 재생한다. (애니메이션은 켜지면 처음부터 시작한다)
    /// </summary>
    private void Restart(Vector3 position, float scale, float durationScale)
    {
        transform.position = position;
        transform.localScale = Vector3.one * scale;
        gameObject.SetActive(true);

        // 스프라이트 애니메이션은 여유 없이 끝낸다 → 반복 재생으로 저장된 클립이면 첫 그림이 다시 나온다
        float margin = _particles.Length > 0 ? ParticleEndMargin : 0f;
        _remain = _lifeTime * durationScale + margin;

        for (int i = 0; i < _animators.Length; i++)
        {
            _animators[i].speed = 1f / durationScale;
        }

        for (int i = 0; i < _particles.Length; i++)
        {
            _particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _particles[i].main;
            main.simulationSpeed = _baseSpeeds[i] / durationScale;
        }

        for (int i = 0; i < _particles.Length; i++)
        {
            _particles[i].Play(true);
        }
    }
}