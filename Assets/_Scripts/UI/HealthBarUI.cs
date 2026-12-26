using TMPro;
using UnityEngine;

// player health on the HUD
public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private StatBarUI bar;
    [SerializeField] private TMP_Text numbers; // current and max health
    [SerializeField] private GameObject eatKey; // shown when food would heal
    [SerializeField] private GameObject healIcon; // shown while healing at the fire

    private PlayerHealth health;
    private PlayerHunger hunger;
    private PlayerInventory inventory;

    public void Initialize(PlayerHealth targetHealth, PlayerHunger targetHunger, PlayerInventory targetInventory)
    {
        health = targetHealth;
        hunger = targetHunger;
        inventory = targetInventory;
        health.Changed += OnHealthChanged;
        inventory.Changed += OnInventoryChanged;
        OnHealthChanged(health.Current, health.Max);
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.Changed -= OnHealthChanged;
        }
        if (inventory != null)
        {
            inventory.Changed -= OnInventoryChanged;
        }
    }

    void Update()
    {
        if (health != null && healIcon.activeSelf != health.IsHealing)
        {
            healIcon.SetActive(health.IsHealing);
        }
    }

    private void OnHealthChanged(float current, float max)
    {
        bar.Show(current / max);
        numbers.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}"; // 0 only when dead
        eatKey.SetActive(hunger.WouldHeal);
    }

    private void OnInventoryChanged(ResourceType type, int count)
    {
        eatKey.SetActive(hunger.WouldHeal);
    }
}
