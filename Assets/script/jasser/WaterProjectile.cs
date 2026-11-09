using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class WaterProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 1.5f;
    [SerializeField] private float extinguishPower = 0.012f;
    [SerializeField] private float gravityScale = 0.15f;
    [SerializeField] private float pushMultiplier = 3f;

    [Header("Impact effect (optional)")]
    [SerializeField] private GameObject impactPrefab;          // e.g. Water_Impact or a Splash variant
    [SerializeField] private float impactLifetime = 2f;
    [SerializeField] private float minImpactInterval = 0.15f;  // max splashes per second ≈ 1 / this

    private static float nextImpactTime;

    private Rigidbody rb;
    private Vector3 lastVelocity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => nextImpactTime = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;          // we apply a reduced gravity ourselves
    }

    private void Start() => Destroy(gameObject, lifetime);

    private void FixedUpdate()
    {
        rb.AddForce(Physics.gravity * gravityScale, ForceMode.Acceleration);
        lastVelocity = rb.linearVelocity;
    }

    private void OnTriggerEnter(Collider other)
    {
        FireController fire = other.GetComponentInParent<FireController>();
        if (fire == null) return;

        fire.ApplyExtinguisher(extinguishPower);
        SpawnImpact(transform.position, Vector3.up);
        Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        ContactPoint contact = collision.GetContact(0);

        // Feu avec un collider non-trigger
        FireController fire = collision.collider.GetComponentInParent<FireController>();
        if (fire != null) fire.ApplyExtinguisher(extinguishPower);

        if (collision.rigidbody != null)
        {
            collision.rigidbody.AddForceAtPosition(
                lastVelocity * rb.mass * pushMultiplier, contact.point, ForceMode.Impulse);
        }

        SpawnImpact(contact.point, contact.normal);
        Destroy(gameObject);
    }

    private void SpawnImpact(Vector3 position, Vector3 normal)
    {
        if (impactPrefab == null || Time.time < nextImpactTime) return;
        nextImpactTime = Time.time + minImpactInterval;

        // Keeps the prefab's authored orientation, re-aimed along the surface normal
        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal) * impactPrefab.transform.rotation;
        GameObject fx = Instantiate(impactPrefab, position, rotation);
        Destroy(fx, impactLifetime);
    }
}