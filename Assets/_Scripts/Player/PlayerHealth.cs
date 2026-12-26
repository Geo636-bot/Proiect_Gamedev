using System;
using UnityEngine;

public enum DeathCause
{
    Hit,
    Hunger,
    Darkness
}

// player health, heals only near fire
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(0f)] private float hitCooldown = 0.5f;

    [Header("Regen")]
    [SerializeField, Min(0f)] private float regenPerSecond = 5f;
    [SerializeField, Min(0f)] private float regenDelay = 4f;

    [Header("Saved by the great fire")]
    [SerializeField, Range(0f, 1f)] private float savedHealth = 0.5f;
    [SerializeField] private float savedSeconds = 2.5f; // without any damage

    public float Current { get; private set; }
    public float Max => maxHealth;
    public bool IsDead => Current <= 0f;
    public DeathCause Cause { get; private set; }
    public float DamageFactor { get; set; } = 1f; // less with armor
    public bool IsHealing { get; private set; }
    // true saves the player from death
    public Func<bool> LastChance { get; set; }

    // current and max health
    public event Action<float, float> Changed;
    public event Action Damaged;
    public event Action<int> Hit; // how much a monster took
    public event Action Died;

    private PlayerHunger hunger;
    private float nextHitTime;
    private float savedEndTime;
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
        bool fed = hunger == null || !hunger.IsLow;
        bool canHeal = !IsDead && Current < maxHealth && fed && Time.time >= regenStartTime;
        IsHealing = canHeal && Campfire.IsNearLitCampfire(transform.position);
        if (!IsHealing)
        {
            return;
        }

        Current = Mathf.Min(maxHealth, Current + regenPerSecond * Time.deltaTime);
        Changed?.Invoke(Current, maxHealth);
    }

    // load after the cores
    public void Restore(float value)
    {
        Current = Mathf.Clamp(value, 1f, maxHealth);
        Changed?.Invoke(Current, maxHealth);
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }
        Current = Mathf.Min(maxHealth, Current + amount);
        Changed?.Invoke(Current, maxHealth);
    }

    public bool TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f || Time.time < nextHitTime)
        {
            return false;
        }

        nextHitTime = Time.time + hitCooldown;
        int loss = Mathf.Max(1, Mathf.RoundToInt(amount * DamageFactor));
        Damaged?.Invoke();
        Hit?.Invoke(loss);
        Lose(loss, DeathCause.Hit);
        return true;
    }

    // no hits for a moment
    public void Protect(float seconds)
    {
        nextHitTime = Mathf.Max(nextHitTime, Time.time + seconds);
    }

    // slow loss from hunger or darkness
    public void Drain(float amount, DeathCause cause)
    {
        if (!IsDead && amount > 0f && Time.time >= savedEndTime)
        {
            Lose(amount, cause);
        }
    }

    public void AddMaxHealth(float amount)
    {
        maxHealth += amount;
        Heal(amount);
    }

    private void Lose(float amount, DeathCause cause)
    {
        regenStartTime = Time.time + regenDelay;
        bool isDeadly = Current - amount <= 0f;
        if (isDeadly && LastChance != null && LastChance())
        {
            Current = maxHealth * savedHealth;
            savedEndTime = Time.time + savedSeconds;
            Protect(savedSeconds);
            Changed?.Invoke(Current, maxHealth);
            return;
        }

        Current = Mathf.Max(0f, Current - amount);
        Changed?.Invoke(Current, maxHealth);
        if (IsDead)
        {
            Cause = cause;
            Died?.Invoke();
        }
    }
}
