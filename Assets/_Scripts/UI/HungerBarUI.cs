using UnityEngine;

// player hunger on the HUD
public class HungerBarUI : MonoBehaviour
{
    [SerializeField] private StatBarUI bar;
    [SerializeField] private GameObject eatKey;

    private PlayerHunger hunger;
    private PlayerInventory inventory;

    public void Initialize(PlayerHunger targetHunger, PlayerInventory targetInventory)
    {
        hunger = targetHunger;
        inventory = targetInventory;
        hunger.Changed += OnHungerChanged;
        inventory.Changed += OnInventoryChanged;
        OnHungerChanged(hunger.CurrentHunger, hunger.MaxHunger);
    }

    void OnDestroy()
    {
        if (hunger != null)
        {
            hunger.Changed -= OnHungerChanged;
        }
        if (inventory != null)
        {
            inventory.Changed -= OnInventoryChanged;
        }
    }

    private void OnHungerChanged(float current, float max)
    {
        bar.Show(current / max);
        RefreshKey();
    }

    private void OnInventoryChanged(ResourceType type, int count)
    {
        if (type == ResourceType.Berries)
        {
            RefreshKey();
        }
    }

    private void RefreshKey()
    {
        eatKey.SetActive(hunger.NormalizedHunger < 0.75f && inventory.GetCount(ResourceType.Berries) > 0);
    }
}
