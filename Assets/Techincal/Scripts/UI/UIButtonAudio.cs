using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIButtonAudio : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    private Button button;

    private void Start()
    {
        if (TryGetComponent(out Button thisButon))
        {
            button = thisButon;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && !button.IsInteractable()) return;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUIHover();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (button != null && !button.IsInteractable()) return;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUIClick();
        }
    }
}