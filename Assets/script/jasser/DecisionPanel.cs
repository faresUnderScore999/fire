using UnityEngine;
using UnityEngine.UI;

public class DecisionPanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button interveneButton;
    [SerializeField] private Button evacuateButton;

    private PlayerMove player;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerMove>();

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
        player.ControlsEnabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Choose(PlayerChoice choice)
    {
        panel.SetActive(false);
        player.ControlsEnabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ScenarioManager.Instance.MakeDecision(choice);
    }
}