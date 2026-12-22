using UnityEngine;

// items dropped on the ground, collected when the player walks over them (trigger)
public class ItemPickup : MonoBehaviour
{
    private const string ResourcePath = "World/ItemPickup"; // inside a Resources folder

    [SerializeField] private SpriteRenderer iconRenderer;
    [Tooltip("How far from the player it falls (towards the camera, so you can see it)")]
    [SerializeField] private float dropDistance = 0.7f;
    [Tooltip("The player is on top of it when it is dropped, so the first contact does not count")]
    [SerializeField] private float ignoreTime = 0.2f;

    private ItemStack stack;
    private Transform cameraTransform;
    private float spawnTime;

    public static void Spawn(ItemStack stack, Vector3 playerPosition)
    {
        ItemPickup prefab = Resources.Load<ItemPickup>(ResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"Missing prefab Resources/{ResourcePath}");
            return;
        }

        ItemPickup pickup = Instantiate(prefab);
        pickup.Place(stack, playerPosition);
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
        transform.position = position;
    }

    void LateUpdate()
    {
        // always faces the camera
        if (cameraTransform != null)
        {
            iconRenderer.transform.rotation = cameraTransform.rotation;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (Time.time - spawnTime < ignoreTime || !other.TryGetComponent(out PlayerInventory inventory))
        {
            return;
        }

        int left = inventory.Add(stack.Item.Type, stack.Count);
        if (left <= 0)
        {
            Destroy(gameObject);
        }
        else
        {
            stack = new ItemStack(stack.Item, left); // the inventory is full, the rest stays here
        }
    }
}
