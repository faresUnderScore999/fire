using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable), typeof(AudioSource))]
public class RetourExtincteur : MonoBehaviour
{
    AudioSource audioSource;
    XRGrabInteractable grab;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        grab = GetComponent<XRGrabInteractable>();
        grab.activated.AddListener(_ => Jet(true));
        grab.deactivated.AddListener(_ => Jet(false));
        grab.selectExited.AddListener(_ => Jet(false));
    }

    void Jet(bool actif)
    {
        if (actif && !audioSource.isPlaying) audioSource.Play();
        if (!actif) audioSource.Stop();
    }
}