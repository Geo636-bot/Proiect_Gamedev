using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// adds missing systems to the scene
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

        // needs a player and a HUD
        if (inventory == null || hud == null)
        {
            return;
        }

        BaseGrid grid = FindOrCreate<BaseGrid>();
        GameObject player = inventory.gameObject;
        GetOrAdd<PlayerHunger>(player);
        PlayerHealth health = GetOrAdd<PlayerHealth>(player);
        GetOrAdd<PlayerModes>(player);
        GetOrAdd<PlayerCrafting>(player);
        GetOrAdd<BaseBuilder>(player);
        GetOrAdd<PlayerVisual>(player);
        GetOrAdd<PlayerGear>(player);
        GetOrAdd<PlayerAttack>(player);
        GetOrAdd<PlayerParry>(player);
        GetOrAdd<BossPowers>(player);

        DayNightCycle cycle = FindOrCreate<DayNightCycle>();
        SurvivalGoal goal = FindOrCreate<SurvivalGoal>();
        goal.Initialize(cycle, health);
        Darkness darkness = Darkness.CreateFromResources();
        darkness.Initialize(health, cycle);
        GreatFire fire = GreatFire.CreateFromResources();
        fire.Initialize(goal, darkness, health);
        FindOrCreate<MonsterPaths>().Initialize(grid, player.transform);
        MonsterSpawner spawner = FindOrCreate<MonsterSpawner>();
        spawner.Initialize(cycle, health, goal);
        FindOrCreate<GameFeel>().Initialize(player, spawner, fire);
        ParryHintUI.Create(player);
        RunSaver saver = FindOrCreate<RunSaver>();
        saver.Initialize(player, cycle, goal, fire, spawner);
        if (RunSave.IsContinuing && RunSave.TryRead(out RunSave save))
        {
            saver.Restore(save);
        }
        RunSave.IsContinuing = false;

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
        PauseMenuController.CreateFromResources(hud.transform).Initialize(goal, player);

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

        helpText.text += "\nR - Eat\nC - Craft\nB - Build\nLMB - Attack, chop, mine\nRMB - Parry\nEsc - Pause";
        GetOrAdd<FadeOut>(controls.gameObject);
    }
}
