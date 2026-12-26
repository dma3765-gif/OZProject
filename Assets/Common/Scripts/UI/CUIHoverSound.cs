using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 포인터가 버튼에 들어올 때 UI 효과음 재생
/// </summary>
public sealed class CUIHoverSound : MonoBehaviour, IPointerEnterHandler
{
    /// <summary>
    /// 버튼 포인터 진입 시 공용 클릭 효과음 재생
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (TryGetComponent(out Button button) && !button.interactable)
        {
            return;
        }

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play(AudioKey.UIButton01);
        }
    }
}
