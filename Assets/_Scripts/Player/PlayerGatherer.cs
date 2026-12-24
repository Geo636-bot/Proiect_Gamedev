using System;
using UnityEngine;

// gathers the closest resource with F
[RequireComponent(typeof(PlayerInventory))]
public class PlayerGatherer : MonoBehaviour
{
    private const string ResourceTag = "Resource";

    [Header("Gathering")]
    [SerializeField] private float gatherRadius = 2f;
    [SerializeField] private float gatherCooldown = 0.25f;
    [SerializeField] private float holdGatherInterval = 0.5f; // when you just hold F
    [SerializeField] private float scanInterval = 0.1f;
    [SerializeField] private LayerMask resourceLayers = ~0;

    // nearby resource (or null)
    public ResourceNode CurrentTarget { get; private set; }

    public event Action<ResourceNode> TargetChanged;
    public event Action<ResourceType> Gathered;

    private PlayerInventory inventory;
    private PlayerMovement movement;
    private PlayerControls controls;
    private readonly Collider[] hits = new Collider[16];
    private float nextGatherTime;
    private float nextScanTime;
    private float nextHoldGatherTime;

    void Awake()
    {
        // inventory is on the same object
        inventory = GetComponent<PlayerInventory>();
        movement = GetComponent<PlayerMovement>();
        controls = new PlayerControls();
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
        // look for resources 10 times per second, not every frame
        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + scanInterval;
            RefreshTarget();
        }

        // press F = gather once, hold F = keep gathering (a bit slower)
        bool pressed = controls.Player.Interact.WasPressedThisFrame();
        bool holding = controls.Player.Interact.IsPressed() && Time.time >= nextHoldGatherTime;
        if (pressed || holding)
        {
            nextHoldGatherTime = Time.time + holdGatherInterval;
            RefreshTarget();
            TryGather();
        }
    }

    public bool TryGather()
    {
        if (CurrentTarget == null || Time.time < nextGatherTime)
        {
            return false;
        }

        // full inventory: the resource stays on the map
        if (!inventory.CanAdd(CurrentTarget.Type))
        {
            return false;
        }

        Vector3 toTarget = CurrentTarget.transform.position - transform.position;
        if (!CurrentTarget.TryGather(out ResourceType type))
        {
            return false;
        }
        if (movement != null)
        {
            movement.Face(toTarget);
        }

        nextGatherTime = Time.time + gatherCooldown;
        inventory.Add(type, 1);
        Gathered?.Invoke(type);
        return true;
    }

    private void RefreshTarget()
    {
        ResourceNode closest = FindClosestResource();

        // ReferenceEquals also catches destroyed resources
        if (!ReferenceEquals(closest, CurrentTarget))
        {
            CurrentTarget = closest;
            TargetChanged?.Invoke(CurrentTarget);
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
            // empty bushes waiting to regrow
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
