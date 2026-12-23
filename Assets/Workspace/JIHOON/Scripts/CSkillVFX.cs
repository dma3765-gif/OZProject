using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스킬 이펙트 파티클을 지연 재생하고 정리
/// </summary>
public sealed class CSkillVFX : MonoBehaviour
{
    [SerializeField] private string[] _embeddedSpriteNames = Array.Empty<string>();
    [SerializeField] private string[] _embeddedRendererNames = Array.Empty<string>();
    [SerializeField, TextArea] private string[] _embeddedSpriteBase64 = Array.Empty<string>();

    private ParticleSystem[] _particles;
    private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

    private void Awake()
    {
        _particles = GetComponentsInChildren<ParticleSystem>(true);
        ApplyEmbeddedSprites();
    }

    /// <summary>
    /// 에디터의 프리팹 재생성 코드가 기존 프리팹에 포함된 원본 PNG 데이터를 읽습니다.
    /// </summary>
    public bool TryGetEmbeddedSprite(string spriteName, out string base64)
    {
        for (int i = 0; i < _embeddedSpriteNames.Length && i < _embeddedSpriteBase64.Length; i++)
        {
            if (string.Equals(_embeddedSpriteNames[i], spriteName, StringComparison.Ordinal))
            {
                base64 = _embeddedSpriteBase64[i];
                return !string.IsNullOrEmpty(base64);
            }
        }

        base64 = null;
        return false;
    }

    private void ApplyEmbeddedSprites()
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("Sprites/Default shader is unavailable for the skill VFX.", this);
            return;
        }

        ParticleSystemRenderer[] renderers = GetComponentsInChildren<ParticleSystemRenderer>(true);
        foreach (ParticleSystemRenderer renderer in renderers)
        {
            int spriteIndex = Array.IndexOf(_embeddedRendererNames, renderer.gameObject.name);
            if (spriteIndex < 0 || spriteIndex >= _embeddedSpriteNames.Length || spriteIndex >= _embeddedSpriteBase64.Length)
            {
                continue;
            }

            string spriteName = _embeddedSpriteNames[spriteIndex];
            string base64 = _embeddedSpriteBase64[spriteIndex];
            if (string.IsNullOrEmpty(base64))
            {
                continue;
            }

            if (!_materials.TryGetValue(spriteName, out Material material))
            {
                byte[] imageBytes;
                try
                {
                    imageBytes = Convert.FromBase64String(base64);
                }
                catch (FormatException exception)
                {
                    Debug.LogError($"Embedded VFX sprite data is invalid ({spriteName}): {exception.Message}", this);
                    continue;
                }

                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                {
                    name = spriteName,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                if (!ImageConversion.LoadImage(texture, imageBytes, false))
                {
                    Destroy(texture);
                    Debug.LogError($"Could not decode embedded VFX sprite: {spriteName}", this);
                    continue;
                }

                material = new Material(shader)
                {
                    name = "EmbeddedVFX_" + spriteName,
                    mainTexture = texture,
                    color = Color.white,
                    renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent
                };
                _materials.Add(spriteName, material);
            }

            renderer.sharedMaterial = material;
        }
    }

    /// <summary>
    /// 설정한 시간 뒤 파티클을 재생합니다. 재생이 끝나면 자동으로 게임 오브젝트를 제거합니다.
    /// </summary>
    public void PlayAfter(float delay)
    {
        StartCoroutine(PlayEffect(delay));
    }

    private IEnumerator PlayEffect(float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        float life = 0f;

        for (int i = 0; i < _particles.Length; i++)
        {
            ParticleSystem.MainModule main = _particles[i].main;
            life = Mathf.Max(life, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
            _particles[i].Play();
        }

        Destroy(gameObject, life + 0.1f);
    }

    private void OnDestroy()
    {
        foreach (Material material in _materials.Values)
        {
            if (material == null)
            {
                continue;
            }

            Texture texture = material.mainTexture;
            Destroy(material);
            if (texture != null)
            {
                Destroy(texture);
            }
        }
    }
}
