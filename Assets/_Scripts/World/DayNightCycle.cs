using System;
using UnityEngine;

public enum DayPhase
{
    Dawn,
    Day,
    Dusk,
    Night
}

// runs the clock and the sun
public class DayNightCycle : MonoBehaviour
{
    private const float DawnStart = 0.22f;
    private const float DuskStart = 0.74f;
    private const float NightStart = 0.85f;

    [Header("Timing, in seconds")]
    [SerializeField, Min(1f)] private float daySeconds = 160f;
    [SerializeField, Min(1f)] private float duskSeconds = 40f; // enough time to walk home
    [SerializeField, Min(1f)] private float nightSeconds = 60f;
    [SerializeField, Range(0f, 1f)] private float startTimeOfDay = 0.30f; // about 7 in the morning
    [SerializeField] private float sunriseSeconds = 3f; // when all monsters are dead

    [Header("Sun reference (optional - auto-finds Directional Light)")]
    [SerializeField] private Light sunLight;

    [Header("Sun intensity")]
    [SerializeField] private float dayIntensity = 1.2f;
    [SerializeField] private float duskIntensity = 0.55f;
    [SerializeField] private float nightIntensity = 0.5f;

    [Header("Sun colors")]
    [SerializeField] private Color dawnColor = new Color(1.00f, 0.72f, 0.48f, 1f);
    [SerializeField] private Color dayColor = new Color(1.00f, 0.96f, 0.88f, 1f);
    [SerializeField] private Color duskColor = new Color(0.95f, 0.52f, 0.32f, 1f);
    [SerializeField] private Color nightColor = new Color(0.32f, 0.44f, 0.72f, 1f);

    [Header("Ambient colors")]
    [SerializeField] private Color daySkyAmbient = new Color(0.62f, 0.69f, 0.80f, 1f);
    [SerializeField] private Color nightSkyAmbient = new Color(0.22f, 0.27f, 0.42f, 1f);
    [SerializeField] private Color dayEquatorAmbient = new Color(0.47f, 0.49f, 0.45f, 1f);
    [SerializeField] private Color nightEquatorAmbient = new Color(0.16f, 0.19f, 0.30f, 1f);
    [SerializeField] private Color dayGroundAmbient = new Color(0.25f, 0.23f, 0.20f, 1f);
    [SerializeField] private Color nightGroundAmbient = new Color(0.04f, 0.04f, 0.06f, 1f);

    public int CurrentDay { get; private set; } = 1;
    public float TimeOfDay { get; private set; }
    public DayPhase CurrentPhase { get; private set; }
    public bool IsNight => CurrentPhase == DayPhase.Night;
    public bool IsDark => IsNight || CurrentPhase == DayPhase.Dusk;
    // 0 is day, 1 is night
    public float DuskProgress => IsNight ? 1f : Mathf.InverseLerp(DuskStart, NightStart, TimeOfDay);
    // passed part of day or night
    public float Progress => IsNight
        ? Mathf.Repeat(TimeOfDay - NightStart, 1f) / (1f - NightStart + DawnStart)
        : (TimeOfDay - DawnStart) / (NightStart - DawnStart);

    public event Action<DayPhase> PhaseChanged;
    public event Action NightStarted;
    public event Action DayStarted;

    private bool isRushing; // the sun comes up early
    private float rushSpeed;
    private Color initialSkyAmbient;
    private Color initialEquatorAmbient;
    private Color initialGroundAmbient;
    private bool savedAmbient;

    public string FormattedClock
    {
        get
        {
            int tens = Mathf.FloorToInt(TimeOfDay * 24f * 6f) % 144; // only every ten minutes
            return $"{tens / 6:00}:{tens % 6 * 10:00}";
        }
    }

    void Awake()
    {
        TimeOfDay = Mathf.Repeat(startTimeOfDay, 1f);
        CurrentPhase = EvaluatePhase(TimeOfDay);

        initialSkyAmbient = RenderSettings.ambientSkyColor;
        initialEquatorAmbient = RenderSettings.ambientEquatorColor;
        initialGroundAmbient = RenderSettings.ambientGroundColor;
        savedAmbient = true;

        FindSunIfNeeded();
        ApplyLighting();
    }

    void OnDestroy()
    {
        if (savedAmbient)
        {
            RenderSettings.ambientSkyColor = initialSkyAmbient;
            RenderSettings.ambientEquatorColor = initialEquatorAmbient;
            RenderSettings.ambientGroundColor = initialGroundAmbient;
        }
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        TimeOfDay = Mathf.Repeat(TimeOfDay + Time.deltaTime * ClockSpeed(), 1f);

        DayPhase nextPhase = EvaluatePhase(TimeOfDay);
        if (nextPhase != CurrentPhase)
        {
            DayPhase oldPhase = CurrentPhase;
            CurrentPhase = nextPhase;
            PhaseChanged?.Invoke(CurrentPhase);

            if (CurrentPhase == DayPhase.Night)
            {
                NightStarted?.Invoke();
            }
            else if (oldPhase == DayPhase.Night && CurrentPhase == DayPhase.Dawn)
            {
                // new day at dawn, not midnight
                CurrentDay++;
                DayStarted?.Invoke();
            }
        }

        ApplyLighting();
    }

    // from a saved game
    public void Restore(int day, float time)
    {
        CurrentDay = day;
        TimeOfDay = time;
        CurrentPhase = EvaluatePhase(time);
        ApplyLighting();
    }

    public void SetNightLength(float seconds)
    {
        nightSeconds = seconds;
    }

    // night won, the sun comes up
    public void EndNight()
    {
        if (IsNight && !isRushing)
        {
            rushSpeed = Mathf.Repeat(startTimeOfDay - TimeOfDay, 1f) / sunriseSeconds;
            isRushing = true;
        }
    }

    // share of the day per second
    private float ClockSpeed()
    {
        isRushing = isRushing && (IsNight || TimeOfDay < startTimeOfDay);
        if (isRushing)
        {
            return rushSpeed;
        }
        switch (CurrentPhase)
        {
            case DayPhase.Night:
                return (1f - NightStart + DawnStart) / nightSeconds;
            case DayPhase.Dusk:
                return (NightStart - DuskStart) / duskSeconds;
            default:
                return (DuskStart - startTimeOfDay) / daySeconds;
        }
    }

    private void FindSunIfNeeded()
    {
        if (sunLight != null)
        {
            return;
        }

        Light[] lights = FindObjectsByType<Light>();
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type == LightType.Directional)
            {
                sunLight = lights[i];
                break;
            }
        }
    }

    private void ApplyLighting()
    {
        // 0 at midnight, 1 at noon
        float sunHeight = -Mathf.Cos(TimeOfDay * Mathf.PI * 2f); // from -1 to 1
        float daylightFactor = Mathf.SmoothStep(0f, 1f, (sunHeight + 0.25f) / 0.75f);

        if (sunLight != null)
        {
            // never too low, even at night
            float pitch = Mathf.Lerp(28f, 62f, daylightFactor);
            // turns back slowly, shadows never jump
            float yaw = IsNight
                ? Mathf.Lerp(SunYaw(NightStart), SunYaw(DawnStart), Progress)
                : SunYaw(TimeOfDay);
            sunLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            sunLight.color = EvaluateSunColor(TimeOfDay);
            sunLight.intensity = EvaluateSunIntensity(TimeOfDay, daylightFactor);
        }

        RenderSettings.ambientSkyColor = Color.Lerp(nightSkyAmbient, daySkyAmbient, daylightFactor);
        RenderSettings.ambientEquatorColor = Color.Lerp(nightEquatorAmbient, dayEquatorAmbient, daylightFactor);
        RenderSettings.ambientGroundColor = Color.Lerp(nightGroundAmbient, dayGroundAmbient, daylightFactor);
    }

    private static float SunYaw(float t)
    {
        return Mathf.Lerp(-60f, 120f, t);
    }

    private Color EvaluateSunColor(float t)
    {
        if (t < 0.20f)
        {
            return nightColor;
        }
        if (t < 0.28f)
        {
            return Color.Lerp(nightColor, dawnColor, (t - 0.20f) / 0.08f);
        }
        if (t < 0.36f)
        {
            return Color.Lerp(dawnColor, dayColor, (t - 0.28f) / 0.08f);
        }
        if (t < 0.72f)
        {
            return dayColor;
        }
        if (t < 0.80f)
        {
            return Color.Lerp(dayColor, duskColor, (t - 0.72f) / 0.08f);
        }
        if (t < 0.88f)
        {
            return Color.Lerp(duskColor, nightColor, (t - 0.80f) / 0.08f);
        }
        return nightColor;
    }

    private float EvaluateSunIntensity(float t, float daylightFactor)
    {
        float curve = Mathf.Lerp(nightIntensity, dayIntensity, daylightFactor);
        if (t < 0.5f)
        {
            return curve;
        }
        // evening sun stays a bit stronger
        float evening = Mathf.Lerp(duskIntensity, nightIntensity, Mathf.InverseLerp(DuskStart, NightStart, t));
        return Mathf.Max(curve, evening);
    }

    private static DayPhase EvaluatePhase(float t)
    {
        if (t >= DawnStart && t < 0.32f)
        {
            return DayPhase.Dawn;
        }
        if (t >= 0.32f && t < 0.74f)
        {
            return DayPhase.Day;
        }
        if (t >= DuskStart && t < NightStart)
        {
            return DayPhase.Dusk;
        }
        return DayPhase.Night;
    }
}
