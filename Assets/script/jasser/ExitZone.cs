using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ExitZone : MonoBehaviour
{
    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMove>() == null) return;
        if (ScenarioManager.Instance != null) ScenarioManager.Instance.NotifyEvacuated();
    }
}