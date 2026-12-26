using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// pause menu and end screen
public class PauseMenuController : MonoBehaviour
{
    private const string ResourcePath = "UI/PauseMenu"; // inside a Resources folder
    private const string MainMenuScene = "MainMenu";

    [Header("Pause")]
    [SerializeField] private GameObject pauseOverlay;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Button quitButton;

    [Header("End of a run")]
    [SerializeField] private CanvasGroup endOverlay;
    [SerializeField] private TMP_Text endTitle;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button againButton;
    [SerializeField] private Button endMenuButton;
    [SerializeField] private Button endQuitButton;
    [SerializeField] private float endDelay = 1f;
    [SerializeField] private float endFade = 0.5f;

    public bool IsPaused { get; private set; }
    public bool IsGameOver { get; private set; }
    public bool ShowsPauseCard => IsPaused && pauseOverlay.activeSelf;

    private SurvivalGoal goal;
    private CameraFollow cameraFollow;
    private PlayerModes modes;
    private Behaviour[] gameplay; // switched off while paused
    private SettingsPanel settingsPanel; // created on first use
    private Button askedButton;
    private float askedTime;

    public static PauseMenuController CreateFromResources(Transform parent)
    {
        return Instantiate(Resources.Load<PauseMenuController>(ResourcePath), parent, false);
    }

    public void Initialize(SurvivalGoal targetGoal, GameObject player)
    {
        goal = targetGoal;
        goal.Ended += OnRunEnded;
        cameraFollow = FindAnyObjectByType<CameraFollow>();
        modes = player.GetComponent<PlayerModes>();
        gameplay = new Behaviour[]
        {
            cameraFollow, modes, player.GetComponent<PlayerMovement>(), player.GetComponent<PlayerGatherer>(),
            player.GetComponent<PlayerCrafting>(), player.GetComponent<PlayerAttack>(), player.GetComponent<PlayerParry>()
        };
    }

    void Awake()
    {
        resumeButton.onClick.AddListener(ResumeGame);
        settingsButton.onClick.AddListener(OpenSettings);
        restartButton.onClick.AddListener(() => AskFirst(restartButton, RestartGame));
        menuButton.onClick.AddListener(() => AskFirst(menuButton, GoToMainMenu));
        quitButton.onClick.AddListener(() => AskFirst(quitButton, QuitGame));
        againButton.onClick.AddListener(RestartGame);
        endMenuButton.onClick.AddListener(GoToMainMenu);
        endQuitButton.onClick.AddListener(QuitGame);
        pauseOverlay.SetActive(false);
        endOverlay.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (goal != null)
        {
            goal.Ended -= OnRunEnded;
        }
        Time.timeScale = 1f;
    }

    void Update()
    {
        bool pressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
            || (Gamepad.current != null && IsPaused && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (!pressed || IsGameOver)
        {
            return;
        }

        // closes open panels before pausing
        if (modes.Current != PlayerMode.None)
        {
            modes.Close();
        }
        else if (settingsPanel != null && settingsPanel.IsOpen)
        {
            settingsPanel.Close();
        }
        else if (IsPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    private void PauseGame()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        SetGameplayEnabled(false);
        ShowPauseCard();
    }

    private void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SetGameplayEnabled(true);
        pauseOverlay.SetActive(false);
    }

    private void ShowPauseCard()
    {
        transform.SetAsLastSibling();
        pauseOverlay.SetActive(true);
        Select(resumeButton);
    }

    private void OpenSettings()
    {
        if (settingsPanel == null)
        {
            settingsPanel = SettingsPanel.CreateFromResources(transform);
            settingsPanel.Closed += ShowPauseCard;
        }
        pauseOverlay.SetActive(false);
        settingsPanel.Open();
    }

    private void RestartGame()
    {
        RunSave.Delete();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void GoToMainMenu()
    {
        RunSaver.Current.TrySave();
        SceneManager.LoadScene(MainMenuScene);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // first press only asks
    private void AskFirst(Button button, Action action)
    {
        if (askedButton == null)
        {
            StartCoroutine(Ask(button));
        }
        // ignores a fast second click
        else if (askedButton == button && Time.unscaledTime - askedTime > 0.5f)
        {
            action();
        }
    }

    private IEnumerator Ask(Button button)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        string text = label.text;
        askedButton = button;
        askedTime = Time.unscaledTime;
        label.text = "Sure?";
        yield return new WaitForSecondsRealtime(2f);
        label.text = text;
        askedButton = null;
    }

    private void OnRunEnded(DeathCause cause)
    {
        IsGameOver = true;
        IsPaused = false;
        SetGameplayEnabled(false);
        cameraFollow.enabled = true; // still shakes from the last hit
        cameraFollow.StopShowing();

        endTitle.text = cause == DeathCause.Hunger ? "You Starved"
            : cause == DeathCause.Darkness ? "Lost in the Dark" : "You Died";
        string best = goal.IsNewBest ? $"<color=#FFBD48>New best {goal.BestNights}</color>" : $"Best {goal.BestNights}";
        resultText.text = $"Nights {goal.NightsSurvived}\n{best}";
        StartCoroutine(ShowEndScreen());
    }

    // delayed to avoid accidental clicks
    private IEnumerator ShowEndScreen()
    {
        yield return new WaitForSecondsRealtime(endDelay);
        Time.timeScale = 0f;

        transform.SetAsLastSibling();
        endOverlay.gameObject.SetActive(true);
        endOverlay.interactable = false;
        for (float time = 0f; time < endFade; time += Time.unscaledDeltaTime)
        {
            endOverlay.alpha = time / endFade;
            yield return null;
        }
        endOverlay.alpha = 1f;
        yield return new WaitForSecondsRealtime(0.25f);
        endOverlay.interactable = true;
        Select(againButton);
    }

    private void SetGameplayEnabled(bool isEnabled)
    {
        foreach (Behaviour script in gameplay)
        {
            script.enabled = isEnabled;
        }
    }

    // for arrow keys and gamepad
    private static void Select(Button button)
    {
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}
