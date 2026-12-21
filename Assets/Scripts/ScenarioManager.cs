using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;

public enum EtatScenario
{
    Attente,
    Alerte,
    Intervention,
    Reussite,
    Echec
}

public class ScenarioManager : MonoBehaviour
{
    public static ScenarioManager Instance;

    [Header("Etat")]
    public EtatScenario etat = EtatScenario.Attente;

    [Header("Reglages")]
    public float tempsMax = 60f;
    public float dureeAlerte = 3f;
    public float dureeExtinction = 3f;
    public float distanceExtinction = 3f;

    [Header("Interface")]
    public TextMeshProUGUI texteEtat;
    public TextMeshProUGUI texteChrono;
    public GameObject panneauAlerte;

    [Header("Boutons Menu VR")]
    public GameObject boutonDemarrerUI;
    public GameObject boutonRecommencerUI;

    [Header("Debug")]
    public bool afficherDebug = true;

    [Header("Obstacles")]
    public GameObject obstaclePrefab;
    public int nombreObstacles = 5;

    private List<GameObject> obstacles = new List<GameObject>();

    private GameObject feu;
    private GameObject extincteur;

    private Vector3 feuScaleInitial;
    private float feuIntensite = 1f;

    private float chrono;
    private float minuteurAlerte;
    private float minuteurDebug;

    private bool aExtincteur;
    private bool pulverise;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        feu = GameObject.FindWithTag("Feu");
        extincteur = GameObject.FindWithTag("Extincteur");

        if (feu != null)
            feuScaleInitial = feu.transform.localScale;
        else
            Debug.LogWarning("Aucun objet avec le tag Feu !");

        if (extincteur != null)
        {
            XRGrabInteractable grab =
                extincteur.GetComponent<XRGrabInteractable>();

            if (grab != null)
            {
                grab.selectEntered.AddListener(_ => ExtincteurPris(true));
                grab.selectExited.AddListener(_ => ExtincteurPris(false));
                grab.activated.AddListener(_ => Pulveriser(true));
                grab.deactivated.AddListener(_ => Pulveriser(false));
            }
            else
            {
                Debug.LogWarning("Extincteur sans XRGrabInteractable !");
            }
        }
        else
        {
            Debug.LogWarning("Aucun objet avec le tag Extincteur !");
        }

        ChangerEtat(EtatScenario.Attente);
    }

    // =====================================
    // BOUTONS VR (appeles par le On Click)
    // =====================================

    public void DemarrerDepuisBouton()
    {
        if (etat != EtatScenario.Attente)
            return;

        if (afficherDebug)
            Debug.Log("Bouton DEMARRER active");

        ChangerEtat(EtatScenario.Alerte);
    }

    public void RecommencerDepuisBouton()
    {
        if (etat != EtatScenario.Reussite &&
            etat != EtatScenario.Echec)
            return;

        if (afficherDebug)
            Debug.Log("Bouton RECOMMENCER active");

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex);
    }

    // =====================================
    // EXTINCTEUR
    // =====================================

    public void ExtincteurPris(bool pris)
    {
        aExtincteur = pris;

        if (etat == EtatScenario.Intervention && texteEtat != null)
        {
            texteEtat.text = pris
                ? "Allez vers le feu et appuyez sur la gachette (ou F)"
                : "Prenez l'extincteur";
        }
    }

    public void Pulveriser(bool actif)
    {
        pulverise = actif;
    }

    // Gardee pour que TriggerRelay continue de compiler
    public void ZoneEntree(string id, bool dedans)
    {
    }

    // =====================================
    // UPDATE
    // =====================================

    void Update()
    {
        Keyboard kb = Keyboard.current;

        switch (etat)
        {
            case EtatScenario.Attente:
                // Bouton VR en principal, Espace en secours
                if (kb != null && kb.spaceKey.wasPressedThisFrame)
                    DemarrerDepuisBouton();
                break;

            case EtatScenario.Alerte:

                if (panneauAlerte != null)
                    panneauAlerte.transform.Rotate(0, 120f * Time.deltaTime, 0);

                minuteurAlerte -= Time.deltaTime;

                if (minuteurAlerte <= 0f)
                    ChangerEtat(EtatScenario.Intervention);

                break;

            case EtatScenario.Intervention:
                UpdateIntervention(kb);
                break;

            case EtatScenario.Reussite:
            case EtatScenario.Echec:
                // Bouton VR en principal, R en secours
                if (kb != null && kb.rKey.wasPressedThisFrame)
                    RecommencerDepuisBouton();
                break;
        }
    }

    // =====================================
    // INTERVENTION
    // =====================================

    void UpdateIntervention(Keyboard kb)
    {
        chrono -= Time.deltaTime;

        if (texteChrono != null)
        {
            texteChrono.text =
                "Temps : " + Mathf.Max(chrono, 0).ToString("F1") + " s";
        }

        if (panneauAlerte != null)
            panneauAlerte.transform.Rotate(0, 120f * Time.deltaTime, 0);

        if (chrono <= 0f)
        {
            ChangerEtat(EtatScenario.Echec);
            return;
        }

        bool clavierF = kb != null && kb.fKey.isPressed;

        float distance =
            (feu != null && extincteur != null)
            ? Vector3.Distance(extincteur.transform.position,
                               feu.transform.position)
            : 999f;

        bool procheDuFeu = distance <= distanceExtinction;

        if (afficherDebug)
        {
            minuteurDebug -= Time.deltaTime;

            if (minuteurDebug <= 0f)
            {
                minuteurDebug = 1f;

                Debug.Log(
                    $"aExtincteur={aExtincteur} " +
                    $"distanceFeu={distance:F1} " +
                    $"proche={procheDuFeu} " +
                    $"pulverise={pulverise} F={clavierF}");
            }
        }

        if (aExtincteur && procheDuFeu && (pulverise || clavierF))
        {
            if (feu == null)
                return;

            feuIntensite -= Time.deltaTime / dureeExtinction;

            feu.transform.localScale =
                feuScaleInitial * Mathf.Max(feuIntensite, 0f);

            if (feuIntensite <= 0f)
            {
                Destroy(feu);
                ChangerEtat(EtatScenario.Reussite);
            }
        }
    }

    // =====================================
    // CHANGEMENT ETAT
    // =====================================

    void ChangerEtat(EtatScenario nouvelEtat)
    {
        etat = nouvelEtat;

        if (boutonDemarrerUI != null)
            boutonDemarrerUI.SetActive(etat == EtatScenario.Attente);

        if (boutonRecommencerUI != null)
            boutonRecommencerUI.SetActive(
                etat == EtatScenario.Reussite ||
                etat == EtatScenario.Echec);

        switch (etat)
        {
            case EtatScenario.Attente:

                if (panneauAlerte != null)
                    panneauAlerte.SetActive(false);

                if (texteEtat != null)
                    texteEtat.text = "Cliquez sur DEMARRER (ou Espace)";

                if (texteChrono != null)
                    texteChrono.text = "";

                break;

            case EtatScenario.Alerte:

                if (panneauAlerte != null)
                    panneauAlerte.SetActive(true);

                minuteurAlerte = dureeAlerte;

                if (texteEtat != null)
                    texteEtat.text = "ALERTE INCENDIE !";

                break;

            case EtatScenario.Intervention:

                chrono = tempsMax;
                feuIntensite = 1f;

                SpawnObstacles();

                if (texteEtat != null)
                {
                    texteEtat.text = aExtincteur
                        ? "Allez vers le feu et appuyez sur la gachette (ou F)"
                        : "Prenez l'extincteur";
                }

                break;

            case EtatScenario.Reussite:

                if (panneauAlerte != null)
                    panneauAlerte.SetActive(false);

                NettoyerObstacles();

                if (texteEtat != null)
                    texteEtat.text = "FEU MAITRISE ! (R pour recommencer)";

                if (texteChrono != null)
                    texteChrono.text = "BRAVO !";

                break;

            case EtatScenario.Echec:

                if (panneauAlerte != null)
                    panneauAlerte.SetActive(false);

                NettoyerObstacles();

                if (texteEtat != null)
                    texteEtat.text = "TEMPS ECOULE ! (R pour recommencer)";

                if (texteChrono != null)
                    texteChrono.text = "REESSAYEZ !";

                break;
        }
    }

    // =====================================
    // OBSTACLES
    // =====================================

    void SpawnObstacles()
    {
        if (obstaclePrefab == null)
            return;

        for (int i = 0; i < nombreObstacles; i++)
        {
            Vector3 pos = new Vector3(
                Random.Range(-8f, 8f),
                5f,
                Random.Range(-6f, 4f));

            obstacles.Add(Instantiate(obstaclePrefab, pos, Quaternion.identity));
        }
    }

    void NettoyerObstacles()
    {
        foreach (GameObject o in obstacles)
        {
            if (o != null)
                Destroy(o);
        }

        obstacles.Clear();
    }
}