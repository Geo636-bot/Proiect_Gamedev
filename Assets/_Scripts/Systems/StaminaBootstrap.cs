using UnityEngine;
using UnityEngine.SceneManagement;

// adds the stamina bar at runtime, same idea as SurvivalSystemsBootstrap
// (separate file so we dont get merge conflicts on the same script)
public static class StaminaBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayerMovement movement = Object.FindAnyObjectByType<PlayerMovement>();
        HUDController hud = Object.FindAnyObjectByType<HUDController>();
        if (movement == null || hud == null)
        {
            return;
        }

        if (Object.FindAnyObjectByType<StaminaBarUI>() == null)
        {
            StaminaBarUI bar = hud.gameObject.AddComponent<StaminaBarUI>();
            bar.Initialize(movement);
        }
    }
}
