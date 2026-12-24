using UnityEngine;

public class CSoundEnablePlay : MonoBehaviour
{
    [SerializeField] private string _soundId;

    private AudioManager _audio;

    private void OnEnable()
    {
        if (_audio == null)
        {
            if (AudioManager.Instance == null)
            {
                Debug.Log($"{name} : 사운드 매니저 없음. SoundEnablePlay 비활성화.");
                enabled = false;
                return;
            }

            _audio = AudioManager.Instance;
        }


        if (string.IsNullOrEmpty(_soundId))
        {
            Debug.Log($"{name} : 인스펙터 Id 비어있음. SoundEnablePlay 비활성화.");
            enabled = false;
            return;
        }

        _audio.Play(_soundId);
    }
}
