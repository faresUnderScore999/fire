using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EvacuatingNPC : MonoBehaviour
{
    [SerializeField] private Transform exit;
    [SerializeField] private AlarmStation alarm;
    [SerializeField] private float reactionDelay = 1.5f;
    [SerializeField] private float arriveDistance = 1f;
    [SerializeField] private float retryInterval = 0.5f;

    public bool HasEvacuated { get; private set; }
    public event Action Evacuated;

    private NavMeshAgent agent;
    private float retryTimer;
    private bool evacuating;

    private void Awake() => agent = GetComponent<NavMeshAgent>();

    private void Start()
    {
        if (exit == null)
        {
            Debug.LogError("[NPC] Aucune sortie assignée (champ Exit).", this);
            enabled = false;
            return;
        }

        if (alarm == null) alarm = FindAnyObjectByType<AlarmStation>();

        if (alarm != null) alarm.AlarmTriggered += OnAlarm;
        else StartEvacuation();
    }

    private void OnDestroy()
    {
        if (alarm != null) alarm.AlarmTriggered -= OnAlarm;
    }

    private void OnAlarm() => Invoke(nameof(StartEvacuation), reactionDelay);

    private void StartEvacuation()
    {
        if (!agent.isOnNavMesh)
        {
            Debug.LogError("[NPC] L'agent n'est pas sur le NavMesh.", this);
            return;
        }

        evacuating = true;
        agent.SetDestination(exit.position);
    }

    private void Update()
    {
        if (!evacuating || HasEvacuated || agent.pathPending) return;

        Vector3 delta = exit.position - transform.position;
        delta.y = 0f;
        if (delta.magnitude <= arriveDistance)
        {
            HasEvacuated = true;
            agent.ResetPath();
            Debug.Log("NPC evacuated");
            Evacuated?.Invoke();
            return;
        }

        // Chemin bloqué par le feu ? On réessaie jusqu'à ce qu'il s'ouvre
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