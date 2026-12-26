using UnityEngine;
using UnityEngine.InputSystem;

// uses and drops items
[RequireComponent(typeof(PlayerInventory))]
public class PlayerItemActions : MonoBehaviour
{
    private PlayerInventory inventory;
    private PlayerModes modes;
    private PlayerHunger hunger;
    private PlayerControls controls;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        controls = new PlayerControls();
    }

    void Start()
    {
        modes = GetComponent<PlayerModes>();
    }

    void OnEnable()
    {
        controls.Player.QuickBar.performed += OnQuickBar;
        controls.Player.Enable();
    }

    void OnDisable()
    {
        controls.Player.QuickBar.performed -= OnQuickBar;
        controls.Player.Disable();
    }

    void OnDestroy()
    {
        controls.Dispose();
    }

    // false if nothing happened
    public bool Use(int slot)
    {
        ItemStack stack = inventory.GetSlot(slot);
        if (Time.timeScale <= 0f || stack.IsEmpty || !stack.Item.IsEdible)
        {
            return false;
        }

        // hunger may be missing in Awake
        if (hunger == null && !TryGetComponent(out hunger))
        {
            return false;
        }

        inventory.PreferredSlot = slot;
        bool eaten = hunger.TryEat(stack.Item.Type);
        inventory.PreferredSlot = -1;
        return eaten;
    }

    public void Drop(int slot)
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        ItemStack stack = inventory.TakeSlot(slot);
        if (!stack.IsEmpty)
        {
            ItemPickup.Spawn(stack, transform.position);
        }
    }

    // bindings match the slot order
    private void OnQuickBar(InputAction.CallbackContext context)
    {
        int slot = context.action.GetBindingIndexForControl(context.control);
        if (slot >= 0 && slot < PlayerInventory.QuickBarSize && !modes.UsesNumbers)
        {
            Use(slot);
        }
    }
}
