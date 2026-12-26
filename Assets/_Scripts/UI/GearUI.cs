using TMPro;
using UnityEngine;

// shows the tools of the player
public class GearUI : MonoBehaviour
{
    [SerializeField] private GearSlotUI[] slots;
    [SerializeField] private float refreshInterval = 0.2f;
    [SerializeField] private RectTransform dashShade; // covers boots until dash is ready
    [SerializeField] private TMP_Text damageText; // of the weapon

    private PlayerInventory inventory;
    private PlayerCrafting crafting;
    private BossPowers powers;
    private PlayerAttack attack;
    private float nextRefreshTime;

    public void Initialize(PlayerInventory targetInventory, PlayerCrafting targetCrafting, BossPowers targetPowers)
    {
        inventory = targetInventory;
        crafting = targetCrafting;
        powers = targetPowers;
        attack = inventory.GetComponent<PlayerAttack>();
        inventory.SlotsChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.SlotsChanged -= Refresh;
        }
    }

    void Update()
    {
        if (inventory == null)
        {
            return;
        }
        if (Time.time >= nextRefreshTime)
        {
            nextRefreshTime = Time.time + refreshInterval;
            Refresh();
        }

        float shade = 1f - powers.DashReady;
        if (dashShade.anchorMax.y != shade)
        {
            dashShade.anchorMax = new Vector2(1f, shade);
        }
    }

    private void Refresh()
    {
        foreach (GearSlotUI slot in slots)
        {
            slot.Show(inventory, crafting);
        }
        damageText.text = $"{attack.Damage} dmg";
    }
}
