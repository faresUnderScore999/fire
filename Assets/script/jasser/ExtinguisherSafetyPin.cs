using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Goupille de securite de l'extincteur (methode PASS).
/// XRSimpleInteractable : quand le joueur selectionne la goupille, elle est « retiree ».
/// Le VRExtinguisherSpray refuse de pulveriser tant que IsPulled est false.
/// Pas besoin de Rigidbody.
/// </summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class ExtinguisherSafetyPin : MonoBehaviour
{
    [Tooltip("Desactiver la goupille : IsPulled est immediatement vrai.")]
    [SerializeField] private bool disablePin;

    public bool IsPulled { get; private set; }

    private XRSimpleInteractable interactable;

    private void Awake()
    {
        if (disablePin)
        {
            IsPulled = true;
            gameObject.SetActive(false);
            return;
        }

        interactable = GetComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(OnPulled);
    }

    private void OnDestroy()
    {
        if (interactable != null)
            interactable.selectEntered.RemoveListener(OnPulled);
    }

    private void OnPulled(SelectEnterEventArgs args)
    {
        Pull();
    }

    /// <summary>
    /// Retire la goupille par code (bouton manette, etc.).
    /// </summary>
    public void Pull()
    {
        if (IsPulled) return;
        IsPulled = true;
        gameObject.SetActive(false);
    }
}
