using TMPro;
using UnityEngine;

/// <summary>
/// Anything the player can interact with by looking at it and pressing a key.
/// </summary>
public interface IInteractable
{
    /// <summary>Text shown on screen while the player looks at the object. Empty = nothing shown.</summary>
    string GetPrompt();

    void Interact();
}

/// <summary>
/// Attach to the Main Camera.
/// Looks at what is in front of the player and lets them interact with it (default key: E).
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactRange = 3f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private LayerMask interactMask = ~0;
    [Tooltip("UI text that displays the interaction prompt")]
    [SerializeField] private TMP_Text promptText;

    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Update()
    {
        IInteractable target = FindTarget();

        if (promptText != null)
            promptText.text = target != null ? target.GetPrompt() : "";

        if (target != null && Input.GetKeyDown(interactKey))
            target.Interact();
    }

    private IInteractable FindTarget()
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactMask, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<IInteractable>();

        return null;
    }
}