using UnityEngine;
using Unity.XR.CoreUtils;

[RequireComponent(typeof(Collider))]
public class ExitZone : MonoBehaviour
{
    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        bool isPlayer = other.GetComponentInParent<PlayerMove>() != null
                     || other.GetComponentInParent<XROrigin>() != null;
        if (!isPlayer) return;
        if (ScenarioManager.Instance != null) ScenarioManager.Instance.NotifyEvacuated();
    }
}