using UnityEngine;

/// <summary>
/// Accroche un Canvas World Space au poignet gauche du joueur VR.
/// Le Canvas suit la position et la rotation du controleur gauche avec un decalage configurable.
/// </summary>
public class WristHUD : MonoBehaviour
{
    [Tooltip("Transform du controleur gauche (Left Controller sous le XR Origin).")]
    [SerializeField] private Transform wristTransform;

    [Header("Position")]
    [SerializeField] private Vector3 positionOffset = new Vector3(0f, 0.15f, 0.08f);
    [SerializeField] private Vector3 rotationOffset = new Vector3(30f, 180f, 0f);

    [Header("Lissage")]
    [SerializeField] private float smoothSpeed = 12f;

    private void LateUpdate()
    {
        if (wristTransform == null) return;

        Vector3 targetPos = wristTransform.TransformPoint(positionOffset);
        Quaternion targetRot = wristTransform.rotation * Quaternion.Euler(rotationOffset);

        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * smoothSpeed);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * smoothSpeed);
    }
}
