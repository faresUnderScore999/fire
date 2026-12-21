using UnityEngine;

/// <summary>
/// Place le Canvas World Space parent devant le joueur VR a chaque affichage du panneau
/// (OnEnable), a hauteur des yeux et tourne vers lui. Evite qu'un panneau de decision
/// apparaisse dans le dos du joueur ou a l'autre bout de la piece.
/// Si un mur est plus proche que la distance voulue, le panneau est rapproche.
/// Sans camera (scene desktop sans ce composant), rien ne change.
/// </summary>
public class VRPanelPlacement : MonoBehaviour
{
    [SerializeField] private Transform head;                 // Main Camera du XR Origin (auto si vide)
    [SerializeField] private float distance = 1.0f;
    [SerializeField] private float minDistance = 0.5f;
    [SerializeField] private float heightOffset = -0.15f;    // un peu sous les yeux : plus confortable
    [SerializeField] private LayerMask wallMask = ~0;

    private void OnEnable()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        Transform target = canvas != null ? canvas.rootCanvas.transform : transform;

        // Direction du regard, a plat (le panneau reste vertical)
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.001f) forward = head.up;
        forward.Normalize();

        float d = distance;
        if (Physics.Raycast(head.position, forward, out RaycastHit hit, distance, wallMask, QueryTriggerInteraction.Ignore))
            d = Mathf.Max(minDistance, hit.distance - 0.1f);

        target.position = head.position + forward * d + Vector3.up * heightOffset;
        target.rotation = Quaternion.LookRotation(forward, Vector3.up);   // UI lisible : +Z s'eloigne du joueur
    }
}
