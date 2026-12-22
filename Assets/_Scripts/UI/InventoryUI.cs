using TMPro;
using UnityEngine;
using UnityEngine.UI;

// quick bar (always visible) + the rest of the slots, opened with Tab; the game keeps running
// drag = move, drag outside = drop on the ground, right click = eat
// prefab: _Prefabs/Resources/UI/InventoryUI, added to the HUD by InventoryBootstrap
public class InventoryUI : MonoBehaviour
{
    private const string ResourcePath = "UI/InventoryUI"; // inside a Resources folder

    [Header("Slots (the quick bar first, same order as in PlayerInventory)")]
    [SerializeField] private InventorySlotUI[] slots;

    [Header("Panel opened with Tab")]
    [SerializeField] private RectTransform panel;

    [Header("Item under the mouse")]
    [SerializeField] private Image dragIcon;
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private TMP_Text tooltipTitle;
    [SerializeField] private TMP_Text tooltipText;

    public bool IsOpen => panel.gameObject.activeSelf;

    private PlayerInventory inventory;
    private PlayerItemActions actions;
    private HUDController hud;
    private PlayerControls controls;
    private InventorySlotUI hoveredSlot;
    private InventorySlotUI draggedSlot;

    public static InventoryUI CreateFromResources(Transform parent)
    {
        InventoryUI prefab = Resources.Load<InventoryUI>(ResourcePath);
        return prefab != null ? Instantiate(prefab, parent, false) : null;
    }

    public void Initialize(PlayerInventory targetInventory, PlayerItemActions targetActions, HUDController targetHud)
    {
        inventory = targetInventory;
        actions = targetActions;
        hud = targetHud;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Setup(this, i);
        }
        inventory.SlotsChanged += Refresh;
        Refresh();
    }

    void Awake()
    {
        controls = new PlayerControls();
        panel.gameObject.SetActive(false);
        dragIcon.gameObject.SetActive(false);
        tooltip.gameObject.SetActive(false);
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
        if (inventory != null)
        {
            inventory.SlotsChanged -= Refresh;
        }
    }

    void Update()
    {
        // paused or game over
        if (Time.timeScale <= 0f)
        {
            Close();
            return;
        }

        if (controls.Player.Inventory.WasPressedThisFrame())
        {
            SetOpen(!IsOpen);
        }
    }

    public void Close()
    {
        CancelDrag();
        HideTooltip();
        if (IsOpen)
        {
            SetOpen(false);
        }
    }

    private void SetOpen(bool open)
    {
        CancelDrag();
        HideTooltip();
        panel.gameObject.SetActive(open);
        // the panel covers the place of the "[F] Chop" hint, so the hint goes above it
        hud.SetHintOffset(open ? panel.rect.height + 6f : 0f);
    }

    private void Refresh()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Show(inventory.GetSlot(i));
        }

        // the dragged item can disappear in the meantime (eaten with R, used for a campfire)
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

        tooltipTitle.text = stack.Item.DisplayName;
        tooltipText.text = stack.Item.IsEdible
            ? $"{stack.Item.Description}\nRight click - Eat"
            : stack.Item.Description;

        // above the slot
        RectTransform slotRect = (RectTransform)slot.transform;
        tooltip.position = slotRect.TransformPoint(new Vector3(slotRect.rect.center.x, slotRect.rect.yMax + 10f, 0f));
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
        // the HUD canvas is Screen Space - Overlay, so its world position is the screen position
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

    // droppedOn = the UI object under the mouse (null = the game world)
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
