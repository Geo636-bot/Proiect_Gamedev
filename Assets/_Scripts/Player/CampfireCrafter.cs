using System;
using UnityEngine;
using UnityEngine.InputSystem;

// lets the player craft a campfire (3 Wood + 2 Stone) or refuel a nearby one (1 Wood) with C
[RequireComponent(typeof(PlayerInventory))]
public class CampfireCrafter : MonoBehaviour
{
    [Header("Recipe")]
    [SerializeField, Min(1)] private int woodCost = 3;
    [SerializeField, Min(1)] private int stoneCost = 2;
    [SerializeField, Min(1)] private int refuelWoodCost = 1;
    [SerializeField, Min(5f)] private float refuelSeconds = 35f;

    [Header("Placement")]
    [SerializeField] private float placeDistance = 1.9f;
    [SerializeField] private float refuelRadius = 2.6f;
    [SerializeField] private float placementCheckRadius = 0.65f;
    [SerializeField] private LayerMask blockingLayers = ~0;
    [SerializeField] private GameObject campfirePrefab;

    public int WoodCost => woodCost;
    public int StoneCost => stoneCost;
    public int RefuelWoodCost => refuelWoodCost;
    // next to a fire that needs wood
    public bool CanRefuel => FindRefuelTarget() != null;

    private PlayerInventory inventory;

    // fired when a campfire is successfully placed / refueled / an action failed
    public event Action CampfireCrafted;
    public event Action CampfireRefueled;
    public event Action CampfireFailed;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        bool craftPressed =
            (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

        if (craftPressed)
        {
            TryCraftOrRefuel();
        }
    }

    public bool TryCraftOrRefuel()
    {
        if (inventory == null)
        {
            return false;
        }

        // if standing right next to an existing campfire that can take fuel, refuel it instead
        Campfire nearby = FindRefuelTarget();
        if (nearby != null)
        {
            if (inventory.GetCount(ResourceType.Wood) >= refuelWoodCost)
            {
                inventory.Add(ResourceType.Wood, -refuelWoodCost);
                nearby.AddFuel(refuelSeconds);
                CampfireRefueled?.Invoke();
                return true;
            }

            CampfireFailed?.Invoke();
            return false;
        }

        if (!HasCraftResources())
        {
            CampfireFailed?.Invoke();
            return false;
        }

        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.forward;
        }
        forward.Normalize();

        Vector3 targetPos = transform.position + forward * placeDistance;
        targetPos.y = 0f;

        if (Physics.CheckSphere(targetPos + Vector3.up * 0.8f, placementCheckRadius, blockingLayers, QueryTriggerInteraction.Ignore))
        {
            CampfireFailed?.Invoke();
            return false;
        }

        inventory.Add(ResourceType.Wood, -woodCost);
        inventory.Add(ResourceType.Stone, -stoneCost);

        if (campfirePrefab != null)
        {
            Instantiate(campfirePrefab, targetPos, Quaternion.identity);
        }
        else
        {
            Campfire.CreateDefault(targetPos);
        }

        CampfireCrafted?.Invoke();
        return true;
    }

    private bool HasCraftResources()
    {
        return inventory != null
            && inventory.GetCount(ResourceType.Wood) >= woodCost
            && inventory.GetCount(ResourceType.Stone) >= stoneCost;
    }

    private Campfire FindRefuelTarget()
    {
        Campfire nearby = Campfire.FindClosest(transform.position, refuelRadius);
        return nearby != null && nearby.FuelRatio < 0.85f ? nearby : null;
    }
}
