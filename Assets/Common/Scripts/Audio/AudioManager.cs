using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SO 오디오 데이터의 ID로 배경음악과 효과음을 재생하는 매니저
/// </summary>
public class AudioManager : PersistentSingleton<AudioManager>
{
    #region 상수

    private const float DefaultVolume = 1.0f;

    #endregion

    #region 인스펙터

    [Header("오디오 설정")]
    [SerializeField] private AudioData _audioData;

    [Header("SFX 풀링 설정")]
    [SerializeField, Min(0)] private int _minSfxSources = 8;
    [SerializeField, Min(1)] private int _maxSfxSources = 32;
    [SerializeField, Min(0f)] private float _sfxReleaseTime = 10f;

    #endregion

    #region 내부 변수

    private readonly List<SfxPlayback> _sfxPlaybacks = new List<SfxPlayback>();
    private AudioSource _bgmSource;
    private string _bgmId;
    private bool _isBgmPaused;
    private float _bgmBaseVolume = DefaultVolume;

    private float _bgmMasterVolume = DefaultVolume;
    private float _sfxMasterVolume = DefaultVolume;
    private bool _isMuted;

    #endregion

    #region 속성

    public float BgmVolume => _bgmMasterVolume;
    public float SfxVolume => _sfxMasterVolume;
    public bool IsMuted => _isMuted;

    #endregion

    #region 이벤트

    private void Update()
    {
        UpdateSfxPlaybacks();
    }

    private void OnValidate()
    {
        _maxSfxSources = Mathf.Max(1, _maxSfxSources);
        _minSfxSources = Mathf.Clamp(_minSfxSources, 0, _maxSfxSources);
        _sfxReleaseTime = Mathf.Max(0f, _sfxReleaseTime);
    }

    #endregion

    #region 커스텀 메소드 (Public)

    /// <summary>
    /// 키에 해당하는 효과음을 한 번 재생하거나 배경음악을 반복 재생
    /// </summary>
    public void Play(string id, float volume = DefaultVolume, bool loop = false)
    {
        if (string.IsNullOrWhiteSpace(id) || _audioData == null || !_audioData.TryGetEntry(id, out AudioDataItem entry))
        {
            Debug.LogWarning($"[AudioManager] 등록된 오디오 키를 찾을 수 없음:{id}", this);
            return;
        }

        if (entry.Clip == null)
        {
            Debug.LogWarning($"[AudioManager] 오디오 클립이 등록되지 않음: {id}", this);
            return;
        }

        volume = Mathf.Clamp01(volume);

        switch (entry.Type)
        {
            case EAudioType.BGM:
                PlayBgm(entry, volume);
                break;
            case EAudioType.SFX:
                PlaySfx(entry, volume, loop);
                break;
        }
    }

    /// <summary>
    /// 키가 일치하는 배경음악이나 효과음을 일시정지
    /// </summary>
    public void Pause(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return;

        if (_bgmSource != null && _bgmSource.isPlaying && _bgmId.EqualsIC(id))
        {
            _bgmSource.Pause();
            _isBgmPaused = true;
        }

        foreach (SfxPlayback playback in _sfxPlaybacks)
        {
            if (playback.IsActive && playback.Source.isPlaying && playback.Id.EqualsIC(id))
            {
                playback.Source.Pause();
                playback.IsPaused = true;
            }
        }
    }

    /// <summary>
    /// 키가 일치하는 일시정지된 배경음악이나 효과음을 이어서 재생
    /// </summary>
    public void Resume(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return;

        if (_bgmSource != null && _isBgmPaused && _bgmId.EqualsIC(id))
        {
            _bgmSource.UnPause();
            _isBgmPaused = false;
        }

        foreach (SfxPlayback playback in _sfxPlaybacks)
        {
            if (playback.IsPaused && playback.Id.EqualsIC(id))
            {
                playback.Source.UnPause();
                playback.IsPaused = false;
            }
        }
    }

    /// <summary>
    /// 키가 일치하는 배경음악이나 효과음을 완전히 정지
    /// </summary>
    public void Stop(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return;

        if (_bgmSource != null && _bgmId.EqualsIC(id))
        {
            ClearBgmState();
        }

        foreach (SfxPlayback playback in _sfxPlaybacks)
        {
            if (playback.IsActive && playback.Id.EqualsIC(id))
            {
                ResetSfxPlayback(playback);
            }
        }
    }

    /// <summary>
    /// 현재 재생 중인 모든 오디오 일시정지
    /// </summary>
    public void PauseAll()
    {
        if (_bgmSource != null && _bgmSource.isPlaying)
        {
            _bgmSource.Pause();
            _isBgmPaused = true;
        }

        foreach (SfxPlayback playback in _sfxPlaybacks)
        {
            if (playback.IsActive && playback.Source.isPlaying)
            {
                playback.Source.Pause();
                playback.IsPaused = true;
            }
        }
    }

    /// <summary>
    /// 일시정지된 모든 오디오 이어서 재생
    /// </summary>
    public void ResumeAll()
    {
        if (_bgmSource != null && _isBgmPaused)
        {
            _bgmSource.UnPause();
            _isBgmPaused = false;
        }

        foreach (SfxPlayback playback in _sfxPlaybacks)
        {
            if (playback.IsPaused)
            {
                playback.Source.UnPause();
                playback.IsPaused = false;
            }
        }
    }

    /// <summary>
    /// 모든 배경음악과 효과음을 즉시 정지
    /// </summary>
    public void StopAll()
    {
        ClearBgmState();

        foreach (SfxPlayback playback in _sfxPlaybacks)
        {
            if (playback.IsActive) ResetSfxPlayback(playback);
        }
    }

    public void SetBgmVolume(float volume)
    {
        _bgmMasterVolume = Mathf.Clamp01(volume);
        ApplyBgmVolume();
    }

    public void SetSfxVolume(float volume)
    {
        _sfxMasterVolume = Mathf.Clamp01(volume);
        ApplySfxVolume();
    }

    public void SetMute(bool isMuted)
    {
        _isMuted = isMuted;
        ApplyBgmVolume();
        ApplySfxVolume();
    }

    #endregion

    #region 커스텀 메소드 (Private)

    private void PlaySfx(AudioDataItem entry, float volume, bool loop)
    {
        SfxPlayback playback = GetAvailableSfxPlayback();
        if (playback == null) return;

        playback.Id = entry.Id;
        playback.BaseVolume = volume;
        playback.IsPaused = false;
        playback.IsActive = true;
        playback.IdleTime = 0f;
        playback.Source.clip = entry.Clip;
        playback.Source.loop = loop;
        playback.Source.volume = _isMuted ? 0f : volume * _sfxMasterVolume;
        playback.Source.Play();
    }

    private void PlayBgm(AudioDataItem entry, float volume)
    {
        if (_bgmSource == null) _bgmSource = CreateSource(true);

        if (_bgmId.EqualsIC(entry.Id))
        {
            _bgmBaseVolume = volume;

            if (_bgmSource.isPlaying)
            {
                ApplyBgmVolume();
                return;
            }

            if (_isBgmPaused)
            {
                _bgmSource.UnPause();
                _isBgmPaused = false;
                ApplyBgmVolume();
                return;
            }
        }

        _bgmSource.Stop();
        _bgmId = entry.Id;
        _bgmBaseVolume = volume;
        _isBgmPaused = false;
        _bgmSource.clip = entry.Clip;
        ApplyBgmVolume();
        _bgmSource.Play();
    }

    private void ClearBgmState()
    {
        if (_bgmSource == null) return;

        _bgmSource.Stop();
        _bgmSource.clip = null;
        _bgmId = null;
        _isBgmPaused = false;
    }

    private void ApplyBgmVolume()
    {
        if (_bgmSource != null)
        {
            _bgmSource.volume = _isMuted ? 0f : _bgmBaseVolume * _bgmMasterVolume;
        }
    }

    private void ApplySfxVolume()
    {
        foreach (SfxPlayback playback in _sfxPlaybacks)
        {
            if (playback.IsActive)
            {
                playback.Source.volume = _isMuted ? 0f : playback.BaseVolume * _sfxMasterVolume;
            }
        }
    }

    private SfxPlayback GetAvailableSfxPlayback()
    {
        foreach (SfxPlayback playback in _sfxPlaybacks)
        {
            if (playback.IsPaused || playback.Source.isPlaying) continue;
            if (AudioListener.pause && playback.IsActive) continue;

            if (playback.IsActive) ResetSfxPlayback(playback);
            return playback;
        }

        if (_sfxPlaybacks.Count >= _maxSfxSources) return null;

        SfxPlayback newPlayback = new SfxPlayback(CreateSource(false));
        _sfxPlaybacks.Add(newPlayback);
        return newPlayback;
    }

    private void UpdateSfxPlaybacks()
    {
        if (AudioListener.pause) return;

        for (int i = _sfxPlaybacks.Count - 1; i >= 0; i--)
        {
            SfxPlayback playback = _sfxPlaybacks[i];

            if (playback.IsPaused || playback.Source.isPlaying) continue;

            if (playback.IsActive)
            {
                ResetSfxPlayback(playback);
            }
            else
            {
                playback.IdleTime += Time.unscaledDeltaTime;
            }

            if (_sfxPlaybacks.Count > _minSfxSources && playback.IdleTime >= _sfxReleaseTime)
            {
                ReleaseSfxPlayback(i);
            }
        }
    }

    private void ResetSfxPlayback(SfxPlayback playback)
    {
        playback.Source.Stop();
        playback.Source.loop = false;
        playback.Source.clip = null;
        playback.Id = null;
        playback.IsPaused = false;
        playback.IsActive = false;
        playback.IdleTime = 0f;
        playback.BaseVolume = DefaultVolume;
    }

    private void ReleaseSfxPlayback(int index)
    {
        SfxPlayback playback = _sfxPlaybacks[index];
        _sfxPlaybacks.RemoveAt(index);
        Destroy(playback.Source);
    }

    private AudioSource CreateSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        return source;
    }

    #endregion

    private class SfxPlayback
    {
        public AudioSource Source { get; }
        public string Id { get; set; }
        public bool IsPaused { get; set; }
        public bool IsActive { get; set; }
        public float IdleTime { get; set; }
        public float BaseVolume { get; set; } = DefaultVolume;

        internal SfxPlayback(AudioSource source)
        {
            Source = source;
        }
    }
}