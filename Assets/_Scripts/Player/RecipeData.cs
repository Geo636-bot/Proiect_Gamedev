using System;
using UnityEngine;

// one crafting recipe
[CreateAssetMenu(fileName = "NewRecipe", menuName = "Game/Recipe")]
public class RecipeData : ScriptableObject
{
    [Serializable]
    public struct Cost
    {
        public ItemData item;
        [Min(1)] public int amount;
    }

    [SerializeField] private ItemData result;
    [SerializeField] private Cost[] costs;

    [Header("When it shows up")]
    [SerializeField] private int order;
    [SerializeField] private bool needsFire;
    [SerializeField] private ItemData[] needsItems = { };
    [SerializeField] private ItemData[] hiddenWith = { }; // hidden when player owns one

    public ItemData Result => result;
    public Cost[] Costs => costs;
    public int Order => order;
    public bool NeedsFire => needsFire;
    public ItemData[] NeedsItems => needsItems;
    public ItemData[] HiddenWith => hiddenWith;
}
