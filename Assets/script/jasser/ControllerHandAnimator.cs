using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Anime le modele de main VR selon la valeur du grip (Select Value).
/// Lit l'action Input System « Select Value » et pilote le float « Grip »
/// de l'Animator avec un lissage de 0.08 s (blend tree MainOuverte/MainFermee).
/// A placer sur le HandVisual_L / HandVisual_R de chaque controleur.
/// </summary>
[RequireComponent(typeof(Animator))]
public class ControllerHandAnimator : MonoBehaviour
{
    [SerializeField] private InputActionReference selectValueAction;
    [SerializeField] private float dampTime = 0.08f;

    private Animator animator;
    private static readonly int GripHash = Animator.StringToHash("Grip");

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        if (selectValueAction != null) selectValueAction.action.Enable();
    }

    private void OnDisable()
    {
        if (selectValueAction != null) selectValueAction.action.Disable();
    }

    private void Update()
    {
        if (animator == null || selectValueAction == null) return;

        float target = selectValueAction.action.ReadValue<float>();
        float current = animator.GetFloat(GripHash);

        // Lissage exponentiel : atteint ~63 % de la cible en dampTime secondes
        float t = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(dampTime, 0.001f));
        animator.SetFloat(GripHash, Mathf.Lerp(current, target, t));
    }
}
