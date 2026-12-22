using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// one slot on the screen: shows the item and sends the mouse events to InventoryUI
public class InventorySlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.12f);
    [SerializeField] private Color hoverColor = new Color(1f, 1f, 1f, 0.28f);

    public int Index { get; private set; }

    private InventoryUI owner;

    public void Setup(InventoryUI inventoryUI, int index)
    {
        owner = inventoryUI;
        Index = index;
    }

    public void Show(ItemStack stack)
    {
        icon.enabled = !stack.IsEmpty;
        icon.sprite = stack.IsEmpty ? null : stack.Item.Icon;
        countText.text = stack.Count > 1 ? stack.Count.ToString() : string.Empty;
    }

    // half transparent while the item is dragged
    public void SetDragged(bool dragged)
    {
        icon.color = new Color(1f, 1f, 1f, dragged ? 0.35f : 1f);
    }

    void OnDisable()
    {
        background.color = normalColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        background.color = hoverColor;
        owner.ShowTooltip(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        background.color = normalColor;
        owner.HideTooltip();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            owner.UseSlot(Index);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            owner.BeginDrag(this, eventData.position);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        owner.Drag(eventData.position);
    }

    // called on the slot under the mouse, before OnEndDrag
    public void OnDrop(PointerEventData eventData)
    {
        owner.DropOnSlot(this);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        owner.EndDrag(eventData.pointerCurrentRaycast.gameObject);
    }
}
