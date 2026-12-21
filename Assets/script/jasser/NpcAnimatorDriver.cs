using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NpcAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private AlarmStation alarm;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int ScaredHash = Animator.StringToHash("Scared");
    private static readonly int RunSpeedScaleHash = Animator.StringToHash("RunSpeedScale");
    private NavMeshAgent agent;
    private bool hasRunSpeedScale;   // parametre optionnel : absent de certains Animator Controllers

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (alarm == null) alarm = FindAnyObjectByType<AlarmStation>();

        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.nameHash == RunSpeedScaleHash && p.type == AnimatorControllerParameterType.Float)
                hasRunSpeedScale = true;
    }

    private void Update()
    {
        animator.SetFloat(SpeedHash, agent.velocity.magnitude, 0.1f, Time.deltaTime);
        animator.SetBool(ScaredHash, alarm != null && alarm.IsActive);
        if (hasRunSpeedScale)
            animator.SetFloat(RunSpeedScaleHash, Mathf.Clamp(agent.velocity.magnitude / 4.5f, 0.6f, 1.2f));
    }
}