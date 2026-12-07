using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class EquipmentCheckGate : MonoBehaviour
{
    [System.Serializable]
    public class EquipmentSlotCheck
    {
        public string itemName;
        public XRSocketInteractor socket;
        public XRGrabInteractable grabbableItem;
        public Toggle toggle;

        [HideInInspector] public bool isPlaced;
    }

    [SerializeField] private List<EquipmentSlotCheck> items = new List<EquipmentSlotCheck>();
    [SerializeField] private Button validateButton;
    [SerializeField] private string nextSceneName = "";

    private void OnEnable()
    {
        foreach (var entry in items)
        {
            if (entry.toggle != null)
            {
                entry.toggle.interactable = false;
                entry.toggle.isOn = false;
                entry.toggle.onValueChanged.AddListener(_ => UpdateValidateButtonState());
            }

            if (entry.socket != null)
            {
                entry.socket.selectEntered.AddListener(args => OnItemPlaced(entry, args.interactableObject));
                entry.socket.selectExited.AddListener(args => OnItemRemoved(entry, args.interactableObject));
            }
        }

        if (validateButton != null)
        {
            validateButton.interactable = false;
            validateButton.onClick.AddListener(OnValidateClicked);
        }

        RefreshInitialState();
    }

    private void OnDisable()
    {
        foreach (var entry in items)
        {
            if (entry.toggle != null)
                entry.toggle.onValueChanged.RemoveAllListeners();

            if (entry.socket != null)
            {
                entry.socket.selectEntered.RemoveAllListeners();
                entry.socket.selectExited.RemoveAllListeners();
            }
        }

        if (validateButton != null)
            validateButton.onClick.RemoveListener(OnValidateClicked);
    }

    private void RefreshInitialState()
    {
        foreach (var entry in items)
        {
            bool placed = entry.socket != null && entry.socket.hasSelection;
            if (!placed && entry.socket != null && entry.grabbableItem != null)
            {
                placed = entry.socket.IsSelecting(entry.grabbableItem);
            }

            entry.isPlaced = placed;

            if (entry.toggle != null)
            {
                if (!entry.isPlaced)
                    entry.toggle.SetIsOnWithoutNotify(false);

                entry.toggle.interactable = entry.isPlaced;
            }
        }

        UpdateValidateButtonState();
    }

    private void OnItemPlaced(EquipmentSlotCheck entry, IXRSelectInteractable interactable)
    {
        if (entry.grabbableItem != null && interactable.transform != entry.grabbableItem.transform)
            return;

        entry.isPlaced = true;
        if (entry.toggle != null)
            entry.toggle.interactable = true;

        UpdateValidateButtonState();
    }

    private void OnItemRemoved(EquipmentSlotCheck entry, IXRSelectInteractable interactable)
    {
        if (entry.grabbableItem != null && interactable.transform != entry.grabbableItem.transform)
            return;

        entry.isPlaced = false;
        if (entry.toggle != null)
        {
            entry.toggle.SetIsOnWithoutNotify(false);
            entry.toggle.interactable = false;
        }

        UpdateValidateButtonState();
    }

    private void UpdateValidateButtonState()
    {
        if (validateButton == null) return;

        bool allChecked = items.Count > 0;
        foreach (var entry in items)
        {
            if (entry.toggle == null || !entry.isPlaced || !entry.toggle.isOn)
            {
                allChecked = false;
                break;
            }
        }

        validateButton.interactable = allChecked;
    }

    private void OnValidateClicked()
    {
        UpdateValidateButtonState();
        if (validateButton == null || !validateButton.interactable) return;

        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogWarning("Next Scene Name is empty on EquipmentCheckGate.");
            return;
        }

        SceneManager.LoadScene(nextSceneName);
    }
}