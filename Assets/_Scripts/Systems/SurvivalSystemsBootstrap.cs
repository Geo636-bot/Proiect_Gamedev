using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// wires Sprint 2 survival components at runtime if they are not already placed in the scene
// keeps Game.unity untouched to avoid merge conflicts while multiple teammates edit the project
public static class SurvivalSystemsBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayerInventory inventory = Object.FindAnyObjectByType<PlayerInventory>();
        HUDController hud = Object.FindAnyObjectByType<HUDController>();

        // only attach in gameplay scenes that have both a player and a HUD
        if (inventory == null || hud == null)
        {
            return;
        }

        PlayerHunger hunger = inventory.GetComponent<PlayerHunger>();
        if (hunger == null)
        {
            hunger = inventory.gameObject.AddComponent<PlayerHunger>();
        }

        CampfireCrafter crafter = inventory.GetComponent<CampfireCrafter>();
        if (crafter == null)
        {
            inventory.gameObject.AddComponent<CampfireCrafter>();
        }

        DayNightCycle cycle = Object.FindAnyObjectByType<DayNightCycle>();
        if (cycle == null)
        {
            GameObject cycleObj = new GameObject("DayNightCycle");
            cycle = cycleObj.AddComponent<DayNightCycle>();
        }

        HungerBarUI hungerUI = Object.FindAnyObjectByType<HungerBarUI>();
        if (hungerUI == null)
        {
            hungerUI = hud.gameObject.AddComponent<HungerBarUI>();
            hungerUI.Initialize(hunger, inventory);
        }

        DayClockUI clockUI = Object.FindAnyObjectByType<DayClockUI>();
        if (clockUI == null)
        {
            clockUI = hud.gameObject.AddComponent<DayClockUI>();
            clockUI.Initialize(cycle);
        }

        PauseMenuController pauseMenu = Object.FindAnyObjectByType<PauseMenuController>();
        if (pauseMenu == null)
        {
            pauseMenu = hud.gameObject.AddComponent<PauseMenuController>();
            pauseMenu.Initialize(hunger);
        }

        UpdateControlsHelp(hud.transform);
    }

    private static void UpdateControlsHelp(Transform hudRoot)
    {
        Transform controlsTransform = hudRoot.Find("ControlsHelp");
        if (controlsTransform == null)
        {
            return;
        }

        TMP_Text helpText = controlsTransform.GetComponent<TMP_Text>();
        if (helpText == null || helpText.text.Contains("Eat Berry"))
        {
            return;
        }

        helpText.text += "\nF - Eat Berry\nC - Campfire\nEsc - Pause";

        RectTransform rect = controlsTransform.GetComponent<RectTransform>();
        if (rect != null && rect.sizeDelta.y < 245f)
        {
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, 245f);
        }
    }
}
