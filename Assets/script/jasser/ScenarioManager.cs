using System;
using UnityEngine;
using System.Collections;

public enum ScenarioState { Detect, Alarm, Call, Assess, Decision, Finished }
public enum PlayerChoice { None, Intervene, Evacuate }

public class ScenarioManager : MonoBehaviour
{
    [Header("Sources d'événements")]
    [SerializeField] private FireDetector fireDetector;
    [SerializeField] private AlarmStation alarmStation;
    [SerializeField] private EmergencyPhone emergencyPhone;
    [SerializeField] private FireManager fireManager;


    private void OnEnable()
    {
        if (fireDetector != null) fireDetector.FireDetected += OnFireDetected;
        if (alarmStation != null) alarmStation.AlarmTriggered += OnAlarmTriggered;
        if (emergencyPhone != null) emergencyPhone.CallCompleted += OnCallCompleted;
        if (fireManager != null) fireManager.AllFiresControlled += OnAllFiresControlled;   // OnEnable

    }

    private void OnDisable()
    {
        if (fireDetector != null) fireDetector.FireDetected -= OnFireDetected;
        if (alarmStation != null) alarmStation.AlarmTriggered -= OnAlarmTriggered;
        if (emergencyPhone != null) emergencyPhone.CallCompleted -= OnCallCompleted;
        if (fireManager != null) fireManager.AllFiresControlled -= OnAllFiresControlled;   // OnDisable
    }

    private void OnFireDetected(FireController fire)
    {
        Debug.Log("[Scenario] FireDetected reçu");
        Complete(ScenarioState.Detect);

        // Cas où l'alarme a été tirée avant la détection
        if (alarmStation != null && alarmStation.IsActive)
            Complete(ScenarioState.Alarm);
    }

    private void OnAlarmTriggered()
    {
        Complete(ScenarioState.Alarm);
    }

    private void OnCallCompleted()
    {
        Complete(ScenarioState.Call);
    }
    public static ScenarioManager Instance { get; private set; }

    public ScenarioState Current { get; private set; } = ScenarioState.Detect;

    // Le HUD et les autres scripts s'abonnent à cet événement
    public event Action<ScenarioState> OnStateChanged;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Si un champ est vide dans l'Inspector, on le cherche dans la scène
        if (fireDetector == null) fireDetector = FindAnyObjectByType<FireDetector>();
        if (alarmStation == null) alarmStation = FindAnyObjectByType<AlarmStation>();
        if (emergencyPhone == null) emergencyPhone = FindAnyObjectByType<EmergencyPhone>();

        if (fireDetector == null) Debug.LogError("[Scenario] FireDetector introuvable");
        if (alarmStation == null) Debug.LogError("[Scenario] AlarmStation introuvable");
        if (emergencyPhone == null) Debug.LogError("[Scenario] EmergencyPhone introuvable");

        if (fireManager == null) fireManager = FindAnyObjectByType<FireManager>();
    }

    public bool IsState(ScenarioState state) => Current == state;

    [Header("Étapes")]
    [SerializeField] private float assessDuration = 3f;

    public PlayerChoice Choice { get; private set; } = PlayerChoice.None;

    // Le jet d'eau n'est utilisable qu'après avoir choisi d'intervenir
    public bool CanSpray => Current == ScenarioState.Decision && Choice == PlayerChoice.Intervene;

    private FireController[] fires = System.Array.Empty<FireController>();

    private void Start()
    {
        OnStateChanged?.Invoke(Current);

        fires = FindObjectsByType<FireController>(FindObjectsSortMode.None);
        foreach (FireController fire in fires) fire.OnControlled += OnFireControlled;
    }
    private void OnAllFiresControlled()
    {
        if (Choice == PlayerChoice.Intervene) Complete(ScenarioState.Decision);
    }

    private void OnDestroy()
    {
        foreach (FireController fire in fires)
            if (fire != null) fire.OnControlled -= OnFireControlled;
    }

    private IEnumerator AssessRoutine()
    {
        yield return new WaitForSeconds(assessDuration);
        Complete(ScenarioState.Assess);
    }

    public void MakeDecision(PlayerChoice choice)
    {
        if (Current != ScenarioState.Decision || Choice != PlayerChoice.None) return;
        Choice = choice;
        Debug.Log("Décision : " + choice);

        if (choice == PlayerChoice.Intervene && fireManager != null)
            fireManager.StartTimer();
    }


    public void NotifyEvacuated()
    {
        if (Choice == PlayerChoice.Evacuate) Complete(ScenarioState.Decision);
    }

    private void OnFireControlled(FireController fire)
    {
        if (Choice == PlayerChoice.Intervene) Complete(ScenarioState.Decision);
    }

    private void OnFinished()
    {
        if (alarmStation != null) alarmStation.Silence();
        if (Choice == PlayerChoice.Evacuate && fireManager != null)
            fireManager.ShowEvacuated();
        Debug.Log("Scénario terminé, choix : " + Choice);
    }

    // Valide une étape : ne marche que si c'est bien l'étape en cours
    public bool Complete(ScenarioState step)
    {
        if (Current != step)
        {
            Debug.LogWarning($"Complete({step}) refusé, état actuel : {Current}");
            return false;
        }

        Current = step + 1; // passe à l'étape suivante
        Debug.Log("Scénario : " + Current);
        OnStateChanged?.Invoke(Current);
        if (Current == ScenarioState.Assess) StartCoroutine(AssessRoutine());
        if (Current == ScenarioState.Finished) OnFinished();
        return true;
    }
}