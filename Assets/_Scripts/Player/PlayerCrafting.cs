using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// makes items with numbers or clicks
[RequireComponent(typeof(PlayerInventory), typeof(PlayerModes))]
public class PlayerCrafting : MonoBehaviour
{
    private const string RecipesPath = "Recipes"; // inside a Resources folder

    public RecipeData[] Recipes { get; private set; }

    public event Action<RecipeData> Crafted;
    public event Action<RecipeData> Failed;

    private PlayerInventory inventory;
    private PlayerModes modes;
    private readonly List<RecipeData> available = new List<RecipeData>();

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        modes = GetComponent<PlayerModes>();
        Recipes = Resources.LoadAll<RecipeData>(RecipesPath);
        Array.Sort(Recipes, (a, b) => a.Order.CompareTo(b.Order));
        modes.NumberPressed += OnNumber;
    }

    void OnDestroy()
    {
        modes.NumberPressed -= OnNumber;
    }

    // gamepad makes the first affordable item
    void Update()
    {
        bool pressed = Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame;
        if (!pressed || modes.Current != PlayerMode.Craft)
        {
            return;
        }
        RecipeData recipe = GetAvailable().Find(CanAfford);
        if (recipe != null)
        {
            TryCraft(recipe);
        }
    }

    // useful recipes, in number order
    public List<RecipeData> GetAvailable()
    {
        available.Clear();
        foreach (RecipeData recipe in Recipes)
        {
            if (IsAvailable(recipe))
            {
                available.Add(recipe);
            }
        }
        return available;
    }

    public bool IsAvailable(RecipeData recipe)
    {
        if (recipe.NeedsFire && !Campfire.IsNearLitCampfire(transform.position))
        {
            return false;
        }
        foreach (ItemData item in recipe.NeedsItems)
        {
            if (inventory.GetCount(item.Type) <= 0)
            {
                return false;
            }
        }
        foreach (ItemData item in recipe.HiddenWith)
        {
            if (inventory.GetCount(item.Type) > 0)
            {
                return false;
            }
        }
        return true;
    }

    public bool CanAfford(RecipeData recipe)
    {
        foreach (RecipeData.Cost cost in recipe.Costs)
        {
            if (inventory.GetCount(cost.item.Type) < cost.amount)
            {
                return false;
            }
        }
        return true;
    }

    public bool TryCraft(RecipeData recipe)
    {
        if (!enabled || Time.timeScale <= 0f || !IsAvailable(recipe))
        {
            return false;
        }
        if (!CanAfford(recipe))
        {
            Failed?.Invoke(recipe);
            return false;
        }

        foreach (RecipeData.Cost cost in recipe.Costs)
        {
            inventory.Add(cost.item.Type, -cost.amount);
        }
        int left = inventory.Add(recipe.Result.Type, 1);
        if (left > 0)
        {
            ItemPickup.Spawn(new ItemStack(recipe.Result, left), transform.position);
        }
        Crafted?.Invoke(recipe);
        return true;
    }

    private void OnNumber(int number)
    {
        if (modes.Current == PlayerMode.Craft && number < GetAvailable().Count)
        {
            TryCraft(available[number]);
        }
    }
}
