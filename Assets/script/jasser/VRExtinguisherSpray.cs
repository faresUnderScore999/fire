using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Extincteur VR : grab (grip) pour saisir, trigger pour pulveriser.
/// Instancie les memes projectiles d'eau que la version desktop.
/// Necessite un XRGrabInteractable sur le meme GameObject.
/// La goupille de securite (ExtinguisherSafetyPin) doit etre retiree avant de pouvoir pulveriser.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VRExtinguisherSpray : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField] private Rigidbody waterPrefab;
    [SerializeField] private Transform nozzle;
    [SerializeField] private ParticleSystem sprayVfx;

    [Header("Jet")]
    [SerializeField] private float speed = 12f;
    [SerializeField] private float shotsPerSecond = 20f;
    [SerializeField] private float spread = 0.25f;

    [Header("Retour haptique")]
    [SerializeField] private float hapticAmplitude = 0.3f;
    [SerializeField] private float hapticDuration = 0.1f;

    [Header("Goupille")]
    [Tooltip("Laisser vide si pas de goupille.")]
    [SerializeField] private ExtinguisherSafetyPin safetyPin;

    public bool IsSpraying { get; private set; }

    private XRGrabInteractable grab;
    private bool isHeld;
    private bool triggerHeld;
    private XRNode holdingNode;
    private float nextShot;

    private InputAction pinPullAction;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);
        grab.activated.AddListener(OnActivated);
        grab.deactivated.AddListener(OnDeactivated);

        pinPullAction = new InputAction("PinPull", InputActionType.Button);
        pinPullAction.AddBinding("<XRController>{RightHand}/primaryButton");
        pinPullAction.AddBinding("<XRController>{LeftHand}/primaryButton");
        pinPullAction.performed += OnPinPullPressed;
    }

    private void OnEnable()
    {
        pinPullAction?.Enable();
    }

    private void OnDisable()
    {
        pinPullAction?.Disable();
    }

    private void OnDestroy()
    {
        if (pinPullAction != null)
        {
            pinPullAction.performed -= OnPinPullPressed;
            pinPullAction.Dispose();
        }
        if (grab == null) return;
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
        grab.activated.RemoveListener(OnActivated);
        grab.deactivated.RemoveListener(OnDeactivated);
    }

    private void OnPinPullPressed(InputAction.CallbackContext ctx)
    {
        if (isHeld && safetyPin != null && !safetyPin.IsPulled)
            safetyPin.Pull();
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        isHeld = true;
        // Determine quelle main tient l'extincteur pour le retour haptique
        var interactor = args.interactorObject as XRBaseInteractor;
        if (interactor != null)
        {
            holdingNode = interactor.handedness == InteractorHandedness.Left
                ? XRNode.LeftHand : XRNode.RightHand;
        }
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        isHeld = false;
        triggerHeld = false;
        StopSpray();
    }

    private void OnActivated(ActivateEventArgs args)
    {
        triggerHeld = true;
    }

    private void OnDeactivated(DeactivateEventArgs args)
    {
        triggerHeld = false;
        StopSpray();
    }

    private void Update()
    {
        bool canSpray = isHeld
                        && triggerHeld
                        && (safetyPin == null || safetyPin.IsPulled)
                        && (ScenarioManager.Instance == null || ScenarioManager.Instance.CanSpray);

        if (canSpray)
        {
            if (!IsSpraying) StartSpray();
            Spray();
            SendHaptic();
        }
        else if (IsSpraying)
        {
            StopSpray();
        }
    }

    private void StartSpray()
    {
        IsSpraying = true;
        if (sprayVfx != null) sprayVfx.Play();
    }

    private void StopSpray()
    {
        if (!IsSpraying) return;
        IsSpraying = false;
        if (sprayVfx != null)
            sprayVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void Spray()
    {
        if (nozzle == null || waterPrefab == null) return;
        if (Time.time < nextShot) return;
        nextShot = Time.time + 1f / shotsPerSecond;

        Vector3 dir = nozzle.forward;
        Rigidbody ball = Instantiate(waterPrefab, nozzle.position, Quaternion.LookRotation(dir));
        ball.linearVelocity = dir * speed + Random.insideUnitSphere * spread;
    }

    private void SendHaptic()
    {
        if (!isHeld) return;
        InputDevice device = InputDevices.GetDeviceAtXRNode(holdingNode);
        if (device.isValid)
            device.SendHapticImpulse(0, hapticAmplitude, hapticDuration);
    }
}
