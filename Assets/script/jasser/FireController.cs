using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.VFX;

public class FireController : MonoBehaviour
{
    public enum FireState { Burning, Controlled }

    [Header("Intensity")]
    [Range(0f, 1f)] public float intensity = 0.6f;
    [SerializeField] private float growthRate = 0.01f;        // per second while untouched
    [SerializeField] private float controlledThreshold = 0.05f;

    [Header("Fire effects (one prefab per size)")]
    [SerializeField] private GameObject smallFirePrefab;
    [SerializeField] private GameObject mediumFirePrefab;
    [SerializeField] private GameObject bigFirePrefab;
    [Tooltip("Optional: a burning patch on the floor, shown only at the biggest size.")]
    [SerializeField] private GameObject floorFirePrefab;
    [SerializeField] private float effectsScale = 1f;
    [SerializeField, Range(0.05f, 0.95f)] private float mediumFrom = 0.35f;
    [SerializeField, Range(0.05f, 0.95f)] private float bigFrom = 0.7f;
    [SerializeField] private float hysteresis = 0.03f;        // avoids flickering between sizes

    [Header("Light")]
    [SerializeField] private Light fireLight;
    [SerializeField] private float maxLightIntensity = 3f;
    [SerializeField] private float flickerAmount = 0.25f;
    [SerializeField] private float flickerSpeed = 8f;

    [Header("Navigation and cleanup")]
    [SerializeField] private NavMeshObstacle obstacle;
    [SerializeField] private float cleanupDelay = 3f;         // lets the last flames and smoke fade

    public FireState State { get; private set; } = FireState.Burning;
    public event Action<float> OnIntensityChanged;
    public event Action<FireController> OnControlled;

    private readonly GameObject[] sizes = new GameObject[3];  // small, medium, big
    private GameObject floorFire;
    private int currentSize = -1;
    private float flickerSeed;

    private void Awake()
    {
        flickerSeed = UnityEngine.Random.value * 100f;

        sizes[0] = SpawnEffect(smallFirePrefab);
        sizes[1] = SpawnEffect(mediumFirePrefab);
        sizes[2] = SpawnEffect(bigFirePrefab);
        floorFire = SpawnEffect(floorFirePrefab);

        if (sizes[0] == null || sizes[1] == null || sizes[2] == null)
            Debug.LogWarning("FireController: assign the small, medium and big fire prefabs.", this);
    }

    private void Start() => ApplyVisuals();

    private void Update()
    {
        if (State == FireState.Burning)
            SetIntensity(intensity + growthRate * Time.deltaTime);

        UpdateLight();
    }

    public void ApplyExtinguisher(float amount)
    {
        if (State != FireState.Burning) return;
        SetIntensity(intensity - amount);
    }

    private void SetIntensity(float value)
    {
        intensity = Mathf.Clamp01(value);
        ApplyVisuals();
        OnIntensityChanged?.Invoke(intensity);

        if (intensity <= controlledThreshold) Control();
    }

    // ---- Effects ----

    private void ApplyVisuals()
    {
        int size = ChooseSize(currentSize, intensity);
        if (size == currentSize) return;

        if (currentSize >= 0) SetEffectPlaying(sizes[currentSize], false);   // old one fades out
        currentSize = size;
        SetEffectPlaying(sizes[currentSize], true);
        SetEffectPlaying(floorFire, currentSize == 2);
    }

    private int ChooseSize(int current, float value)
    {
        if (current < 0) return value < mediumFrom ? 0 : (value < bigFrom ? 1 : 2);

        if (current == 0 && value > mediumFrom + hysteresis) return 1;
        if (current == 1 && value > bigFrom + hysteresis) return 2;
        if (current == 2 && value < bigFrom - hysteresis) return 1;
        if (current == 1 && value < mediumFrom - hysteresis) return 0;
        return current;
    }

    private GameObject SpawnEffect(GameObject prefab)
    {
        if (prefab == null) return null;

        GameObject instance = Instantiate(prefab, transform);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one * effectsScale;
        SetEffectPlaying(instance, false, true);
        return instance;
    }

    private static void SetEffectPlaying(GameObject root, bool playing, bool clear = false)
    {
        if (root == null) return;

        foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (playing) ps.Play(false);
            else ps.Stop(false, clear ? ParticleSystemStopBehavior.StopEmittingAndClear
                                      : ParticleSystemStopBehavior.StopEmitting);
        }

        foreach (VisualEffect vfx in root.GetComponentsInChildren<VisualEffect>(true))
        {
            if (playing) vfx.Play();
            else vfx.Stop();
        }
    }

    private void UpdateLight()
    {
        if (fireLight == null || !fireLight.enabled) return;

        float noise = Mathf.PerlinNoise(flickerSeed, Time.time * flickerSpeed);
        float flicker = 1f + (noise - 0.5f) * 2f * flickerAmount;
        fireLight.intensity = Mathf.Lerp(0f, maxLightIntensity, intensity) * flicker;
    }

    private void Control()
    {
        State = FireState.Controlled;
        if (obstacle != null) obstacle.enabled = false;       // the NPC can walk through again

        foreach (GameObject size in sizes) SetEffectPlaying(size, false);
        SetEffectPlaying(floorFire, false);
        if (fireLight != null) fireLight.enabled = false;

        OnControlled?.Invoke(this);
        Destroy(gameObject, cleanupDelay);
    }
}