using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Extincteur VR : grab (grip) pour saisir, trigger pour pulveriser.
/// Jet d'eau continu (ParticleSystem) ; l'extinction est calculee par un lancer de spheres
/// le long de la trajectoire du jet (meme vitesse et meme gravite que les particules).
/// Sans jet assigne, ancien mode : projectiles d'eau (comme la version desktop).
/// Necessite un XRGrabInteractable sur le meme GameObject.
/// La goupille de securite (ExtinguisherSafetyPin) doit etre retiree avant de pouvoir pulveriser.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VRExtinguisherSpray : MonoBehaviour
{
    [Header("Jet d'eau continu")]
    [Tooltip("Particules du jet, enfant de la buse. Vide = ancien mode projectiles.")]
    [SerializeField] private ParticleSystem waterStream;
    [Tooltip("Intensite retiree par seconde quand le jet touche le feu.")]
    [SerializeField] private float extinguishRate = 0.22f;
    [SerializeField] private float streamRange = 5f;
    [SerializeField] private float castRadius = 0.15f;
    [SerializeField] private int castSegments = 10;
    [SerializeField] private float pushForce = 4f;
    [Tooltip("Eclaboussures emises au point d'impact (systeme en espace monde).")]
    [SerializeField] private ParticleSystem splash;
    [SerializeField] private float splashPerSecond = 150f;
    [Tooltip("Optionnel : effet instancie a l'impact (en plus des eclaboussures).")]
    [SerializeField] private GameObject impactPrefab;
    [SerializeField] private float impactInterval = 0.25f;
    [SerializeField] private float impactLifetime = 1.5f;

    [Header("Ancien mode projectiles")]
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
    private float nextImpact;
    private float splashBudget;
    private Transform holderRoot;
    private readonly RaycastHit[] castHits = new RaycastHit[16];
    private readonly System.Collections.Generic.HashSet<FireController> firesHit = new System.Collections.Generic.HashSet<FireController>();

    /// <summary>Dernier point d'impact du jet (pour le debug et les tests).</summary>
    public Vector3? LastStreamHit { get; private set; }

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

        // Le jet ne doit couler que pendant la pulverisation, quel que soit le reglage du prefab
        if (waterStream != null)
        {
            ParticleSystem.MainModule main = waterStream.main;
            main.playOnAwake = false;
            waterStream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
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
            // Le jet ignore le corps du joueur (rig XR)
            var origin = interactor.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            holderRoot = origin != null ? origin.transform : null;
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
        if (waterStream != null) waterStream.Play(true);
    }

    private void StopSpray()
    {
        if (!IsSpraying) return;
        IsSpraying = false;
        LastStreamHit = null;
        if (waterStream != null)
            waterStream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (sprayVfx != null)
            sprayVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void Spray()
    {
        if (waterStream != null) { SprayStream(); return; }
        if (nozzle == null || waterPrefab == null) return;
        if (Time.time < nextShot) return;
        nextShot = Time.time + 1f / shotsPerSecond;

        Vector3 dir = nozzle.forward;
        Rigidbody ball = Instantiate(waterPrefab, nozzle.position, Quaternion.LookRotation(dir));
        ball.linearVelocity = dir * speed + Random.insideUnitSphere * spread;
    }

    // Suit la trajectoire des particules par segments ; eteint les feux traverses,
    // s'arrete au premier obstacle solide (mur, sol, objet).
    private void SprayStream()
    {
        ParticleSystem.MainModule main = waterStream.main;
        float speed0 = Mathf.Max(0.1f, main.startSpeed.constant);
        Vector3 gravity = Physics.gravity * main.gravityModifier.constant;
        float totalTime = Mathf.Min(main.startLifetime.constant, streamRange / speed0);
        float dt = totalTime / Mathf.Max(1, castSegments);

        Vector3 pos = waterStream.transform.position;
        Vector3 vel = waterStream.transform.forward * speed0;
        firesHit.Clear();
        LastStreamHit = null;

        for (int i = 0; i < castSegments; i++)
        {
            Vector3 next = pos + vel * dt + 0.5f * gravity * dt * dt;
            Vector3 step = next - pos;
            float len = step.magnitude;
            if (len < 1e-4f) break;

            int n = Physics.SphereCastNonAlloc(pos, castRadius, step / len, castHits, len, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(castHits, 0, n, HitComparer.Instance);
            for (int h = 0; h < n; h++)
            {
                Collider c = castHits[h].collider;
                if (c.transform.IsChildOf(transform) || (holderRoot != null && c.transform.IsChildOf(holderRoot))) continue;

                FireController fire = c.GetComponentInParent<FireController>();
                if (fire != null && firesHit.Add(fire)) fire.ApplyExtinguisher(extinguishRate * Time.deltaTime);
                if (c.isTrigger) continue;

                // Obstacle solide : fin du jet
                Vector3 point = castHits[h].distance > 0f ? castHits[h].point : pos;
                LastStreamHit = point;
                if (castHits[h].rigidbody != null && !castHits[h].rigidbody.isKinematic)
                    castHits[h].rigidbody.AddForceAtPosition(step / len * pushForce, point, ForceMode.Force);
                SpawnImpact(point, castHits[h].normal);
                return;
            }
            pos = next;
            vel += gravity * dt;
        }
    }

    private void SpawnImpact(Vector3 point, Vector3 normal)
    {
        if (splash != null)
        {
            splash.transform.SetPositionAndRotation(point + normal * 0.02f, Quaternion.LookRotation(normal));
            splashBudget += splashPerSecond * Time.deltaTime;
            int count = (int)splashBudget;
            if (count > 0)
            {
                if (!splash.isPlaying) splash.Play(false);
                splash.Emit(count);
                splashBudget -= count;
            }
        }
        if (impactPrefab == null || Time.time < nextImpact) return;
        nextImpact = Time.time + impactInterval;
        Quaternion rot = Quaternion.FromToRotation(Vector3.up, normal) * impactPrefab.transform.rotation;
        Destroy(Instantiate(impactPrefab, point, rot), impactLifetime);
    }

    private class HitComparer : System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly HitComparer Instance = new HitComparer();
        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }

    private void SendHaptic()
    {
        if (!isHeld) return;
        InputDevice device = InputDevices.GetDeviceAtXRNode(holdingNode);
        if (device.isValid)
            device.SendHapticImpulse(0, hapticAmplitude, hapticDuration);
    }
}
