using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

public class FireManager : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private FireController firePrefab;

    [Header("UI")]
    [SerializeField] private Slider intensityBar;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Button restartButton;

    [Header("Ecran de fin (optionnel, VR)")]
    [Tooltip("Panneau de bilan. Vide = ancien affichage dans le texte d'etat (scene desktop).")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endRecapText;
    [SerializeField] private Color successColor = new Color(0.45f, 0.9f, 0.5f);
    [SerializeField] private Color failColor = new Color(1f, 0.45f, 0.4f);

    [Header("Rules")]
    [SerializeField] private float timeLimit = 60f;
    [SerializeField] private float spreadCheckInterval = 8f;
    [SerializeField] private float spreadIntensity = 0.9f;
    [SerializeField] private int maxFires = 2;

    private readonly List<FireController> fires = new List<FireController>();
    private float startTime;
    private float nextSpreadCheck;
    private bool finished;
    public bool IsFinished => finished;

    private void Start()
    {
        startTime = Time.time;
        nextSpreadCheck = startTime + spreadCheckInterval;

        restartButton.gameObject.SetActive(false);
        restartButton.onClick.AddListener(Restart);
        if (endPanel != null) endPanel.SetActive(false);

        GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("FireSpawn");
        if (spawnPoints.Length == 0)
        {
            Debug.LogError("No object tagged 'FireSpawn' in the scene.");
            return;
        }

        Spawn(spawnPoints[Random.Range(0, spawnPoints.Length)].transform.position);
        stateText.text = "Feu en cours";
    }

    private void Update()
    {
        if (finished)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
            return;
        }

        float strongest = 0f;
        foreach (FireController f in fires)
            if (f != null && f.intensity > strongest) strongest = f.intensity;
        intensityBar.value = strongest;

        // Le chrono ne démarre qu'au choix "Intervenir"
        if (!timerRunning)
        {
            timerText.text = $"Temps : {timeLimit:0} s";
            return;
        }

        float remaining = Mathf.Max(0f, timeLimit - (Time.time - startTime));
        timerText.text = $"Temps : {remaining:0} s";

        if (remaining <= 0f) { Finish(false); return; }

        if (Time.time >= nextSpreadCheck)
        {
            nextSpreadCheck = Time.time + spreadCheckInterval;
            TrySpread();
        }
    }

    private void Spawn(Vector3 position)
    {
        FireController fire = Instantiate(firePrefab, position, Quaternion.identity);
        fire.OnControlled += HandleControlled;
        fires.Add(fire);
    }

    // If a fire is raging, a new one starts near a random flammable object
    private void TrySpread()
    {
        if (fires.Count == 0 || fires.Count >= maxFires) return;

        bool raging = false;
        foreach (FireController f in fires)
            if (f.intensity >= spreadIntensity) raging = true;
        if (!raging) return;

        GameObject[] flammables = GameObject.FindGameObjectsWithTag("Flammable");
        if (flammables.Length == 0) return;

        Transform target = flammables[Random.Range(0, flammables.Length)].transform;
        Vector3 pos = new Vector3(target.position.x, 0f, target.position.z);

        foreach (FireController f in fires)
            if (Vector3.Distance(f.transform.position, pos) < 1.5f) return;

        Spawn(pos);
    }
    public event System.Action AllFiresControlled;
    private bool timerRunning;

    // Appelé par le ScenarioManager quand le joueur choisit d'intervenir
    public void StartTimer()
    {
        if (timerRunning) return;
        timerRunning = true;
        startTime = Time.time;
        nextSpreadCheck = startTime + spreadCheckInterval;
    }

    // Appelé par le ScenarioManager quand le joueur a évacué
    public void ShowEvacuated()
    {
        if (finished) return;
        Finish(true, "Évacuation réussie");
    }
    private void HandleControlled(FireController fire)
    {
        fires.Remove(fire);
        if (finished || fires.Count != 0) return;

        AllFiresControlled?.Invoke();   // le scénario passe à "Finished"
        Finish(true);
    }

    private void Finish(bool success, string customMessage = null)
    {
        finished = true;
        float elapsed = Time.time - startTime;

        string title;
        if (customMessage != null) title = customMessage;
        else title = success ? $"Feu maîtrisé en {elapsed:0} s" : "Échec : feu non maîtrisé";
        if (success && customMessage == null) intensityBar.value = 0f;

        EmergencyPhone phone = FindAnyObjectByType<EmergencyPhone>();
        int phoneErrors = phone != null ? phone.Errors : 0;

        if (endPanel != null)
        {
            // Bilan detaille dans le panneau de fin (VR)
            stateText.text = title;
            if (endTitleText != null)
            {
                endTitleText.text = title;
                endTitleText.color = success ? successColor : failColor;
            }
            if (endRecapText != null) endRecapText.text = BuildRecap(success, customMessage != null, elapsed, phoneErrors);
            endPanel.SetActive(true);
        }
        else
        {
            // Ancien affichage (scene desktop)
            stateText.text = title + $"\nErreurs au téléphone : {phoneErrors}";
        }

        restartButton.gameObject.SetActive(true);
        if (PlayerControlLock.Instance != null) PlayerControlLock.Instance.Lock();
    }

    private string BuildRecap(bool success, bool evacuated, float elapsed, int phoneErrors)
    {
        var sb = new System.Text.StringBuilder();
        ScenarioManager scenario = ScenarioManager.Instance;

        string choice = scenario == null ? "-" :
            scenario.Choice == PlayerChoice.Intervene ? "Intervenir avec l’extincteur" :
            scenario.Choice == PlayerChoice.Evacuate ? "Évacuer" : "Aucun";
        sb.AppendLine($"Décision : <b>{choice}</b>");

        if (!evacuated)
            sb.AppendLine(success ? $"Temps d’extinction : <b>{elapsed:0} s</b> / {timeLimit:0} s"
                                  : $"Temps écoulé : <b>{timeLimit:0} s</b>");

        string phoneLine = phoneErrors == 0 ? "aucune erreur" : phoneErrors == 1 ? "1 mauvais numéro" : $"{phoneErrors} mauvais numéros";
        sb.AppendLine($"Appel des secours (198) : <b>{phoneLine}</b>");

        if (scenario != null)
        {
            int done = Mathf.Clamp((int)scenario.Current, 0, (int)ScenarioState.Finished);
            sb.AppendLine($"Étapes validées : <b>{done} / {(int)ScenarioState.Finished}</b>");
        }
        return sb.ToString().TrimEnd();
    }

    private void Restart()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
            return;
        }
#if UNITY_EDITOR
        // Scene absente des Build Settings : rechargement par son chemin (Editeur uniquement)
        EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        Debug.LogError($"[FireManager] La scene {scene.name} doit etre ajoutee aux Build Settings pour Rejouer.");
#endif
    }
}