using UnityEngine;

public class AjusterPieds : MonoBehaviour
{
    void Start()
    {
        CharacterController cc = GetComponent<CharacterController>();
        Animator anim = GetComponentInChildren<Animator>();
        if (cc == null || anim == null) return;

        // Bas du controller dans le monde
        float solY = transform.position.y + cc.center.y - cc.height / 2f;

        // Point le plus bas du personnage
        float basModele = float.MaxValue;
        foreach (Renderer r in anim.GetComponentsInChildren<Renderer>())
            basModele = Mathf.Min(basModele, r.bounds.min.y);

        // Decaler le personnage pour que ses pieds touchent le sol
        anim.transform.position += Vector3.up * (solY - basModele);
    }
}