using UnityEngine;

/// <summary>
/// Accroche un Canvas World Space au poignet gauche du joueur VR (menu de poignet).
/// Le Canvas suit la position et la rotation du controleur gauche avec un decalage configurable.
/// Conseil : placer le Canvas en enfant du controleur ; il est alors solidaire de la main
/// et le lissage ne sert qu'a amortir les tremblements.
/// Option « regard » : le panneau n'apparait que quand le joueur regarde son poignet,
/// pour ne pas encombrer le champ de vision le reste du temps.
/// </summary>
public class WristHUD : MonoBehaviour
{
    [Tooltip("Transform du controleur gauche (Left Controller sous le XR Origin).")]
    [SerializeField] private Transform wristTransform;

    [Header("Position")]
    [SerializeField] private Vector3 positionOffset = new Vector3(0f, 0.15f, 0.08f);
    [SerializeField] private Vector3 rotationOffset = new Vector3(30f, 180f, 0f);

    [Header("Lissage")]
    [SerializeField] private float smoothSpeed = 12f;

    [Header("Affichage au regard")]
    [SerializeField] private bool showOnlyWhenLooked = true;
    [Tooltip("Tete du joueur (Main Camera). Auto si vide.")]
    [SerializeField] private Transform head;
    [Tooltip("Angle max entre le regard et le panneau pour l'afficher (degres).")]
    [SerializeField] private float gazeAngle = 30f;
    [SerializeField] private float fadeSpeed = 8f;

    private CanvasGroup group;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        if (head == null && Camera.main != null) head = Camera.main.transform;
    }

    // Place le panneau directement au poignet : pas de glissement depuis l'origine au demarrage
    private void OnEnable()
    {
        if (wristTransform != null)
            transform.SetPositionAndRotation(TargetPosition(), TargetRotation());
        if (group != null && showOnlyWhenLooked) group.alpha = 0f;
    }

    private void LateUpdate()
    {
        if (wristTransform != null)
        {
            // Lissage independant du framerate (meme rendu a 30 ou 90 i/s)
            float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, TargetPosition(), t);
            transform.rotation = Quaternion.Slerp(transform.rotation, TargetRotation(), t);
        }

        UpdateVisibility();
    }

    private void UpdateVisibility()
    {
        if (group == null) return;
        float target = 1f;
        if (showOnlyWhenLooked && head != null)
        {
            Vector3 toPanel = transform.position - head.position;
            bool lookedAt = Vector3.Angle(head.forward, toPanel) < gazeAngle;
            bool facing = Vector3.Dot(transform.forward, toPanel.normalized) > 0.2f; // face lisible vers le joueur
            target = lookedAt && facing ? 1f : 0f;
        }
        group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
        group.interactable = group.blocksRaycasts = group.alpha > 0.5f;
    }

    /// <summary>Angle actuel regard/panneau (debug, tests).</summary>
    public float CurrentGazeAngle => head == null ? -1f : Vector3.Angle(head.forward, transform.position - head.position);

    private Vector3 TargetPosition() => wristTransform.TransformPoint(positionOffset);
    private Quaternion TargetRotation() => wristTransform.rotation * Quaternion.Euler(rotationOffset);
}
