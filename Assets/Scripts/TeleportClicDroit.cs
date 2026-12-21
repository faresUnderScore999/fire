using UnityEngine;
using UnityEngine.InputSystem;

public class TeleportClicDroit : MonoBehaviour
{
    public Transform rig;        // XR Origin (XR Rig)
    public Transform origine;    // Main Camera ou Right Controller
    public float distanceMax = 30f;

    void Update()
    {
        if (Mouse.current == null) return;

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            Ray ray = new Ray(origine.position, origine.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, distanceMax))
            {
                Vector3 cible = hit.point;
                cible.y = rig.position.y;

                CharacterController cc = rig.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;

                rig.position = cible;

                if (cc != null) cc.enabled = true;
            }
        }
    }
}