using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Goupille de securite de l'extincteur (methode PASS).
/// XRGrabInteractable separe : quand le joueur la saisit, elle est « retiree ».
/// Le VRExtinguisherSpray refuse de pulveriser tant que IsPulled est false.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class ExtinguisherSafetyPin : MonoBehaviour
{
    [Tooltip("Desactiver la goupille : IsPulled est immediatement vrai.")]
    [SerializeField] private bool disablePin;

    public bool IsPulled { get; private set; }

    private XRGrabInteractable grab;

    private void Awake()
    {
        if (disablePin)
        {
            IsPulled = true;
            gameObject.SetActive(false);
            return;
        }

        grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(OnPulled);
    }

    private void OnDestroy()
    {
        if (grab != null)
            grab.selectEntered.RemoveListener(OnPulled);
    }

    private void OnPulled(SelectEnterEventArgs args)
    {
        IsPulled = true;
        // Desactive la goupille : XRI la lache automatiquement
        gameObject.SetActive(false);
    }
}
