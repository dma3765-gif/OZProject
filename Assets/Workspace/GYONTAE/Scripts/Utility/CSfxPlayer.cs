/// <summary>
/// 공용 AudioManager 효과음 재생 헬퍼. ID 가 비어 있거나 AudioManager 가 없으면 아무것도 하지 않는다.
/// </summary>
public static class CSfxPlayer
{
    /// <summary>
    /// 효과음을 재생한다.
    /// </summary>
    public static void Play(string sfxId)
    {
        if (string.IsNullOrWhiteSpace(sfxId) || !AudioManager.HasInstance)
        {
            return;
        }

        AudioManager.Instance.Play(sfxId);
    }
}
