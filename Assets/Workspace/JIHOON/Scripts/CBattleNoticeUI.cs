using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 라운드 시작과 전투 결과를 움직이는 배너 형태로 표시하는 UI
/// </summary>
public sealed class CBattleNoticeUI : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private RectTransform _banner;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _label;
    [SerializeField, Min(0.05f)] private float _dropTime = 0.55f;
    [SerializeField, Min(0f)] private float _holdTime = 0.8f;
    [SerializeField, Min(0.05f)] private float _fadeTime = 0.25f;
    #endregion

    #region 내부변수
    private Coroutine _playRoutine;
    private Vector2 _targetPosition; 
    #endregion

    private void Awake()
    {
        if (_banner == null)
        {
            _banner = transform.Find("Banner") as RectTransform;
        }
        if (_canvasGroup == null && _banner != null)
        {
            _canvasGroup = _banner.GetComponent<CanvasGroup>();
        }
        if (_label == null && _banner != null)
        {
            _label = _banner.GetComponentInChildren<TMP_Text>(true);
        }

        if (_banner != null)
        {
            _targetPosition = _banner.anchoredPosition;
        }
        SetVisible(false);
    }

    /// <summary>
    /// 라운드 시작 문구를 표시한 뒤 전투 시작 함수를 호출
    /// </summary>
    public void ShowRoundStart(int round, Action onComplete)
    {
        if (_label == null || _banner == null || _canvasGroup == null)
        {
            onComplete?.Invoke();
            return;
        }

        _label.text = $"ROUND {Mathf.Max(1, round)}";
        _label.color = new Color32(255, 224, 146, 255);
        Play(onComplete);
    }

    /// <summary>
    /// 안내 문구를 표시
    /// </summary>
    public void ShowMessage(string message)
    {
        if (_label == null || _banner == null || _canvasGroup == null)
        {
            return;
        }

        _label.text = message;
        _label.color = new Color32(255, 224, 146, 255);
        Play(null);
    }

    /// <summary>
    /// 승리 또는 패배 문구를 표시
    /// </summary>
    public void ShowResult(bool victory, Action onComplete = null)
    {
        if (_label == null || _banner == null || _canvasGroup == null)
        {
            onComplete?.Invoke();
            return;
        }

        _label.text = victory ? "VICTORY" : "DEFEAT";
        _label.color = victory ? new Color32(255, 229, 143, 255) : new Color32(255, 145, 133, 255);
        Play(onComplete);
    }

    private void Play(Action onComplete)
    {
        if (_playRoutine != null)
        {
            StopCoroutine(_playRoutine);
        }

        _playRoutine = StartCoroutine(PlayBanner(onComplete));
    }

    /// <summary>
    /// 시각적으로 텍스트가 나타나고 사라지는 애니메이션을 재생
    /// 크기와 위치를 조정하여 배너가 화면 위에서 아래로 떨어지는 듯한 효과를 줌
    /// </summary>
    /// <param name="onComplete"></param>
    /// <returns></returns>
    private IEnumerator PlayBanner(Action onComplete)
    {
        _banner.anchoredPosition = _targetPosition + Vector2.up * (Screen.height * 0.72f);
        _banner.localScale = Vector3.one * 0.82f;
        SetVisible(true);

        //int fcount = 0;
        //const int maxDropFrames = 30;

        float elapesd = 0f;
        
        while (elapesd < _dropTime)
        {
            //fcount++;
            elapesd += Time.unscaledDeltaTime;

            // 불투명도 및 스케일 0에서 1로 점점 증가
            float amount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapesd / _dropTime));
            //float amount = Mathf.SmoothStep(0f, 1f, (float)fcount / maxDropFrames);

            // 배너가 떨어지는 동안 점점 커지면서 위치를 이동
            //_banner.anchoredPosition = Vector2.Lerp(_banner.anchoredPosition, _targetPosition, amount); 
            _banner.anchoredPosition = Vector2.LerpUnclamped(_targetPosition + Vector2.up * (Screen.height * 0.72f), _targetPosition, amount);            
            _banner.localScale = Vector3.LerpUnclamped(Vector3.one * 0.82f, Vector3.one, amount);
            _canvasGroup.alpha = amount;
            yield return null;
        }

        _banner.anchoredPosition = _targetPosition;
        _banner.localScale = Vector3.one;
        _canvasGroup.alpha = 1f;
        if (_holdTime > 0f)
        {
            yield return new WaitForSecondsRealtime(_holdTime);
        }

        elapesd = 0f;
        while (elapesd < _fadeTime)
        {
            elapesd += Time.unscaledDeltaTime;
            _canvasGroup.alpha = 1f - Mathf.Clamp01(elapesd / _fadeTime);
            yield return null;
        }

        SetVisible(false);
        _playRoutine = null;
        onComplete?.Invoke();
    }

    private void SetVisible(bool visible)
    {
        if (_canvasGroup == null)
        {
            return;
        }

        _canvasGroup.alpha = visible ? 1f : 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;
    }
}
