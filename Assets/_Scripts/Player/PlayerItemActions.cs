using UnityEngine;
using UnityEngine.InputSystem;

// what you can do with the items: use them (keys 1-6 for the quick bar) or drop them on the ground
[RequireComponent(typeof(PlayerInventory))]
public class PlayerItemActions : MonoBehaviour
{
    private PlayerInventory inventory;
    private PlayerHunger hunger;
    private PlayerControls controls;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        controls = new PlayerControls();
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

    // returns false if nothing happened (empty slot, not edible, not hungry)
    public bool Use(int slot)
    {
        ItemStack stack = inventory.GetSlot(slot);
        if (Time.timeScale <= 0f || stack.IsEmpty || !stack.Item.IsEdible)
        {
            return false;
        }

        // PlayerHunger is added at runtime, so it may not be there yet in Awake
        if (hunger == null && !TryGetComponent(out hunger))
        {
            return false;
        }

        inventory.PreferredSlot = slot;
        bool eaten = hunger.TryEatBerry();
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

    // the bindings are in the same order as the slots (1 = first slot)
    private void OnQuickBar(InputAction.CallbackContext context)
    {
        int slot = context.action.GetBindingIndexForControl(context.control);
        if (slot >= 0 && slot < PlayerInventory.QuickBarSize)
        {
            Use(slot);
        }
    }
}
