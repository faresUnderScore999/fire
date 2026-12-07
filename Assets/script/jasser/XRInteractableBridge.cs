using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Pont entre une XRSimpleInteractable (VR) et le composant Interactable (desktop).
/// Quand le joueur VR selectionne l'objet (grip), cela appelle Interactable.Interact(),
/// declenchant la meme logique que la touche E en desktop.
/// Usage : placer sur le meme GameObject que l'Interactable et ajouter un XRSimpleInteractable.
/// </summary>
[RequireComponent(typeof(Interactable))]
[RequireComponent(typeof(XRSimpleInteractable))]
public class XRInteractableBridge : MonoBehaviour
{
    private Interactable interactable;
    private XRSimpleInteractable xrInteractable;

    private void Awake()
    {
        interactable = GetComponent<Interactable>();
        xrInteractable = GetComponent<XRSimpleInteractable>();
        xrInteractable.selectEntered.AddListener(OnXRSelect);
    }

    private void OnDestroy()
    {
        if (xrInteractable != null)
            xrInteractable.selectEntered.RemoveListener(OnXRSelect);
    }

    private void OnXRSelect(SelectEnterEventArgs args)
    {
        if (interactable != null && interactable.CanInteract)
            interactable.Interact();
    }
}
