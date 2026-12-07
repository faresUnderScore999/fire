using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Rapporte les evenements de socket (objet place / retire) sans modifier l'enum ScenarioState.
/// A placer sur le meme GameObject que le XRSocketInteractor.
/// </summary>
[RequireComponent(typeof(XRSocketInteractor))]
public class SocketEventReporter : MonoBehaviour
{
    [SerializeField] private string objectName = "Extincteur";

    public event Action ObjectSocketed;
    public event Action ObjectRemoved;

    private XRSocketInteractor socket;

    private void Awake()
    {
        socket = GetComponent<XRSocketInteractor>();
        socket.selectEntered.AddListener(OnSocketed);
        socket.selectExited.AddListener(OnRemoved);
    }

    private void OnDestroy()
    {
        if (socket == null) return;
        socket.selectEntered.RemoveListener(OnSocketed);
        socket.selectExited.RemoveListener(OnRemoved);
    }

    private void OnSocketed(SelectEnterEventArgs args)
    {
        Debug.Log($"[Socket] {objectName} place dans le support.");
        ObjectSocketed?.Invoke();
    }

    private void OnRemoved(SelectExitEventArgs args)
    {
        Debug.Log($"[Socket] {objectName} retire du support.");
        ObjectRemoved?.Invoke();
    }
}
