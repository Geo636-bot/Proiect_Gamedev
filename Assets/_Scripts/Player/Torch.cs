using System;
using UnityEngine;

// player torch that burns when dark
public class Torch : MonoBehaviour
{
    [SerializeField] private FlameEffect flame;
    [SerializeField] private Light glow;
    [SerializeField] private float glowIntensity = 5f;
    [SerializeField] private float flameSize = 0.45f;
    [SerializeField] private float fadeTime = 1f;

    public static event Action Lit;

    private DayNightCycle cycle;
    private float strength;

    void Awake()
    {
        flame.Show(0f, flameSize);
        glow.enabled = false;
    }

    void Start()
    {
        cycle = FindAnyObjectByType<DayNightCycle>();
    }

    void Update()
    {
        if (cycle.IsDark && strength == 0f)
        {
            Lit?.Invoke();
        }
        strength = Mathf.MoveTowards(strength, cycle.IsDark ? 1f : 0f, Time.deltaTime / fadeTime);
        flame.Show(strength, flameSize);
        glow.enabled = strength > 0f;
        glow.intensity = glowIntensity * strength * Mathf.Lerp(0.8f, 1.1f, Mathf.PerlinNoise(Time.time * 6f, 0f));
    }
}
