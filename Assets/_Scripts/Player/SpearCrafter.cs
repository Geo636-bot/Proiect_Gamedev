using System;
using UnityEngine;
using UnityEngine.InputSystem;

// crafts a spear with V
[RequireComponent(typeof(PlayerInventory))]
public class SpearCrafter : MonoBehaviour
{
    [SerializeField, Min(0)] private int woodCost = 2;
    [SerializeField, Min(0)] private int stoneCost = 2;

    public int WoodCost => woodCost;
    public int StoneCost => stoneCost;
    public bool HasSpear => inventory.GetCount(ResourceType.Spear) > 0;

    public event Action Crafted;
    public event Action Failed;

    private PlayerInventory inventory;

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

        bool pressed =
            (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame);
        if (pressed)
        {
            TryCraft();
        }
    }

    public bool TryCraft()
    {
        bool canCraft = !HasSpear
            && inventory.GetCount(ResourceType.Wood) >= woodCost
            && inventory.GetCount(ResourceType.Stone) >= stoneCost
            && inventory.CanAdd(ResourceType.Spear);
        if (!canCraft)
        {
            Failed?.Invoke();
            return false;
        }

        inventory.Add(ResourceType.Wood, -woodCost);
        inventory.Add(ResourceType.Stone, -stoneCost);
        inventory.Add(ResourceType.Spear, 1);
        Crafted?.Invoke();
        return true;
    }
}
