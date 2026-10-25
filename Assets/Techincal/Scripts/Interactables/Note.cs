using UnityEngine;
using UnityEngine.Localization.Settings;

public class Note : MonoBehaviour, IInteractable
{
    [SerializeField] private MeshRenderer itemRenderer;
    [SerializeField] private GameObject noteCanvas;
    private int hoverLayer;
    private int originalLayer;
    public bool isNoteOpen = false;

    public static Note Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        if (itemRenderer != null) originalLayer = itemRenderer.gameObject.layer;
        hoverLayer = LayerMask.NameToLayer("HoverOutlinedInteractable");
    }

    public void Interact()
    {
        noteCanvas.SetActive(true);
        if (GameManager.Instance != null) GameManager.Instance.PauseGame(false);
        isNoteOpen = true;
    }

    public void CloseNote()
    {
        noteCanvas.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.ResumeGame(false);
        isNoteOpen = false;
    }

    public string GetInteractionPrompt() => LocalizationSettings.StringDatabase.GetLocalizedString("InteractionPromptsTable", "Prompt_Note");

    public void OnHoverEnter()
    {
        if (itemRenderer != null && hoverLayer != -1)
        {
            itemRenderer.gameObject.layer = hoverLayer;
        }
    }

    public void OnHoverExit()
    {
        if (itemRenderer != null && hoverLayer != -1)
        {
            // Only revert if this specific layer was applied
            if (itemRenderer.gameObject.layer == hoverLayer)
            {
                itemRenderer.gameObject.layer = originalLayer;
            }
        }
    }
}
