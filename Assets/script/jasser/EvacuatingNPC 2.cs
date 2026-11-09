// Archived duplicate: the active implementation is in the matching file without " 2".
#if false
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EvacuatingNPC : MonoBehaviour
{
    [SerializeField] private Transform exit;
    [SerializeField] private float arriveDistance = 1f;
    [SerializeField] private float retryInterval = 0.5f;

    private NavMeshAgent agent;
    private float retryTimer;
    private bool evacuated;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.SetDestination(exit.position);
    }

    private void Update()
    {
        if (evacuated || agent.pathPending) return;

        // Arrived?
        Vector3 delta = exit.position - transform.position;
        delta.y = 0f;
        if (delta.magnitude <= arriveDistance)
        {
            evacuated = true;
            agent.ResetPath();
            Debug.Log("NPC evacuated");
            return;
        }

        // Path blocked by the fire? Keep retrying until it opens
        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            retryTimer -= Time.deltaTime;
            if (retryTimer <= 0f)
            {
                agent.SetDestination(exit.position);
                retryTimer = retryInterval;
            }
        }
    }
}
#endif
