using System;
using System.Collections;
using UnityEngine;

// gathers resources and feeds the fire
[RequireComponent(typeof(PlayerInventory))]
public class PlayerGatherer : MonoBehaviour
{
    private const string ResourceTag = "Resource";
    public const float HitMoment = 0.4f; // part of swing when it hits

    [Header("Gathering")]
    [SerializeField] private float gatherRadius = 2f;
    [SerializeField] private float scanInterval = 0.1f;
    [SerializeField, Min(1)] private int unitsWithTool = 2;
    [SerializeField] private LayerMask resourceLayers = ~0;

    [Header("One swing")]
    [SerializeField] private float handSeconds = 0.62f;
    [SerializeField] private float toolSeconds = 0.5f;
    [SerializeField] private float pickSeconds = 0.3f; // for berries and mushrooms
    [SerializeField] private float swingStamina = 8f;
    [SerializeField, Range(0f, 1f)] private float walkFactor = 0.4f; // slower walk during a swing
    [SerializeField] private float extraReach = 0.5f; // extra range when it hits

    [Header("How far the monsters in the dens can hear it")]
    [SerializeField] private float woodNoise = 17f;
    [SerializeField] private float stoneNoise = 21f; // also for iron

    [Header("Great fire")]
    [SerializeField] private float fireReach = 2.4f; // measured from the stones
    [SerializeField, Range(0f, 1f)] private float fuelShare = 0.1f; // part of full fuel per log
    [SerializeField] private float feedInterval = 0.25f; // seconds between logs, holding F

    // closest resource, can be null
    public ResourceNode CurrentTarget { get; private set; }
    // the target needs a swing
    public bool CanSwing => CurrentTarget != null && IsHard(CurrentTarget.Type);
    // near a fire that needs wood
    public bool IsAtFire { get; private set; }
    public bool HasWood => inventory.GetCount(ResourceType.Wood) > 0;
    public bool CanFeed => IsAtFire && HasWood;
    public bool IsWorking => work != null;
    public BossLoot Loot { get; private set; } // boss loot close to the player

    public event Action<ResourceNode> TargetChanged;
    public event Action PlaceChanged; // reached or left fire or loot
    public static event Action<Vector3, float> MadeNoise; // place and hearing distance

    public event Action<ResourceType, float> Started; // resource and seconds of the swing
    public event Action<ResourceType> Gathered;
    public event Action Refused; // gathering is not possible
    public event Action TooTired;

    private PlayerInventory inventory;
    private PlayerMovement movement;
    private PlayerGear gear;
    private PlayerControls controls;
    private readonly Collider[] hits = new Collider[16];
    private float nextScanTime;
    private float nextFeedTime;
    private Coroutine work; // the current swing

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        movement = GetComponent<PlayerMovement>();
        controls = new PlayerControls();
    }

    void Start()
    {
        gear = GetComponent<PlayerGear>();
    }

    public bool HasToolFor(ResourceNode node)
    {
        return (!node.NeedsAxe || gear.HasAxe) && (!node.NeedsPickaxe || gear.HasPickaxe);
    }

    void OnEnable()
    {
        controls.Player.Enable();
    }

    void OnDisable()
    {
        controls.Player.Disable();
    }

    void OnDestroy()
    {
        controls.Dispose();
    }

    void Update()
    {
        // do not scan every frame
        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + scanInterval;
            RefreshTarget();
        }

        if (IsWorking || Time.timeScale <= 0f)
        {
            return;
        }
        bool pressed = controls.Player.Interact.WasPressedThisFrame();
        if (pressed)
        {
            RefreshTarget();
            Interact();
        }
        else if (CanFeed && Time.time >= nextFeedTime && controls.Player.Interact.IsPressed())
        {
            Feed();
        }
    }

    private void Interact()
    {
        if (Loot != null)
        {
            Loot.Take();
            nextScanTime = 0f;
        }
        else if (CanFeed)
        {
            Feed();
        }
        else if (CurrentTarget != null && !CanSwing && CanGather(CurrentTarget))
        {
            work = StartCoroutine(Work(CurrentTarget, pickSeconds, int.MaxValue));
        }
        else if (CurrentTarget != null)
        {
            Refused?.Invoke();
        }
    }

    // false when not ready yet
    public bool TrySwing()
    {
        if (IsWorking)
        {
            return false;
        }
        RefreshTarget();
        if (!CanSwing)
        {
            return false;
        }

        ResourceType type = CurrentTarget.Type;
        bool hasTool = gear.ToolFor(type) != null;
        if (!CanGather(CurrentTarget))
        {
            Refused?.Invoke();
        }
        else if (!movement.UseStamina(swingStamina))
        {
            TooTired?.Invoke();
        }
        else
        {
            int units = hasTool && type != ResourceType.Iron ? unitsWithTool : 1;
            work = StartCoroutine(Work(CurrentTarget, hasTool ? toolSeconds : handSeconds, units));
        }
        return true;
    }

    private void Feed()
    {
        nextFeedTime = Time.time + feedInterval;
        inventory.Add(ResourceType.Wood, -1);
        ThrownThing.ThrowAt(ThrownThing.LogPath, transform.position + Vector3.up * 0.4f, GreatFire.Current.transform.position + Vector3.up * 0.5f);
        GreatFire.Current.Feed(fuelShare * GreatFire.Current.Fire.MaxFuel);
        movement.Face(GreatFire.Current.transform.position - transform.position);
        Gathered?.Invoke(ResourceType.Berries); // only for the hand movement
    }

    private bool IsAtHungryFire()
    {
        GreatFire fire = GreatFire.Current;
        if (fire == null || (CurrentTarget != null && !CanSwing))
        {
            return false;
        }

        Vector3 toFire = fire.transform.position - transform.position;
        toFire.y = 0f;
        bool hasRoom = fire.Fire.FuelRatio <= 1f - fuelShare * 0.5f;
        if (!hasRoom || toFire.magnitude > fire.Radius + fireReach)
        {
            return false;
        }
        // not through a wall
        return !Physics.Raycast(transform.position, toFire.normalized, out RaycastHit hit, toFire.magnitude, ~0, QueryTriggerInteraction.Ignore)
            || hit.collider.GetComponentInParent<Structure>() == null;
    }

    private IEnumerator Work(ResourceNode node, float seconds, int units)
    {
        movement.Slow(walkFactor, seconds);
        movement.Face(node.transform.position - transform.position, seconds);
        Started?.Invoke(node.Type, seconds);

        yield return new WaitForSeconds(seconds * HitMoment);
        if (enabled && node != null && CanGather(node) && DistanceTo(node) <= gatherRadius + extraReach)
        {
            Take(node, units);
        }
        yield return new WaitForSeconds(seconds * (1f - HitMoment));
        work = null;
    }

    // cancels the current swing
    public void StopWorking()
    {
        if (IsWorking)
        {
            StopCoroutine(work);
            work = null;
            movement.Slow(1f, 0f);
            movement.StopFacing();
            gear.StopSwing();
        }
    }

    private float DistanceTo(ResourceNode node)
    {
        return Vector3.Distance(node.GetComponent<Collider>().ClosestPoint(transform.position), transform.position);
    }

    private bool CanGather(ResourceNode node)
    {
        return HasToolFor(node) && inventory.CanAdd(node.Type);
    }

    private void Take(ResourceNode node, int units)
    {
        int amount = 0;
        ResourceType type = node.Type;
        while (amount < units && node.TryGather(transform.position, out type))
        {
            amount++;
        }
        if (amount == 0)
        {
            return;
        }

        int left = inventory.Add(type, amount);
        if (left > 0)
        {
            ItemPickup.Spawn(new ItemStack(inventory.GetItem(type), left), transform.position);
        }
        GainPopup.Spawn(inventory.GetItem(type), amount, Vector3.Lerp(node.transform.position, transform.position, 0.35f) + Vector3.up, transform);
        Gathered?.Invoke(type);
        if (IsHard(type))
        {
            MadeNoise?.Invoke(transform.position, type == ResourceType.Wood ? woodNoise : stoneNoise);
        }
    }

    // hitting it is loud
    public static bool IsHard(ResourceType type)
    {
        return type == ResourceType.Wood || type == ResourceType.Stone || type == ResourceType.Iron;
    }

    private void RefreshTarget()
    {
        ResourceNode closest = FindClosestResource();

        // also catches destroyed resources
        if (!ReferenceEquals(closest, CurrentTarget))
        {
            CurrentTarget = closest;
            TargetChanged?.Invoke(CurrentTarget);
        }

        bool isAtFire = IsAtHungryFire();
        BossLoot loot = BossLoot.FindNear(transform.position);
        if (isAtFire != IsAtFire || !ReferenceEquals(loot, Loot))
        {
            IsAtFire = isAtFire;
            Loot = loot;
            PlaceChanged?.Invoke();
        }
    }

    private ResourceNode FindClosestResource()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, gatherRadius, hits, resourceLayers,
            QueryTriggerInteraction.Collide);

        ResourceNode closest = null;
        float closestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i];
            if (!hit.CompareTag(ResourceTag) || !hit.TryGetComponent(out ResourceNode node))
            {
                continue;
            }
            // skip empty bushes
            if (node.IsEmpty)
            {
                continue;
            }

            float distance = (hit.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = node;
            }
        }
        return closest;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, gatherRadius);
    }
}
