using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// buttons of the main menu
public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "Game";

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Settings panel (instance of the SettingsPanel prefab)")]
    [SerializeField] private SettingsPanel settingsPanel;

    [Header("Title (optional)")]
    [Tooltip("if set, the title shows the Product Name from Player Settings")]
    [SerializeField] private TMP_Text titleText;

    private bool hasSave;
    private bool isAsking; // asking before deleting the save
    private float askedTime;

    void OnEnable()
    {
        Bind(continueButton, Continue);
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
        Unbind(continueButton, Continue);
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
        // time may still be paused
        Time.timeScale = 1f;

        if (titleText != null)
        {
            titleText.text = Application.productName;
        }
        if (settingsPanel != null)
        {
            settingsPanel.gameObject.SetActive(false);
        }

        hasSave = RunSave.TryRead(out RunSave save);
        continueButton.gameObject.SetActive(hasSave);
        if (hasSave)
        {
            LabelOf(continueButton).text = $"Continue  Day {save.day}";
            LabelOf(playButton).text = "New game";
        }

        // for keyboard and gamepad
        Select(hasSave ? continueButton : playButton);
    }

    private static TMP_Text LabelOf(Button button)
    {
        return button.GetComponentInChildren<TMP_Text>(true);
    }

    void Update()
    {
        bool back =
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (back && settingsPanel != null && settingsPanel.IsOpen)
        {
            settingsPanel.Close();
        }
    }

    public void Continue()
    {
        RunSave.IsContinuing = true;
        StartGame();
    }

    public void Play()
    {
        if (hasSave && !isAsking)
        {
            StartCoroutine(Ask());
            return;
        }
        if (isAsking && Time.unscaledTime < askedTime + 0.5f)
        {
            return; // ignore a double click
        }
        RunSave.Delete();
        RunSave.IsContinuing = false;
        StartGame();
    }

    private IEnumerator Ask()
    {
        isAsking = true;
        askedTime = Time.unscaledTime;
        LabelOf(playButton).text = "Sure?";
        yield return new WaitForSecondsRealtime(2f);
        LabelOf(playButton).text = "New game";
        isAsking = false;
    }

    private void StartGame()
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

    // keeps keyboard and gamepad working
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
