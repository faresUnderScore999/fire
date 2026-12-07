using UnityEngine;
using UnityEngine.UI;

public class DecisionPanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button interveneButton;
    [SerializeField] private Button evacuateButton;

    private void Start()
    {
        interveneButton.onClick.AddListener(() => Choose(PlayerChoice.Intervene));
        evacuateButton.onClick.AddListener(() => Choose(PlayerChoice.Evacuate));
        panel.SetActive(false);

        ScenarioManager.Instance.OnStateChanged += OnStateChanged;
        OnStateChanged(ScenarioManager.Instance.Current);
    }

    private void OnDestroy()
    {
        if (ScenarioManager.Instance != null)
            ScenarioManager.Instance.OnStateChanged -= OnStateChanged;
    }

    private void OnStateChanged(ScenarioState state)
    {
        if (state != ScenarioState.Decision) return;

        panel.SetActive(true);
        if (PlayerControlLock.Instance != null) PlayerControlLock.Instance.Lock();
    }

    private void Choose(PlayerChoice choice)
    {
        panel.SetActive(false);
        if (PlayerControlLock.Instance != null) PlayerControlLock.Instance.Unlock();

        ScenarioManager.Instance.MakeDecision(choice);
    }
}