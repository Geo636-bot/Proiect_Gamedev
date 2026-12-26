using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// one card in the crafting row
public class CraftCardUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private RectTransform content;
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private CraftCostUI[] costs;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color(0.04f, 0.05f, 0.07f, 0.68f);
    [SerializeField] private Color readyColor = new Color(0.95f, 0.70f, 0.22f, 0.9f); // just became possible
    [SerializeField] private Color doneColor = new Color(0.20f, 0.45f, 0.24f, 0.75f);
    [SerializeField] private Color failColor = new Color(0.62f, 0.16f, 0.14f, 0.85f);

    public RecipeData Recipe { get; private set; }

    private PlayerCrafting crafting;
    private Coroutine blinkRoutine;
    private bool wasReady;
    private bool isHovered;

    public void Setup(RecipeData recipe, PlayerCrafting playerCrafting)
    {
        Recipe = recipe;
        crafting = playerCrafting;
        icon.sprite = recipe.Result.Icon;
        for (int i = 0; i < costs.Length; i++)
        {
            costs[i].gameObject.SetActive(i < recipe.Costs.Length);
        }
    }

    // index -1 hides the card
    public void Refresh(PlayerInventory inventory, int index)
    {
        bool wasVisible = gameObject.activeSelf;
        gameObject.SetActive(index >= 0);
        if (index < 0)
        {
            wasReady = false;
            return;
        }

        keyText.text = (index + 1).ToString();

        for (int i = 0; i < Recipe.Costs.Length; i++)
        {
            RecipeData.Cost cost = Recipe.Costs[i];
            costs[i].Show(cost.item.Icon, cost.amount, inventory.GetCount(cost.item.Type) >= cost.amount);
        }
        bool isReady = crafting.CanAfford(Recipe);
        icon.color = new Color(1f, 1f, 1f, isReady ? 1f : 0.4f);
        if (isReady && !wasReady && wasVisible)
        {
            Blink(readyColor, 0f);
        }
        wasReady = isReady;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            crafting.TryCraft(Recipe);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        InventoryUI.Current.ShowTooltip(Recipe.Result, (RectTransform)transform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        InventoryUI.Current.HideTooltip();
    }

    public void PlayDone()
    {
        Blink(doneColor, 0f);
    }

    public void PlayFail()
    {
        Blink(failColor, 7f);
    }

    void OnDisable()
    {
        // do not leave the tooltip open
        if (isHovered && InventoryUI.Current != null)
        {
            InventoryUI.Current.HideTooltip();
        }
        isHovered = false;
        blinkRoutine = null;
        content.anchoredPosition = Vector2.zero;
        background.color = normalColor;
    }

    private void Blink(Color color, float shake)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }
        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
        }
        blinkRoutine = StartCoroutine(BlinkRoutine(color, shake));
    }

    private IEnumerator BlinkRoutine(Color color, float shake)
    {
        const float Duration = 0.35f;
        for (float time = 0f; time < Duration; time += Time.deltaTime)
        {
            float left = 1f - time / Duration;
            background.color = Color.Lerp(normalColor, color, left);
            content.anchoredPosition = Vector2.right * (Mathf.Sin(time * 60f) * shake * left);
            yield return null;
        }
        content.anchoredPosition = Vector2.zero;
        background.color = normalColor;
        blinkRoutine = null;
    }
}
