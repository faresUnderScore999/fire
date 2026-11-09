using System;
using TMPro;
using UnityEngine;

public class ChecklistHUD : MonoBehaviour
{
    [Serializable]
    public class Item
    {
        public ScenarioState step;   // étape associée à cette ligne
        public TMP_Text text;        // le texte à mettre à jour
        public string label;         // ex. "Repérer le feu"
    }

    [SerializeField] private Item[] items;

    [Header("Couleurs")]
    [SerializeField] private Color doneColor = new Color(0.5f, 0.9f, 0.55f);
    [SerializeField] private Color currentColor = Color.yellow;
    [SerializeField] private Color pendingColor = new Color(1f, 1f, 1f, 0.5f);

    private void Start()
    {
        // Start (et non OnEnable) : le ScenarioManager a déjà fait son Awake
        if (ScenarioManager.Instance == null)
        {
            Debug.LogError("[HUD] ScenarioManager introuvable");
            return;
        }

        ScenarioManager.Instance.OnStateChanged += Refresh;
        Refresh(ScenarioManager.Instance.Current); // affichage initial
    }

    private void OnDestroy()
    {
        if (ScenarioManager.Instance != null)
            ScenarioManager.Instance.OnStateChanged -= Refresh;
    }

    private void Refresh(ScenarioState current)
    {
        foreach (Item item in items)
        {
            if (item.text == null) continue;

            if (item.step < current)          // étape terminée
            {
                item.text.text = $"[X] <s>{item.label}</s>";
                item.text.color = doneColor;
            }
            else if (item.step == current)    // étape en cours
            {
                item.text.text = $"[ ] {item.label}";
                item.text.color = currentColor;
            }
            else                              // étape à venir
            {
                item.text.text = $"[ ] {item.label}";
                item.text.color = pendingColor;
            }
        }
    }
}