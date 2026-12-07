using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class ObjectiveCounter : MonoBehaviour
{
    public XRSocketInteractor[] sockets;
    public TMP_Text counterText;
    public UnityEvent onCompleted;
    public UnityEvent onUncompleted;

    bool completed;

    void OnEnable()
    {
        foreach (var s in sockets)
        {
            s.selectEntered.AddListener(OnChanged);
            s.selectExited.AddListener(OnChanged);
        }
        Refresh();
    }

    void OnDisable()
    {
        foreach (var s in sockets)
        {
            s.selectEntered.RemoveListener(OnChanged);
            s.selectExited.RemoveListener(OnChanged);
        }
    }

    void OnChanged(BaseInteractionEventArgs _) => Refresh();

    void Refresh()
    {
        int count = 0;
        foreach (var s in sockets) if (s.hasSelection) count++;
        counterText.text = $"{count} / {sockets.Length}";

        bool now = count == sockets.Length;
        if (now && !completed) onCompleted.Invoke();
        if (!now && completed) onUncompleted.Invoke();
        completed = now;
    }
}