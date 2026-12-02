using System;
using UnityEngine;

public enum DayPhase
{
    Dawn,
    Day,
    Dusk,
    Night
}

// drives the directional sun light and ambient colors across a full day/night loop
public class DayNightCycle : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField, Min(10f)] private float dayDurationSeconds = 90f;
    [SerializeField, Range(0f, 1f)] private float startTimeOfDay = 0.30f; // ~07:12 morning

    [Header("Sun reference (optional - auto-finds Directional Light)")]
    [SerializeField] private Light sunLight;

    [Header("Sun intensity")]
    [SerializeField] private float dayIntensity = 1.2f;
    [SerializeField] private float duskIntensity = 0.55f;
    [SerializeField] private float nightIntensity = 0.16f;

    [Header("Sun colors")]
    [SerializeField] private Color dawnColor = new Color(1.00f, 0.72f, 0.48f, 1f);
    [SerializeField] private Color dayColor = new Color(1.00f, 0.96f, 0.88f, 1f);
    [SerializeField] private Color duskColor = new Color(0.95f, 0.52f, 0.32f, 1f);
    [SerializeField] private Color nightColor = new Color(0.32f, 0.44f, 0.72f, 1f);

    [Header("Ambient colors")]
    [SerializeField] private Color daySkyAmbient = new Color(0.62f, 0.69f, 0.80f, 1f);
    [SerializeField] private Color nightSkyAmbient = new Color(0.08f, 0.11f, 0.20f, 1f);
    [SerializeField] private Color dayEquatorAmbient = new Color(0.47f, 0.49f, 0.45f, 1f);
    [SerializeField] private Color nightEquatorAmbient = new Color(0.06f, 0.08f, 0.14f, 1f);
    [SerializeField] private Color dayGroundAmbient = new Color(0.25f, 0.23f, 0.20f, 1f);
    [SerializeField] private Color nightGroundAmbient = new Color(0.04f, 0.04f, 0.06f, 1f);

    public int CurrentDay { get; private set; } = 1;
    public float TimeOfDay { get; private set; }
    public DayPhase CurrentPhase { get; private set; }
    public bool IsNight => CurrentPhase == DayPhase.Night;

    public event Action<int> DayChanged;
    public event Action<DayPhase> PhaseChanged;
    public event Action NightStarted;
    public event Action DayStarted;

    private Color initialSkyAmbient;
    private Color initialEquatorAmbient;
    private Color initialGroundAmbient;
    private bool savedAmbient;

    public string FormattedClock
    {
        get
        {
            float totalHours = TimeOfDay * 24f;
            int hours = Mathf.FloorToInt(totalHours) % 24;
            int minutes = Mathf.FloorToInt((totalHours - Mathf.Floor(totalHours)) * 60f);
            return $"{hours:00}:{minutes:00}";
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
        if (Time.timeScale <= 0f || dayDurationSeconds <= 0f)
        {
            return;
        }

        float previousTime = TimeOfDay;
        TimeOfDay += Time.deltaTime / dayDurationSeconds;

        if (TimeOfDay >= 1f)
        {
            TimeOfDay -= 1f;
            CurrentDay++;
            DayChanged?.Invoke(CurrentDay);
        }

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
                DayStarted?.Invoke();
            }
        }

        // avoid warning for unused local when only using TimeOfDay directly
        if (previousTime != TimeOfDay)
        {
            ApplyLighting();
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
        // smooth daylight curve: 0 at midnight (0.0), 1 at noon (0.5)
        float sunHeight = -Mathf.Cos(TimeOfDay * Mathf.PI * 2f); // -1..1
        float daylightFactor = Mathf.SmoothStep(0f, 1f, (sunHeight + 0.25f) / 1.15f);

        if (sunLight != null)
        {
            // keep a readable overhead angle even at night so moonlight still casts subtle depth
            float pitch = Mathf.Lerp(28f, 62f, daylightFactor);
            float yaw = Mathf.Lerp(-60f, 120f, TimeOfDay);
            sunLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            sunLight.color = EvaluateSunColor(TimeOfDay);
            sunLight.intensity = EvaluateSunIntensity(TimeOfDay, daylightFactor);
        }

        RenderSettings.ambientSkyColor = Color.Lerp(nightSkyAmbient, daySkyAmbient, daylightFactor);
        RenderSettings.ambientEquatorColor = Color.Lerp(nightEquatorAmbient, dayEquatorAmbient, daylightFactor);
        RenderSettings.ambientGroundColor = Color.Lerp(nightGroundAmbient, dayGroundAmbient, daylightFactor);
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
        if (t >= 0.72f && t <= 0.84f)
        {
            float duskT = Mathf.InverseLerp(0.72f, 0.84f, t);
            return Mathf.Lerp(dayIntensity, duskIntensity, duskT);
        }
        return Mathf.Lerp(nightIntensity, dayIntensity, daylightFactor);
    }

    private static DayPhase EvaluatePhase(float t)
    {
        if (t >= 0.22f && t < 0.32f)
        {
            return DayPhase.Dawn;
        }
        if (t >= 0.32f && t < 0.74f)
        {
            return DayPhase.Day;
        }
        if (t >= 0.74f && t < 0.85f)
        {
            return DayPhase.Dusk;
        }
        return DayPhase.Night;
    }
}
