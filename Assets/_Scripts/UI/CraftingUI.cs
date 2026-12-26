using System.Collections.Generic;
using UnityEngine;

// crafting row above the quick bar
public class CraftingUI : MonoBehaviour
{
    [SerializeField] private GameObject row;
    [SerializeField] private CraftCardUI cardTemplate;
    [SerializeField] private float refreshInterval = 0.15f;

    private PlayerInventory inventory;
    private PlayerCrafting crafting;
    private PlayerModes modes;
    private CraftCardUI[] cards;
    private float nextRefreshTime;

    public void Initialize(PlayerInventory targetInventory, PlayerCrafting targetCrafting, PlayerModes targetModes)
    {
        inventory = targetInventory;
        crafting = targetCrafting;
        modes = targetModes;

        cards = new CraftCardUI[crafting.Recipes.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i] = Instantiate(cardTemplate, cardTemplate.transform.parent);
            cards[i].Setup(crafting.Recipes[i], crafting);
        }
        cardTemplate.gameObject.SetActive(false);

        inventory.SlotsChanged += Refresh;
        modes.Changed += OnModeChanged;
        crafting.Crafted += OnCrafted;
        crafting.Failed += OnFailed;
        OnModeChanged(modes.Current);
    }

    void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.SlotsChanged -= Refresh;
        }
        if (modes != null)
        {
            modes.Changed -= OnModeChanged;
        }
        if (crafting != null)
        {
            crafting.Crafted -= OnCrafted;
            crafting.Failed -= OnFailed;
        }
    }

    void Update()
    {
        // some recipes need a fire nearby
        if (row.activeSelf && Time.time >= nextRefreshTime)
        {
            Refresh();
        }
    }

    private void OnModeChanged(PlayerMode mode)
    {
        row.SetActive(mode == PlayerMode.Craft);
        Refresh();
    }

    private void Refresh()
    {
        if (!row.activeSelf)
        {
            return;
        }

        nextRefreshTime = Time.time + refreshInterval;
        List<RecipeData> available = crafting.GetAvailable();
        foreach (CraftCardUI card in cards)
        {
            card.Refresh(inventory, available.IndexOf(card.Recipe));
        }
    }

    private void OnCrafted(RecipeData recipe)
    {
        CardFor(recipe).PlayDone();
    }

    private void OnFailed(RecipeData recipe)
    {
        CardFor(recipe).PlayFail();
    }

    private CraftCardUI CardFor(RecipeData recipe)
    {
        return System.Array.Find(cards, card => card.Recipe == recipe);
    }
}
