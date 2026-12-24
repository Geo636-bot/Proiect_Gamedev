using System;
using UnityEngine;

// player health, comes back slowly when not hungry
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(0f)] private float hitCooldown = 0.5f;

    [Header("Regen")]
    [SerializeField, Min(0f)] private float regenPerSecond = 2f;
    [SerializeField, Min(0f)] private float regenDelay = 6f;
    [SerializeField, Range(0f, 1f)] private float regenMinHunger = 0.4f;

    public float Current { get; private set; }
    public float Max => maxHealth;
    public bool IsDead => Current <= 0f;

    // (current, max)
    public event Action<float, float> Changed;
    public event Action Damaged;
    public event Action Died;

    private PlayerHunger hunger;
    private float nextHitTime;
    private float regenStartTime;

    void Awake()
    {
        Current = maxHealth;
    }

    void Start()
    {
        hunger = GetComponent<PlayerHunger>();
    }

    void Update()
    {
        bool fed = hunger == null || hunger.NormalizedHunger >= regenMinHunger;
        if (IsDead || Current >= maxHealth || !fed || Time.time < regenStartTime)
        {
            return;
        }

        Current = Mathf.Min(maxHealth, Current + regenPerSecond * Time.deltaTime);
        Changed?.Invoke(Current, maxHealth);
    }

    public bool TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f || Time.time < nextHitTime)
        {
            return false;
        }

        nextHitTime = Time.time + hitCooldown;
        regenStartTime = Time.time + regenDelay;
        Current = Mathf.Max(0f, Current - amount);
        Changed?.Invoke(Current, maxHealth);
        Damaged?.Invoke();
        if (IsDead)
        {
            Died?.Invoke();
        }
        return true;
    }
}
