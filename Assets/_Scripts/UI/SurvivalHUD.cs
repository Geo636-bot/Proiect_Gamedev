using UnityEngine;

// the survival part of the HUD
public class SurvivalHUD : MonoBehaviour
{
    private const string ResourcePath = "UI/SurvivalHUD"; // inside a Resources folder

    [SerializeField] private HealthBarUI healthBar;
    [SerializeField] private HungerBarUI hungerBar;
    [SerializeField] private StaminaBarUI staminaBar;
    [SerializeField] private CraftingUI crafting;
    [SerializeField] private BuildBarUI building;
    [SerializeField] private GearUI gear;
    [SerializeField] private ModeButtonUI[] modeButtons;
    [SerializeField] private NightsUI nights;
    [SerializeField] private DamageOverlayUI damageOverlay;
    [SerializeField] private HungerAlertUI hungerAlert;
    [SerializeField] private FireArrowUI fireArrow;

    public static SurvivalHUD CreateFromResources(Transform parent)
    {
        SurvivalHUD prefab = Resources.Load<SurvivalHUD>(ResourcePath);
        if (prefab == null)
        {
            return null;
        }
        SurvivalHUD hud = Instantiate(prefab, parent, false);
        hud.transform.SetAsFirstSibling();
        return hud;
    }

    public void Initialize(GameObject player, SurvivalGoal goal, DayNightCycle cycle)
    {
        PlayerInventory inventory = player.GetComponent<PlayerInventory>();
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        PlayerHunger hunger = player.GetComponent<PlayerHunger>();
        PlayerModes modes = player.GetComponent<PlayerModes>();
        PlayerCrafting playerCrafting = player.GetComponent<PlayerCrafting>();
        healthBar.Initialize(health, hunger, inventory);
        hungerBar.Initialize(hunger, inventory);
        staminaBar.Initialize(player.GetComponent<PlayerMovement>());
        crafting.Initialize(inventory, playerCrafting, modes);
        building.Initialize(inventory, modes, player.GetComponent<BaseBuilder>());
        gear.Initialize(inventory, playerCrafting, player.GetComponent<BossPowers>());
        foreach (ModeButtonUI button in modeButtons)
        {
            button.Initialize(modes, playerCrafting);
        }
        nights.Initialize(goal, cycle, playerCrafting);
        damageOverlay.Initialize(health, hunger);
        hungerAlert.Initialize(hunger, goal);
        fireArrow.Initialize(player.transform, cycle);
    }
}
