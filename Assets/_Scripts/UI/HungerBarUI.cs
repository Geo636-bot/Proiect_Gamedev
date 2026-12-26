using UnityEngine;

// player hunger on the HUD
public class HungerBarUI : MonoBehaviour
{
    [SerializeField] private StatBarUI bar;
    [SerializeField] private GameObject eatKey;
    [SerializeField] private GameObject warmIcon; // hunger drops slower at a fire

    private PlayerHunger hunger;
    private PlayerInventory inventory;

    public void Initialize(PlayerHunger targetHunger, PlayerInventory targetInventory)
    {
        hunger = targetHunger;
        inventory = targetInventory;
        hunger.Changed += OnHungerChanged;
        hunger.NothingToEat += bar.Shake;
        inventory.Changed += OnInventoryChanged;
        OnHungerChanged(hunger.CurrentHunger, hunger.MaxHunger);
    }

    void OnDestroy()
    {
        if (hunger != null)
        {
            hunger.Changed -= OnHungerChanged;
            hunger.NothingToEat -= bar.Shake;
        }
        if (inventory != null)
        {
            inventory.Changed -= OnInventoryChanged;
        }
    }

    void Update()
    {
        bool isWarm = hunger != null && Campfire.IsNearLitCampfire(hunger.transform.position);
        if (warmIcon.activeSelf != isWarm)
        {
            warmIcon.SetActive(isWarm);
        }
    }

    private void OnHungerChanged(float current, float max)
    {
        bar.Show(current / max);
        RefreshKey();
    }

    private void OnInventoryChanged(ResourceType type, int count)
    {
        RefreshKey();
    }

    private void RefreshKey()
    {
        eatKey.SetActive(hunger.NormalizedHunger < 0.75f && hunger.HasFood);
    }
}
