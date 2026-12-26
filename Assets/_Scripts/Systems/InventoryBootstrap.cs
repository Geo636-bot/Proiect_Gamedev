using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// adds the inventory UI at runtime
public static class InventoryBootstrap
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
        if (inventory == null || hud == null || Object.FindAnyObjectByType<InventoryUI>() != null)
        {
            return;
        }

        if (!inventory.TryGetComponent(out PlayerItemActions actions))
        {
            actions = inventory.gameObject.AddComponent<PlayerItemActions>();
        }
        if (!inventory.TryGetComponent(out PlayerModes modes))
        {
            modes = inventory.gameObject.AddComponent<PlayerModes>();
        }

        InventoryUI ui = InventoryUI.CreateFromResources(hud.transform);
        if (ui == null)
        {
            Debug.LogError("Missing prefab Resources/UI/InventoryUI");
            return;
        }
        ui.Initialize(inventory, actions, modes, hud);

        Transform help = hud.transform.Find("ControlsHelp");
        if (help != null && help.TryGetComponent(out TMP_Text helpText))
        {
            helpText.text += "\nTab - Bag";
        }
    }
}
