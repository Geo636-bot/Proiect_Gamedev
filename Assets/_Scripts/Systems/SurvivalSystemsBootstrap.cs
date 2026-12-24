using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// wires the survival components at runtime if they are not already placed in the scene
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

        GameObject player = inventory.gameObject;
        PlayerHunger hunger = GetOrAdd<PlayerHunger>(player);
        PlayerHealth health = GetOrAdd<PlayerHealth>(player);
        GetOrAdd<CampfireCrafter>(player);
        GetOrAdd<SpearCrafter>(player);
        GetOrAdd<PlayerAttack>(player);

        DayNightCycle cycle = FindOrCreate<DayNightCycle>();
        SurvivalGoal goal = FindOrCreate<SurvivalGoal>();
        goal.Initialize(cycle, hunger, health);
        FindOrCreate<MonsterSpawner>().Initialize(cycle, health);

        SurvivalHUD survivalHUD = SurvivalHUD.CreateFromResources(hud.transform);
        if (survivalHUD != null)
        {
            survivalHUD.Initialize(player, goal, cycle);
        }
        else
        {
            Debug.LogError("Missing prefab Resources/UI/SurvivalHUD");
        }

        if (Object.FindAnyObjectByType<DayClockUI>() == null)
        {
            hud.gameObject.AddComponent<DayClockUI>().Initialize(cycle);
        }
        if (Object.FindAnyObjectByType<PauseMenuController>() == null)
        {
            hud.gameObject.AddComponent<PauseMenuController>().Initialize(goal);
        }

        UpdateControlsHelp(hud.transform);
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        return target.TryGetComponent(out T component) ? component : target.AddComponent<T>();
    }

    private static T FindOrCreate<T>() where T : Component
    {
        T existing = Object.FindAnyObjectByType<T>();
        return existing != null ? existing : new GameObject(typeof(T).Name).AddComponent<T>();
    }

    private static void UpdateControlsHelp(Transform hudRoot)
    {
        Transform controls = hudRoot.Find("ControlsHelp");
        if (controls == null || !controls.TryGetComponent(out TMP_Text helpText))
        {
            return;
        }

        helpText.text += "\nLMB - Attack\nEsc - Pause";
        GetOrAdd<FadeOut>(controls.gameObject);
    }
}
