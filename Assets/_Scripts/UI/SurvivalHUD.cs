using UnityEngine;

// bars, recipes and nights on the HUD
// prefab: _Prefabs/Resources/UI/SurvivalHUD, added by SurvivalSystemsBootstrap
public class SurvivalHUD : MonoBehaviour
{
    private const string ResourcePath = "UI/SurvivalHUD"; // inside a Resources folder

    [SerializeField] private HealthBarUI healthBar;
    [SerializeField] private HungerBarUI hungerBar;
    [SerializeField] private StaminaBarUI staminaBar;
    [SerializeField] private CraftingUI crafting;
    [SerializeField] private NightsUI nights;
    [SerializeField] private DamageOverlayUI damageOverlay;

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
        healthBar.Initialize(health);
        hungerBar.Initialize(player.GetComponent<PlayerHunger>(), inventory);
        staminaBar.Initialize(player.GetComponent<PlayerMovement>());
        crafting.Initialize(inventory, player.GetComponent<CampfireCrafter>(), player.GetComponent<SpearCrafter>());
        nights.Initialize(goal, cycle);
        damageOverlay.Initialize(health);
    }
}
