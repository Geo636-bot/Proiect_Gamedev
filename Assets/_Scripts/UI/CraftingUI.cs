using UnityEngine;

// keeps the campfire and spear cards up to date
public class CraftingUI : MonoBehaviour
{
    [SerializeField] private CraftCardUI campfireCard;
    [SerializeField] private CraftCardUI spearCard;
    [SerializeField] private float refreshInterval = 0.2f;

    private PlayerInventory inventory;
    private CampfireCrafter campfire;
    private SpearCrafter spear;
    private float nextRefreshTime;

    public void Initialize(PlayerInventory targetInventory, CampfireCrafter campfireCrafter, SpearCrafter spearCrafter)
    {
        inventory = targetInventory;
        campfire = campfireCrafter;
        spear = spearCrafter;
        inventory.SlotsChanged += Refresh;
        campfire.CampfireCrafted += campfireCard.PlayDone;
        campfire.CampfireRefueled += campfireCard.PlayDone;
        campfire.CampfireFailed += campfireCard.PlayFail;
        spear.Failed += spearCard.PlayFail;
        Refresh();
    }

    void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.SlotsChanged -= Refresh;
        }
        if (campfire != null)
        {
            campfire.CampfireCrafted -= campfireCard.PlayDone;
            campfire.CampfireRefueled -= campfireCard.PlayDone;
            campfire.CampfireFailed -= campfireCard.PlayFail;
        }
        if (spear != null)
        {
            spear.Failed -= spearCard.PlayFail;
        }
    }

    void Update()
    {
        // the campfire card also depends on the fire next to the player
        if (inventory != null && Time.time >= nextRefreshTime)
        {
            nextRefreshTime = Time.time + refreshInterval;
            Refresh();
        }
    }

    private void Refresh()
    {
        if (campfire.CanRefuel)
        {
            campfireCard.Show(inventory, campfire.RefuelWoodCost, 0);
        }
        else
        {
            campfireCard.Show(inventory, campfire.WoodCost, campfire.StoneCost);
        }

        spearCard.gameObject.SetActive(!spear.HasSpear);
        spearCard.Show(inventory, spear.WoodCost, spear.StoneCost);
    }
}
