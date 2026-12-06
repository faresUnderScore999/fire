using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

public class CustomBypassTeleport : MonoBehaviour
{
    [Header("XR & Locomotion References")]
    [Tooltip("Your XR Origin (XR Rig) in the scene. Auto-found if left empty.")]
    public XROrigin xrOrigin;

    [Tooltip("Optional: TeleportationProvider under Locomotion. If assigned, uses QueueTeleportRequest; otherwise moves XR Origin directly.")]
    public TeleportationProvider teleportationProvider;

    [Header("Aim Raycast Settings (Any Surface)")]
    [Tooltip("Transform where the aim ray starts (e.g., Right Controller or Ray Origin Transform). Defaults to this GameObject.")]
    public Transform rayOrigin;

    [Tooltip("Maximum raycast distance in meters.")]
    public float maxDistance = 50f;

    [Tooltip("Which physics layers the aim ray can hit. Set to Everything to bypass layer filters.")]
    public LayerMask aimLayerMask = ~0;

    [Tooltip("Small vertical offset above the hit point so feet don't clip into the floor.")]
    public float heightOffset = 0.05f;

    [Tooltip("Show a debug line in Scene view while in Play mode.")]
    public bool drawDebugRay = true;

    [Header("Keyboard Triggers")]
    [Tooltip("Press to teleport to wherever rayOrigin is aiming.")]
    public Key aimTeleportKey = Key.T;

    [Tooltip("Optional fixed destination transform for instant jump.")]
    public Transform fixedDestination;

    [Tooltip("Press to jump straight to Fixed Destination.")]
    public Key fixedTeleportKey = Key.B;

    private CharacterController _characterController;

    void Awake()
    {
        if (xrOrigin == null)
            xrOrigin = FindFirstObjectByType<XROrigin>();

        if (rayOrigin == null)
            rayOrigin = transform;

        if (xrOrigin != null)
            _characterController = xrOrigin.GetComponent<CharacterController>();
    }

    void Update()
    {
        if (Keyboard.current == null || xrOrigin == null)
            return;

        if (drawDebugRay && rayOrigin != null)
        {
            Debug.DrawRay(rayOrigin.position, rayOrigin.forward * maxDistance, Color.cyan);
        }

        if (Keyboard.current[aimTeleportKey].wasPressedThisFrame)
        {
            TeleportAlongAim();
        }

        if (fixedDestination != null && Keyboard.current[fixedTeleportKey].wasPressedThisFrame)
        {
            ExecuteTeleport(fixedDestination.position, fixedDestination.rotation);
        }
    }

    public void TeleportAlongAim()
    {
        if (rayOrigin == null)
            return;

        if (Physics.Raycast(rayOrigin.position, rayOrigin.forward, out RaycastHit hit, maxDistance, aimLayerMask, QueryTriggerInteraction.Ignore))
        {
            Vector3 targetPos = hit.point + Vector3.up * heightOffset;
            ExecuteTeleport(targetPos, xrOrigin.transform.rotation);
        }
    }

    public void ExecuteTeleport(Vector3 destinationPosition, Quaternion destinationRotation)
    {
        if (teleportationProvider != null && teleportationProvider.isActiveAndEnabled)
        {
            var request = new TeleportRequest
            {
                destinationPosition = destinationPosition,
                destinationRotation = destinationRotation,
                matchOrientation = MatchOrientation.None
            };
            teleportationProvider.QueueTeleportRequest(request);
            return;
        }

        // Direct fallback move that temporarily disables CharacterController to avoid physics pushback
        bool hadController = _characterController != null;
        bool wasEnabled = hadController && _characterController.enabled;

        if (hadController)
            _characterController.enabled = false;

        xrOrigin.MoveCameraToWorldLocation(destinationPosition);
        xrOrigin.transform.rotation = destinationRotation;

        if (hadController)
            _characterController.enabled = wasEnabled;
    }
}