using System;
using System.Collections.Generic;
using UnityEngine;

// an item lying on the ground
public class ItemPickup : MonoBehaviour
{
    private const string ResourcePath = "World/ItemPickup";

    [SerializeField] private SpriteRenderer iconRenderer;
    [Tooltip("How far from the player it falls (towards the camera, so you can see it)")]
    [SerializeField] private float dropDistance = 0.7f;
    [Tooltip("The player is on top of it when it is dropped, so the first contact does not count")]
    [SerializeField] private float ignoreTime = 0.2f;

    public static event Action Collected;
    public static event Action<ItemData> ToolCollected; // the core of an elite
    public static event Action Dropped; // by the player

    [Header("Drops from monsters")]
    [SerializeField] private float pullDistance = 4.5f;
    [SerializeField] private float pullSpeed = 9f;
    [SerializeField] private float joinDistance = 2.5f; // closer drops become one

    private static readonly List<ItemPickup> Drops = new List<ItemPickup>(); // from monsters

    public ItemStack Stack => stack;
    public bool IsPulled => pullTarget != null;

    private ItemStack stack;
    private Transform cameraTransform;
    private Transform pullTarget; // null means it stays put
    private PlayerInventory pullInventory;
    private float spawnTime;

    public static void Spawn(ItemStack stack, Vector3 playerPosition, Transform pulledBy = null)
    {
        ItemPickup prefab = Resources.Load<ItemPickup>(ResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"Missing prefab Resources/{ResourcePath}");
            return;
        }
        if (pulledBy != null && TryJoin(stack, playerPosition))
        {
            return;
        }

        Create(prefab, stack, playerPosition, pulledBy);
        if (pulledBy == null)
        {
            Dropped?.Invoke();
        }
    }

    // places an item from a save
    public static void Put(ItemStack stack, Vector3 position, Transform pulledBy)
    {
        ItemPickup pickup = Create(Resources.Load<ItemPickup>(ResourcePath), stack, position, pulledBy);
        pickup.transform.position = position;
    }

    private static ItemPickup Create(ItemPickup prefab, ItemStack stack, Vector3 position, Transform pulledBy)
    {
        ItemPickup pickup = Instantiate(prefab);
        pickup.pullTarget = pulledBy;
        pickup.pullInventory = pulledBy != null ? pulledBy.GetComponent<PlayerInventory>() : null;
        pickup.Place(stack, position);
        if (pulledBy != null)
        {
            Drops.Add(pickup);
        }
        return pickup;
    }

    // joins close drops of one kind
    private static bool TryJoin(ItemStack stack, Vector3 position)
    {
        foreach (ItemPickup other in Drops)
        {
            Vector3 offset = other.transform.position - position;
            offset.y = 0f;
            if (other.stack.Item == stack.Item && offset.magnitude < other.joinDistance)
            {
                other.stack = new ItemStack(stack.Item, other.stack.Count + stack.Count);
                return true;
            }
        }
        return false;
    }

    void OnDestroy()
    {
        Drops.Remove(this);
    }

    private void Place(ItemStack newStack, Vector3 playerPosition)
    {
        stack = newStack;
        iconRenderer.sprite = stack.Item.Icon;
        spawnTime = Time.time;

        Vector3 toCamera = Vector3.back;
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            toCamera = Vector3.ProjectOnPlane(-cameraTransform.forward, Vector3.up).normalized;
        }
        Vector3 position = playerPosition + toCamera * dropDistance;
        position.y = 0f; // the ground is at 0

        // never outside the map
        float tooDeep = Darkness.Current.DepthOutside(position) + 1f;
        transform.position = Vector3.MoveTowards(position, Vector3.zero, Mathf.Max(0f, tooDeep));
    }

    void Update()
    {
        bool canMove = pullTarget != null && !stack.IsEmpty && Time.time - spawnTime >= 0.6f;
        if (!canMove || !pullInventory.CanAdd(stack.Item.Type))
        {
            return;
        }

        Vector3 target = pullTarget.position;
        target.y = transform.position.y;
        if ((target - transform.position).sqrMagnitude < pullDistance * pullDistance)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, pullSpeed * Time.deltaTime);
        }
    }

    void LateUpdate()
    {
        // always faces the camera
        if (cameraTransform != null)
        {
            iconRenderer.transform.rotation = cameraTransform.rotation;
        }
    }

    // retry after a full inventory
    void OnTriggerStay(Collider other)
    {
        if (pullTarget != null)
        {
            Collect(other);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        Collect(other);
    }

    private void Collect(Collider other)
    {
        bool justDropped = pullTarget == null && Time.time - spawnTime < ignoreTime;
        // empty means already collected
        if (stack.IsEmpty || justDropped || !other.TryGetComponent(out PlayerInventory inventory))
        {
            return;
        }

        int left = inventory.Add(stack.Item.Type, stack.Count);
        if (left < stack.Count)
        {
            Collected?.Invoke();
            if (stack.Item.IsTool)
            {
                ToolCollected?.Invoke(stack.Item);
            }
        }
        if (left <= 0)
        {
            stack = default;
            Destroy(gameObject);
        }
        else
        {
            stack = new ItemStack(stack.Item, left); // the rest stays on the ground
        }
    }
}
