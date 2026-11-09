using UnityEngine;

public class PlayerAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private ExtinguisherSpray spray;       // optional
    [SerializeField] private float damp = 0.1f;
    [SerializeField] private int upperBodyLayer = -1;       // index of the UpperBody layer, -1 if none
    [SerializeField] private float layerBlendSpeed = 8f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int DirHash = Animator.StringToHash("Dir");
    private static readonly int SprayingHash = Animator.StringToHash("Spraying");

    private Vector3 lastPosition;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spray == null) spray = GetComponent<ExtinguisherSpray>();
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 worldVelocity = (transform.position - lastPosition) / dt;
        lastPosition = transform.position;

        // Horizontal only (gravity and slopes don't count as walking)
        worldVelocity.y = 0f;
        Vector3 local = transform.InverseTransformDirection(worldVelocity);

        animator.SetFloat(SpeedHash, worldVelocity.magnitude, damp, Time.deltaTime);

        // Walking backwards plays the walk clip in reverse
        float dir = local.z < -0.1f ? -1f : 1f;
        animator.SetFloat(DirHash, dir, damp, Time.deltaTime);

        bool spraying = spray != null && spray.IsSpraying;
        animator.SetBool(SprayingHash, spraying);

        if (upperBodyLayer >= 0 && upperBodyLayer < animator.layerCount)
        {
            float target = spraying ? 1f : 0f;
            float weight = Mathf.MoveTowards(animator.GetLayerWeight(upperBodyLayer), target,
                                             layerBlendSpeed * Time.deltaTime);
            animator.SetLayerWeight(upperBodyLayer, weight);
        }
    }
}