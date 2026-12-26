using System;
using System.Collections.Generic;
using UnityEngine;

// content of one slot
public readonly struct ItemStack
{
    public readonly ItemData Item;
    public readonly int Count;

    public ItemStack(ItemData item, int count)
    {
        Item = item;
        Count = count;
    }

    public bool IsEmpty => Item == null || Count <= 0;
}

// inventory slots, tools are kept apart
public class PlayerInventory : MonoBehaviour
{
    public const int SlotCount = 12;
    public const int QuickBarSize = 6;
    private const string ItemsPath = "Items"; // inside a Resources folder

    // type and new total
    public event Action<ResourceType, int> Changed;
    // also when an item only moves
    public event Action SlotsChanged;

    // removing starts here, -1 is none
    public int PreferredSlot { get; set; } = -1;

    private readonly ItemStack[] slots = new ItemStack[SlotCount];
    private readonly List<ItemData> tools = new List<ItemData>();
    private readonly Dictionary<ResourceType, ItemData> items = new Dictionary<ResourceType, ItemData>();

    void Awake()
    {
        foreach (ItemData item in Resources.LoadAll<ItemData>(ItemsPath))
        {
            items[item.Type] = item;
        }
    }

    public ItemStack GetSlot(int index)
    {
        return slots[index];
    }

    public IReadOnlyList<ItemData> Tools => tools;

    // from a saved game
    public void Restore(RunSave.Stack[] savedSlots, ResourceType[] savedTools)
    {
        for (int i = 0; i < SlotCount && i < savedSlots.Length; i++)
        {
            SetSlot(i, GetItem(savedSlots[i].type), savedSlots[i].count);
        }
        tools.Clear();
        foreach (ResourceType type in savedTools)
        {
            tools.Add(GetItem(type));
        }
        SlotsChanged?.Invoke();
    }

    public ItemData GetItem(ResourceType type)
    {
        return items.TryGetValue(type, out ItemData item) ? item : null;
    }

    public int GetCount(ResourceType type)
    {
        int total = 0;
        foreach (ItemData tool in tools)
        {
            if (tool.Type == type)
            {
                total++;
            }
        }
        foreach (ItemStack slot in slots)
        {
            if (!slot.IsEmpty && slot.Item.Type == type)
            {
                total += slot.Count;
            }
        }
        return total;
    }

    // room for at least one more
    public bool CanAdd(ResourceType type)
    {
        if (GetItem(type).IsTool)
        {
            return true;
        }
        foreach (ItemStack slot in slots)
        {
            if (slot.IsEmpty || (slot.Item.Type == type && slot.Count < slot.Item.MaxStack))
            {
                return true;
            }
        }
        return false;
    }

    // negative removes, returns what is left
    public int Add(ResourceType type, int amount)
    {
        if (amount < 0)
        {
            Remove(type, -amount);
            return 0;
        }

        if (!items.TryGetValue(type, out ItemData item))
        {
            Debug.LogError($"No ItemData for {type} in Resources/{ItemsPath}", this);
            return amount;
        }

        if (item.IsTool)
        {
            for (int i = 0; i < amount; i++)
            {
                tools.Add(item);
            }
            NotifyChanged(type);
            return 0;
        }

        // fill started stacks first
        int left = amount;
        for (int i = 0; i < SlotCount && left > 0; i++)
        {
            if (slots[i].Item == item)
            {
                left = FillSlot(i, item, left);
            }
        }
        for (int i = 0; i < SlotCount && left > 0; i++)
        {
            if (slots[i].IsEmpty)
            {
                left = FillSlot(i, item, left);
            }
        }

        if (left != amount)
        {
            NotifyChanged(type);
        }
        return left;
    }

    // joins the same items, swaps others
    public void Move(int from, int to)
    {
        if (from == to || slots[from].IsEmpty)
        {
            return;
        }

        ItemStack source = slots[from];
        ItemStack target = slots[to];
        if (target.Item == source.Item && target.Count < target.Item.MaxStack)
        {
            int left = FillSlot(to, source.Item, source.Count);
            SetSlot(from, source.Item, left);
        }
        else
        {
            slots[to] = source;
            slots[from] = target;
        }
        SlotsChanged?.Invoke();
    }

    // empties the slot and returns it
    public ItemStack TakeSlot(int index)
    {
        ItemStack stack = slots[index];
        if (!stack.IsEmpty)
        {
            slots[index] = default;
            NotifyChanged(stack.Item.Type);
        }
        return stack;
    }

    private void Remove(ResourceType type, int amount)
    {
        int left = amount - tools.RemoveAll(tool => tool.Type == type);
        if (PreferredSlot >= 0)
        {
            left = TakeFromSlot(PreferredSlot, type, left);
        }
        // empties the quick bar last
        for (int i = SlotCount - 1; i >= 0 && left > 0; i--)
        {
            left = TakeFromSlot(i, type, left);
        }

        if (left != amount)
        {
            NotifyChanged(type);
        }
    }

    // returns what did not fit
    private int FillSlot(int index, ItemData item, int amount)
    {
        int count = slots[index].Count;
        int moved = Mathf.Min(amount, item.MaxStack - count);
        SetSlot(index, item, count + moved);
        return amount - moved;
    }

    // returns what is left to remove
    private int TakeFromSlot(int index, ResourceType type, int amount)
    {
        ItemStack slot = slots[index];
        if (slot.IsEmpty || slot.Item.Type != type)
        {
            return amount;
        }
        int taken = Mathf.Min(amount, slot.Count);
        SetSlot(index, slot.Item, slot.Count - taken);
        return amount - taken;
    }

    private void SetSlot(int index, ItemData item, int count)
    {
        slots[index] = count > 0 ? new ItemStack(item, count) : default;
    }

    private void NotifyChanged(ResourceType type)
    {
        SlotsChanged?.Invoke();
        Changed?.Invoke(type, GetCount(type));
    }
}
