using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// main menu: Play, Settings (shared SettingsPanel prefab, the audio settings go in it later), Quit
public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "Game";

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Settings panel (instance of the SettingsPanel prefab)")]
    [SerializeField] private SettingsPanel settingsPanel;

    [Header("Title (optional)")]
    [Tooltip("if set, the title shows the Product Name from Player Settings")]
    [SerializeField] private TMP_Text titleText;

    void OnEnable()
    {
        Bind(playButton, Play);
        Bind(settingsButton, OpenSettings);
        Bind(quitButton, Quit);
        if (settingsPanel != null)
        {
            settingsPanel.Closed += OnSettingsClosed;
        }
    }

    void OnDisable()
    {
        Unbind(playButton, Play);
        Unbind(settingsButton, OpenSettings);
        Unbind(quitButton, Quit);
        if (settingsPanel != null)
        {
            settingsPanel.Closed -= OnSettingsClosed;
        }
    }

    void Start()
    {
        // if we come back from a paused game, time would still be stopped
        Time.timeScale = 1f;

        if (titleText != null)
        {
            titleText.text = Application.productName;
        }
        if (settingsPanel != null)
        {
            settingsPanel.gameObject.SetActive(false);
        }

        // so the menu also works with arrows / gamepad, not only the mouse
        Select(playButton);
    }

    public void Play()
    {
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError($"Scene '{gameSceneName}' is not in the Build Profiles scene list.");
            return;
        }
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.Open();
        }
    }

    // back on the Settings button, so the keyboard / gamepad keeps working
    private void OnSettingsClosed()
    {
        Select(settingsButton);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void Select(Button button)
    {
        if (button != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }

    private static void Bind(Button button, UnityAction action)
    {
        if (button != null)
        {
            button.onClick.AddListener(action);
        }
    }

    private static void Unbind(Button button, UnityAction action)
    {
        if (button != null)
        {
            button.onClick.RemoveListener(action);
        }
    }
}
