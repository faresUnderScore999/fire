using UnityEngine;
using Unity.XR.CoreUtils;

/// <summary>
/// Verrouille/deverrouille les controles joueur (locomotion VR ou PlayerMove desktop).
/// En VR : desactive les providers de locomotion trouves sous le XROrigin.
/// En desktop : delegue a PlayerMove.ControlsEnabled + verrouillage du curseur.
/// Utilisation : PlayerControlLock.Instance.Lock() / Unlock().
/// </summary>
public class PlayerControlLock : MonoBehaviour
{
    public static PlayerControlLock Instance { get; private set; }

    [Tooltip("Laisser vide : detecte automatiquement le mode VR ou desktop.")]
    [SerializeField] private bool forceDesktopMode;

    private PlayerMove playerMove;
    private MonoBehaviour[] locomotionProviders;
    private bool isVR;
    private int lockCount;

    public bool IsLocked => lockCount > 0;
    public bool IsVR => isVR;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        if (forceDesktopMode)
        {
            SetupDesktop();
            return;
        }

        XROrigin xrOrigin = GetComponentInParent<XROrigin>();
        if (xrOrigin == null) xrOrigin = FindAnyObjectByType<XROrigin>();

        if (xrOrigin != null)
            SetupVR(xrOrigin);
        else
            SetupDesktop();
    }

    private void SetupVR(XROrigin origin)
    {
        isVR = true;
        // Cherche tous les LocomotionProvider (move, turn, teleport) sous le rig
        // On stocke en tant que MonoBehaviour pour eviter un couplage dur au type exact
        var all = origin.GetComponentsInChildren<MonoBehaviour>(true);
        var list = new System.Collections.Generic.List<MonoBehaviour>();
        foreach (var mb in all)
        {
            // Verifie si le type herite de LocomotionProvider par son nom de base
            System.Type t = mb.GetType();
            while (t != null && t != typeof(MonoBehaviour))
            {
                if (t.Name == "LocomotionProvider")
                {
                    list.Add(mb);
                    break;
                }
                t = t.BaseType;
            }
        }
        locomotionProviders = list.ToArray();
    }

    private void SetupDesktop()
    {
        isVR = false;
        playerMove = GetComponent<PlayerMove>();
        if (playerMove == null) playerMove = FindAnyObjectByType<PlayerMove>();
    }

    /// <summary>Desactive les controles (empilable : chaque Lock doit etre suivi d'un Unlock).</summary>
    public void Lock()
    {
        lockCount++;
        if (lockCount == 1) ApplyLock(true);
    }

    /// <summary>Reactive les controles quand tous les verrous sont retires.</summary>
    public void Unlock()
    {
        lockCount = Mathf.Max(0, lockCount - 1);
        if (lockCount == 0) ApplyLock(false);
    }

    /// <summary>Force le deverrouillage total (utile au restart).</summary>
    public void ForceUnlock()
    {
        lockCount = 0;
        ApplyLock(false);
    }

    private void ApplyLock(bool locked)
    {
        if (isVR)
        {
            if (locomotionProviders != null)
                foreach (var p in locomotionProviders)
                    if (p != null) p.enabled = !locked;
            // Pas de curseur en VR
        }
        else
        {
            if (playerMove != null) playerMove.ControlsEnabled = !locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }
    }
}
