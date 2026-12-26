using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the quick bar and the bag
public class InventoryUI : MonoBehaviour
{
    private const string ResourcePath = "UI/InventoryUI";

    [Header("Slots (the quick bar first, same order as in PlayerInventory)")]
    [SerializeField] private InventorySlotUI[] slots;

    [Header("The bag")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private float rowHeight = 118f; // crafting row and build row

    [Header("Item under the mouse")]
    [SerializeField] private Image dragIcon;
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private TMP_Text tooltipTitle;
    [SerializeField] private TMP_Text tooltipText;

    private PlayerInventory inventory;
    private PlayerItemActions actions;
    private PlayerModes modes;
    private HUDController hud;
    private InventorySlotUI hoveredSlot;
    private InventorySlotUI draggedSlot;

    public static InventoryUI Current { get; private set; }

    public static InventoryUI CreateFromResources(Transform parent)
    {
        InventoryUI prefab = Resources.Load<InventoryUI>(ResourcePath);
        return prefab != null ? Instantiate(prefab, parent, false) : null;
    }

    public void Initialize(PlayerInventory targetInventory, PlayerItemActions targetActions, PlayerModes targetModes, HUDController targetHud)
    {
        inventory = targetInventory;
        actions = targetActions;
        modes = targetModes;
        hud = targetHud;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Setup(this, i);
        }
        inventory.SlotsChanged += Refresh;
        modes.Changed += OnModeChanged;
        Refresh();
    }

    void Awake()
    {
        Current = this;
        panel.gameObject.SetActive(false);
        dragIcon.gameObject.SetActive(false);
        tooltip.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
        if (inventory != null)
        {
            inventory.SlotsChanged -= Refresh;
        }
        if (modes != null)
        {
            modes.Changed -= OnModeChanged;
        }
    }

    private void OnModeChanged(PlayerMode mode)
    {
        CancelDrag();
        HideTooltip();
        panel.gameObject.SetActive(mode == PlayerMode.Bag);
        // moves the hint above the panel
        float height = mode == PlayerMode.Bag ? panel.rect.height : mode == PlayerMode.None ? 0f : rowHeight;
        hud.SetHintOffset(height > 0f ? height + 6f : 0f);
        hud.SetBuilding(mode == PlayerMode.Build);
    }

    private void Refresh()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Show(inventory.GetSlot(i));
        }

        // the dragged item may be gone
        if (draggedSlot != null && inventory.GetSlot(draggedSlot.Index).IsEmpty)
        {
            CancelDrag();
        }
        if (hoveredSlot != null)
        {
            ShowTooltip(hoveredSlot);
        }
    }

    public void UseSlot(int index)
    {
        actions.Use(index);
    }

    public void ShowTooltip(InventorySlotUI slot)
    {
        hoveredSlot = slot;
        ItemStack stack = inventory.GetSlot(slot.Index);
        bool visible = !stack.IsEmpty && draggedSlot == null;
        tooltip.gameObject.SetActive(visible);
        if (!visible)
        {
            return;
        }

        string text = stack.Item.IsEdible ? $"{stack.Item.Description}\nRight click - Eat" : stack.Item.Description;
        FillTooltip(stack.Item.DisplayName, text, (RectTransform)slot.transform);
    }

    // for tools and crafting cards
    public void ShowTooltip(ItemData item, RectTransform place)
    {
        hoveredSlot = null;
        tooltip.gameObject.SetActive(true);
        int level = PlayerGear.LevelOf(item.Type);
        string damage = level > 0 ? $"\nDamage {inventory.GetComponent<PlayerAttack>().DamageWith(level)}" : string.Empty;
        FillTooltip(item.DisplayName, item.Description + damage, place);
    }

    private void FillTooltip(string title, string text, RectTransform place)
    {
        tooltipTitle.text = title;
        tooltipText.text = text;
        tooltip.position = place.TransformPoint(new Vector3(place.rect.center.x, place.rect.yMax + 10f, 0f));
    }

    public void HideTooltip()
    {
        hoveredSlot = null;
        tooltip.gameObject.SetActive(false);
    }

    public void BeginDrag(InventorySlotUI slot, Vector2 mousePosition)
    {
        ItemStack stack = inventory.GetSlot(slot.Index);
        if (stack.IsEmpty || Time.timeScale <= 0f)
        {
            return;
        }

        HideTooltip();
        draggedSlot = slot;
        slot.SetDragged(true);
        dragIcon.sprite = stack.Item.Icon;
        dragIcon.gameObject.SetActive(true);
        Drag(mousePosition);
    }

    public void Drag(Vector2 mousePosition)
    {
        // works only with an overlay canvas
        if (draggedSlot != null)
        {
            dragIcon.transform.position = mousePosition;
        }
    }

    public void DropOnSlot(InventorySlotUI target)
    {
        if (draggedSlot == null)
        {
            return;
        }
        int from = draggedSlot.Index;
        CancelDrag();
        inventory.Move(from, target.Index);
        ShowTooltip(target);
    }

    // droppedOn is null outside the UI
    public void EndDrag(GameObject droppedOn)
    {
        if (draggedSlot == null)
        {
            return; // already moved to another slot
        }
        int from = draggedSlot.Index;
        CancelDrag();

        bool outside = droppedOn == null || !droppedOn.transform.IsChildOf(transform);
        if (outside)
        {
            actions.Drop(from);
        }
    }

    private void CancelDrag()
    {
        if (draggedSlot != null)
        {
            draggedSlot.SetDragged(false);
            draggedSlot = null;
        }
        dragIcon.gameObject.SetActive(false);
    }
}
