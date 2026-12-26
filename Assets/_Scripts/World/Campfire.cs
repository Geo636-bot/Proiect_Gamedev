using System;
using System.Collections.Generic;
using UnityEngine;

// a fire that burns fuel
public class Campfire : MonoBehaviour
{
    private static readonly List<Campfire> ActiveCampfires = new List<Campfire>();

    [Header("Fuel")]
    [SerializeField, Min(1f)] private float maxFuel = 100f;
    [SerializeField, Min(0f)] private float startFuel = 50f;
    [SerializeField] private float dayBurnRate = 0.25f; // per second
    [SerializeField] private float nightBurnRate = 0.9f;
    [SerializeField] private float sputterFuel = 10f; // flickers below this fuel
    [SerializeField] private bool burnsForever; // used in the main menu

    [Header("Look")]
    [SerializeField] private float warmthRadius = 6f;
    [SerializeField] private float maxLightIntensity = 10f;
    [SerializeField] private float maxLightRange = 18f;
    [SerializeField] private float flameSize = 1.9f;
    [SerializeField] private Light fireLight;
    [SerializeField] private FlameEffect flame;

    [Header("When it grows")]
    [SerializeField] private float flareTime = 1.8f;
    [SerializeField] private float flareStrength = 1.3f;
    [SerializeField] private float jumpTime = 0.35f; // seconds the flame jumps or shrinks

    public float Fuel { get; private set; }
    public float MaxFuel => maxFuel;
    public float FirstMaxFuel { get; private set; } // before it has grown
    public float FuelRatio => Mathf.Clamp01(Fuel / maxFuel);
    public bool IsLit => Fuel > 0f;
    public float WarmthRadius => warmthRadius * growth;

    // gets weaker below 60% fuel
    private float LightStrength => Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(FuelRatio * 1.6f));

    public event Action<Campfire> Lit;
    public event Action<Campfire> Extinguished;

    private DayNightCycle cycle;
    private float flickerSeed;
    private float growth = 1f;
    private float flareEndTime;
    private float jumpEndTime;
    private float jumpSize;

    public static bool IsNearLitCampfire(Vector3 position)
    {
        foreach (Campfire fire in ActiveCampfires)
        {
            Vector3 offset = position - fire.transform.position;
            offset.y = 0f;
            if (fire.IsLit && offset.sqrMagnitude <= fire.WarmthRadius * fire.WarmthRadius)
            {
                return true;
            }
        }
        return false;
    }

    void Awake()
    {
        FirstMaxFuel = maxFuel;
        Fuel = Mathf.Min(startFuel, maxFuel);
        flickerSeed = UnityEngine.Random.Range(0f, 100f);
    }

    void Start()
    {
        cycle = FindAnyObjectByType<DayNightCycle>();
    }

    void OnEnable()
    {
        ActiveCampfires.Add(this);
    }

    void OnDisable()
    {
        ActiveCampfires.Remove(this);
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        if (IsLit && !burnsForever)
        {
            bool isNight = cycle != null && cycle.IsNight;
            AddFuel(-(isNight ? nightBurnRate : dayBurnRate) * Time.deltaTime);
        }
        UpdateFireVisuals();
    }

    // negative amount removes fuel
    public void AddFuel(float amount)
    {
        bool wasLit = IsLit;
        Fuel = Mathf.Clamp(Fuel + amount, 0f, maxFuel);
        if (IsLit != wasLit)
        {
            if (IsLit)
            {
                Lit?.Invoke(this);
            }
            else
            {
                Extinguished?.Invoke(this);
            }
        }
    }

    // bigger after every night
    public void Grow(float newGrowth, float extraMaxFuel, float extraFuel)
    {
        growth = newGrowth;
        maxFuel += extraMaxFuel;
        AddFuel(extraFuel);
        flareEndTime = Time.time + flareTime;
    }

    // positive is up, negative is down
    public void Jump(float size)
    {
        jumpSize = size;
        jumpEndTime = Time.time + jumpTime;
    }

    private void UpdateFireVisuals()
    {
        float flare = 1f + flareStrength * Mathf.Clamp01((flareEndTime - Time.time) / flareTime);
        float jump = 1f + jumpSize * Mathf.Clamp01((jumpEndTime - Time.time) / jumpTime);
        float strength = LightStrength * jump;
        float dying = Fuel < sputterFuel ? Mathf.Lerp(0.35f, 1f, Fuel / sputterFuel) : 1f;
        flame.Show(IsLit ? strength * dying : 0f, flameSize * growth * Mathf.Sqrt(flare) * Mathf.Lerp(1f, jump, 0.5f));

        fireLight.enabled = IsLit;
        if (!IsLit)
        {
            return;
        }
        float time = Time.time + flickerSeed;
        float flicker = 0.88f + 0.12f * Mathf.Sin(time * 11f) + 0.06f * Mathf.Sin(time * 23f);
        if (Fuel < sputterFuel && Mathf.PerlinNoise(Time.time * 7f, flickerSeed) < 0.45f)
        {
            flicker *= 0.4f;
        }
        fireLight.intensity = maxLightIntensity * growth * strength * flicker * flare;
        fireLight.range = maxLightRange * growth * Mathf.Lerp(0.55f, 1f, strength) * flare;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.55f, 0.15f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, warmthRadius);
    }
}
