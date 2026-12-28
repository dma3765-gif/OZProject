using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AudioManager 효과음 재생 도우미. AudioManager 가 없거나 ID 가 비어 있으면 조용히 넘어간다.
/// ㄴ 타격음처럼 한 프레임에 여러 번 날 수 있는 소리는 같은 ID 를 짧은 간격 안에 다시 내지 않는다. (소리 겹침 / 음원 고갈 방지)
/// </summary>
public static class CSfxPlayer
{
    // 같은 효과음을 다시 낼 수 있는 최소 간격 (초)
    private const float DefaultMinInterval = 0.06f;

    // 효과음 ID 별 마지막 재생 시각 (unscaledTime)
    private static readonly Dictionary<string, float> _lastPlayTimes = new Dictionary<string, float>();

    /// <summary>
    /// 효과음을 재생한다.
    /// </summary>
    public static void Play(string sfxId, float volume = 1f)
    {
        if (string.IsNullOrWhiteSpace(sfxId) || !AudioManager.HasInstance)
        {
            return;
        }

        AudioManager.Instance.Play(sfxId, volume);
    }

    /// <summary>
    /// 같은 효과음을 minInterval 초 안에 이미 냈으면 건너뛰고, 아니면 재생한다. (타격음 / 피격음 / 몬스터 등장음)
    /// </summary>
    public static void PlayThrottled(string sfxId, float volume = 1f, float minInterval = DefaultMinInterval)
    {
        if (string.IsNullOrWhiteSpace(sfxId))
        {
            return;
        }

        float now = Time.unscaledTime;

        if (_lastPlayTimes.TryGetValue(sfxId, out float last) && now - last < minInterval)
        {
            return;
        }

        _lastPlayTimes[sfxId] = now;
        Play(sfxId, volume);
    }

    /// <summary>
    /// 단계별 효과음 배열에서 단계에 맞는 소리를 재생한다. (0번부터, 배열보다 높으면 마지막 소리)
    /// </summary>
    public static void PlayByStep(string[] sfxIds, int step, float volume = 1f)
    {
        if (sfxIds == null || sfxIds.Length == 0)
        {
            return;
        }

        Play(sfxIds[Mathf.Clamp(step, 0, sfxIds.Length - 1)], volume);
    }
}
