using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// handles Esc pause menu and the screen at the end of a run
public class PauseMenuController : MonoBehaviour
{
    private const string MainMenuScene = "MainMenu";
    private const float ButtonStep = 70f; // vertical distance between two buttons

    [Header("References")]
    [SerializeField] private SurvivalGoal goal;

    [Header("UI panels (optional - auto-built if empty)")]
    [SerializeField] private GameObject pauseOverlay;
    [SerializeField] private GameObject gameOverOverlay;
    [SerializeField] private TMP_Text gameOverTitle;
    [SerializeField] private TMP_Text resultText;

    public bool IsPaused { get; private set; }
    public bool IsGameOver { get; private set; }

    private PlayerMovement playerMovement;
    private PlayerGatherer playerGatherer;
    private CameraFollow cameraFollow;
    private CampfireCrafter campfireCrafter;
    private PlayerAttack playerAttack;
    private SpearCrafter spearCrafter;
    private SettingsPanel settingsPanel; // created the first time Settings is pressed
    private InventoryUI inventoryUI;
    private bool subscribed;

    public void Initialize(SurvivalGoal targetGoal)
    {
        Unsubscribe();
        goal = targetGoal;
        CacheGameplayScripts();
        EnsureUI();
        Subscribe();
    }

    void Start()
    {
        if (goal == null)
        {
            goal = FindAnyObjectByType<SurvivalGoal>();
        }

        CacheGameplayScripts();
        EnsureUI();
        Subscribe();

        SetOverlayActive(pauseOverlay, false);
        SetOverlayActive(gameOverOverlay, false);
    }

    void OnEnable()
    {
        if (goal != null)
        {
            Subscribe();
        }
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void OnDestroy()
    {
        if (IsPaused || IsGameOver)
        {
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        if (IsGameOver)
        {
            return;
        }

        bool pausePressed =
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        if (pausePressed)
        {
            // Esc first closes the inventory or the settings, then the pause menu
            if (inventoryUI != null && inventoryUI.IsOpen)
            {
                inventoryUI.Close();
            }
            else if (settingsPanel != null && settingsPanel.IsOpen)
            {
                settingsPanel.Close();
            }
            else
            {
                TogglePause();
            }
        }
    }

    public void TogglePause()
    {
        if (IsGameOver)
        {
            return;
        }

        if (IsPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (IsPaused || IsGameOver)
        {
            return;
        }

        IsPaused = true;
        Time.timeScale = 0f;
        SetGameplayEnabled(false);

        if (pauseOverlay != null)
        {
            pauseOverlay.transform.SetAsLastSibling();
            pauseOverlay.SetActive(true);
            SelectFirstButton(pauseOverlay);
        }
    }

    public void ResumeGame()
    {
        if (!IsPaused || IsGameOver)
        {
            return;
        }

        IsPaused = false;
        Time.timeScale = 1f;
        SetGameplayEnabled(true);
        SetOverlayActive(pauseOverlay, false);
    }

    public void RestartGame()
    {
        IsPaused = false;
        IsGameOver = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OpenSettings()
    {
        if (!IsPaused || pauseOverlay == null)
        {
            return;
        }

        if (settingsPanel == null)
        {
            settingsPanel = SettingsPanel.CreateFromResources(pauseOverlay.transform.parent);
            if (settingsPanel == null)
            {
                return;
            }
            settingsPanel.Closed += OnSettingsClosed;
        }

        pauseOverlay.SetActive(false);
        settingsPanel.Open();
    }

    // back to the pause card when Back (or Esc) closes the settings
    private void OnSettingsClosed()
    {
        if (IsPaused && pauseOverlay != null)
        {
            pauseOverlay.SetActive(true);
            pauseOverlay.transform.SetAsLastSibling();
            SelectFirstButton(pauseOverlay);
        }
    }

    public void GoToMainMenu()
    {
        IsPaused = false;
        IsGameOver = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuScene);
    }

    // the button only shows up if the MainMenu scene is in the Build Profiles scene list
    private static bool HasMainMenu()
    {
        return Application.CanStreamedLevelBeLoaded(MainMenuScene);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnRunEnded(bool won)
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;
        IsPaused = false;
        Time.timeScale = 0f;
        SetGameplayEnabled(false);

        SetOverlayActive(pauseOverlay, false);

        if (gameOverTitle != null)
        {
            gameOverTitle.text = won ? "You Survived" : "Game Over";
            gameOverTitle.color = won ? new Color(1f, 0.78f, 0.34f, 1f) : new Color(0.95f, 0.34f, 0.30f, 1f);
        }
        if (resultText != null)
        {
            resultText.text = $"Nights {goal.NightsSurvived} / {goal.TargetNights}\nBest {goal.BestNights}";
        }

        if (gameOverOverlay != null)
        {
            gameOverOverlay.transform.SetAsLastSibling();
            gameOverOverlay.SetActive(true);
            SelectFirstButton(gameOverOverlay);
        }
    }

    private void CacheGameplayScripts()
    {
        if (playerMovement == null)
        {
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        }
        if (playerGatherer == null)
        {
            playerGatherer = FindAnyObjectByType<PlayerGatherer>();
        }
        if (cameraFollow == null)
        {
            cameraFollow = FindAnyObjectByType<CameraFollow>();
        }
        if (campfireCrafter == null)
        {
            campfireCrafter = FindAnyObjectByType<CampfireCrafter>();
        }
        if (playerAttack == null)
        {
            playerAttack = FindAnyObjectByType<PlayerAttack>();
        }
        if (spearCrafter == null)
        {
            spearCrafter = FindAnyObjectByType<SpearCrafter>();
        }
        if (inventoryUI == null)
        {
            inventoryUI = FindAnyObjectByType<InventoryUI>();
        }
    }

    private void SetGameplayEnabled(bool enabledState)
    {
        if (playerMovement != null)
        {
            playerMovement.enabled = enabledState;
        }
        if (playerGatherer != null)
        {
            playerGatherer.enabled = enabledState;
        }
        if (cameraFollow != null)
        {
            cameraFollow.enabled = enabledState;
        }
        if (campfireCrafter != null)
        {
            campfireCrafter.enabled = enabledState;
        }
        if (playerAttack != null)
        {
            playerAttack.enabled = enabledState;
        }
        if (spearCrafter != null)
        {
            spearCrafter.enabled = enabledState;
        }
    }

    private void Subscribe()
    {
        if (subscribed || goal == null)
        {
            return;
        }

        goal.Ended += OnRunEnded;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed || goal == null)
        {
            return;
        }

        goal.Ended -= OnRunEnded;
        subscribed = false;
    }

    // so the menu also works with arrows / gamepad
    private static void SelectFirstButton(GameObject overlay)
    {
        Button button = overlay.GetComponentInChildren<Button>();
        if (button != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }

    private static void SetOverlayActive(GameObject overlay, bool active)
    {
        if (overlay != null)
        {
            overlay.SetActive(active);
        }
    }

    private void EnsureUI()
    {
        if (pauseOverlay != null && gameOverOverlay != null)
        {
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = FindAnyObjectByType<Canvas>();
        }
        if (canvas == null)
        {
            return;
        }

        TMP_FontAsset font = FindSharedFont(canvas);

        if (pauseOverlay == null)
        {
            pauseOverlay = BuildPauseOverlay(canvas.transform, font);
            pauseOverlay.SetActive(false);
        }

        if (gameOverOverlay == null)
        {
            gameOverOverlay = BuildGameOverOverlay(canvas.transform, font);
            gameOverOverlay.SetActive(false);
        }
    }

    private GameObject BuildPauseOverlay(Transform canvasTransform, TMP_FontAsset font)
    {
        GameObject backdrop = CreateBackdrop("PauseOverlay", canvasTransform);
        // Settings and Main Menu only show up if their prefab / scene exist in this branch
        bool hasSettings = SettingsPanel.ExistsInResources();
        bool hasMainMenu = HasMainMenu();
        float extra = ((hasSettings ? 1 : 0) + (hasMainMenu ? 1 : 0)) * ButtonStep;
        RectTransform card = CreateCard("PauseCard", backdrop.transform, new Vector2(440f, 388f + extra));

        CreateLabel("Title", card, font, "Paused", 42f, FontStyles.Bold, new Vector2(0f, -30f), new Vector2(360f, 54f), Color.white);

        float y = -112f;
        CreateButton("ResumeButton", card, font, "Resume", new Vector2(0f, y), new Color(0.24f, 0.56f, 0.32f, 1f), ResumeGame);
        y -= ButtonStep;
        if (hasSettings)
        {
            CreateButton("SettingsButton", card, font, "Settings", new Vector2(0f, y), new Color(0.25f, 0.30f, 0.38f, 1f), OpenSettings);
            y -= ButtonStep;
        }
        CreateButton("RestartButton", card, font, "Restart", new Vector2(0f, y), new Color(0.25f, 0.30f, 0.38f, 1f), RestartGame);
        y -= ButtonStep;
        if (hasMainMenu)
        {
            CreateButton("MainMenuButton", card, font, "Main Menu", new Vector2(0f, y), new Color(0.30f, 0.36f, 0.46f, 1f), GoToMainMenu);
            y -= ButtonStep;
        }
        CreateButton("QuitButton", card, font, "Quit", new Vector2(0f, y), new Color(0.55f, 0.22f, 0.22f, 1f), QuitGame);

        CreateLabel("ControlsFooter", card, font, "WASD Move | LMB Attack | F Gather | R Eat", 16f, FontStyles.Normal,
            new Vector2(0f, y - 82f), new Vector2(400f, 30f), new Color(0.8f, 0.8f, 0.8f, 0.9f));

        return backdrop;
    }

    private GameObject BuildGameOverOverlay(Transform canvasTransform, TMP_FontAsset font)
    {
        GameObject backdrop = CreateBackdrop("GameOverOverlay", canvasTransform);
        bool hasMainMenu = HasMainMenu();
        float extra = hasMainMenu ? ButtonStep : 0f;
        RectTransform card = CreateCard("GameOverCard", backdrop.transform, new Vector2(420f, 340f + extra));

        gameOverTitle = CreateLabel("Title", card, font, "Game Over", 42f, FontStyles.Bold, new Vector2(0f, -34f), new Vector2(360f, 54f),
            new Color(0.95f, 0.34f, 0.30f, 1f));

        resultText = CreateLabel("ResultText", card, font, string.Empty, 24f, FontStyles.Normal,
            new Vector2(0f, -104f), new Vector2(360f, 64f), new Color(0.92f, 0.92f, 0.92f, 1f));

        CreateButton("RestartButton", card, font, "Try Again", new Vector2(0f, -192f), new Color(0.24f, 0.56f, 0.32f, 1f), RestartGame);
        if (hasMainMenu)
        {
            CreateButton("MainMenuButton", card, font, "Main Menu", new Vector2(0f, -264f), new Color(0.30f, 0.36f, 0.46f, 1f), GoToMainMenu);
        }
        CreateButton("QuitButton", card, font, "Quit", new Vector2(0f, -264f - extra), new Color(0.55f, 0.22f, 0.22f, 1f), QuitGame);

        return backdrop;
    }

    private static GameObject CreateBackdrop(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image img = obj.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.58f);
        img.raycastTarget = true;
        return obj;
    }

    private static RectTransform CreateCard(string name, Transform parent, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        Image img = obj.GetComponent<Image>();
        img.color = new Color(0.10f, 0.11f, 0.14f, 0.95f);
        return rect;
    }

    private static TMP_Text CreateLabel(string name, Transform parent, TMP_FontAsset font, string text,
        float fontSize, FontStyles style, Vector2 anchoredPos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void CreateButton(string name, Transform parent, TMP_FontAsset font, string label,
        Vector2 anchoredPos, Color baseColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(280f, 54f);

        Image img = obj.GetComponent<Image>();
        img.color = Color.white;

        Button btn = obj.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = baseColor;
        colors.highlightedColor = Color.Lerp(baseColor, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.2f);
        colors.selectedColor = colors.highlightedColor;
        btn.colors = colors;
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(obj.transform, false);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.text = label;
        tmp.fontSize = 26f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
    }

    private static TMP_FontAsset FindSharedFont(Canvas canvas)
    {
        TMP_Text existing = canvas.GetComponentInChildren<TMP_Text>(true);
        return existing != null ? existing.font : null;
    }
}
