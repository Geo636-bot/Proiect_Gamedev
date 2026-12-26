using System;
using System.Collections;
using UnityEngine;

// the main fire of the base
[RequireComponent(typeof(Campfire))]
public class GreatFire : MonoBehaviour
{
    private const string ResourcePath = "World/GreatFire"; // inside a Resources folder

    [Header("Growing")]
    [SerializeField] private float growthPerNight = 0.12f;
    [SerializeField] private float maxGrowth = 1.9f;
    [SerializeField] private float fuelPerNight = 20f; // extra fuel and extra room

    [Header("Shadows, only when it is dark")]
    [SerializeField] private Light glow;
    [SerializeField, Range(0f, 1f)] private float shadowStrength = 0.75f;

    [Header("Attacked")]
    [SerializeField] private float radius = 1.35f; // of the stones
    [SerializeField] private int burnBack = 2; // damage to a biting monster
    [SerializeField, Range(0f, 1f)] private float lowFuel = 0.3f;

    [Header("Saves the player once per night")]
    [SerializeField] private float saveRadius = 5f; // monsters inside are thrown back
    [SerializeField] private float fuelAfterSave = 8f;

    [Header("After a night")]
    [SerializeField] private float shake = 0.15f;
    [SerializeField] private Light wave; // light that runs from the fire
    [SerializeField] private float waveTime = 4.5f;
    [SerializeField] private float waveHeight = 5f;

    public static GreatFire Current { get; private set; }

    public static event Action Grew;
    public event Action Bitten;
    public event Action Fed;
    public event Action GotLow;
    public event Action SavedPlayer;

    public Campfire Fire { get; private set; }
    public float Radius => radius;

    private SurvivalGoal goal;
    private Darkness darkness;
    private WorldGenerator world;
    private CameraFollow cameraFollow;
    private DayNightCycle cycle;
    private float waveBrightness;
    private bool wasLow;
    private bool hasSaved;
    private PlayerHealth player;

    // the golden heart on the HUD
    public bool CanSave => !hasSaved && Fire.IsLit;
    public bool HasSaved => hasSaved;

    public static GreatFire CreateFromResources()
    {
        return Instantiate(Resources.Load<GreatFire>(ResourcePath));
    }

    void Awake()
    {
        Current = this;
        Fire = GetComponent<Campfire>();
    }

    public void Initialize(SurvivalGoal targetGoal, Darkness targetDarkness, PlayerHealth targetPlayer)
    {
        goal = targetGoal;
        darkness = targetDarkness;
        player = targetPlayer;
        player.LastChance = TrySave;
        world = FindAnyObjectByType<WorldGenerator>();
        cameraFollow = FindAnyObjectByType<CameraFollow>();
        cycle = FindAnyObjectByType<DayNightCycle>();
        waveBrightness = wave.intensity;
        goal.NightSurvived += OnNightSurvived;
        Monster.Killed += OnMonsterKilled;
    }

    void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
        if (goal != null)
        {
            goal.NightSurvived -= OnNightSurvived;
        }
        Monster.Killed -= OnMonsterKilled;
    }

    void Update()
    {
        darkness.FireStrength = Fire.IsLit ? Fire.FuelRatio : 0f;
        bool isLow = Fire.FuelRatio < lowFuel;
        if (isLow && !wasLow && Fire.IsLit)
        {
            GotLow?.Invoke();
        }
        wasLow = isLow;

        // fire shadows only when dark
        glow.shadowStrength = Mathf.MoveTowards(glow.shadowStrength, cycle.IsDark ? shadowStrength : 0f, 0.5f * Time.deltaTime);
    }

    public void Feed(float fuel)
    {
        Fire.AddFuel(fuel);
        Fire.Jump(0.5f);
        Fed?.Invoke();
    }

    public void TakeBite(float fuel, Monster monster)
    {
        if (!Fire.IsLit)
        {
            return;
        }
        Fire.AddFuel(-fuel);
        Fire.Jump(-0.45f);
        BurstEffect.Spawn(transform.position + Vector3.up * 0.8f, new Color(1f, 0.6f, 0.2f), 12, 0.12f);
        monster.Ignite(burnBack);
        Bitten?.Invoke();
    }

    // saves the player, costs fuel
    private bool TrySave()
    {
        if (!CanSave)
        {
            return false;
        }
        hasSaved = true;
        darkness.Forgive();
        Fire.AddFuel(Mathf.Min(0f, fuelAfterSave - Fire.Fuel));
        SendLight(player.transform.position);
        StartCoroutine(ThrowBack());
        SavedPlayer?.Invoke();
        return true;
    }

    // wait until monsters finished moving
    private IEnumerator ThrowBack()
    {
        yield return new WaitForFixedUpdate();
        foreach (Monster monster in Monster.Alive.ToArray())
        {
            Vector3 offset = monster.transform.position - player.transform.position;
            offset.y = 0f;
            if (offset.magnitude < saveRadius)
            {
                monster.Throw(player.transform.position, 14f, 1f);
                monster.Ignite(3);
            }
        }
    }

    // sends light to a place
    public void SendLight(Vector3 target)
    {
        StopAllCoroutines();
        StartCoroutine(SendWave(target));
    }

    // from a saved game
    public void Restore(int nights, float fuel, bool wasUsed)
    {
        hasSaved = wasUsed;
        Grow(nights, fuelPerNight * nights);
        Fire.AddFuel(fuel - Fire.Fuel);
    }

    private void Grow(int nights, float moreFuel)
    {
        float growth = Mathf.Min(1f + growthPerNight * nights, maxGrowth);
        Fire.Grow(growth, moreFuel, moreFuel);
        darkness.FireGrowth = growth;
    }

    private void OnNightSurvived(int nights)
    {
        hasSaved = false;
        Grow(nights, fuelPerNight);
        world.GrowBack();
        cameraFollow.Shake(shake, 1.2f);
        SendLight(transform.position);
        Grew?.Invoke();
    }

    // full again after a boss
    private void OnMonsterKilled(Monster monster)
    {
        if (monster is Boss)
        {
            Fire.AddFuel(Fire.MaxFuel);
            Fire.Jump(1.5f);
            SendLight(transform.position);
            Grew?.Invoke();
        }
    }

    private IEnumerator SendWave(Vector3 target)
    {
        wave.enabled = true;
        for (float time = 0f; time < waveTime; time += Time.deltaTime)
        {
            float t = time / waveTime;
            float way = Mathf.SmoothStep(0f, 1f, t * 1.7f);
            wave.transform.position = Vector3.Lerp(transform.position, target, way) + Vector3.up * waveHeight;
            wave.intensity = waveBrightness * Mathf.Sin(t * Mathf.PI);
            yield return null;
        }
        wave.enabled = false;
    }
}
