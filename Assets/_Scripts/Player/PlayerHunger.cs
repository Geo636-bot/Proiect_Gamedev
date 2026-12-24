using System;
using UnityEngine;
using UnityEngine.InputSystem;

// hunger meter that drains over time and can be refilled by eating berries (R)
[RequireComponent(typeof(PlayerInventory))]
public class PlayerHunger : MonoBehaviour
{
    [Header("Hunger")]
    [SerializeField, Min(1f)] private float maxHunger = 100f;
    [SerializeField, Min(0f)] private float drainPerSecond = 1.2f;
    [SerializeField, Min(1f)] private float sprintDrainMultiplier = 1.5f;
    [SerializeField, Range(0.1f, 1f)] private float campfireDrainMultiplier = 0.5f;

    [Header("Eating")]
    [SerializeField, Min(1f)] private float berryRestoreAmount = 25f;
    [SerializeField, Min(0f)] private float eatCooldown = 0.35f;

    public float CurrentHunger { get; private set; }
    public float MaxHunger => maxHunger;
    public float NormalizedHunger => maxHunger > 0f ? CurrentHunger / maxHunger : 0f;
    public bool IsStarved { get; private set; }

    public event Action<float, float> Changed;
    public event Action<float> Ate;
    public event Action Starved;
    public event Action HungerDroppedBelowQuarter;   // fired once when hunger falls below 25%

    private PlayerInventory inventory;
    private Vector3 lastPosition;
    private float nextEatTime;
    private float lastNotifiedHunger;
    private bool lowHungerNotified;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        CurrentHunger = maxHunger;
        lastNotifiedHunger = CurrentHunger;
        lastPosition = transform.position;
    }

    void Start()
    {
        Changed?.Invoke(CurrentHunger, maxHunger);
    }

    void Update()
    {
        if (IsStarved || Time.timeScale <= 0f)
        {
            return;
        }

        DrainHunger();
        HandleEatInput();
        lastPosition = transform.position;
    }

    // consumes one berry from inventory if the player is hungry
    public bool TryEatBerry()
    {
        if (IsStarved || Time.time < nextEatTime)
        {
            return false;
        }

        if (inventory == null || inventory.GetCount(ResourceType.Berries) <= 0)
        {
            return false;
        }

        if (CurrentHunger >= maxHunger - 0.01f)
        {
            return false;
        }

        inventory.Add(ResourceType.Berries, -1);
        nextEatTime = Time.time + eatCooldown;

        float restored = Restore(berryRestoreAmount);
        Ate?.Invoke(restored);
        return true;
    }

    public float Restore(float amount)
    {
        if (IsStarved || amount <= 0f)
        {
            return 0f;
        }

        float before = CurrentHunger;
        CurrentHunger = Mathf.Min(maxHunger, CurrentHunger + amount);
        float gained = CurrentHunger - before;

        if (gained > 0f)
        {
            NotifyChanged();
            // allow the growl to fire again next time hunger drops below the threshold
            if (CurrentHunger >= maxHunger * 0.25f)
            {
                lowHungerNotified = false;
            }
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
        if (IsMovingAndSprinting())
        {
            rate *= sprintDrainMultiplier;
        }
        if (Campfire.IsNearLitCampfire(transform.position))
        {
            rate *= campfireDrainMultiplier;
        }

        CurrentHunger = Mathf.Max(0f, CurrentHunger - rate * Time.deltaTime);

        // stomach growl once when hunger drops below 25%
        if (!lowHungerNotified && !IsStarved && CurrentHunger < maxHunger * 0.25f)
        {
            lowHungerNotified = true;
            HungerDroppedBelowQuarter?.Invoke();
        }

        if (CurrentHunger <= 0f)
        {
            IsStarved = true;
            NotifyChanged();
            Starved?.Invoke();
            return;
        }

        // avoid firing UI updates every single micro-frame
        if (Mathf.Abs(CurrentHunger - lastNotifiedHunger) >= 0.25f)
        {
            NotifyChanged();
        }
    }

    private void HandleEatInput()
    {
        bool eatPressed =
            (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

        if (eatPressed)
        {
            TryEatBerry();
        }
    }

    private bool IsMovingAndSprinting()
    {
        bool moved = (transform.position - lastPosition).sqrMagnitude > 0.0001f;
        if (!moved)
        {
            return false;
        }

        bool sprintHeld =
            (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed) ||
            (Gamepad.current != null && Gamepad.current.leftStickButton.isPressed);

        return sprintHeld;
    }

    private void NotifyChanged()
    {
        lastNotifiedHunger = CurrentHunger;
        Changed?.Invoke(CurrentHunger, maxHunger);
    }
}
