using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// one inventory slot on the screen
public class InventorySlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text keyText; // only on the quick bar
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.12f);
    [SerializeField] private Color hoverColor = new Color(1f, 1f, 1f, 0.28f);

    public int Index { get; private set; }

    private InventoryUI owner;
    private ItemStack lastStack;
    private Coroutine popRoutine;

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
        if (keyText != null)
        {
            keyText.enabled = !stack.IsEmpty && stack.Item.IsEdible; // the keys only work on food
        }

        bool gotMore = !stack.IsEmpty && (stack.Item != lastStack.Item || stack.Count > lastStack.Count);
        if (gotMore && isActiveAndEnabled)
        {
            if (popRoutine != null)
            {
                StopCoroutine(popRoutine);
            }
            popRoutine = StartCoroutine(Pop());
        }
        lastStack = stack;
    }

    private IEnumerator Pop()
    {
        const float Duration = 0.22f;
        for (float time = 0f; time < Duration; time += Time.deltaTime)
        {
            icon.transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, time / Duration);
            yield return null;
        }
        icon.transform.localScale = Vector3.one;
        popRoutine = null;
    }

    // half transparent while dragged
    public void SetDragged(bool dragged)
    {
        icon.color = new Color(1f, 1f, 1f, dragged ? 0.35f : 1f);
    }

    void OnDisable()
    {
        background.color = normalColor;
        icon.transform.localScale = Vector3.one;
        popRoutine = null;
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

    // target slot, runs before OnEndDrag
    public void OnDrop(PointerEventData eventData)
    {
        owner.DropOnSlot(this);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        owner.EndDrag(eventData.pointerCurrentRaycast.gameObject);
    }
}
