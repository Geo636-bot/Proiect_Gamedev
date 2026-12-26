using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// hunger that drains over time
[RequireComponent(typeof(PlayerInventory))]
public class PlayerHunger : MonoBehaviour
{
    [Header("Hunger")]
    [SerializeField, Min(1f)] private float maxHunger = 100f;
    [SerializeField, Min(0f)] private float drainPerSecond = 0.45f;
    [SerializeField, Min(1f)] private float sprintDrainMultiplier = 1.5f;
    [SerializeField, Range(0.1f, 1f)] private float campfireDrainMultiplier = 0.5f;

    [Header("Low hunger")]
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;
    [SerializeField] private float growlInterval = 12f;
    [SerializeField, Min(0f)] private float starvingDamagePerSecond = 4f; // health lost at zero hunger

    [Header("Eating")]
    [SerializeField, Min(0f)] private float eatCooldown = 1f;
    [SerializeField, Range(0f, 1f)] private float hurtBelow = 0.75f; // below this health, healing food first

    public float CurrentHunger { get; private set; }
    public float MaxHunger => maxHunger;
    public float NormalizedHunger => maxHunger > 0f ? CurrentHunger / maxHunger : 0f;
    public bool IsLow => NormalizedHunger <= lowThreshold;
    public bool IsStarving => CurrentHunger <= 0f;
    public bool WouldHeal => IsHurt && FindFood().Exists(food => food.HealthRestore > 0f);
    public bool HasFood => FindFood().Count > 0;

    private bool IsHurt => health != null && health.Current < health.Max * hurtBelow;

    public event Action<float, float> Changed;
    public event Action<float> Ate;
    public event Action StomachGrowled; // repeats while hunger is low
    public event Action NothingToEat;

    private PlayerInventory inventory;
    private PlayerMovement movement;
    private PlayerHealth health;
    private float nextEatTime;
    private float lastNotifiedHunger;
    private float nextGrowlTime;
    private readonly List<ItemData> foods = new List<ItemData>();

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        movement = GetComponent<PlayerMovement>();
        CurrentHunger = maxHunger;
        lastNotifiedHunger = CurrentHunger;
    }

    void Start()
    {
        health = GetComponent<PlayerHealth>();
        Changed?.Invoke(CurrentHunger, maxHunger);
    }

    void Update()
    {
        if (Time.timeScale <= 0f || (health != null && health.IsDead))
        {
            return;
        }

        DrainHunger();
        HandleEatInput();
    }

    // from a saved game
    public void Load(float value)
    {
        CurrentHunger = Mathf.Clamp(value, 0f, maxHunger);
        NotifyChanged();
    }

    // healing food first when hurt
    public bool TryEatAny()
    {
        int order = IsHurt ? -1 : 1;
        FindFood().Sort((a, b) => order * a.HealthRestore.CompareTo(b.HealthRestore));
        foreach (ItemData food in foods.ToArray())
        {
            if (TryEat(food.Type))
            {
                return true;
            }
        }
        return false;
    }

    private List<ItemData> FindFood()
    {
        foods.Clear();
        for (int i = 0; i < PlayerInventory.SlotCount; i++)
        {
            ItemStack slot = inventory.GetSlot(i);
            if (!slot.IsEmpty && slot.Item.IsEdible)
            {
                foods.Add(slot.Item);
            }
        }
        return foods;
    }

    public bool TryEat(ResourceType type)
    {
        ItemData food = inventory.GetItem(type);
        bool isDead = health != null && health.IsDead;
        if (isDead || Time.time < nextEatTime || food == null || !food.IsEdible || inventory.GetCount(type) <= 0)
        {
            return false;
        }

        bool fillsHunger = food.HungerRestore > 0f && CurrentHunger < maxHunger - 0.01f;
        bool heals = food.HealthRestore > 0f && health != null && health.Current < health.Max;
        if (!fillsHunger && !heals)
        {
            return false;
        }

        inventory.Add(type, -1);
        nextEatTime = Time.time + eatCooldown;
        float restored = Restore(food.HungerRestore);
        if (health != null)
        {
            health.Heal(food.HealthRestore);
        }
        Ate?.Invoke(restored);
        return true;
    }

    public float Restore(float amount)
    {
        if (amount <= 0f)
        {
            return 0f;
        }

        float before = CurrentHunger;
        CurrentHunger = Mathf.Min(maxHunger, CurrentHunger + amount);
        float gained = CurrentHunger - before;

        if (gained > 0f)
        {
            NotifyChanged();
        }
        return gained;
    }

    private void DrainHunger()
    {
        if (drainPerSecond <= 0f)
        {
            return;
        }

        float rate = drainPerSecond;
        if (movement != null && movement.IsSprinting)
        {
            rate *= sprintDrainMultiplier;
        }
        if (Campfire.IsNearLitCampfire(transform.position))
        {
            rate *= campfireDrainMultiplier;
        }

        CurrentHunger = Mathf.Max(0f, CurrentHunger - rate * Time.deltaTime);

        if (IsStarving && health != null)
        {
            health.Drain(starvingDamagePerSecond * Time.deltaTime, DeathCause.Hunger);
        }
        Growl();

        // avoid UI updates every frame
        bool hitZero = IsStarving && lastNotifiedHunger > 0f;
        if (hitZero || Mathf.Abs(CurrentHunger - lastNotifiedHunger) >= 0.25f)
        {
            NotifyChanged();
        }
    }

    private void Growl()
    {
        if (!IsLow)
        {
            nextGrowlTime = 0f;
            return;
        }

        if (Time.time >= nextGrowlTime)
        {
            nextGrowlTime = Time.time + (IsStarving ? growlInterval * 0.5f : growlInterval);
            StomachGrowled?.Invoke();
        }
    }

    private void HandleEatInput()
    {
        bool eatPressed =
            (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

        if (eatPressed)
        {
            if (!TryEatAny() && !HasFood)
            {
                NothingToEat?.Invoke();
            }
        }
    }

    private void NotifyChanged()
    {
        lastNotifiedHunger = CurrentHunger;
        Changed?.Invoke(CurrentHunger, maxHunger);
    }
}
